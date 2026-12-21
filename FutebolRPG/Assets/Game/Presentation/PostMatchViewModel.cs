using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // O que a tela do pós-jogo recebe ao abrir: o relatório da rodada e a posição do usuário
    // na tabela ANTES dela (a partida já mudou a tabela quando a tela abre).
    public sealed class PostMatchArg
    {
        public PostMatchReport Report;
        public int UserPositionBefore;
        // O XP que cada jogador recebeu nesta partida, guardado ao fechar a rodada: voltar ao pós-jogo
        // depois de escolher um traço (ex.: "Aprendiz rápido") não muda o que foi mostrado.
        public Dictionary<string, int> AwardedXp = new Dictionary<string, int>();

        // Chamar logo depois de GameSession.FinishRound, com os traços de antes de qualquer escolha.
        public static PostMatchArg Create(GameSession g, PostMatchReport report, int userPositionBefore)
        {
            var arg = new PostMatchArg { Report = report, UserPositionBefore = userPositionBefore };
            var prog = new ProgressionService(g.Data);
            foreach (var p in g.UserTeam.Squad)
                if (report.UserMatch.Stats.TryGetValue(p.Id, out var st))
                    arg.AwardedXp[p.Id] = prog.AwardedMatchXp(p, st);
            return arg;
        }
    }

    // Pós-jogo: resultado, notas, XP, subidas de nível, a rodada inteira e a tabela. Só lê o estado.
    public class PostMatchViewModel
    {
        public class RatingRow
        {
            public string PlayerId, Name;
            public int Minutes, Goals, XpGained;
            // Nota com uma casa decimal.
            public float Rating;
        }

        public class LevelUpRow
        {
            public string PlayerId, PlayerName;
            public int NewLevel;
            // "+2 Finalização".
            public string AttributeRaisedText;
            // Posição da oferta de traço na lista do jogador (-1 = não há oferta pendente para abrir).
            public int OfferIndex = -1;
            public bool HasPendingOffer => OfferIndex >= 0;
        }

        public class ResultRow
        {
            public string Text;
            public bool IsUser;
        }

        // "Serrano 2 × 1 Litoral" e "Vitória" / "Empate" / "Derrota", do ponto de vista do usuário.
        public string ScoreLine, Result;
        // Derrota do usuário (a tela usa para a cor de tensão, sem comparar texto).
        public bool IsDefeat;
        public List<RatingRow> Ratings = new List<RatingRow>();
        public List<LevelUpRow> LevelUps = new List<LevelUpRow>();
        public List<ResultRow> OtherResults = new List<ResultRow>();
        public TableViewModel TableTop;
        public int UserPositionBefore, UserPositionNow;
        public string PositionChangeText;

        // Posição do usuário na tabela (1 = líder).
        public static int UserPosition(GameSession g)
            => g.State.Table.Standings().FindIndex(r => r.TeamId == g.State.UserTeamId) + 1;

        // Sem um arg guardado (testes e leituras avulsas): o XP sai dos traços de agora.
        public static PostMatchViewModel From(GameSession g, PostMatchReport r, int userPositionBefore)
            => From(g, PostMatchArg.Create(g, r, userPositionBefore));

        public static PostMatchViewModel From(GameSession g, PostMatchArg arg)
        {
            var r = arg.Report;
            int userPositionBefore = arg.UserPositionBefore;
            var m = r.UserMatch;
            string NameOf(string teamId) => g.State.Teams.First(t => t.Id == teamId).Name;
            string Line(MatchResult x) => ScreenTexts.Scoreboard(NameOf(x.HomeId), x.HomeGoals, x.AwayGoals, NameOf(x.AwayId));

            bool home = m.HomeId == g.State.UserTeamId;
            int mine = home ? m.HomeGoals : m.AwayGoals;
            int theirs = home ? m.AwayGoals : m.HomeGoals;

            var vm = new PostMatchViewModel
            {
                ScoreLine = Line(m),
                IsDefeat = mine < theirs,
                Result = mine > theirs ? "Vitória" : mine == theirs ? "Empate" : "Derrota",
                TableTop = TableViewModel.From(g),
                UserPositionBefore = userPositionBefore,
                UserPositionNow = UserPosition(g),
            };
            vm.PositionChangeText = ScreenTexts.PositionChange(vm.UserPositionBefore, vm.UserPositionNow);

            // Notas: só quem é do elenco do usuário e entrou em campo; melhor nota primeiro (o elenco desempata).
            foreach (var p in g.UserTeam.Squad)
            {
                if (!m.Stats.TryGetValue(p.Id, out var st)) continue;
                vm.Ratings.Add(new RatingRow
                {
                    PlayerId = p.Id, Name = p.Name, Minutes = st.Minutes, Goals = st.Goals,
                    Rating = (float)Math.Round(st.Rating, 1),
                    XpGained = arg.AwardedXp.TryGetValue(p.Id, out var xp) ? xp : 0,
                });
            }
            vm.Ratings = vm.Ratings.OrderByDescending(x => x.Rating).ToList();

            // Subidas da semana (treino, eventos e partida), com a oferta de traço que ainda está pendente.
            // Duas ofertas iguais do mesmo jogador usam posições diferentes.
            var usadas = new HashSet<(string, int)>();
            foreach (var up in r.LevelUps)
            {
                var p = g.UserTeam.Find(up.PlayerId);
                var row = new LevelUpRow
                {
                    PlayerId = up.PlayerId,
                    PlayerName = p?.Name ?? "Jogador",
                    NewLevel = up.NewLevel,
                    AttributeRaisedText = $"+{up.PointsGained} {Texts.Attr(up.AttributeRaised)}",
                };
                if (p != null && up.TraitOffer != null && up.TraitOffer.Count > 0)
                {
                    for (int i = 0; i < p.PendingTraitOffers.Count; i++)
                    {
                        if (usadas.Contains((p.Id, i))) continue;
                        if (!p.PendingTraitOffers[i].SequenceEqual(up.TraitOffer)) continue;
                        row.OfferIndex = i;
                        usadas.Add((p.Id, i));
                        break;
                    }
                }
                vm.LevelUps.Add(row);
            }

            // A rodada inteira, com o jogo do usuário primeiro.
            vm.OtherResults.Add(new ResultRow { Text = vm.ScoreLine, IsUser = true });
            foreach (var o in r.OtherResults) vm.OtherResults.Add(new ResultRow { Text = Line(o), IsUser = false });
            return vm;
        }
    }
}
