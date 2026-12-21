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
    }
}
