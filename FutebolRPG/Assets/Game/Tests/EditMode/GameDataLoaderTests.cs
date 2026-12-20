using System.IO;
using System.Linq;
using NUnit.Framework;
using Newtonsoft.Json.Linq;

namespace Game.Core.Tests
{
    public class GameDataLoaderTests
    {
        [Test] public void CarregaTudo() {
            var d = TestData.Load();
            Assert.AreEqual(3, d.Formations.Count);
            Assert.IsTrue(d.Formations.Values.All(f => f.Slots.Length == 11 && f.Slots.Count(s => s == Position.GOL) == 1));
            // Valores de ajuste: o teste só confere que vieram do arquivo e fazem sentido (o número é do JSON).
            Assert.That(d.Targets.MaxTraitPickRateWhenOffered, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f));
            Assert.That(d.Tuning.LancesPerMatch, Is.GreaterThan(0));
            Assert.AreEqual(8, d.Names.TeamNames.Length);
        }
        [Test] public void MetaNumericaAusente_ErroComArquivoEChave() {
            foreach (var key in new[] { "SimulationSeasons", "MaxTraitImpactVsMedian" }) {
                var dir = TestData.CopyDataToTemp();
                try {
                    var path = Path.Combine(dir, "balance-targets.json");
                    var json = JObject.Parse(File.ReadAllText(path));
                    Assert.IsTrue(json.Remove(key), "a chave precisa existir antes de remover: " + key);
                    File.WriteAllText(path, json.ToString());
                    var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir), key);
                    StringAssert.Contains("balance-targets.json", ex.Message);
                    StringAssert.Contains(key, ex.Message);
                } finally { TestData.DeleteTemp(dir); }
            }
        }
        [Test] public void TuningComMinMaiorQueMax_ErroComArquivoEChaves() {
            var dir = TestData.CopyDataToTemp();
            try {
                var path = Path.Combine(dir, "tuning.json");
                var json = JObject.Parse(File.ReadAllText(path));
                json["EventsPerWeekMin"] = json["EventsPerWeekMax"].Value<int>() + 1;
                File.WriteAllText(path, json.ToString());
                var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
                StringAssert.Contains("tuning.json", ex.Message);
                StringAssert.Contains("EventsPerWeekMin", ex.Message);
                StringAssert.Contains("EventsPerWeekMax", ex.Message);
            } finally { TestData.DeleteTemp(dir); }
        }
        [Test] public void ArquivoFaltando_ErroComNomeDoArquivo() {
            var dir = TestData.CopyDataToTemp();
            try {
                File.Delete(Path.Combine(dir, "tuning.json"));
                var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
                StringAssert.Contains("tuning.json", ex.Message);
            } finally { TestData.DeleteTemp(dir); }
        }
        [Test] public void ChaveDeTuningRemovida_ErroComArquivoEChave() {
            var dir = TestData.CopyDataToTemp();
            try {
                var path = Path.Combine(dir, "tuning.json");
                var json = JObject.Parse(File.ReadAllText(path));
                Assert.IsTrue(json.Remove("LancesPerMatch"), "a chave precisa existir antes de remover");
                File.WriteAllText(path, json.ToString());
                var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
                StringAssert.Contains("tuning.json", ex.Message);
                StringAssert.Contains("LancesPerMatch", ex.Message);
            } finally { TestData.DeleteTemp(dir); }
        }
        [Test] public void ChaveDeTuningDesconhecida_ErroComNomeDoArquivo() {
            var dir = TestData.CopyDataToTemp();
            try {
                var path = Path.Combine(dir, "tuning.json");
                var json = JObject.Parse(File.ReadAllText(path));
                json["ChaveInventada"] = 1;
                File.WriteAllText(path, json.ToString());
                var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
                StringAssert.Contains("tuning.json", ex.Message);
            } finally { TestData.DeleteTemp(dir); }
        }
        [Test] public void FormacaoInvalida_ErroComNomeDoArquivo() {
            var dir = TestData.CopyDataToTemp();
            try {
                File.WriteAllText(Path.Combine(dir, "formations.json"), "[{\"Id\":\"x\",\"Name\":\"x\",\"Slots\":[\"GOL\",\"ATA\"]}]");
                var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
                StringAssert.Contains("formations.json", ex.Message);
            } finally { TestData.DeleteTemp(dir); }
        }
        [Test] public void MetasSemFaixa_ErroComNomeDoArquivo() {
            var dir = TestData.CopyDataToTemp();
            try {
                File.WriteAllText(Path.Combine(dir, "balance-targets.json"), "{\"MaxTraitPickRateWhenOffered\":0.25}");
                var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
                StringAssert.Contains("balance-targets.json", ex.Message);
            } finally { TestData.DeleteTemp(dir); }
        }
    }
}
