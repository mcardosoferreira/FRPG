using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class RandomTests
    {
        [Test] public void MesmaSemente_MesmaSequencia() {
            var a = new XorShiftRandom(42); var b = new XorShiftRandom(42);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.Next(0, 1000), b.Next(0, 1000));
        }
        [Test] public void EstadoRestaurado_ContinuaIgual() {
            var a = new XorShiftRandom(7); a.Next(0, 10);
            var s = a.GetState(); var esperado = a.Next(0, 1000);
            var b = new XorShiftRandom(1); b.SetState(s);
            Assert.AreEqual(esperado, b.Next(0, 1000));
        }
        [Test] public void Next_RespeitaLimites() {
            var r = new XorShiftRandom(3);
            for (int i = 0; i < 10000; i++) { var v = r.Next(5, 8); Assert.That(v, Is.InRange(5, 7)); }
            for (int i = 0; i < 10000; i++) Assert.That(r.NextDouble(), Is.GreaterThanOrEqualTo(0).And.LessThan(1));
        }
        [Test] public void SementeZero_NaoTravaEmZero() {
            var r = new XorShiftRandom(0);
            Assert.That(Enumerable.Range(0, 50).Select(_ => r.Next(0, 1000)).Distinct().Count(), Is.GreaterThan(10));
        }
    }
}
