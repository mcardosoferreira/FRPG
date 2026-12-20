using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class ProgressionTests
    {
        GameData data;
        ProgressionService prog;

        [SetUp] public void SetUp() { data = TestData.Load(); prog = new ProgressionService(data); }

        static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        // Ids dos traços que a posição aceita, em ordem alfabética.
        List<string> TraitsFor(Position pos)
            => data.Traits.Values.Where(t => t.Positions.Contains(pos)).Select(t => t.Id)
                   .OrderBy(i => i, StringComparer.Ordinal).ToList();

        [Test] public void CurvaDeXp()
        {
            var t = data.Tuning;
            Assert.AreEqual(0, prog.XpForLevel(1));
            Assert.AreEqual(Round(t.XpBase), prog.XpForLevel(2));
            Assert.AreEqual(Round(t.XpBase * Math.Pow(2, t.XpExponent)), prog.XpForLevel(3));
            Assert.Greater(prog.XpForLevel(4), prog.XpForLevel(3));
        }

        [Test] public void SubirNivel_DaPontosNoFoco_EOfereceTraco()
        {
            var pl = TestFactory.Player(); pl.TrainingFocus = Attr.Drible; pl.PotentialLevel = 10;
            int before = pl.GetAttr(Attr.Drible);
            var ups = prog.AwardXp(pl, prog.XpForLevel(2), new XorShiftRandom(1));
            Assert.AreEqual(1, ups.Count);
            Assert.AreEqual(2, pl.Level);
            Assert.AreEqual(before + data.Tuning.AttributePointsPerLevel, pl.GetAttr(Attr.Drible));
            Assert.AreEqual(Attr.Drible, ups[0].AttributeRaised);
            Assert.AreEqual(data.Tuning.AttributePointsPerLevel, ups[0].PointsGained);
            Assert.AreEqual(2, ups[0].NewLevel);
            Assert.AreEqual(pl.Id, ups[0].PlayerId);
            Assert.AreEqual(1, pl.PendingTraitOffers.Count);
            Assert.AreEqual(3, pl.PendingTraitOffers[0].Count);
            CollectionAssert.AreEqual(pl.PendingTraitOffers[0], ups[0].TraitOffer);
        }

        [Test] public void SemFoco_SobeAtributoPrincipalDaPosicao()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 10; // MEI
            var key = LeagueGenerator.KeyAttrs(pl.Position)[0];
            var ups = prog.AwardXp(pl, prog.XpForLevel(2), new XorShiftRandom(1));
            Assert.AreEqual(key, ups[0].AttributeRaised);
            Assert.AreEqual(10 + data.Tuning.AttributePointsPerLevel, pl.GetAttr(key));
        }

        [Test] public void VariosNiveisDeUmaVez()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 10;
            var ups = prog.AwardXp(pl, prog.XpForLevel(3), new XorShiftRandom(1));
            Assert.AreEqual(2, ups.Count);
            Assert.AreEqual(3, pl.Level);
            Assert.AreEqual(2, pl.PendingTraitOffers.Count);
            Assert.AreEqual(new[] { 2, 3 }, ups.Select(u => u.NewLevel).ToArray());
        }

        [Test] public void NoPotencial_NaoSobe_XpAcumula()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 2; pl.Level = 2; pl.Xp = prog.XpForLevel(2);
            var ups = prog.AwardXp(pl, 1000, new XorShiftRandom(1));
            Assert.AreEqual(0, ups.Count);
            Assert.AreEqual(2, pl.Level);
            Assert.AreEqual(prog.XpForLevel(2) + 1000, pl.Xp);
            Assert.AreEqual(0, pl.PendingTraitOffers.Count);
        }

        [Test] public void ParaNoPotencial_MesmoComXpDeSobra()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 3;
            var ups = prog.AwardXp(pl, prog.XpForLevel(10), new XorShiftRandom(1));
            Assert.AreEqual(2, ups.Count);
            Assert.AreEqual(3, pl.Level);
        }

        [Test] public void Atributo20_NaoPassaDe20()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 10; pl.TrainingFocus = Attr.Passe;
            pl.Attributes[Attr.Passe] = Player.MaxAttr;
            var ups = prog.AwardXp(pl, prog.XpForLevel(2), new XorShiftRandom(1));
            Assert.AreEqual(Player.MaxAttr, pl.GetAttr(Attr.Passe));
            Assert.AreEqual(2, pl.Level);
            Assert.AreEqual(0, ups[0].PointsGained);
        }

        [Test] public void Atributo19_GanhaSoOQueCabe()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 10; pl.TrainingFocus = Attr.Passe;
            pl.Attributes[Attr.Passe] = Player.MaxAttr - 1;
            var ups = prog.AwardXp(pl, prog.XpForLevel(2), new XorShiftRandom(1));
            Assert.AreEqual(Player.MaxAttr, pl.GetAttr(Attr.Passe));
            Assert.AreEqual(1, ups[0].PointsGained);
        }

        [Test] public void PoucosTracosElegiveis_OfertaMenor_SemRepetir()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 10;
            var all = TraitsFor(pl.Position);
            var left = all.Skip(all.Count - 2).ToList();
            pl.TraitIds.AddRange(all.Take(all.Count - 2));
            var ups = prog.AwardXp(pl, prog.XpForLevel(2), new XorShiftRandom(1));
            Assert.AreEqual(1, ups.Count);
            Assert.AreEqual(1, pl.PendingTraitOffers.Count);
            CollectionAssert.AreEquivalent(left, pl.PendingTraitOffers[0]);
        }

        [Test] public void ZeroTracosElegiveis_SemOferta_NivelSobe()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 10;
            pl.TraitIds.AddRange(TraitsFor(pl.Position));
            var ups = prog.AwardXp(pl, prog.XpForLevel(2), new XorShiftRandom(1));
            Assert.AreEqual(2, pl.Level);
            Assert.AreEqual(1, ups.Count);
            Assert.AreEqual(0, ups[0].TraitOffer.Count);
            Assert.AreEqual(0, pl.PendingTraitOffers.Count);
        }

        [Test] public void Oferta_RespeitaPosicaoPosseEExclusao()
        {
            // Goleiro com um traço que exclui outro: nunca vê o excluído, nem o que já tem, nem de outra posição.
            var pl = TestFactory.Player(); pl.Position = Position.GOL;
            var withExcl = data.Traits.Values.First(t => t.Positions.Contains(Position.GOL) && t.ExcludesTraitIds.Length > 0);
            pl.TraitIds.Add(withExcl.Id);
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var offer = TraitOffers.Create(pl, data, new XorShiftRandom(seed), 10);
                Assert.AreEqual(offer.Count, offer.Distinct().Count());
                foreach (var id in offer)
                {
                    var def = data.Traits[id];
                    Assert.IsTrue(def.Positions.Contains(Position.GOL), id);
                    Assert.IsFalse(pl.TraitIds.Contains(id), id);
                    Assert.IsFalse(withExcl.ExcludesTraitIds.Contains(id), id);
                }
            }
        }

        [Test] public void Oferta_RespeitaExclusaoNosDoisSentidos()
        {
            // Quem já tem um traço não recebe outro que aquele exclui; e idem se o EXCLUÍDO é quem lista o possuído.
            var pl = TestFactory.Player(); pl.Position = Position.ZAG;
            var owned = data.Traits.Values.First(t => t.Positions.Contains(Position.ZAG) && t.ExcludesTraitIds.Length > 0);
            pl.TraitIds.Add(owned.Id);
            var offer = TraitOffers.Create(pl, data, new XorShiftRandom(3), 20);
            foreach (var id in offer)
            {
                Assert.IsFalse(owned.ExcludesTraitIds.Contains(id), id);
                Assert.IsFalse(data.Traits[id].ExcludesTraitIds.Contains(owned.Id), id);
            }
        }

        // O tamanho da oferta vem do tuning (TraitOfferSize), não do código.
        [Test] public void Oferta_TamanhoVemDoTuning()
        {
            var pl = TestFactory.Player();
            int eligible = TraitsFor(pl.Position).Count;
            int size = data.Tuning.TraitOfferSize;
            Assert.That(size, Is.InRange(1, eligible - 1), "o teste precisa de mais elegíveis que o tamanho da oferta");
            Assert.AreEqual(size, TraitOffers.Create(pl, data, new XorShiftRandom(9)).Count);

            data.Tuning.TraitOfferSize = size + 1;
            Assert.AreEqual(size + 1, TraitOffers.Create(pl, data, new XorShiftRandom(9)).Count);
        }

        [Test] public void Oferta_MesmaSemente_MesmoResultado()
        {
            var a = TraitOffers.Create(TestFactory.Player(), data, new XorShiftRandom(9));
            var b = TraitOffers.Create(TestFactory.Player(), data, new XorShiftRandom(9));
            CollectionAssert.AreEqual(a, b);
        }

        [Test] public void Choose_TracoForaDaOferta_Lanca()
        {
            var pl = TestFactory.Player();
            pl.PendingTraitOffers.Add(new List<string> { "maestro", "garcom" });
            Assert.Throws<ArgumentException>(() => TraitOffers.Choose(pl, 0, "lider"));
            Assert.Throws<ArgumentException>(() => TraitOffers.Choose(pl, 5, "maestro"));
            Assert.AreEqual(1, pl.PendingTraitOffers.Count);
            Assert.AreEqual(0, pl.TraitIds.Count);
        }

        [Test] public void Choose_AdicionaTraco_ERemoveOferta()
        {
            var pl = TestFactory.Player();
            pl.PendingTraitOffers.Add(new List<string> { "maestro", "garcom" });
            pl.PendingTraitOffers.Add(new List<string> { "lider" });
            TraitOffers.Choose(pl, 0, "garcom");
            CollectionAssert.AreEqual(new[] { "garcom" }, pl.TraitIds);
            Assert.AreEqual(1, pl.PendingTraitOffers.Count);
            CollectionAssert.AreEqual(new[] { "lider" }, pl.PendingTraitOffers[0]);
        }

        [Test] public void AprendizRapido_MultiplicaXp()
        {
            var fast = data.Traits.Values.First(t => t.Effect == TraitEffectType.FastLearner);
            var pl = TestFactory.Player(); pl.PotentialLevel = 10; pl.TraitIds.Add(fast.Id);
            var normal = TestFactory.Player("p2"); normal.PotentialLevel = 10;
            prog.AwardXp(pl, 40, new XorShiftRandom(1));
            prog.AwardXp(normal, 40, new XorShiftRandom(1));
            Assert.AreEqual(40, normal.Xp);
            Assert.AreEqual(Round(40 * (1 + fast.Value)), pl.Xp);
            Assert.Greater(pl.Xp, normal.Xp);
        }

        [Test] public void MatchXp_SomaMinutosEEventos_JovemMultiplica()
        {
            var t = data.Tuning;
            var s = new PlayerMatchStats { Minutes = 90, Goals = 2, Tackles = 3, Saves = 1 };
            double raw = 90 * t.XpPerMinute + 2 * t.XpGoal + 3 * t.XpTackle + 1 * t.XpSave;
            Assert.AreEqual(Round(raw), prog.MatchXp(s, false));
            Assert.AreEqual(Round(raw * t.YouthXpMultiplier), prog.MatchXp(s, true));
            Assert.AreEqual(0, prog.MatchXp(new PlayerMatchStats(), false));
        }

        [Test] public void XpNegativoOuZero_NaoFazNada()
        {
            var pl = TestFactory.Player(); pl.PotentialLevel = 10;
            Assert.AreEqual(0, prog.AwardXp(pl, 0, new XorShiftRandom(1)).Count);
            Assert.AreEqual(0, pl.Xp);
        }
    }
}
