using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json.Linq;

namespace Game.Core.Tests
{
    public class CoachTests
    {
        // Primeira habilidade (em ordem de id) com o efeito pedido; vem sempre dos dados.
        static SkillDef SkillWith(GameData d, SkillEffectType effect)
            => d.Skills.Values.Where(s => s.Effect == effect).OrderBy(s => s.Id, StringComparer.Ordinal).First();

        static Coach CoachWith(GameData d, params SkillDef[] skills)
        {
            var c = new Coach();
            foreach (var s in skills) c.UnlockedSkillIds.Add(s.Id);
            return c;
        }

        // ---------- Desbloqueio ----------

        [Test] public void Desbloqueia_GastaPontos()
        {
            var d = TestData.Load();
            var root = d.Skills.Values.First(s => string.IsNullOrEmpty(s.RequiresId));
            var c = new Coach { SkillPoints = root.Cost + 1 };
            Assert.AreEqual(UnlockResult.Ok, CoachService.Unlock(c, root.Id, d));
            Assert.AreEqual(1, c.SkillPoints);
            CollectionAssert.Contains(c.UnlockedSkillIds, root.Id);
        }

        [Test] public void SemRequisito_Recusa_SemGastar()
        {
            var d = TestData.Load();
            var child = d.Skills.Values.First(s => !string.IsNullOrEmpty(s.RequiresId));
            var c = new Coach { SkillPoints = 99 };
            Assert.AreEqual(UnlockResult.MissingRequirement, CoachService.Unlock(c, child.Id, d));
            Assert.AreEqual(99, c.SkillPoints);
            Assert.IsEmpty(c.UnlockedSkillIds);
        }

        [Test] public void SemPontos_Recusa()
        {
            var d = TestData.Load();
            var root = d.Skills.Values.First(s => string.IsNullOrEmpty(s.RequiresId));
            var c = new Coach { SkillPoints = root.Cost - 1 };
            Assert.AreEqual(UnlockResult.NotEnoughPoints, CoachService.Unlock(c, root.Id, d));
            Assert.AreEqual(root.Cost - 1, c.SkillPoints);
            Assert.IsEmpty(c.UnlockedSkillIds);
        }

        [Test] public void JaDesbloqueada_Recusa_SemGastar()
        {
            var d = TestData.Load();
            var root = d.Skills.Values.First(s => string.IsNullOrEmpty(s.RequiresId));
            var c = new Coach { SkillPoints = 10 };
            CoachService.Unlock(c, root.Id, d);
            int left = c.SkillPoints;
            Assert.AreEqual(UnlockResult.AlreadyUnlocked, CoachService.Unlock(c, root.Id, d));
            Assert.AreEqual(left, c.SkillPoints);
            Assert.AreEqual(1, c.UnlockedSkillIds.Count);
        }

        [Test] public void HabilidadeDesconhecida_Recusa()
        {
            var d = TestData.Load();
            var c = new Coach { SkillPoints = 5 };
            Assert.AreEqual(UnlockResult.UnknownSkill, CoachService.Unlock(c, "nao-existe", d));
            Assert.AreEqual(UnlockResult.UnknownSkill, CoachService.Unlock(c, null, d));
            Assert.AreEqual(5, c.SkillPoints);
        }

        [Test] public void Cadeia_PodeSerDesbloqueadaNaOrdem_PagandoCadaCusto()
        {
            var d = TestData.Load();
            int total = d.Skills.Values.Sum(s => s.Cost);
            var c = new Coach { SkillPoints = total };
            // Repete até não sobrar nada desbloqueável: toda a árvore tem de ser alcançável.
            bool progress = true;
            while (progress)
            {
                progress = false;
                foreach (var s in d.Skills.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
                    if (CoachService.Unlock(c, s.Id, d) == UnlockResult.Ok) progress = true;
            }
            Assert.AreEqual(d.Skills.Count, c.UnlockedSkillIds.Count);
            Assert.AreEqual(0, c.SkillPoints);
        }

        // ---------- Pontos de ação ----------

        [Test] public void ExtraActionPoints_AumentaPA()
        {
            var d = TestData.Load();
            var skill = SkillWith(d, SkillEffectType.ExtraActionPoints);
            int basePa = CoachService.ActionPointsFor(new Coach(), d);
            Assert.AreEqual(d.Tuning.BaseActionPoints, basePa); // técnico neutro
            Assert.AreEqual(basePa + skill.Value, CoachService.ActionPointsFor(CoachWith(d, skill), d));

            // E a partida usa esse valor.
            var (sim, _) = TestFactory.Match(seed: 3, setupOverride: s => s.HomeCoach = CoachWith(d, skill));
            Assert.AreEqual(basePa + skill.Value, sim.ActionPoints(Side.Home));
            Assert.AreEqual(basePa, sim.ActionPoints(Side.Away));
        }

        [Test] public void PA_Atributos_DegrausSimetricosEmVoltaDoNeutro()
        {
            var d = TestData.Load();
            var t = d.Tuning;
            int step = t.CoachAttrPerExtraPoint, neutral = t.CoachAttrNeutralSum;
            // Soma [neutro, neutro+passo) = base; [neutro-passo, neutro) = base-1; [neutro+passo, neutro+2*passo) = base+1.
            for (int i = 0; i < step; i++)
            {
                Assert.AreEqual(t.BaseActionPoints - 1, CoachService.ActionPointsFor(new Coach { Tatica = neutral - step + i, LeituraDeJogo = 0 }, d), "abaixo, soma " + (neutral - step + i));
                Assert.AreEqual(t.BaseActionPoints, CoachService.ActionPointsFor(new Coach { Tatica = neutral + i, LeituraDeJogo = 0 }, d), "neutro, soma " + (neutral + i));
                Assert.AreEqual(t.BaseActionPoints + 1, CoachService.ActionPointsFor(new Coach { Tatica = neutral + step + i, LeituraDeJogo = 0 }, d), "acima, soma " + (neutral + step + i));
            }
        }

        [Test] public void PA_SemTecnico_Zero_ENuncaAbaixoDoMinimo()
        {
            var d = TestData.Load();
            Assert.AreEqual(0, CoachService.ActionPointsFor(null, d));
            Assert.AreEqual(d.Tuning.MinActionPoints, CoachService.ActionPointsFor(new Coach { Tatica = 1, LeituraDeJogo = 1 }, d));
        }

        // ---------- Treino ----------

        [Test] public void TrainingSlotBonus_AumentaVagas()
        {
            var d = TestData.Load();
            var skill = SkillWith(d, SkillEffectType.TrainingSlotBonus);
            var coach = CoachWith(d, skill);
            Assert.AreEqual(d.Tuning.TrainingSlots, CoachService.TrainingSlotsFor(new Coach(), d));
            int slots = CoachService.TrainingSlotsFor(coach, d);
            Assert.AreEqual(d.Tuning.TrainingSlots + skill.Value, slots);

            // Efeito real: um plano com vagas+bônus jogadores só é aceito com o bônus.
            var team = LeagueGenerator.Generate(d, new XorShiftRandom(5))[0];
            var plan = new TrainingPlan();
            foreach (var p in team.Squad.Take(slots)) plan.Assignments[p.Id] = Attr.Passe;
            var prog = new ProgressionService(d);
            Assert.Throws<ArgumentException>(() => Training.Apply(team, plan, CoachService.TrainingSlotsFor(new Coach(), d), d, prog, new XorShiftRandom(1)));
            Assert.DoesNotThrow(() => Training.Apply(team, plan, slots, d, prog, new XorShiftRandom(1)));
        }

        // ---------- Ordens e discurso ----------

        [Test] public void OrderEffectBonus_FortaleceOrdemTatica()
        {
            var d = TestData.Load();
            var skill = SkillWith(d, SkillEffectType.OrderEffectBonus);
            // Mesma semente e times: só muda a ordem dada e o técnico. Mede a chance real de posse do mandante.
            double HomePossession(Coach coach, string orderId)
            {
                var (sim, _) = TestFactory.Match(seed: 3, setupOverride: s => s.HomeCoach = coach);
                sim.Advance();
                if (orderId != null) Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, orderId));
                return new LanceResolver(sim, sim.Data.Tuning, new XorShiftRandom(1)).PossessionChanceHome();
            }
            double none = HomePossession(new Coach(), null);
            double plain = HomePossession(new Coach(), "pressionar");
            double boosted = HomePossession(CoachWith(d, skill), "pressionar");
            double baseGain = d.Orders["pressionar"].Value * d.Tuning.OrderBaseEffect;
            Assert.That(none, Is.InRange(d.Tuning.ChanceMin + 0.1, d.Tuning.ChanceMax - 0.1), "fora do limite, o fator não apareceria");
            Assert.AreEqual(baseGain, plain - none, 1e-9);
            Assert.AreEqual(baseGain * (1 + skill.Value / 100.0), boosted - none, 1e-9);
            Assert.AreEqual(1 + skill.Value / 100.0, CoachService.OrderEffectMultiplier(CoachWith(d, skill), d), 1e-12);
            Assert.AreEqual(1.0, CoachService.OrderEffectMultiplier(new Coach(), d), 1e-12);
        }

        [Test] public void SpeechMoraleBonus_AumentaMoralDoDiscurso()
        {
            var d = TestData.Load();
            var skill = SkillWith(d, SkillEffectType.SpeechMoraleBonus);
            Action<MatchSetup> setup = s =>
            {
                s.HomeCoach = CoachWith(d, skill);
                foreach (var p in s.Home.Squad.Concat(s.Away.Squad)) p.Morale = 40; // longe do teto de 100
            };
            var (sim, _) = TestFactory.Match(seed: 3, setupOverride: setup);
            sim.Advance();
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "discurso"));
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Away, "discurso"));
            int speech = (int)d.Orders["discurso"].Value;
            foreach (var id in sim.OnField(Side.Home)) Assert.AreEqual(40 + speech + skill.Value, sim.TeamOf(Side.Home).Find(id).Morale);
            foreach (var id in sim.OnField(Side.Away)) Assert.AreEqual(40 + speech, sim.TeamOf(Side.Away).Find(id).Morale);
        }

        [Test] public void HalftimeFatigueRecovery_RecuperaFadigaNoIntervalo()
        {
            var d = TestData.Load();
            var skill = SkillWith(d, SkillEffectType.HalftimeFatigueRecovery);
            int Run(Coach coach, out System.Collections.Generic.List<int> fatigues)
            {
                var (sim, _) = TestFactory.Match(seed: 8, setupOverride: s => s.HomeCoach = coach);
                while (!sim.IsFinished)
                {
                    sim.Advance();
                    var dp = sim.PendingDecision;
                    if (dp == null) continue;
                    if (dp.Kind == DecisionKind.Intervalo)
                    {
                        fatigues = sim.OnField(Side.Home).Select(id => sim.TeamOf(Side.Home).Find(id).Fatigue).ToList();
                        return sim.Minute;
                    }
                    sim.ContinueAfterDecision();
                }
                throw new InvalidOperationException("sem intervalo");
            }
            Run(new Coach(), out var without);
            Run(CoachWith(d, skill), out var with);
            Assert.AreEqual(without.Count, with.Count);
            Assert.IsTrue(without.Any(f => f > 0), "precisa haver fadiga para recuperar");
            for (int i = 0; i < without.Count; i++) Assert.AreEqual(Math.Max(0, without[i] - skill.Value), with[i]);
            Assert.Less(with.Sum(), without.Sum());
        }

        [Test] public void RevealOpponentLineup_SoExpoeParaInterface()
        {
            var d = TestData.Load();
            var skill = SkillWith(d, SkillEffectType.RevealOpponentLineup);
            Assert.IsFalse(CoachService.CanSeeOpponentLineup(new Coach(), d));
            Assert.IsFalse(CoachService.CanSeeOpponentLineup(null, d));
            Assert.IsTrue(CoachService.CanSeeOpponentLineup(CoachWith(d, skill), d));
        }

        // Timeout: o laço até o intervalo não tem contador; se a partida travar, o teste falha em vez de pendurar.
        [Test, Timeout(120000)] public void MesmaOrdemTaticaNaMesmaDecisao_Recusada_SemCobrarPA()
        {
            var (sim, _) = TestFactory.Match(seed: 3, tuningOverride: t => t.BaseActionPoints = 10);
            sim.Advance();
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "pressionar"));
            int pa = sim.ActionPoints(Side.Home);
            Assert.AreEqual(OrderResult.InvalidArgs, sim.ApplyOrder(Side.Home, "pressionar"));
            Assert.AreEqual(pa, sim.ActionPoints(Side.Home));
            // Outra tática troca a anterior normalmente.
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "recuar"));
            // No intervalo (decisão dos dois lados) a mesma ordem volta a valer.
            sim.ContinueAfterDecision();
            while (!sim.IsFinished && (sim.PendingDecision == null || sim.PendingDecision.Kind != DecisionKind.Intervalo))
            {
                if (sim.PendingDecision != null) sim.ContinueAfterDecision();
                sim.Advance();
            }
            Assert.IsNotNull(sim.PendingDecision, "o intervalo precisa ter sido alcançado");
            Assert.AreEqual(DecisionKind.Intervalo, sim.PendingDecision.Kind);
            Assert.Contains(Side.Home, sim.PendingDecision.Sides.ToList());
            Assert.AreEqual(OrderResult.Ok, sim.ApplyOrder(Side.Home, "recuar"));
        }
        // ---------- Dados ----------

        [Test] public void Dados_6PorRamo_RequisitosExistem()
        {
            var d = TestData.Load();
            foreach (var branch in new[] { "Motivador", "Estrategista" })
            {
                var skills = d.Skills.Values.Where(s => s.Branch == branch).ToList();
                Assert.AreEqual(6, skills.Count, branch);
                Assert.IsTrue(skills.Any(s => string.IsNullOrEmpty(s.RequiresId)), branch + " precisa de uma raiz");
                foreach (var s in skills)
                {
                    Assert.That(s.Cost, Is.InRange(1, 3), s.Id);
                    Assert.Greater(s.Value, 0, s.Id);
                    Assert.IsNotEmpty(s.Name, s.Id);
                    Assert.IsNotEmpty(s.Description, s.Id);
                    if (!string.IsNullOrEmpty(s.RequiresId))
                    {
                        Assert.IsTrue(d.Skills.ContainsKey(s.RequiresId), s.Id + " exige habilidade inexistente");
                        Assert.AreEqual(branch, d.Skills[s.RequiresId].Branch, s.Id + " exige habilidade de outro ramo");
                    }
                }
            }
        }

        [Test] public void Dados_TodoTipoDeEfeitoTemHabilidade()
        {
            var d = TestData.Load();
            foreach (SkillEffectType e in Enum.GetValues(typeof(SkillEffectType)))
                Assert.IsTrue(d.Skills.Values.Any(s => s.Effect == e), "sem habilidade para " + e);
        }

        // Troca o skills.json de uma cópia temporária e carrega.
        static GameDataException LoadWithSkills(Action<JArray> edit)
        {
            var dir = TestData.CopyDataToTemp();
            try
            {
                var path = Path.Combine(dir, "skills.json");
                var arr = JArray.Parse(File.ReadAllText(path));
                edit(arr);
                File.WriteAllText(path, arr.ToString());
                return Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
            }
            finally { TestData.DeleteTemp(dir); }
        }

        [Test] public void Loader_RamoSemSeisHabilidades_Erro()
        {
            var ex = LoadWithSkills(a => a.RemoveAt(0));
            StringAssert.Contains("skills.json", ex.Message);
        }

        [Test] public void Loader_RequisitoInexistente_Erro()
        {
            var ex = LoadWithSkills(a => a[1]["RequiresId"] = "fantasma");
            StringAssert.Contains("skills.json", ex.Message);
            StringAssert.Contains("fantasma", ex.Message);
        }

        [Test] public void Loader_Ciclo_Erro()
        {
            // A raiz passa a exigir uma folha da própria cadeia.
            var ex = LoadWithSkills(a => a[0]["RequiresId"] = a[1]["Id"]);
            StringAssert.Contains("skills.json", ex.Message);
            StringAssert.Contains("ciclo", ex.Message);
        }

        [Test] public void Loader_IdRepetido_Erro()
        {
            var ex = LoadWithSkills(a => a[1]["Id"] = a[0]["Id"]);
            StringAssert.Contains("skills.json", ex.Message);
        }
    }
}
