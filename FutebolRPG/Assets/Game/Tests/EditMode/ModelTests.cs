using NUnit.Framework;

namespace Game.Core.Tests
{
    public class ModelTests
    {
        [Test] public void AddAttr_LimitaEntre1e20() {
            var p = TestFactory.Player(); p.Attributes[Attr.Passe] = 19;
            p.AddAttr(Attr.Passe, 5);  Assert.AreEqual(20, p.GetAttr(Attr.Passe));
            p.AddAttr(Attr.Passe, -50); Assert.AreEqual(1, p.GetAttr(Attr.Passe));
        }
        [Test] public void AddMorale_E_AddFatigue_LimitamEntre0e100() {
            var p = TestFactory.Player(); p.AddMorale(500); p.AddFatigue(-5);
            Assert.AreEqual(100, p.Morale); Assert.AreEqual(0, p.Fatigue);
        }
    }
}
