using System;
using Game.Core;
using Game.Presentation;
using NUnit.Framework;

namespace Game.App.Tests
{
    public class TextsTests
    {
        [Test] public void Texts_CobreTodosOsValoresDosEnums()
        {
            foreach (Position p in Enum.GetValues(typeof(Position)))
            {
                Assert.IsNotEmpty(Texts.Position(p));
                Assert.IsNotEmpty(Texts.PositionShort(p));
            }
            foreach (Attr a in Enum.GetValues(typeof(Attr))) Assert.IsNotEmpty(Texts.Attr(a));
            foreach (OrderResult r in Enum.GetValues(typeof(OrderResult))) Assert.IsNotNull(Texts.Order(r));
            foreach (UnlockResult r in Enum.GetValues(typeof(UnlockResult))) Assert.IsNotNull(Texts.Unlock(r));
        }

        [Test] public void Texts_ValoresExatos()
        {
            Assert.AreEqual("Goleiro", Texts.Position(Position.GOL));
            Assert.AreEqual("Atacante", Texts.Position(Position.ATA));
            Assert.AreEqual("GOL", Texts.PositionShort(Position.GOL));
            Assert.AreEqual("ATA", Texts.PositionShort(Position.ATA));
            Assert.AreEqual("Finalização", Texts.Attr(Attr.Finalizacao));
            Assert.AreEqual("Físico", Texts.Attr(Attr.Fisico));
            Assert.AreEqual("Posicionamento", Texts.Attr(Attr.Posicionamento));
            Assert.AreEqual("", Texts.Order(OrderResult.Ok));
            Assert.AreEqual("Pontos de ação insuficientes.", Texts.Order(OrderResult.NotEnoughPoints));
            Assert.AreEqual("Só dá para dar ordens nas pausas.", Texts.Order(OrderResult.NoDecisionOpen));
            Assert.AreEqual("Agora é a vez do adversário decidir.", Texts.Order(OrderResult.SideNotDeciding));
            Assert.AreEqual("Essa ordem não vale agora.", Texts.Order(OrderResult.InvalidArgs));
            Assert.AreEqual("Você já tem essa habilidade.", Texts.Unlock(UnlockResult.AlreadyUnlocked));
            Assert.AreEqual("Desbloqueie antes a habilidade anterior do ramo.", Texts.Unlock(UnlockResult.MissingRequirement));
            Assert.AreEqual("Pontos de habilidade insuficientes.", Texts.Unlock(UnlockResult.NotEnoughPoints));
            Assert.AreEqual("Habilidade desconhecida.", Texts.Unlock(UnlockResult.UnknownSkill));
            Assert.AreEqual("", Texts.Unlock(UnlockResult.Ok));
        }
    }
}
