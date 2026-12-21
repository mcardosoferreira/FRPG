using System.Collections.Generic;

namespace Game.Presentation
{
    // Frases montadas a partir dos view models das telas de leitura (hub e ficha).
    // Ficam aqui, com teste, para os scripts de tela só copiarem o texto para o Label.
    public static class ScreenTexts
    {
        // ---- Hub da semana ----

        public static string Round(WeekHubViewModel vm) => $"Rodada {vm.Round} de {vm.TotalRounds}";

        // No fim da temporada não há adversário (posição 0).
        public static string Opponent(WeekHubViewModel vm)
        {
            if (vm.OpponentPosition == 0) return "Sem próxima partida.";
            string mando = vm.IsHome ? "em casa" : "fora";
            return $"{vm.OpponentName} · {mando} · {vm.OpponentPosition}º na tabela";
        }

        public static string UserPosition(WeekHubViewModel vm) => $"Seu time: {vm.UserPosition}º na tabela";

        public static string Events(WeekHubViewModel vm)
            => vm.PendingEvents > 0 ? $"Eventos ({vm.PendingEvents})" : "Eventos";

        public static string Training(WeekHubViewModel vm) => vm.TrainingDone ? "Treino (feito)" : "Treino";

        public static string Coach(WeekHubViewModel vm)
            => vm.SkillPoints > 0 ? $"Técnico · {vm.SkillPoints} pontos" : "Técnico";

        // "" quando não há ofertas (a tela esconde o aviso âmbar).
        public static string TraitOffers(WeekHubViewModel vm)
        {
            if (vm.PendingTraitOffers == 0) return "";
            if (vm.PendingTraitOffers == 1) return "1 oferta de traço pendente";
            return $"{vm.PendingTraitOffers} ofertas de traço pendentes";
        }

        // "" quando o técnico ainda não revela a escalação do adversário.
        public static string OpponentLineup(WeekHubViewModel vm)
            => vm.OpponentLineup.Count == 0 ? "" : "Escalação deles: " + string.Join(", ", vm.OpponentLineup);

        // ---- Ficha do jogador ----

        public static string SheetHeader(PlayerSheetViewModel s)
            => $"{s.PositionName} · {s.Age} anos" + (s.IsYouth ? " · base" : "");

        public static string LevelXp(PlayerSheetViewModel s)
            => s.XpForNext == 0
                ? $"Nível {s.Level} · no potencial máximo"
                : $"Nível {s.Level} · XP {s.Xp} / {s.XpForNext} para o próximo";

        // Quanto da barra de XP fica cheia (0 a 1). No potencial máximo, cheia.
        public static float XpProgress(PlayerSheetViewModel s)
        {
            if (s.XpForNext == 0) return 1f;
            float p = (float)s.Xp / s.XpForNext;
            return p < 0f ? 0f : p > 1f ? 1f : p;
        }

        public static string SeasonGains(PlayerSheetViewModel s)
        {
            var partes = new List<string>();
            if (s.LevelsThisSeason == 1) partes.Add("+1 nível");
            if (s.LevelsThisSeason > 1) partes.Add($"+{s.LevelsThisSeason} níveis");
            partes.AddRange(s.TraitsThisSeason);
            return partes.Count == 0 ? "Nesta temporada: nada novo ainda." : "Nesta temporada: " + string.Join(" · ", partes);
        }

        // ---- Elenco ----

        // Marcadores ao lado do nome: "TITULAR", "BASE", os dois ou "" (nenhum).
        public static string SquadTags(SquadViewModel.Row r)
        {
            var partes = new List<string>();
            if (r.IsStarter) partes.Add("TITULAR");
            if (r.IsYouth) partes.Add("BASE");
            return string.Join(" · ", partes);
        }

        // ---- Ficha: casos vazios ----

        public const string PlayerNotFound = "Jogador não encontrado.";

        // "" quando o jogador tem traços (a tela então lista os traços).
        public static string TraitsEmpty(PlayerSheetViewModel s) => s.Traits.Count == 0 ? "Nenhum traço ainda." : "";

        // ---- Eventos, treino e técnico ----

        public const string NoEvents = "Nenhum evento pendente esta semana.";

        public static string EventsLeft(int pending)
            => pending == 1 ? "1 evento pendente" : $"{pending} eventos pendentes";

        public static string EventSubject(string name) => "Jogador do evento: " + name;

        public static string TrainingSlots(TrainingViewModel vm) => $"{vm.Assignments.Count}/{vm.Slots} vagas";

        public const string TrainingConfirmed = "Treino feito.";

        // Uma linha por subida de nível ("Caio subiu para o nível 4"), separadas por quebra de linha.
        // "" se ninguém subiu (a tela não mostra aviso).
        public static string LevelUps(Game.Core.GameSession g, IEnumerable<Game.Core.LevelUp> ups)
        {
            var lines = new List<string>();
            foreach (var up in ups)
            {
                string name = g.UserTeam.Find(up.PlayerId)?.Name ?? "Jogador";
                string line = $"{name} subiu para o nível {up.NewLevel}";
                if (up.TraitOffer != null && up.TraitOffer.Count > 0) line += " · nova oferta de traço";
                lines.Add(line);
            }
            return string.Join("\n", lines);
        }

        public static string CoachAttributes(CoachViewModel vm)
            => $"Tática {vm.Tatica} · Carisma {vm.Carisma} · Leitura de jogo {vm.LeituraDeJogo}";

        public static string CoachPerks(CoachViewModel vm)
            => $"{vm.ActionPointsPerMatch} PA por partida · {vm.TrainingSlots} vagas de treino";

        public static string SkillPoints(CoachViewModel vm)
            => vm.SkillPoints == 1 ? "1 ponto de habilidade" : $"{vm.SkillPoints} pontos de habilidade";

        public static string SkillCost(CoachViewModel.Node n) => n.Cost == 1 ? "custa 1 ponto" : $"custa {n.Cost} pontos";

        public static string SkillRequires(CoachViewModel.Node n) => n.RequiresName == null ? "" : "Requer: " + n.RequiresName;

        public static string SkillBought(string name) => "Habilidade comprada: " + name;

        // ---- Escalação e formação ----

        public static string LineupMissing(int n) => n == 1 ? "Falta 1 jogador." : $"Faltam {n} jogadores.";
        public const string LineupDuplicate = "Mesmo jogador em dois lugares.";
        public const string LineupConfirmed = "Escalação confirmada.";

        // "Lucas (MEI) jogando de ZAG": a posição dele e a do slot.
        public static string LineupOutOfPosition(string name, Game.Core.Position own, Game.Core.Position slot)
            => $"{name} ({Texts.PositionShort(own)}) jogando de {Texts.PositionShort(slot)}";

        public static string LineupTired(string name, int fatigue) => $"{name} está cansado: {fatigue}";

        // O que o botão do slot mostra no campo: a posição do slot e o sobrenome de quem joga ("—" se vazio).
        public static string PitchSlot(LineupViewModel vm, LineupViewModel.Slot slot)
        {
            string quem = "—";
            if (slot.PlayerId != null)
            {
                var row = vm.RowOf(slot.PlayerId);
                if (row != null) quem = row.Name.Substring(row.Name.LastIndexOf(' ') + 1);
            }
            return Texts.PositionShort(slot.Position) + "\n" + quem;
        }

        // "MEI · moral 70 · fadiga 12": o que as listas mostram ao lado do nome.
        public static string LineupRowStats(LineupViewModel.PlayerRow r)
            => $"{r.PositionShort} · moral {r.Morale} · fadiga {r.Fatigue}";

        // ---- Partida: motivos de ordem desligada (além de Texts.Order) ----

        public const string OrderNoSubstitutionsLeft = "Sem substituições restantes.";
        public const string OrderBenchEmpty = "Ninguém no banco pode entrar.";
        public const string OrderTacticActive = "Essa ordem tática já está ativa.";

        // ---- Partida: tela ----

        // Título do painel de PA, pelo tipo da pausa.
        public static string DecisionTitle(Game.Core.DecisionKind kind)
        {
            switch (kind)
            {
                case Game.Core.DecisionKind.Inicio: return "Início";
                case Game.Core.DecisionKind.AposSofrerGol: return "Depois do gol sofrido";
                case Game.Core.DecisionKind.Intervalo: return "Intervalo";
                case Game.Core.DecisionKind.RetaFinal: return "Reta final";
                default: return kind.ToString();
            }
        }

        // "Leões 2 × 1 Tubarões": mandante sempre à esquerda.
        public static string Scoreboard(string home, int homeGoals, int awayGoals, string away)
            => $"{home} {homeGoals} × {awayGoals} {away}";

        public static string MatchMinute(int minute) => $"{minute}'";

        public static string ActionPointsLeft(int pa) => pa == 1 ? "1 PA restante" : $"{pa} PA restantes";

        // Texto do botão da ordem: nome e custo.
        public static string OrderButton(OrderOption o) => $"{o.Name} · {o.Cost} PA";

        // Resultado da ordem no painel: null = deu certo; senão, a mensagem de erro.
        public const string OrderGiven = "Ordem dada.";
        public static string OrderFeedback(string error) => error ?? OrderGiven;
        // Ordem dada em estratégia; recusa em tensão (erro).
        public static string OrderFeedbackClass(string error) => error == null ? "acento-estrategia" : "acento-tensao";

        // O botão "Rápido" vira "Velocidade normal" enquanto o modo rápido está ligado.
        public static string SpeedButton(bool fast) => fast ? "Velocidade normal" : "Rápido";

        // A tela da partida aberta sem uma partida em andamento nem um pedido novo do hub.
        public const string NoMatchInProgress = "Nenhuma partida em andamento.";

        // Uma linha das listas da substituição: "Caio Lima (MEI)".
        public static string SubstitutionRow(Game.Core.Player p) => $"{p.Name} ({Texts.PositionShort(p.Position)})";

        // ---- Avisos do GameApp ----

        public const string ScreenNotReady = "Esta tela chega numa próxima versão.";
        public static string ScreenFailed(string detail) => "Não foi possível abrir a tela: " + detail;
        public static string SaveFailed(string detail) => "Não foi possível salvar: " + detail;
        public static string SaveOpenFailed(string detail) => "Não foi possível abrir o save: " + detail;
        public static string SetAsideFailed(string detail) => "Não foi possível guardar o save ruim à parte: " + detail;
        public static string NewSeasonFailed(string detail) => "Não foi possível começar a temporada: " + detail;
    }
}
