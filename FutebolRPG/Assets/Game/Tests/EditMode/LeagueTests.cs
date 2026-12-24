using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class LeagueTests
    {
        // O time escolhido é o do usuário, e cada time tem a força de names.json.
        [Test] public void TimeEscolhido_EDoUsuario_ECadaTimeTemASuaForca()
        {
            var data = TestData.Load();
            foreach (string nome in data.Names.TeamNames)
            {
                var g = GameSession.NewSeason(data, 5, nome);
                Assert.AreEqual(nome, g.UserTeam.Name);
                Assert.AreEqual(1, g.State.Teams.Count(t => t.IsUserControlled));
                CollectionAssert.AreEquivalent(data.Names.TeamNames, g.State.Teams.Select(t => t.Name));
                foreach (var t in g.State.Teams)
                    Assert.AreEqual(data.Names.TeamTiers[System.Array.IndexOf(data.Names.TeamNames, t.Name)], t.StrengthTier, t.Name);
            }
            Assert.Throws<System.ArgumentException>(() => GameSession.NewSeason(data, 5, "Time que não existe"));
        }

        [Test] public void Gera8TimesCompletos()
        {
            var data = TestData.Load();
            var tun = data.Tuning;
            var teams = LeagueGenerator.Generate(data, new XorShiftRandom(1));
            Assert.AreEqual(8, teams.Count);
            Assert.IsTrue(teams.All(t => t.Squad.Count == tun.SquadSize && t.Squad.Count(p => p.Position == Position.GOL) == 3));
            Assert.IsTrue(teams.All(t => t.Squad.Count(p => p.Position == Position.ZAG) == 4
                && t.Squad.Count(p => p.Position == Position.LAT) == 4
                && t.Squad.Count(p => p.Position == Position.VOL) == 4
                && t.Squad.Count(p => p.Position == Position.MEI) == 4
                && t.Squad.Count(p => p.Position == Position.ATA) == 4));
            Assert.AreEqual(1, teams.Count(t => t.IsUserControlled));
            Assert.IsTrue(teams[0].IsUserControlled);
            Assert.AreEqual(2, teams[0].StrengthTier);
            Assert.AreEqual(tun.YouthCount, teams[0].Squad.Count(p => p.IsYouth && p.Age == tun.YouthAge
                && p.PotentialLevel == tun.YouthPotentialLevel && p.Level == tun.YouthStartLevel));
            Assert.AreEqual(0, teams.Skip(1).SelectMany(t => t.Squad).Count(p => p.IsYouth));
            Assert.AreEqual(teams.SelectMany(t => t.Squad).Count(), teams.SelectMany(t => t.Squad).Select(p => p.Id).Distinct().Count());
            Assert.AreEqual("t0", teams[0].Id);
            Assert.AreEqual("t0p0", teams[0].Squad[0].Id);
        }

        [Test] public void TiersEPotencialEAtributosNosLimites()
        {
            var data = TestData.Load();
            var teams = LeagueGenerator.Generate(data, new XorShiftRandom(3));
            for (int tier = 1; tier <= 4; tier++) Assert.AreEqual(2, teams.Count(t => t.StrengthTier == tier));
            foreach (var p in teams.Skip(1).SelectMany(t => t.Squad))
                Assert.That(p.PotentialLevel, Is.InRange(data.Tuning.VeteranPotentialMin, data.Tuning.VeteranPotentialMax));
            foreach (var p in teams.SelectMany(t => t.Squad))
                foreach (var v in p.Attributes.Values) Assert.That(v, Is.InRange(Player.MinAttr, Player.MaxAttr));
            double Avg(int tier) => teams.Where(t => t.StrengthTier == tier).SelectMany(t => t.Squad)
                .SelectMany(p => p.Attributes.Values).Average();
            Assert.Less(Avg(1), Avg(2)); Assert.Less(Avg(2), Avg(3)); Assert.Less(Avg(3), Avg(4));
        }

        [Test] public void VeteranosTemFolgaDeNivel()
        {
            var teams = LeagueGenerator.Generate(TestData.Load(), new XorShiftRandom(11));
            foreach (var p in teams.SelectMany(t => t.Squad))
            {
                Assert.LessOrEqual(p.Level, p.PotentialLevel);
                Assert.GreaterOrEqual(p.Level, 1);
                if (!p.IsYouth && p.PotentialLevel > 1) Assert.Less(p.Level, p.PotentialLevel);
            }
        }

        [Test] public void NomesCompletosNaoSeRepetem()
        {
            var teams = LeagueGenerator.Generate(TestData.Load(), new XorShiftRandom(9));
            var names = teams.SelectMany(t => t.Squad).Select(p => p.Name).ToList();
            Assert.AreEqual(names.Count, names.Distinct().Count());
            Assert.AreEqual(8, teams.Select(t => t.Name).Distinct().Count());
        }

        [Test] public void MesmaSemente_MesmaLiga()
        {
            var data = TestData.Load();
            var a = LeagueGenerator.Generate(data, new XorShiftRandom(5));
            var b = LeagueGenerator.Generate(data, new XorShiftRandom(5));
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Name, b[i].Name);
                Assert.AreEqual(a[i].StrengthTier, b[i].StrengthTier);
                for (int j = 0; j < a[i].Squad.Count; j++)
                {
                    var pa = a[i].Squad[j]; var pb = b[i].Squad[j];
                    Assert.AreEqual(pa.Id, pb.Id); Assert.AreEqual(pa.Name, pb.Name);
                    Assert.AreEqual(pa.Age, pb.Age); Assert.AreEqual(pa.Position, pb.Position);
                    Assert.AreEqual(pa.PotentialLevel, pb.PotentialLevel);
                    CollectionAssert.AreEquivalent(pa.Attributes, pb.Attributes);
                }
            }
        }

        [Test] public void Calendario_14Rodadas_CadaParUmaVezEmCadaMando()
        {
            var ids = Enumerable.Range(0, 8).Select(i => "t" + i).ToList();
            var rounds = Schedule.DoubleRoundRobin(ids);
            Assert.AreEqual(14, rounds.Count);
            Assert.IsTrue(rounds.All(r => r.Count == 4 && r.SelectMany(f => new[] { f.HomeId, f.AwayId }).Distinct().Count() == 8));
            var pairs = rounds.SelectMany(r => r).Select(f => f.HomeId + ">" + f.AwayId).ToList();
            Assert.AreEqual(56, pairs.Distinct().Count());
        }

        [Test] public void Tabela_PontosEDesempate()
        {
            var t = new LeagueTable(new[] { "a", "b", "c" });
            t.Record("a", "b", 2, 0); t.Record("c", "b", 1, 0); t.Record("a", "c", 1, 1);
            var s = t.Standings();
            Assert.AreEqual("a", s[0].TeamId); Assert.AreEqual(4, s[0].Points);
            Assert.AreEqual("c", s[1].TeamId); Assert.AreEqual(0, s[2].Points);
            Assert.AreEqual(-3, s[2].GoalDiff);
        }

        [Test] public void Tabela_DesempatePorSaldoGolsProEId()
        {
            var t = new LeagueTable(new[] { "a", "b", "c", "d" });
            t.Record("a", "d", 1, 0); // a: 3 pts, saldo +1, 1 gol
            t.Record("b", "d", 3, 2); // b: 3 pts, saldo +1, 3 gols
            t.Record("c", "d", 1, 0); // c: 3 pts, saldo +1, 1 gol
            var s = t.Standings();
            Assert.AreEqual("b", s[0].TeamId);  // mais gols pró
            Assert.AreEqual("a", s[1].TeamId);  // empate total: id
            Assert.AreEqual("c", s[2].TeamId);
        }
    }
}
