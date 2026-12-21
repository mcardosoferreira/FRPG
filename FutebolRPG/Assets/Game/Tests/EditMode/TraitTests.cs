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

        // Traço sem efeito no lance (o bônus dele é de XP, fora da partida): não aparece no relato.
        static bool HasMatchEffect(TraitDef t) => t.Effect != TraitEffectType.FastLearner;

        [Test] public void TodoTraco_DisparaELogaEmAlgumaPartida()
        {
            var data = TestData.Load();
            foreach (var trait in data.Traits.Values.Where(HasMatchEffect))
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

        // "Aprendiz rápido" só dá XP: nada no relato da partida e nada de nota de programador no texto do jogador.
        [Test] public void TracoSemEfeitoNoLance_NaoApareceNoRelato()
        {
            var data = TestData.Load();
            foreach (var trait in data.Traits.Values.Where(t => !HasMatchEffect(t)))
            {
                StringAssert.DoesNotContain("Value", trait.Description, trait.Id);
                for (int seed = 1; seed <= 5; seed++)
                {
                    var (sim, _) = TestFactory.Match(seed, setupOverride: s => { GiveTrait(s.Home, trait); GiveTrait(s.Away, trait); });
                    var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
                    Assert.IsFalse(r.Log.Any(l => l.TraitId == trait.Id), $"'{trait.Id}' apareceu no relato (semente {seed})");
                }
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
            (int logs, float bonus) Fires(int fatigue)
            {
                var (sim, d) = TestFactory.Match(4, setupOverride: s => { GiveTrait(s.Home, trait); GiveTrait(s.Away, trait); });
                var home = sim.State(Side.Home);
                var att = home.Team.Find(home.OnField.First(id => home.Team.Find(id).TraitIds.Contains(trait.Id)));
                var def = sim.State(Side.Away).Team.Find(sim.State(Side.Away).OnField[1]);
                att.Fatigue = fatigue;
                var ctx = new LanceContext { Sim = sim, Minute = 80, Stage = LanceStage.Construcao,
                    AttackSide = Side.Home, DefendSide = Side.Away, Attacker = att, Defender = def };
                TraitRules.Apply(ctx, d);
                return (sim.Log.Count(l => l.Kind == LogKind.Traco && l.TraitId == trait.Id), ctx.BuildUpBonus);
            }
            int limit = data.Tuning.FatigueLateThreshold;
            var below = Fires(limit - 1);
            Assert.AreEqual(0, below.logs);
            Assert.AreEqual(0f, below.bonus, 1e-6);
            var at = Fires(limit);
            Assert.AreEqual(1, at.logs);
            Assert.AreEqual(trait.Value, at.bonus, 1e-6);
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
            Assert.AreEqual(data.Tuning.MoraleLossOnConcede, Loss(false));
            Assert.Less(Loss(true), data.Tuning.MoraleLossOnConcede);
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
        // Contexto de lance montado à mão para checar o bônus de uma regra isolada.
        static (LanceContext ctx, GameData data) Ctx(LanceStage stage, string traitId, Side traitSide, Position traitPos, Action<LanceContext> tweak = null)
        {
            var (sim, data) = TestFactory.Match(6);
            var home = sim.State(Side.Home); var away = sim.State(Side.Away);
            var ctx = new LanceContext { Sim = sim, Minute = 30, Stage = stage, AttackSide = Side.Home, DefendSide = Side.Away,
                Attacker = home.Team.Find(home.OnField.First(id => home.Team.Find(id).Position == Position.MEI)),
                Defender = away.Team.Find(away.OnField.First(id => away.Team.Find(id).Position == Position.ZAG)),
                Shooter = home.Team.Find(home.OnField.First(id => home.Team.Find(id).Position == Position.MEI)),
                Keeper = away.Team.Find(away.OnField.First(id => away.Team.Find(id).Position == Position.GOL)) };
            var holder = traitSide == Side.Home ? ctx.Shooter : ctx.Defender;
            holder.TraitIds.Add(traitId);
            tweak?.Invoke(ctx);
            return (ctx, data);
        }

        [Test] public void Interception_SoQuandoALeituraDoMarcadorSuperaOPasseDeQuemConduz()
        {
            var trait = TestData.Load().Traits["leitor-de-jogo"];
            // Leitura = Mentalidade do marcador contra o Passe de quem conduz.
            var (ctx, data) = Ctx(LanceStage.Construcao, trait.Id, Side.Away, Position.ZAG, c =>
            { c.Defender.Attributes[Attr.Mentalidade] = 10; c.Attacker.Attributes[Attr.Passe] = 10; });
            TraitRules.Apply(ctx, data);
            Assert.AreEqual(0f, ctx.BuildUpBonus, 1e-6);
            Assert.AreEqual(0, ctx.Sim.Log.Count(l => l.TraitId == trait.Id));

            (ctx, data) = Ctx(LanceStage.Construcao, trait.Id, Side.Away, Position.ZAG, c =>
            { c.Defender.Attributes[Attr.Mentalidade] = 15; c.Attacker.Attributes[Attr.Passe] = 10; });
            TraitRules.Apply(ctx, data);
            Assert.AreEqual(-trait.Value, ctx.BuildUpBonus, 1e-6);
            Assert.AreEqual(1, ctx.Sim.Log.Count(l => l.TraitId == trait.Id));
        }

        [Test] public void LongShot_SoEmChuteQueNaoEPenaltiNemBolaAerea()
        {
            var trait = TestData.Load().Traits["canhao-de-longe"];
            float Bonus(bool penalty, bool aerial)
            {
                var (ctx, data) = Ctx(LanceStage.Finalizacao, trait.Id, Side.Home, Position.MEI, c => { c.IsPenalty = penalty; c.IsAerial = aerial; });
                TraitRules.Apply(ctx, data);
                return ctx.GoalBonus;
            }
            Assert.AreEqual(0f, Bonus(true, false), 1e-6);
            Assert.AreEqual(0f, Bonus(false, true), 1e-6);
            Assert.AreEqual(trait.Value, Bonus(false, false), 1e-6);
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

            var (few, _, _) = ZagPair(min - 1);
            var r1 = MatchRunner.RunToEnd(few, new PassiveController(), new PassiveController());
            Assert.AreEqual(0, r1.Log.Count(l => l.Kind == LogKind.Sinergia && l.SynergyId == "entrosamento"));

            var (enough, _, _) = ZagPair(min);
            var r2 = MatchRunner.RunToEnd(enough, new PassiveController(), new PassiveController());
            Assert.AreEqual(1, r2.Log.Count(l => l.Kind == LogKind.Sinergia && l.SynergyId == "entrosamento"));
        }

        [Test] public void Active_DevolveSoSinergiasQueCumpremORequisito()
        {
            var data = TestData.Load();
            var (sim, a, b) = ZagPair(data.Synergies.First(s => s.Id == "entrosamento").MinGamesTogether);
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

        // Joga a partida inteira com o mandante; devolve os 3 primeiros titulares de linha (a, b, c).
        // beforeLoop roda antes de a partida começar; onFinalStretch roda na pausa da reta final.
        static (MatchResult r, string a, string b, string c) PlayedWith(Action<MatchSimulation, GameData> beforeLoop,
                                                                       Action<MatchSimulation> onFinalStretch = null)
        {
            var (sim, data) = TestFactory.Match(8, t => t.CardChancePerLance = 0f);
            var home = sim.TeamOf(Side.Home);
            var field = sim.OnField(Side.Home).Where(id => home.Find(id).Position != Position.GOL).ToList();
            beforeLoop?.Invoke(sim, data);
            while (!sim.IsFinished)
            {
                sim.Advance();
                if (sim.PendingDecision == null) continue;
                if (sim.PendingDecision.Kind == DecisionKind.RetaFinal) onFinalStretch?.Invoke(sim);
                sim.ContinueAfterDecision();
            }
            return (sim.ToResult(), field[0], field[1], field[2]);
        }

        static (string, string) Key(string x, string y) => string.CompareOrdinal(x, y) <= 0 ? (x, y) : (y, x);

        [Test] public void PartnershipsPlayed_SubstitutoComPoucoTempoJuntoNaoConta()
        {
            var data = TestData.Load();
            var t = data.Tuning;
            Assert.That(t.MatchMinutes - t.FinalStretchMinute, Is.LessThan(t.PartnershipMinMinutes), "pré-condição do teste");
            var subOrder = data.Orders.Values.First(o => o.Type == OrderType.Substituicao);
            string benchId = null;
            var (r, a, b, c) = PlayedWith(null, sim =>
            {
                var home = sim.TeamOf(Side.Home);
                var outId = sim.OnField(Side.Home).First(id => home.Find(id).Position != Position.GOL); // = a
                benchId = home.Squad.Select(p => p.Id).First(id => sim.CanEnter(Side.Home, id) && home.Find(id).Position != Position.GOL);
                Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, subOrder.Id, new OrderArgs { PlayerOutId = outId, PlayerInId = benchId }));
            });
            // O reserva só jogou o fim: menos que o mínimo juntos com b.
            CollectionAssert.DoesNotContain(r.PartnershipsPlayed, Key(benchId, b));
            // Quem saiu na reta final jogou o bastante com b.
            CollectionAssert.Contains(r.PartnershipsPlayed, Key(a, b));
        }

        [Test] public void PartnershipsPlayed_CartaoVermelhoQueCortaOTempoJuntoDesfazOPar()
        {
            var (r, a, b, c) = PlayedWith((sim, data) =>
            {
                sim.Advance();                 // abre o momento "Inicio"
                sim.ContinueAfterDecision();
                // Expulso antes de completar o tempo mínimo juntos.
                sim.SendOff(Side.Home, sim.TeamOf(Side.Home).Find(sim.OnField(Side.Home).First(id => sim.TeamOf(Side.Home).Find(id).Position != Position.GOL)),
                            data.Tuning.PartnershipMinMinutes - 1, "teste");
            });
            CollectionAssert.DoesNotContain(r.PartnershipsPlayed, Key(a, b));
            CollectionAssert.DoesNotContain(r.PartnershipsPlayed, Key(a, c));
            // Os demais seguem juntos o jogo todo.
            CollectionAssert.Contains(r.PartnershipsPlayed, Key(b, c));
        }

        [Test] public void PartnershipsPlayed_ParComTempoSuficienteConta()
        {
            var (r, a, b, c) = PlayedWith(null);
            CollectionAssert.Contains(r.PartnershipsPlayed, Key(a, b));
            CollectionAssert.Contains(r.PartnershipsPlayed, Key(b, c));
        }
    }
}
