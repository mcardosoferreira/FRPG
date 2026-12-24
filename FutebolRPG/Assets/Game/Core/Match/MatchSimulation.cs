using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Uma partida. Avança lance a lance e pausa nos momentos de decisão,
    // quando os técnicos gastam pontos de ação (PA) em ordens.
    public class MatchSimulation
    {
        readonly GameData _data;
        readonly Tuning _t;
        readonly SideState _home;
        readonly SideState _away;
        readonly LanceResolver _lances;
        readonly int[] _lanceMinutes;
        readonly List<MatchLogEntry> _log = new List<MatchLogEntry>();
        readonly Dictionary<string, PlayerMatchStats> _stats = new Dictionary<string, PlayerMatchStats>();
        // Sinergias já registradas no relato (lado + id), para registrar uma vez por partida.
        readonly HashSet<string> _synergiesLogged = new HashSet<string>();

        int _nextLance;
        int _minute;
        bool _started, _halftimeDone, _finalStretchDone;

        public bool IsFinished { get; private set; }
        public DecisionPoint PendingDecision { get; private set; }
        public int HomeGoals => _home.Goals;
        public int AwayGoals => _away.Goals;
        public IReadOnlyList<MatchLogEntry> Log => _log;

        public MatchSimulation(MatchSetup setup, GameData data, IRandom rng)
        {
            _data = data;
            _t = data.Tuning;
            _home = CreateSide(Side.Home, setup.Home, setup.HomeCoach);
            _away = CreateSide(Side.Away, setup.Away, setup.AwayCoach);
            _lances = new LanceResolver(this, _t, rng);

            // Minutos dos lances: sorteados entre 1 e o fim do jogo, em ordem.
            _lanceMinutes = new int[_t.LancesPerMatch];
            for (int i = 0; i < _lanceMinutes.Length; i++) _lanceMinutes[i] = rng.Next(1, _t.MatchMinutes + 1);
            Array.Sort(_lanceMinutes);
        }

        SideState CreateSide(Side side, Team team, Coach coach)
        {
            if (team.LineupIds == null || team.LineupIds.Count == 0 || team.LineupIds.Any(id => team.Find(id) == null))
                throw new ArgumentException($"Escalação inválida para o time {team.Name}.");
            var s = new SideState { Side = side, Team = team, Coach = coach, ActionPoints = CoachService.ActionPointsFor(coach, _data) };
            // O id de índice i joga na vaga i da formação. Sem formação que combine, cada um na sua posição.
            _data.Formations.TryGetValue(team.FormationId ?? "", out var formation);
            bool fits = formation != null && formation.Slots.Length == team.LineupIds.Count;
            for (int i = 0; i < team.LineupIds.Count; i++)
            {
                string id = team.LineupIds[i];
                EnterField(s, id, 0, fits ? formation.Slots[i] : team.Find(id).Position);
            }
            s.StartingCount = s.OnField.Count;
            return s;
        }

        public int ActionPoints(Side s) => State(s).ActionPoints;
        public IReadOnlyList<string> OnField(Side s) => State(s).OnField.AsReadOnly();
        public Team TeamOf(Side s) => State(s).Team;
        public int Minute => _minute;
        public int Goals(Side s) => State(s).Goals;
        // Quem está no banco de reservas e ainda não entrou em campo nesta partida.
        public bool CanEnter(Side s, string playerId)
            => playerId != null && State(s).Team.BenchIds.Contains(playerId)
               && State(s).Team.Find(playerId) != null && !State(s).Played.Contains(playerId);
        // Em que posição o jogador atua nesta partida (quem entra herda a vaga de quem saiu).
        public Position RoleOf(Side s, string playerId)
            => State(s).Roles.TryGetValue(playerId, out var role) ? role : State(s).Team.Find(playerId).Position;
        // Só leitura, para a tela: a ordem tática ativa (null = nenhuma) e quantas trocas o lado já fez.
        public OrderType? ActiveTactic(Side s) => State(s).TacticType;
        public int SubstitutionsUsed(Side s) => State(s).SubsUsed;

        // ---------- Fluxo da partida ----------

        // Roda lances até o próximo momento de decisão ou até o fim.
        public void Advance()
        {
            if (IsFinished || PendingDecision != null) return;

            if (!_started)
            {
                _started = true;
                OpenDecision(DecisionKind.Inicio, 0, Side.Home, Side.Away);
                return;
            }

            while (_nextLance < _lanceMinutes.Length)
            {
                int minute = _lanceMinutes[_nextLance];
                if (!_halftimeDone && minute > _t.HalftimeMinute) { Halftime(); return; }
                if (!_finalStretchDone && minute > _t.FinalStretchMinute) { FinalStretch(); return; }

                _minute = minute;
                _nextLance++;
                var concededBefore = (_home.HasConceded, _away.HasConceded);
                _lances.Resolve(minute);

                // Primeiro gol sofrido por um lado: só esse lado decide.
                if (!concededBefore.Item1 && _home.HasConceded) { OpenDecision(DecisionKind.AposSofrerGol, minute, Side.Home); return; }
                if (!concededBefore.Item2 && _away.HasConceded) { OpenDecision(DecisionKind.AposSofrerGol, minute, Side.Away); return; }
            }

            // Se nenhum lance caiu depois do intervalo ou da reta final, as pausas acontecem mesmo assim.
            if (!_halftimeDone) { Halftime(); return; }
            if (!_finalStretchDone) { FinalStretch(); return; }
            Finish();
        }

        void Halftime()
        {
            _halftimeDone = true;
            _minute = _t.HalftimeMinute;
            SetBall(BallZone.Centro);
            AddLog(_minute, LogKind.Intervalo, Side.Home, null, $"{_minute}' Intervalo: {Score()}.");
            foreach (var side in new[] { _home, _away })
            {
                int rest = CoachService.HalftimeFatigueRecovery(side.Coach, _data);
                if (rest > 0) foreach (var id in side.OnField) side.Team.Find(id).AddFatigue(-rest);
            }
            OpenDecision(DecisionKind.Intervalo, _minute, Side.Home, Side.Away);
        }

        void FinalStretch()
        {
            _finalStretchDone = true;
            _minute = _t.FinalStretchMinute;
            OpenDecision(DecisionKind.RetaFinal, _minute, Side.Home, Side.Away);
        }

        void Finish()
        {
            _minute = _t.MatchMinutes;
            IsFinished = true;
            SetBall(BallZone.Centro);
            AddLog(_minute, LogKind.Fim, Side.Home, null, $"{_minute}' Fim de jogo: {Score()}.");
        }

        // Ordens táticas valem até o próximo momento de decisão do próprio lado.
        void OpenDecision(DecisionKind kind, int minute, params Side[] sides)
        {
            SetBall(BallZone.Centro); // pausa de decisão: bola ao centro
            foreach (var s in sides) State(s).Tactic = null;
            PendingDecision = new DecisionPoint { Kind = kind, Minute = minute, Sides = sides.ToList() };
        }

        public void ContinueAfterDecision() => PendingDecision = null;

        // ---------- Ordens ----------

        public OrderResult ApplyOrder(Side s, string orderId, OrderArgs args = null)
        {
            if (PendingDecision == null) return OrderResult.NoDecisionOpen;
            if (!PendingDecision.Sides.Contains(s)) return OrderResult.SideNotDeciding;
            if (orderId == null || !_data.Orders.TryGetValue(orderId, out var order)) return OrderResult.InvalidArgs;
            var side = State(s);
            if (side.ActionPoints < order.PaCost) return OrderResult.NotEnoughPoints;
            // Repetir a mesma ordem tática na mesma decisão não muda nada: recusa sem cobrar PA.
            if (order.Type != OrderType.Substituicao && order.Type != OrderType.Discurso && side.Tactic != null && side.Tactic.Id == order.Id)
                return OrderResult.InvalidArgs;

            SetBall(BallZone.Centro); // ordens e substituições aparecem com a bola ao centro
            switch (order.Type)
            {
                case OrderType.Substituicao:
                    if (!IsValidSub(side, args)) return OrderResult.InvalidArgs;
                    Substitute(side, args.PlayerOutId, args.PlayerInId);
                    break;
                case OrderType.Discurso:
                    // Value = pontos de moral para cada jogador em campo, mais o bônus de habilidade do técnico.
                    int morale = (int)order.Value + CoachService.SpeechMoraleBonus(side.Coach, _data);
                    foreach (var id in side.OnField) side.Team.Find(id).AddMorale(morale);
                    AddLog(_minute, LogKind.Ordem, s, null, $"{_minute}' 📣 {side.Team.Name}: o técnico faz um discurso ao time.");
                    break;
                default:
                    // Ordem tática: substitui a anterior e dura até o próximo momento de decisão.
                    side.Tactic = order;
                    AddLog(_minute, LogKind.Ordem, s, null, $"{_minute}' 📋 {side.Team.Name}: ordem \"{order.Name}\".");
                    break;
            }
            side.ActionPoints -= order.PaCost;
            return OrderResult.Ok;
        }

        // Sai alguém em campo, entra um reserva que ainda não jogou, dentro do limite de trocas.
        // Expulso já não está em campo, então nunca pode ser "substituído".
        bool IsValidSub(SideState side, OrderArgs args)
        {
            if (args == null || args.PlayerOutId == null || args.PlayerInId == null) return false;
            if (side.SubsUsed >= _t.MaxSubstitutions) return false;
            if (!side.OnField.Contains(args.PlayerOutId)) return false;
            return CanEnter(side.Side, args.PlayerInId);
        }

        void Substitute(SideState side, string outId, string inId)
        {
            int slot = side.OnField.IndexOf(outId);
            side.OnField.RemoveAt(slot);
            side.LeftAt[outId] = _minute;
            EnterField(side, inId, _minute, RoleOf(side.Side, outId), slot); // o reserva ocupa a vaga de quem saiu
            side.SubsUsed++;
            AddLog(_minute, LogKind.Substituicao, side.Side, inId,
                $"{_minute}' 🔄 {side.Team.Name}: sai {side.Team.Find(outId).Name}, entra {side.Team.Find(inId).Name}.");
        }

        void EnterField(SideState s, string id, int minute, Position role, int slot = -1)
        {
            s.Roles[id] = role;
            if (slot < 0) s.OnField.Add(id); else s.OnField.Insert(slot, id);
            s.Played.Add(id);
            s.EnteredAt[id] = minute;
            Stats(id).FatigueAtEntry = s.Team.Find(id).Fatigue;
        }

        // ---------- Usados pelo LanceResolver ----------

        internal GameData Data => _data;

        internal SideState State(Side s) => s == Side.Home ? _home : _away;

        internal PlayerMatchStats Stats(string playerId)
        {
            if (!_stats.TryGetValue(playerId, out var st)) _stats[playerId] = st = new PlayerMatchStats();
            return st;
        }

        // Zona da bola: derivada do lance, nunca sorteada (não usa IRandom). Cada entrada do relato leva a zona atual.
        BallZone _ball = BallZone.Centro;

        internal void SetBall(BallZone z) => _ball = z;

        internal void AddLog(int minute, LogKind kind, Side side, string playerId, string text,
                             string traitId = null, string synergyId = null)
        {
            _log.Add(new MatchLogEntry { Minute = minute, Kind = kind, Side = side, PlayerId = playerId,
                                         TraitId = traitId, SynergyId = synergyId, Text = text, Zone = _ball });
        }

        // Registra o disparo de um traço no relato.
        internal void LogTrait(Side side, string playerId, string traitId, string text)
            => AddLog(_minute, LogKind.Traco, side, playerId, text, traitId: traitId);

        // Gol: placar, estatística e moral (quem marca sobe, quem sofre cai).
        internal void ScoreGoal(Side side, Player scorer, int minute)
        {
            var scoring = State(side);
            var conceding = State(side == Side.Home ? Side.Away : Side.Home);
            scoring.Goals++;
            conceding.HasConceded = true;
            Stats(scorer.Id).Goals++;
            foreach (var id in scoring.OnField) scoring.Team.Find(id).AddMorale(_t.MoraleGainOnGoal);
            AddLog(minute, LogKind.Gol, side, scorer.Id, $"{minute}' ⚽ Gol! {scorer.Name} {GoalPhrase(minute)} {Score()}.");
            // Um Líder em campo reduz a perda de moral de quem sofreu o gol.
            int loss = TraitRules.MoraleLossOnConcede(this, conceding.Side, _t.MoraleLossOnConcede, _data);
            foreach (var id in conceding.OnField) conceding.Team.Find(id).AddMorale(-loss);
        }

        // Registra a sinergia no relato na primeira vez em que ela age neste lado.
        internal void LogSynergyOnce(Side side, SynergyDef synergy, string text)
        {
            if (_synergiesLogged.Add(side + ":" + synergy.Id))
                AddLog(_minute, LogKind.Sinergia, side, null, text, synergyId: synergy.Id);
        }

        // Expulsão: o jogador sai de campo e o time segue com menos.
        internal void SendOff(Side side, Player p, int minute, string why)
        {
            var s = State(side);
            s.OnField.Remove(p.Id);
            s.LeftAt[p.Id] = minute;
            Stats(p.Id).SentOff = true;
            AddLog(minute, LogKind.Expulsao, side, p.Id,
                $"{minute}' 🟥 {why}: {p.Name} é expulso! {s.Team.Name} fica com {s.OnField.Count}.");
        }

        // Frase escolhida pelo minuto, para variar o texto sem gastar sorteio.
        static readonly string[] GoalPhrases =
        {
            "finaliza no canto.", "bate cruzado, sem chance para o goleiro.", "aproveita o rebote e empurra para a rede.",
            "sobe mais que todo mundo e cabeceia para o gol.", "chuta forte de fora da área.",
        };
        static string GoalPhrase(int minute) => GoalPhrases[minute % GoalPhrases.Length];

        string Score() => $"{_home.Team.Name} {_home.Goals} x {_away.Goals} {_away.Team.Name}";

        // ---------- Resultado ----------

        public MatchResult ToResult()
        {
            var r = new MatchResult { HomeId = _home.Team.Id, AwayId = _away.Team.Id, HomeGoals = _home.Goals, AwayGoals = _away.Goals,
                                      Log = new List<MatchLogEntry>(_log) };
            foreach (var side in new[] { _home, _away })
                foreach (var id in side.Played)
                {
                    var src = Stats(id);
                    int left = side.LeftAt.TryGetValue(id, out var l) ? l : _minute;
                    var st = new PlayerMatchStats { Minutes = left - side.EnteredAt[id], FatigueAtEntry = src.FatigueAtEntry, Goals = src.Goals, Tackles = src.Tackles,
                                                    Saves = src.Saves, SentOff = src.SentOff };
                    st.Rating = Rating(st);
                    r.Stats[id] = st;
                }
            AddPartnerships(r);
            return r;
        }

        // Pares do mesmo time que dividiram o campo por pelo menos PartnershipMinMinutes.
        void AddPartnerships(MatchResult r)
        {
            foreach (var side in new[] { _home, _away })
            {
                var ids = side.Played.OrderBy(id => id, StringComparer.Ordinal).ToList(); // ordem fixa, sem depender do HashSet
                for (int i = 0; i < ids.Count; i++)
                    for (int j = i + 1; j < ids.Count; j++)
                    {
                        int from = Math.Max(side.EnteredAt[ids[i]], side.EnteredAt[ids[j]]);
                        int to = Math.Min(LeftOrEnd(side, ids[i]), LeftOrEnd(side, ids[j]));
                        if (to - from >= _t.PartnershipMinMinutes) r.PartnershipsPlayed.Add((ids[i], ids[j]));
                    }
            }
        }

        int LeftOrEnd(SideState side, string id) => side.LeftAt.TryGetValue(id, out var l) ? l : _minute;

        // Nota = base + bônus por gol, desarme e defesa − punição por expulsão, dentro da faixa.
        float Rating(PlayerMatchStats s)
        {
            float r = _t.RatingBase + s.Goals * _t.RatingPerGoal + s.Tackles * _t.RatingPerTackle + s.Saves * _t.RatingPerSave
                      - (s.SentOff ? _t.RatingSentOffPenalty : 0);
            return Math.Max(_t.RatingMin, Math.Min(_t.RatingMax, r));
        }
    }
}
