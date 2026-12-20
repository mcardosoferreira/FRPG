using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class TrainingTests
    {
        GameData data;
        ProgressionService prog;

        [SetUp] public void SetUp() { data = TestData.Load(); prog = new ProgressionService(data); }

        static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        // Fadiga inicial alta o bastante para a recuperação do tuning não bater no 0 (o limite cortaria a conta).
        const int StartFatigue = 95;

        Team TwoPlayerTeam(bool youth = false)
        {
            var team = new Team { Id = "t" };
            foreach (var id in new[] { "a", "b" })
            {
                var p = TestFactory.Player(id); p.Fatigue = StartFatigue; p.PotentialLevel = 10; p.IsYouth = youth;
                team.Squad.Add(p);
            }
            return team;
        }

        static TrainingPlan Plan(params (string, Attr)[] items)
        {
            var plan = new TrainingPlan();
            foreach (var (id, a) in items) plan.Assignments[id] = a;
            return plan;
        }

        [Test] public void MaisJogadoresQueVagas_Lanca()
        {
            var team = TwoPlayerTeam();
            var plan = Plan(("a", Attr.Passe), ("b", Attr.Drible));
            Assert.Throws<ArgumentException>(() => Training.Apply(team, plan, 1, data, prog, new XorShiftRandom(1)));
            Assert.AreEqual(StartFatigue, team.Squad[0].Fatigue); // nada mudou
            Assert.AreEqual(0, team.Squad[0].Xp);
        }

        [Test] public void IdForaDoElenco_Lanca_SemMudarNada()
        {
            var team = TwoPlayerTeam();
            var plan = Plan(("a", Attr.Passe), ("zzz", Attr.Drible));
            Assert.Throws<ArgumentException>(() => Training.Apply(team, plan, 5, data, prog, new XorShiftRandom(1)));
            Assert.AreEqual(StartFatigue, team.Squad[0].Fatigue);
            Assert.AreEqual(0, team.Squad[0].Xp);
            Assert.IsNull(team.Squad[0].TrainingFocus);
        }

        [Test] public void Treino_DaXpEFoco_DescansoRecuperaMais()
        {
            var t = data.Tuning;
            var team = TwoPlayerTeam();
            Training.Apply(team, Plan(("a", Attr.Drible)), t.TrainingSlots, data, prog, new XorShiftRandom(1));
            var trained = team.Squad[0]; var rested = team.Squad[1];
            Assert.AreEqual(t.XpTrainingSession, trained.Xp);
            Assert.AreEqual(Attr.Drible, trained.TrainingFocus);
            Assert.AreEqual(StartFatigue - t.FatigueRecoveryTrained, trained.Fatigue);
            Assert.AreEqual(0, rested.Xp);
            Assert.IsNull(rested.TrainingFocus);
            Assert.AreEqual(StartFatigue - t.FatigueRecoveryRest, rested.Fatigue);
            Assert.Less(rested.Fatigue, trained.Fatigue);
        }

        [Test] public void JovemGanhaMaisXpNoTreino()
        {
            var t = data.Tuning;
            var team = TwoPlayerTeam(youth: true);
            Training.Apply(team, Plan(("a", Attr.Passe)), t.TrainingSlots, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(Round(t.XpTrainingSession * t.YouthXpMultiplier), team.Squad[0].Xp);
        }

        [Test] public void Treino_PodeSubirNivel_RetornaLevelUps()
        {
            var team = TwoPlayerTeam();
            var a = team.Squad[0];
            a.Xp = prog.XpForLevel(2) - 1;
            var ups = Training.Apply(team, Plan(("a", Attr.Passe)), data.Tuning.TrainingSlots, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(1, ups.Count);
            Assert.AreEqual(2, a.Level);
            Assert.AreEqual(Attr.Passe, ups[0].AttributeRaised);
        }

        [Test] public void Recuperacao_NaoPassaDeZero_ESomaSobreFadigaDaPartida()
        {
            var team = TwoPlayerTeam();
            team.Squad[0].Fatigue = 3; team.Squad[1].Fatigue = 80;
            Training.Apply(team, new TrainingPlan(), data.Tuning.TrainingSlots, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(0, team.Squad[0].Fatigue);
            Assert.AreEqual(80 - data.Tuning.FatigueRecoveryRest, team.Squad[1].Fatigue);
        }

        static Team MoraleTeam(params int[] morales)
        {
            var team = new Team { Id = "m", Name = "Moral" };
            for (int i = 0; i < morales.Length; i++)
            {
                var p = TestFactory.Player("m" + i);
                p.Morale = morales[i];
                team.Squad.Add(p);
            }
            return team;
        }

        [Test] public void MoralVoltaParaABase_SemPassarDela()
        {
            var t = data.Tuning;
            int b = t.MoraleBaseline, r = t.MoraleWeeklyRecovery;
            Assert.Greater(r, 0, "o teste precisa da recuperação ligada");
            // Com base 70 e recuperação 8: 20 -> 28, 75 -> 70 (não 67), 95 -> 87.
            int low = b - 50, near = b + r / 2 + 1, high = b + 25;
            var team = MoraleTeam(low, near, high);
            // Um treina e dois descansam: a moral volta para todos do mesmo jeito.
            Training.Apply(team, Plan(("m0", Attr.Passe)), t.TrainingSlots, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(low + r, team.Squad[0].Morale);   // abaixo da base: sobe r
            Assert.AreEqual(b, team.Squad[1].Morale);         // perto da base: para nela, sem passar
            Assert.AreEqual(high - r, team.Squad[2].Morale);  // acima da base: desce r
        }

        [Test] public void MoralSemanalZero_NaoMudaNada()
        {
            var local = TestData.Load();
            local.Tuning.MoraleWeeklyRecovery = 0;
            var team = MoraleTeam(20, 75, 95);
            Training.Apply(team, new TrainingPlan(), local.Tuning.TrainingSlots, local, new ProgressionService(local), new XorShiftRandom(1));
            CollectionAssert.AreEqual(new[] { 20, 75, 95 }, team.Squad.Select(p => p.Morale));
        }
    }
}
