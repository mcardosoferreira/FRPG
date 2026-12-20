using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class TrainingTests
    {
        GameData data;
        ProgressionService prog;

        [SetUp] public void SetUp() { data = TestData.Load(); prog = new ProgressionService(data); }

        static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        Team TwoPlayerTeam(bool youth = false)
        {
            var team = new Team { Id = "t" };
            foreach (var id in new[] { "a", "b" })
            {
                var p = TestFactory.Player(id); p.Fatigue = 50; p.PotentialLevel = 10; p.IsYouth = youth;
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
            Assert.AreEqual(50, team.Squad[0].Fatigue); // nada mudou
            Assert.AreEqual(0, team.Squad[0].Xp);
        }

        [Test] public void IdForaDoElenco_Lanca_SemMudarNada()
        {
            var team = TwoPlayerTeam();
            var plan = Plan(("a", Attr.Passe), ("zzz", Attr.Drible));
            Assert.Throws<ArgumentException>(() => Training.Apply(team, plan, 5, data, prog, new XorShiftRandom(1)));
            Assert.AreEqual(50, team.Squad[0].Fatigue);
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
            Assert.AreEqual(50 - t.FatigueRecoveryTrained, trained.Fatigue);
            Assert.AreEqual(0, rested.Xp);
            Assert.IsNull(rested.TrainingFocus);
            Assert.AreEqual(50 - t.FatigueRecoveryRest, rested.Fatigue);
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
    }
}
