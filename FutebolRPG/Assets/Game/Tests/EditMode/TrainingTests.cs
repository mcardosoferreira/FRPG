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

        // Fadiga inicial no máximo; o esperado é Math.Max(0, início - recuperação), qualquer que seja o tuning.
        const int StartFatigue = Player.MaxMeter;
        static int Recovered(int recovery) => Math.Max(Player.MinMeter, StartFatigue - recovery);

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
            Assert.AreEqual(Recovered(t.FatigueRecoveryTrained), trained.Fatigue);
            Assert.AreEqual(0, rested.Xp);
            Assert.IsNull(rested.TrainingFocus);
            Assert.AreEqual(Recovered(t.FatigueRecoveryRest), rested.Fatigue);
            Assert.LessOrEqual(rested.Fatigue, trained.Fatigue);
        }

        [Test] public void TreinoQueCansa_AumentaFadigaDeQuemTreina_ERecuperaQuemDescansa()
        {
            var t = data.Tuning;
            Assert.Greater(t.FatigueGainTrained, 0, "treinar tem que cansar");
            var team = TwoPlayerTeam();
            foreach (var p in team.Squad) p.Fatigue = 50;
            Training.Apply(team, Plan(("a", Attr.Drible)), t.TrainingSlots, data, prog, new XorShiftRandom(1), trainingTires: true);
            Assert.AreEqual(Math.Min(Player.MaxMeter, 50 + t.FatigueGainTrained), team.Squad[0].Fatigue);
            Assert.AreEqual(Math.Max(Player.MinMeter, 50 - t.FatigueRecoveryRest), team.Squad[1].Fatigue);

            // Não passa do máximo.
            team.Squad[0].Fatigue = Player.MaxMeter;
            Training.Apply(team, Plan(("a", Attr.Drible)), t.TrainingSlots, data, prog, new XorShiftRandom(1), trainingTires: true);
            Assert.AreEqual(Player.MaxMeter, team.Squad[0].Fatigue);
        }

        [Test] public void TimeDoComputador_ContinuaRecuperandoAoTreinar()
        {
            var team = TwoPlayerTeam();
            foreach (var p in team.Squad) p.Level = 1;
            // Os dois cabem nas vagas, então os dois treinam.
            var ids = AiManager.AutoTrainingPlan(team, data.Tuning.TrainingSlots).Assignments.Keys;
            CollectionAssert.AreEquivalent(new[] { "a", "b" }, ids);
            Training.Apply(team, AiManager.AutoTrainingPlan(team, data.Tuning.TrainingSlots), data.Tuning.TrainingSlots,
                           data, prog, new XorShiftRandom(1));
            foreach (var p in team.Squad) Assert.AreEqual(Recovered(data.Tuning.FatigueRecoveryTrained), p.Fatigue);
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
            int r = data.Tuning.FatigueRecoveryRest;
            Assert.Greater(r, 1, "o teste precisa de recuperação de descanso");
            team.Squad[0].Fatigue = r / 2; team.Squad[1].Fatigue = Player.MaxMeter;
            Training.Apply(team, new TrainingPlan(), data.Tuning.TrainingSlots, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(0, team.Squad[0].Fatigue);
            Assert.AreEqual(Math.Max(Player.MinMeter, Player.MaxMeter - r), team.Squad[1].Fatigue);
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

        // A moral não é do treino: ela volta à base no pós-jogo (GameSession.FinishRound).
        [Test] public void Treino_NaoMexeNaMoral()
        {
            var t = data.Tuning;
            int low = t.MoraleBaseline / 2, high = (t.MoraleBaseline + Player.MaxMeter) / 2;
            var team = MoraleTeam(low, high);
            Training.Apply(team, Plan(("m0", Attr.Passe)), t.TrainingSlots, data, prog, new XorShiftRandom(1));
            CollectionAssert.AreEqual(new[] { low, high }, team.Squad.Select(p => p.Morale));
        }

        [Test] public void MoralVoltaParaABase_SemPassarDela()
        {
            var t = data.Tuning;
            int b = t.MoraleBaseline, r = t.MoraleWeeklyRecovery;
            Assert.Greater(r, 0, "o teste precisa da recuperação ligada");
            Assert.That(b, Is.InRange(Player.MinMeter + 2 * r, Player.MaxMeter - 2 * r), "base longe dos limites para o teste valer");
            // Ex.: base 70 e recuperação 8: 54 -> 62, 75 -> 70 (não 67), 86 -> 78.
            int low = b - 2 * r, near = b + r / 2 + 1, high = b + 2 * r;
            var team = MoraleTeam(low, near, high);
            WeeklyMorale.Recover(team, t);
            Assert.AreEqual(low + r, team.Squad[0].Morale);   // abaixo da base: sobe r
            Assert.AreEqual(b, team.Squad[1].Morale);         // perto da base: para nela, sem passar
            Assert.AreEqual(high - r, team.Squad[2].Morale);  // acima da base: desce r
        }

        [Test] public void MoralSemanalZero_NaoMudaNada()
        {
            var local = TestData.Load();
            local.Tuning.MoraleWeeklyRecovery = 0;
            int b = local.Tuning.MoraleBaseline;
            var team = MoraleTeam(b / 2, b, (b + Player.MaxMeter) / 2);
            var before = team.Squad.Select(p => p.Morale).ToList();
            WeeklyMorale.Recover(team, local.Tuning);
            CollectionAssert.AreEqual(before, team.Squad.Select(p => p.Morale));
        }
    }
}
