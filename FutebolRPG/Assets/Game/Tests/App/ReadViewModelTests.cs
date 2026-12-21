using System.Linq;
using Game.Core;
using Game.Presentation;
using Game.Unity;
using NUnit.Framework;

namespace Game.App.Tests
{
    public class ReadViewModelTests
    {
        static GameSession Nova(ulong seed) => GameSession.NewSeason(GameDataProvider.Load(), seed);

        // Semente fixa: com a 7, o NewSeason sorteia pelo menos 1 evento na semana 1
        // (achada testando sementes em ordem; os testes conferem isso, então não dependem de sorte).
        const ulong SementeComEventoFixa = 7;

        [Test] public void Hub_ComEventoPendente_NaoPodeJogar_ComMotivo()
        {
            var g = Nova(SementeComEventoFixa);
            Assert.Greater(g.State.PendingEvents.Count, 0, "a semente fixa precisa sortear evento");
            var vm = WeekHubViewModel.From(g);
            Assert.IsFalse(vm.CanPlay);
            Assert.AreEqual("Resolva os eventos da semana.", vm.PlayBlockedReason);
            Assert.AreEqual(g.State.PendingEvents.Count, vm.PendingEvents);
        }

        [Test] public void Hub_SemEventos_PodeJogar_E_MostraAdversarioDaRodada()
        {
            var g = Nova(SementeComEventoFixa);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var vm = WeekHubViewModel.From(g);

            Assert.IsTrue(vm.CanPlay);
            Assert.IsNull(vm.PlayBlockedReason);
            Assert.AreEqual(1, vm.Round);
            Assert.AreEqual(g.State.Schedule.Count, vm.TotalRounds);
            var f = g.CurrentFixture;
            var oppId = f.HomeId == g.UserTeam.Id ? f.AwayId : f.HomeId;
            Assert.AreEqual(g.State.Teams.Single(t => t.Id == oppId).Name, vm.OpponentName);
            Assert.AreEqual(f.HomeId == g.UserTeam.Id, vm.IsHome);
            Assert.AreEqual("Diretoria: terminar entre os " + g.State.ObjectiveTopN + " primeiros", vm.ObjectiveText);
            var table = g.State.Table.Standings();
            Assert.AreEqual(table.FindIndex(r => r.TeamId == g.UserTeam.Id) + 1, vm.UserPosition);
            Assert.AreEqual(table.FindIndex(r => r.TeamId == oppId) + 1, vm.OpponentPosition);
            Assert.AreEqual(g.State.Coach.SkillPoints, vm.SkillPoints);
            Assert.IsFalse(vm.TrainingDone);
        }

        [Test] public void Hub_EscalacaoInvalida_BloqueiaComMotivoDoCore()
        {
            var g = Nova(SementeComEventoFixa);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            g.UserTeam.LineupIds = g.UserTeam.LineupIds.Take(10).ToList();
            var vm = WeekHubViewModel.From(g);
            Assert.IsFalse(vm.CanPlay);
            Assert.AreEqual("Escalação inválida: A escalação precisa de 11 jogadores.", vm.PlayBlockedReason);
        }

        [Test] public void Hub_SomaOfertasDeTracoDoElenco()
        {
            var g = Nova(7);
            g.UserTeam.Squad[0].PendingTraitOffers.Add(new System.Collections.Generic.List<string> { "x" });
            g.UserTeam.Squad[3].PendingTraitOffers.Add(new System.Collections.Generic.List<string> { "y" });
            Assert.AreEqual(2, WeekHubViewModel.From(g).PendingTraitOffers);
        }

        [Test] public void Hub_EscalacaoAdversaria_SoComHabilidade()
        {
            var g = Nova(7);
            Assert.IsEmpty(WeekHubViewModel.From(g).OpponentLineup);

            var skill = g.Data.Skills.Values.First(s => s.Effect == SkillEffectType.RevealOpponentLineup);
            g.State.Coach.UnlockedSkillIds.Add(skill.Id);
            var f = g.CurrentFixture;
            var opp = g.State.Teams.Single(t => t.Id == (f.HomeId == g.UserTeam.Id ? f.AwayId : f.HomeId));
            var vm = WeekHubViewModel.From(g);
            Assert.AreEqual(11, vm.OpponentLineup.Count);
            Assert.AreEqual(opp.LineupIds.Select(id => opp.Find(id).Name).ToList(), vm.OpponentLineup);
        }

        [Test] public void Hub_NoFimDaTemporada_NaoLeCurrentFixture()
        {
            var g = Nova(7);
            while (!g.IsSeasonOver) SeasonAutoPilot.PlayWeek(g);
            WeekHubViewModel vm = null;
            Assert.DoesNotThrow(() => vm = WeekHubViewModel.From(g));
            Assert.IsEmpty(vm.OpponentName);
            Assert.AreEqual(0, vm.OpponentPosition);
            Assert.IsEmpty(vm.OpponentLineup);
            Assert.IsFalse(vm.CanPlay);
            Assert.AreEqual(vm.TotalRounds, vm.Round);
        }

        [Test] public void Elenco_OrdemPorPosicao_E_MarcaTitulares()
        {
            var g = Nova(7);
            var vm = SquadViewModel.From(g);
            Assert.AreEqual(g.UserTeam.Squad.Count, vm.Rows.Count);

            for (int i = 1; i < vm.Rows.Count; i++)
            {
                var a = g.UserTeam.Find(vm.Rows[i - 1].Id);
                var b = g.UserTeam.Find(vm.Rows[i].Id);
                Assert.LessOrEqual((int)a.Position, (int)b.Position, "posição GOL→ATA");
                if (a.Position == b.Position) Assert.GreaterOrEqual(a.Level, b.Level, "nível decrescente");
            }
            foreach (var r in vm.Rows)
                Assert.AreEqual(g.UserTeam.LineupIds.Contains(r.Id), r.IsStarter);
            Assert.AreEqual(11, vm.Rows.Count(r => r.IsStarter));
        }

        [Test] public void Elenco_AtributosPrincipais_TresMaioresEmPortugues()
        {
            var g = Nova(7);
            var p = g.UserTeam.Squad.First(x => x.Position == Position.ATA);
            p.Attributes[Attr.Finalizacao] = 14; p.Attributes[Attr.Drible] = 12; p.Attributes[Attr.Fisico] = 11;
            p.Attributes[Attr.Passe] = 5; p.Attributes[Attr.Defesa] = 5; p.Attributes[Attr.Mentalidade] = 5;
            p.TraitIds.Clear();
            p.PendingTraitOffers.Add(new System.Collections.Generic.List<string>());
            var row = SquadViewModel.From(g).Rows.Single(r => r.Id == p.Id);
            Assert.AreEqual("Fin 14 · Dri 12 · Fís 11", row.KeyAttrs);
            Assert.IsTrue(row.HasPendingOffer);
            Assert.AreEqual("ATA", row.PositionShort);
        }

        [Test] public void Ficha_NiveisETracosDaTemporada_DepoisDeSubir()
        {
            var g = Nova(7);
            for (int i = 0; i < 3; i++) SeasonAutoPilot.PlayWeek(g);

            foreach (var p in g.UserTeam.Squad)
            {
                var vm = PlayerSheetViewModel.From(g, p.Id);
                int start = g.State.LevelAtSeasonStart[p.Id];
                var startTraits = g.State.TraitsAtSeasonStart[p.Id];
                Assert.AreEqual(p.Level - start, vm.LevelsThisSeason);
                Assert.AreEqual(p.Level, vm.Level);
                Assert.AreEqual(p.Xp, vm.Xp);
                Assert.AreEqual(p.PotentialLevel, vm.PotentialLevel);
                Assert.AreEqual(p.TraitIds.Count, vm.Traits.Count);
                var novos = p.TraitIds.Where(t => !startTraits.Contains(t)).Select(t => g.Data.Traits[t].Name).ToList();
                CollectionAssert.AreEqual(novos, vm.TraitsThisSeason);
                Assert.AreEqual(new ProgressionService(g.Data).XpForLevel(p.Level + 1), vm.XpForNext);
                Assert.AreEqual(6, vm.Attributes.Count);
            }
            Assert.IsTrue(g.UserTeam.Squad.Any(p => PlayerSheetViewModel.From(g, p.Id).LevelsThisSeason > 0),
                          "em 3 semanas alguém deve ter subido de nível");
        }

        [Test] public void Ficha_Goleiro_TemReflexoEPosicionamento_NaoFinalizacao()
        {
            var g = Nova(7);
            var gk = g.UserTeam.Squad.First(p => p.Position == Position.GOL);
            var attrs = PlayerSheetViewModel.From(g, gk.Id).Attributes.Select(a => a.Attr).ToList();
            CollectionAssert.Contains(attrs, Attr.Reflexo);
            CollectionAssert.DoesNotContain(attrs, Attr.Finalizacao);
        }

        [Test] public void Ficha_JogadorInexistente_DevolveNull()
        {
            Assert.IsNull(PlayerSheetViewModel.From(Nova(7), "nao-existe"));
        }

        [Test] public void Ficha_NivelNoPotencial_XpForNextEhZero()
        {
            var g = Nova(7);
            var p = g.UserTeam.Squad[0];
            p.Level = p.PotentialLevel;
            Assert.AreEqual(0, PlayerSheetViewModel.From(g, p.Id).XpForNext);
        }

        [Test] public void Tabela_MesmaOrdemDoCore_MarcaUsuario()
        {
            var g = Nova(7);
            for (int i = 0; i < 2; i++) SeasonAutoPilot.PlayWeek(g);
            var vm = TableViewModel.From(g);
            var core = g.State.Table.Standings();
            Assert.AreEqual(core.Count, vm.Rows.Count);
            for (int i = 0; i < core.Count; i++)
            {
                var r = vm.Rows[i];
                Assert.AreEqual(i + 1, r.Pos);
                Assert.AreEqual(g.State.Teams.Single(t => t.Id == core[i].TeamId).Name, r.TeamName);
                Assert.AreEqual(core[i].Points, r.P);
                Assert.AreEqual(core[i].Played, r.J);
                Assert.AreEqual(core[i].Won, r.V);
                Assert.AreEqual(core[i].Drawn, r.E);
                Assert.AreEqual(core[i].Lost, r.D);
                Assert.AreEqual(core[i].GoalsFor, r.GP);
                Assert.AreEqual(core[i].GoalsAgainst, r.GC);
                Assert.AreEqual(core[i].GoalDiff, r.SG);
                Assert.AreEqual(core[i].TeamId == g.UserTeam.Id, r.IsUser);
            }
            Assert.AreEqual(1, vm.Rows.Count(r => r.IsUser));
        }
    }
}
