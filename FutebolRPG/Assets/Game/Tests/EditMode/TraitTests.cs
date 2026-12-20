using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class TraitTests
    {
        // Dá o traço a todo jogador do elenco cuja posição o traço aceita.
        static void GiveTrait(Team team, TraitDef trait)
        {
            foreach (var p in team.Squad)
                if (trait.Positions.Contains(p.Position) && !p.TraitIds.Contains(trait.Id)) p.TraitIds.Add(trait.Id);
        }

        [Test] public void DadosDeTraco_Validos()
        {
            var d = TestData.Load();
            Assert.AreEqual(15, d.Traits.Count);
            Assert.IsTrue(Enum.GetValues(typeof(TraitEffectType)).Cast<TraitEffectType>().All(e => d.Traits.Values.Any(t => t.Effect == e)));
            Assert.IsTrue(Enum.GetValues(typeof(Position)).Cast<Position>().All(p => d.Traits.Values.Count(t => t.Positions.Contains(p)) >= 2));
            foreach (var id in new[] { "frio-nos-penaltis", "pavio-curto", "lider", "folego-de-gato" })
                Assert.IsTrue(d.Traits.ContainsKey(id), id);
            Assert.AreEqual("Frio nos pênaltis", d.Traits["frio-nos-penaltis"].Name);
            Assert.AreEqual("Pavio curto", d.Traits["pavio-curto"].Name);
            Assert.AreEqual("Líder", d.Traits["lider"].Name);
            Assert.AreEqual("Fôlego de gato", d.Traits["folego-de-gato"].Name);
            // Exclusões só citam traços que existem.
            foreach (var t in d.Traits.Values)
                foreach (var ex in t.ExcludesTraitIds) Assert.IsTrue(d.Traits.ContainsKey(ex), $"{t.Id} exclui {ex}");
        }

        [Test] public void TodoTraco_DisparaELogaEmAlgumaPartida()
        {
            var data = TestData.Load();
            foreach (var trait in data.Traits.Values)
            {
                bool fired = false;
                for (int seed = 1; seed <= 200 && !fired; seed++)
                {
                    var (sim, _) = TestFactory.Match(seed, setupOverride: s => { GiveTrait(s.Home, trait); GiveTrait(s.Away, trait); });
                    var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
                    fired = r.Log.Any(l => l.Kind == LogKind.Traco && l.TraitId == trait.Id && l.Text.Contains(trait.Name));
                }
                Assert.IsTrue(fired, $"Traço '{trait.Id}' nunca apareceu no relato em 200 partidas");
            }
        }

        [Test] public void FrioNosPenaltis_ConverteMaisPenaltis()
        {
            var data = TestData.Load();
            var frio = data.Traits["frio-nos-penaltis"];
            // Toda finalização vira pênalti. Taxa do mandante = gols / chutes do mandante.
            double Rate(bool withTrait)
            {
                int goals = 0, shots = 0;
                for (int seed = 1; seed <= 700; seed++)
                {
                    var (sim, _) = TestFactory.Match(seed, t => t.PenaltyShareOfShots = 1f,
                        s => { if (withTrait) GiveTrait(s.Home, frio); });
                    var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
                    int g = r.Log.Count(l => l.Kind == LogKind.Gol && l.Side == Side.Home);
                    int saved = r.Log.Count(l => l.Kind == LogKind.Defesa && l.Side == Side.Away);
                    goals += g; shots += g + saved;
                }
                Assert.That(shots, Is.GreaterThanOrEqualTo(2000));
                return (double)goals / shots;
            }
            double without = Rate(false), with = Rate(true);
            Assert.That(with - without, Is.GreaterThanOrEqualTo(0.10), $"sem={without:F3} com={with:F3}");
        }

        [Test] public void FolegoDeGato_SoAgeDepoisDoLimiteDeFadiga()
        {
            var data = TestData.Load();
            var trait = data.Traits["folego-de-gato"];
            int Fires(int fatigue)
            {
                var (sim, d) = TestFactory.Match(4, setupOverride: s => { GiveTrait(s.Home, trait); GiveTrait(s.Away, trait); });
                var home = sim.State(Side.Home);
                var att = home.Team.Find(home.OnField.First(id => home.Team.Find(id).TraitIds.Contains(trait.Id)));
                var def = sim.State(Side.Away).Team.Find(sim.State(Side.Away).OnField[1]);
                att.Fatigue = fatigue;
                var ctx = new LanceContext { Sim = sim, Minute = 80, Stage = LanceStage.Construcao,
                    AttackSide = Side.Home, DefendSide = Side.Away, Attacker = att, Defender = def };
                TraitRules.Apply(ctx, d);
                return sim.Log.Count(l => l.Kind == LogKind.Traco && l.TraitId == trait.Id);
            }
            int limit = data.Tuning.FatigueLateThreshold;
            Assert.AreEqual(0, Fires(limit - 1));
            Assert.AreEqual(1, Fires(limit));
        }

        [Test] public void FolegoDeGato_SemFadigaNuncaLoga()
        {
            var data = TestData.Load();
            var trait = data.Traits["folego-de-gato"];
            for (int seed = 1; seed <= 20; seed++)
            {
                var (sim, _) = TestFactory.Match(seed, t => t.FatiguePerLance = 0, s => { GiveTrait(s.Home, trait); GiveTrait(s.Away, trait); });
                var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
                Assert.IsFalse(r.Log.Any(l => l.TraitId == trait.Id));
            }
        }

        [Test] public void Lider_ReduzPerdaDeMoralAoSofrerGol()
        {
            var data = TestData.Load();
            int Loss(bool leader)
            {
                var (sim, d) = TestFactory.Match(2, setupOverride: s =>
                {
                    if (leader) GiveTrait(s.Away, data.Traits["lider"]);
                });
                var away = sim.State(Side.Away);
                foreach (var id in away.OnField) away.Team.Find(id).Morale = 70;
                var scorer = sim.State(Side.Home).Team.Find(sim.State(Side.Home).OnField[9]);
                sim.ScoreGoal(Side.Home, scorer, 10);
                return 70 - away.Team.Find(away.OnField[0]).Morale;
            }
            Assert.AreEqual(3, Loss(false));
            Assert.Less(Loss(true), 3);
        }

        [Test] public void Tracos_MesmaSemente_MesmoRelato()
        {
            var data = TestData.Load();
            List<string> Run()
            {
                var (sim, _) = TestFactory.Match(9, setupOverride: s => { foreach (var t in data.Traits.Values) { GiveTrait(s.Home, t); GiveTrait(s.Away, t); } });
                return MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController()).Log.Select(l => l.Text).ToList();
            }
            CollectionAssert.AreEqual(Run(), Run());
        }
    }

    public class SynergyTests
    {
        static (MatchSimulation sim, string a, string b) ZagPair(int games, int seed = 3)
        {
            var (sim, _) = TestFactory.Match(seed);
            var home = sim.TeamOf(Side.Home);
            var zags = sim.OnField(Side.Home).Where(id => home.Find(id).Position == Position.ZAG).ToList();
            Assert.AreEqual(2, zags.Count);
            home.PartnershipGames[Team.PartnershipKey(zags[0], zags[1])] = games;
            return (sim, zags[0], zags[1]);
        }

        [Test] public void Entrosamento_SoComJogosSuficientes()
        {
            var data = TestData.Load();
            int min = data.Synergies.First(s => s.Id == "entrosamento").MinGamesTogether;
            Assert.AreEqual(5, min);

            var (few, _, _) = ZagPair(min - 1);
            var r1 = MatchRunner.RunToEnd(few, new PassiveController(), new PassiveController());
            Assert.AreEqual(0, r1.Log.Count(l => l.Kind == LogKind.Sinergia && l.SynergyId == "entrosamento"));

            var (enough, _, _) = ZagPair(min);
            var r2 = MatchRunner.RunToEnd(enough, new PassiveController(), new PassiveController());
            Assert.AreEqual(1, r2.Log.Count(l => l.Kind == LogKind.Sinergia && l.SynergyId == "entrosamento"));
        }

        [Test] public void Active_DevolveSoSinergiasQueCumpremORequisito()
        {
            var (sim, a, b) = ZagPair(5);
            var data = TestData.Load();
            var home = sim.TeamOf(Side.Home);
            CollectionAssert.Contains(SynergyRules.Active(home, sim.OnField(Side.Home), data).Select(s => s.Id).ToList(), "entrosamento");
            // Sem um dos dois em campo, a sinergia some.
            var without = sim.OnField(Side.Home).Where(id => id != b).ToList();
            CollectionAssert.DoesNotContain(SynergyRules.Active(home, without, data).Select(s => s.Id).ToList(), "entrosamento");
        }

        [Test] public void ParDeTracos_AtivaComOsDoisTracosEmJogadoresDiferentes()
        {
            var data = TestData.Load();
            var pair = data.Synergies.First(s => s.Type == SynergyType.TraitPair);
            var (sim, _) = TestFactory.Match(3);
            var home = sim.TeamOf(Side.Home);
            var onField = sim.OnField(Side.Home);
            Assert.IsEmpty(SynergyRules.Active(home, onField, data).Where(s => s.Id == pair.Id).ToList());
            home.Find(onField[8]).TraitIds.Add(pair.TraitA);
            // Os dois traços no mesmo jogador não bastam.
            home.Find(onField[8]).TraitIds.Add(pair.TraitB);
            Assert.IsEmpty(SynergyRules.Active(home, onField, data).Where(s => s.Id == pair.Id).ToList());
            home.Find(onField[8]).TraitIds.Remove(pair.TraitB);
            home.Find(onField[9]).TraitIds.Add(pair.TraitB);
            Assert.AreEqual(1, SynergyRules.Active(home, onField, data).Count(s => s.Id == pair.Id));
        }

        [Test] public void ExistemPeloMenosTresSinergias_ComPartnershipDeOutraLinha()
        {
            var d = TestData.Load();
            Assert.That(d.Synergies.Count, Is.GreaterThanOrEqualTo(3));
            var e = d.Synergies.First(s => s.Id == "entrosamento");
            Assert.AreEqual(SynergyType.Partnership, e.Type);
            CollectionAssert.AreEqual(new[] { Position.ZAG }, e.PositionGroup);
            Assert.IsTrue(d.Synergies.Any(s => s.Type == SynergyType.Partnership && !s.PositionGroup.Contains(Position.ZAG)));
            Assert.IsTrue(d.Synergies.Any(s => s.Type == SynergyType.TraitPair));
            foreach (var s in d.Synergies.Where(s => s.Type == SynergyType.TraitPair))
            {
                Assert.IsTrue(d.Traits.ContainsKey(s.TraitA)); Assert.IsTrue(d.Traits.ContainsKey(s.TraitB));
            }
        }

        [Test] public void Partida_ExpoeParesQueJogaramJuntos()
        {
            var (sim, a, b) = ZagPair(0);
            var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
            var key = string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);
            CollectionAssert.Contains(r.PartnershipsPlayed, key);
            // Cada par aparece uma vez, sempre em ordem alfabética.
            Assert.AreEqual(r.PartnershipsPlayed.Count, r.PartnershipsPlayed.Distinct().Count());
            Assert.IsTrue(r.PartnershipsPlayed.All(p => string.CompareOrdinal(p.Item1, p.Item2) < 0));
        }
    }
}
