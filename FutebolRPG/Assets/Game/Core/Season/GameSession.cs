using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // O que aconteceu na rodada, para a tela de pós-jogo.
    public class PostMatchReport
    {
        public MatchResult UserMatch;
        public List<MatchResult> OtherResults = new List<MatchResult>();
        // Subidas de nível do time do usuário nesta semana (treino, eventos e partida).
        public List<LevelUp> LevelUps = new List<LevelUp>();
    }

    // Resumo do fim da temporada.
    public class SeasonSummary
    {
        public List<TableRow> FinalTable = new List<TableRow>();
        public bool ObjectiveMet;
        // null enquanto a temporada não acabou.
        public string ChampionId;
        public List<(string playerId, int levelsGained, List<string> traitsGained)> UserPlayers
            = new List<(string playerId, int levelsGained, List<string> traitsGained)>();
    }

    // A temporada em andamento: liga o ciclo Semana → Partida → Pós-jogo de todos os sistemas.
    // Guarda um único gerador aleatório; o estado dele vai no save, então carregar e continuar
    // dá exatamente o mesmo resultado que continuar sem salvar.
    public class GameSession
    {
        readonly GameData _data;
        readonly XorShiftRandom _rng;
        readonly ProgressionService _prog;
        // Partida do usuário em andamento (só na fase Partida).
        MatchSimulation _userMatch;

        public SeasonState State { get; }
        // A partida do usuário em andamento: a mesma que StartUserMatch devolveu (null fora da fase Partida).
        // A interface pode pegá-la aqui para jogar e depois passar para FinishRound.
        public MatchSimulation CurrentMatch => _userMatch;
        public GameData Data => _data;
        public bool IsSeasonOver => State.Phase == WeekPhase.FimDeTemporada;
        public Team UserTeam => State.UserTeam;
        // Quem escolhe os traços dos times do computador (null = regra padrão da IA).
        // Só para simulações (balanceamento); não vai para o save.
        public ITraitChooser AiTraitChooser { get; set; }

        GameSession(GameData data, SeasonState state, XorShiftRandom rng)
        {
            _data = data;
            State = state;
            _rng = rng;
            _prog = new ProgressionService(data);
        }

        // ---------- Criar, salvar e carregar ----------

        public static GameSession NewSeason(GameData data, ulong seed, string userTeam = null)
        {
            var rng = new XorShiftRandom(seed);
            var teams = LeagueGenerator.Generate(data, rng, userTeam);
            FaceAssigner.FillMissing(teams, seed);
            var user = teams.Single(t => t.IsUserControlled);
            var ids = teams.Select(t => t.Id).ToList();
            var state = new SeasonState
            {
                Seed = seed,
                Teams = teams,
                UserTeamId = user.Id,
                Schedule = Schedule.DoubleRoundRobin(ids),
                Table = new LeagueTable(ids),
                ObjectiveTopN = data.Tuning.ObjectiveTopN,
                Phase = WeekPhase.Semana,
            };
            foreach (var p in user.Squad)
            {
                state.LevelAtSeasonStart[p.Id] = p.Level;
                state.TraitsAtSeasonStart[p.Id] = new List<string>(p.TraitIds);
            }

            var g = new GameSession(data, state, rng);
            g.PrepareAiTeams();
            // Escalação inicial do usuário (ele pode trocar com SetLineup).
            var (formationId, lineup) = AiManager.ChooseLineup(user, data);
            user.FormationId = formationId;
            user.LineupIds = lineup;
            user.BenchIds = AiManager.ChooseBench(user, lineup, data.Tuning);
            state.PendingEvents = EventDeck.Draw(state, data, rng);
            return g;
        }

        // Só salva fora da partida (o save é da semana, não do meio do jogo).
        public string Save()
        {
            if (State.Phase == WeekPhase.Partida)
                throw new InvalidOperationException("Não dá para salvar durante a partida.");
            State.SaveVersion = SeasonState.CurrentSaveVersion;
            State.Rng = _rng.GetState();
            return SeasonSerializer.ToJson(State);
        }

        public static GameSession Load(GameData data, string json)
        {
            var state = SeasonSerializer.FromJson(json);
            if (state.SaveVersion >= 1 && state.SaveVersion < SeasonState.OldestSaveVersion)
                throw new InvalidOperationException("Esta carreira é de uma versão antiga do jogo e não abre mais. Comece uma nova temporada.");
            if (state.SaveVersion < 1 || state.SaveVersion > SeasonState.CurrentSaveVersion)
                throw new InvalidOperationException($"Save de versão desconhecida ({state.SaveVersion}): " +
                                                    $"este jogo lê saves da versão {SeasonState.OldestSaveVersion} até a {SeasonState.CurrentSaveVersion}.");
            ValidateLoaded(state);
            FaceAssigner.FillMissing(state.Teams, state.Seed); // save anterior às imagens
            var rng = new XorShiftRandom(state.Seed);
            rng.SetState(state.Rng);
            return new GameSession(data, state, rng);
        }

        // Confere o save antes de usar: uma parte faltando vira um erro claro, não um NullReferenceException depois.
        static void ValidateLoaded(SeasonState s)
        {
            void Require(bool ok, string problem)
            {
                if (!ok) throw new InvalidOperationException("Save inválido: " + problem + ".");
            }
            Require(s.Phase != WeekPhase.Partida, "salvo no meio de uma partida");
            Require(s.Rng != null && (s.Rng.S0 != 0 || s.Rng.S1 != 0), "estado do gerador aleatório ausente");
            Require(s.Teams != null && s.Teams.All(t => t != null), "lista de times ausente");
            Require(s.UserTeam != null, "time do usuário não encontrado");
            Require(s.Teams.All(t => t.LineupIds != null && t.BenchIds != null), "escalação ausente");
            Require(s.Schedule != null && s.Schedule.All(r => r != null), "calendário ausente");
            Require(s.Table != null && s.Table.Rows != null, "tabela ausente");
            Require(s.Coach != null, "técnico ausente");
            Require(s.PendingEvents != null, "lista de eventos pendentes ausente");
            Require(s.WeekLevelUps != null, "lista de subidas de nível da semana ausente");
            Require(s.MinutesThisSeason != null && s.EventLastRound != null
                    && s.LevelAtSeasonStart != null && s.TraitsAtSeasonStart != null, "dados da temporada ausentes");
            // Rodadas jogadas: de 0 até o total; o total só no fim da temporada.
            int lastRound = s.Phase == WeekPhase.FimDeTemporada ? s.Schedule.Count : s.Schedule.Count - 1;
            Require(s.CurrentRound >= 0 && s.CurrentRound <= lastRound,
                    $"rodada {s.CurrentRound} fora do calendário (0 a {lastRound})");
        }

        // ---------- Semana ----------

        // Devolve as subidas de nível que o evento deu (XP); elas também entram no PostMatchReport da semana.
        public List<LevelUp> ResolveEvent(int pendingIndex, int choiceIndex)
        {
            RequirePhase(WeekPhase.Semana);
            if (pendingIndex < 0 || pendingIndex >= State.PendingEvents.Count)
                throw new ArgumentOutOfRangeException(nameof(pendingIndex), pendingIndex, "Evento pendente inexistente");
            // Apply valida tudo antes de mudar o estado; se lançar, o evento continua pendente.
            var ups = EventResolver.Apply(State, State.PendingEvents[pendingIndex], choiceIndex, _data, _prog, _rng);
            State.PendingEvents.RemoveAt(pendingIndex);
            State.WeekLevelUps.AddRange(ups);
            return ups;
        }

        // As vagas dependem do técnico (habilidades dão vagas extras).
        public void SetTraining(TrainingPlan plan)
        {
            RequirePhase(WeekPhase.Semana);
            if (State.TrainingDoneThisWeek)
                throw new InvalidOperationException("O treino desta semana já foi feito.");
            var assignments = plan?.Assignments ?? new Dictionary<string, Attr>();
            int slots = CoachService.TrainingSlotsFor(State.Coach, _data);
            if (assignments.Count > slots)
                throw new ArgumentException("Mais jogadores no treino (" + assignments.Count + ") que vagas (" + slots + ")");
            foreach (var id in assignments.Keys)
                if (UserTeam.Find(id) == null) throw new ArgumentException("Jogador fora do elenco: " + id);
            State.PendingTraining = new TrainingPlan { Assignments = new Dictionary<string, Attr>(assignments) };
        }

        // benchIds: o banco de reservas (pode ter vagas livres). null = o jogo monta o banco sozinho.
        public void SetLineup(string formationId, List<string> playerIds, List<string> benchIds = null)
        {
            RequirePhase(WeekPhase.Semana);
            if (formationId == null || !_data.Formations.ContainsKey(formationId))
                throw new ArgumentException("Formação inexistente: " + formationId);
            string error = LineupError(UserTeam, playerIds)
                           ?? (benchIds == null ? null : BenchError(UserTeam, playerIds, benchIds, _data.Tuning.BenchSize));
            if (error != null) throw new ArgumentException(error);
            UserTeam.FormationId = formationId;
            UserTeam.LineupIds = new List<string>(playerIds);
            UserTeam.BenchIds = benchIds != null ? new List<string>(benchIds)
                                                 : AiManager.ChooseBench(UserTeam, playerIds, _data.Tuning);
        }

        // Banco válido = até size ids distintos do elenco, nenhum deles titular. null = válido.
        public static string BenchError(Team team, IList<string> lineup, IList<string> bench, int size)
        {
            if (bench.Count > size) return $"O banco tem só {size} vagas.";
            if (bench.Distinct().Count() != bench.Count) return "Jogador repetido no banco.";
            foreach (var id in bench)
            {
                if (team.Find(id) == null) return "Jogador fora do elenco: " + id;
                if (lineup.Contains(id)) return "Titular também no banco: " + team.Find(id).Name;
            }
            return null;
        }

        // Escalação válida = 11 ids distintos do elenco. Qualquer um pode jogar em qualquer vaga, até no gol:
        // fora de posição ele rende menos (PositionRules). null = válida.
        public static string LineupError(Team team, IList<string> ids)
        {
            if (ids == null || ids.Count != 11) return "A escalação precisa de 11 jogadores.";
            if (ids.Distinct().Count() != ids.Count) return "Jogador repetido na escalação.";
            foreach (var id in ids)
                if (team.Find(id) == null) return "Jogador fora do elenco: " + id;
            return null;
        }

        public void ChooseTrait(string playerId, int offerIndex, string traitId)
        {
            if (State.Phase == WeekPhase.Partida) throw new InvalidOperationException("Traços se escolhem fora da partida.");
            var p = UserTeam.Find(playerId) ?? throw new ArgumentException("Jogador fora do elenco: " + playerId);
            if (offerIndex < 0 || offerIndex >= p.PendingTraitOffers.Count)
                throw new ArgumentException("Oferta inexistente: " + offerIndex);
            if (!p.PendingTraitOffers[offerIndex].Contains(traitId))
                throw new ArgumentException("Traço fora da oferta: " + traitId);
            // A oferta pode ter sido feita antes de o jogador ganhar um traço que exclui este.
            if (!TraitOffers.Eligible(p, _data).Contains(traitId))
                throw new ArgumentException("Traço não combina com os que o jogador já tem: " + traitId);
            TraitOffers.Choose(p, offerIndex, traitId);
        }

        public UnlockResult UnlockSkill(string skillId)
        {
            if (State.Phase == WeekPhase.Partida) throw new InvalidOperationException("Habilidades se compram fora da partida.");
            return CoachService.Unlock(State.Coach, skillId, _data);
        }

        // ---------- Partida ----------

        // O jogo do usuário nesta rodada.
        public Fixture CurrentFixture => IsSeasonOver ? null
            : State.Schedule[State.CurrentRound].First(f => f.HomeId == State.UserTeamId || f.AwayId == State.UserTeamId);

        public Side UserSide
        {
            get
            {
                var f = CurrentFixture ?? throw new InvalidOperationException("A temporada acabou: não há partida do usuário.");
                return f.HomeId == State.UserTeamId ? Side.Home : Side.Away;
            }
        }

        // Técnico do computador para o adversário do usuário (e para os outros jogos).
        // Usa o gerador da sessão, para o save continuar a mesma sequência.
        public IMatchController CreateAiController() => new SmartController(_data, _rng);

        // Aplica o treino da semana (quem treina cansa, quem descansa recupera fadiga), uma vez só por semana.
        // Chamar antes de escalar permite escolher o time já descansado, como a IA faz.
        // Se não for chamado, StartUserMatch aplica. (A moral volta à base no pós-jogo, não aqui.)
        public List<LevelUp> ApplyTraining()
        {
            RequirePhase(WeekPhase.Semana);
            if (State.TrainingDoneThisWeek)
                throw new InvalidOperationException("O treino desta semana já foi feito.");
            var ups = Training.Apply(UserTeam, State.PendingTraining, CoachService.TrainingSlotsFor(State.Coach, _data),
                                     _data, _prog, _rng, trainingTires: true);
            State.WeekLevelUps.AddRange(ups);
            State.PendingTraining = null;
            State.TrainingDoneThisWeek = true;
            return ups;
        }

        // Começa a partida do usuário (aplica o treino antes, se ainda não foi aplicado).
        // Quem chama joga a partida (ex.: MatchRunner com o controlador do usuário e CreateAiController()).
        public MatchSimulation StartUserMatch()
        {
            RequirePhase(WeekPhase.Semana);
            if (State.PendingEvents.Count > 0)
                throw new InvalidOperationException("Resolva os eventos da semana antes da partida.");
            string error = LineupError(UserTeam, UserTeam.LineupIds);
            if (error != null) throw new InvalidOperationException("Escalação inválida: " + error);

            if (!State.TrainingDoneThisWeek) ApplyTraining();

            _userMatch = new MatchSimulation(SetupFor(CurrentFixture), _data, _rng);
            State.Phase = WeekPhase.Partida;
            return _userMatch;
        }

        MatchSetup SetupFor(Fixture f)
        {
            var home = FindTeam(f.HomeId);
            var away = FindTeam(f.AwayId);
            return new MatchSetup
            {
                Home = home, Away = away,
                // Técnico do computador: atributos padrão e sem árvore de habilidades.
                HomeCoach = home.IsUserControlled ? State.Coach : new Coach(),
                AwayCoach = away.IsUserControlled ? State.Coach : new Coach(),
            };
        }

        Team FindTeam(string id) => State.Teams.First(t => t.Id == id);

        // ---------- Pós-jogo ----------

        public PostMatchReport FinishRound(MatchSimulation userMatch)
        {
            RequirePhase(WeekPhase.Partida);
            if (userMatch == null || !ReferenceEquals(userMatch, _userMatch))
                throw new InvalidOperationException("Esta não é a partida do usuário desta rodada.");
            if (!userMatch.IsFinished)
                throw new InvalidOperationException("A partida do usuário ainda não terminou.");

            var report = new PostMatchReport { UserMatch = userMatch.ToResult() };
            // Subidas da semana antes da partida (treino e eventos), depois as da partida.
            report.LevelUps.AddRange(State.WeekLevelUps);

            // Os outros jogos da rodada, sem pausas, com o técnico do computador nos dois lados.
            var ai = CreateAiController();
            foreach (var f in State.Schedule[State.CurrentRound])
            {
                if (f == CurrentFixture) continue;
                var sim = new MatchSimulation(SetupFor(f), _data, _rng);
                report.OtherResults.Add(MatchRunner.RunToEnd(sim, ai, ai));
            }

            // Moral volta um pouco à base, uma vez por semana e para todos os times: depois dos jogos da rodada
            // (todos jogaram com a mesma moral) e antes da moral do resultado. Assim o resultado e os eventos
            // da próxima semana chegam inteiros ao próximo jogo.
            foreach (var team in State.Teams) WeeklyMorale.Recover(team, _data.Tuning);

            foreach (var r in new[] { report.UserMatch }.Concat(report.OtherResults))
            {
                State.Table.Record(r.HomeId, r.AwayId, r.HomeGoals, r.AwayGoals);
                var homeUps = AfterMatch(FindTeam(r.HomeId), r, r.HomeGoals, r.AwayGoals);
                var awayUps = AfterMatch(FindTeam(r.AwayId), r, r.AwayGoals, r.HomeGoals);
                if (r.HomeId == State.UserTeamId) report.LevelUps.AddRange(homeUps);
                if (r.AwayId == State.UserTeamId) report.LevelUps.AddRange(awayUps);
            }
            UpdateUserStreaks(report.UserMatch);

            State.CurrentRound++;
            State.TrainingDoneThisWeek = false; // semana nova, treino novo
            _userMatch = null;
            State.WeekLevelUps.Clear();

            if (State.CurrentRound >= State.Schedule.Count)
            {
                State.Phase = WeekPhase.FimDeTemporada;
                State.PendingEvents.Clear();
                if (UserPosition() <= State.ObjectiveTopN) State.Coach.SkillPoints += _data.Tuning.SkillPointsPerObjective;
            }
            else
            {
                PrepareAiTeams();
                State.PendingEvents = EventDeck.Draw(State, _data, _rng);
                State.Phase = WeekPhase.Semana;
            }
            return report;
        }

        // XP, minutos, moral e entrosamento de um time depois do jogo. Devolve as subidas de nível.
        List<LevelUp> AfterMatch(Team team, MatchResult r, int goalsFor, int goalsAgainst)
        {
            var t = _data.Tuning;
            int resultMorale = goalsFor > goalsAgainst ? t.MoraleAfterWin
                             : goalsFor == goalsAgainst ? t.MoraleAfterDraw : t.MoraleAfterLoss;
            var ups = new List<LevelUp>();
            // Percorre o elenco (lista), não o Dictionary de estatísticas: a ordem do sorteio fica fixa.
            foreach (var p in team.Squad)
            {
                if (r.Stats.TryGetValue(p.Id, out var st))
                {
                    ups.AddRange(_prog.AwardXp(p, _prog.MatchXp(st, p.IsYouth), _rng));
                    State.MinutesThisSeason[p.Id] = (State.MinutesThisSeason.TryGetValue(p.Id, out var m) ? m : 0) + st.Minutes;
                    p.AddMorale(resultMorale);
                }
                else
                {
                    // Não entrou em campo: sente o resultado e mais a falta de minutos.
                    p.AddMorale(resultMorale + t.MoraleNoMinutes);
                }
                RestAfterMatch(team, p, st);
            }
            foreach (var (a, b) in r.PartnershipsPlayed)
            {
                if (team.Find(a) == null || team.Find(b) == null) continue; // par do outro time
                string key = Team.PartnershipKey(a, b);
                team.PartnershipGames[key] = (team.PartnershipGames.TryGetValue(key, out var n) ? n : 0) + 1;
            }
            return ups;
        }

        // Descanso de quem não começou jogando: fora da lista perde toda a fadiga; no banco, só uma parte.
        // O reserva que entrou tem o mesmo descanso do banco sobre a fadiga que trazia, e fica com a que
        // ganhou em campo (ela sobe a cada lance, então já é proporcional ao tempo jogado).
        void RestAfterMatch(Team team, Player p, PlayerMatchStats stats)
        {
            if (team.LineupIds.Contains(p.Id)) return;
            bool bench = team.BenchIds.Contains(p.Id);
            int before = stats?.FatigueAtEntry ?? p.Fatigue;
            float share = bench ? _data.Tuning.MatchRestBench : _data.Tuning.MatchRestOut;
            p.AddFatigue(-(int)Math.Round(before * share));
        }

        void UpdateUserStreaks(MatchResult r)
        {
            bool home = r.HomeId == State.UserTeamId;
            int gf = home ? r.HomeGoals : r.AwayGoals;
            int ga = home ? r.AwayGoals : r.HomeGoals;
            if (gf > ga)
            {
                State.WinningStreak++;
                State.LosingStreak = 0;
                State.Coach.SkillPoints += _data.Tuning.SkillPointsPerWin;
            }
            else if (gf < ga)
            {
                State.LosingStreak++;
                State.WinningStreak = 0;
            }
            else
            {
                State.WinningStreak = 0;
                State.LosingStreak = 0;
            }
        }

        // Treino, traços e escalação dos times do computador, na ordem da lista de times.
        void PrepareAiTeams()
        {
            foreach (var t in State.Teams)
                if (!t.IsUserControlled) AiManager.PrepareWeek(t, _data, _prog, _rng, AiTraitChooser);
        }

        // Posição do usuário na tabela (1 = primeiro).
        int UserPosition() => State.Table.Standings().FindIndex(r => r.TeamId == State.UserTeamId) + 1;

        // ---------- Resumo ----------

        public SeasonSummary Summary()
        {
            var table = State.Table.Standings();
            var s = new SeasonSummary
            {
                FinalTable = table,
                ChampionId = IsSeasonOver ? table[0].TeamId : null,
                ObjectiveMet = IsSeasonOver && UserPosition() <= State.ObjectiveTopN,
            };
            foreach (var p in UserTeam.Squad)
            {
                int startLevel = State.LevelAtSeasonStart.TryGetValue(p.Id, out var l) ? l : p.Level;
                var startTraits = State.TraitsAtSeasonStart.TryGetValue(p.Id, out var tr) ? tr : new List<string>();
                s.UserPlayers.Add((p.Id, p.Level - startLevel, p.TraitIds.Where(id => !startTraits.Contains(id)).ToList()));
            }
            return s;
        }

        void RequirePhase(WeekPhase phase)
        {
            if (State.Phase != phase)
                throw new InvalidOperationException("Ação permitida só na fase " + phase + " (fase atual: " + State.Phase + ").");
        }
    }
}
