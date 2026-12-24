using System;
using System.IO;
using Game.Core;
using Game.Unity;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Game.App.Tests
{
    // Save em arquivo: cada teste usa uma pasta temporária nova, apagada no TearDown.
    public class SaveStoreTests
    {
        string dir;

        [SetUp] public void CriarPasta()
        {
            dir = Path.Combine(Path.GetTempPath(), "futebolrpg-save-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }

        [TearDown] public void ApagarPasta()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        string SavePath => Path.Combine(dir, SaveStore.FileName(0));

        [Test] public void Gravar_E_Carregar_DevolveAMesmaTemporada()
        {
            var data = GameDataProvider.Load();
            var g = GameSession.NewSeason(data, 7);
            var store = new SaveStore(dir);
            store.Write(g.Save());

            var r = store.TryLoad(data);

            Assert.IsNull(r.Error);
            Assert.AreEqual(g.Save(), r.Session.Save());
        }

        [Test] public void Gravar_DuasVezes_GuardaAAnteriorComoBak()
        {
            var store = new SaveStore(dir);
            store.Write("{ \"primeira\": 1 }");
            store.Write("{ \"segunda\": 2 }");

            Assert.AreEqual("{ \"segunda\": 2 }", File.ReadAllText(SavePath));
            Assert.AreEqual("{ \"primeira\": 1 }", File.ReadAllText(SavePath + ".bak"), "o .bak guarda a versão anterior");
            Assert.IsFalse(File.Exists(SavePath + ".tmp"), "não pode sobrar .tmp");
        }

        [Test] public void Gravar_EmPastaQueNaoExiste_CriaAPasta()
        {
            var sub = Path.Combine(dir, "nova");
            new SaveStore(sub).Write("{}");
            Assert.IsTrue(File.Exists(Path.Combine(sub, SaveStore.FileName(0))));
        }

        [Test] public void ArquivoCorrompido_DevolveErroEmPortugues_SemExcecao()
        {
            File.WriteAllText(SavePath, "{ isso não é json");

            var r = new SaveStore(dir).TryLoad(GameDataProvider.Load());

            Assert.IsNull(r.Session);
            StringAssert.Contains("save", r.Error.ToLowerInvariant());
            StringAssert.DoesNotContain("   at ", r.Error, "nada de stack trace");
        }

        [Test] public void ArquivoVazio_E_VersaoNova_DevolvemErro()
        {
            var data = GameDataProvider.Load();
            var store = new SaveStore(dir);

            File.WriteAllText(SavePath, "");
            var vazio = store.TryLoad(data);
            Assert.IsNull(vazio.Session);
            StringAssert.Contains("save", vazio.Error.ToLowerInvariant());

            var o = JObject.Parse(GameSession.NewSeason(data, 7).Save());
            o["SaveVersion"] = 99;
            File.WriteAllText(SavePath, o.ToString());
            var nova = store.TryLoad(data);
            Assert.IsNull(nova.Session);
            StringAssert.Contains("99", nova.Error, "a mensagem do Core cita a versão");
        }

        [Test] public void SemArquivo_HasSaveFalso_TryLoadComErro()
        {
            var store = new SaveStore(dir);

            Assert.IsFalse(store.HasSave);
            var r = store.TryLoad(GameDataProvider.Load());
            Assert.IsNull(r.Session);
            Assert.IsFalse(string.IsNullOrEmpty(r.Error));
        }

        [Test] public void SepararCorrompido_RenomeiaSemApagar()
        {
            File.WriteAllText(SavePath, "{ lixo");
            var store = new SaveStore(dir);
            Assert.IsTrue(store.HasSave);

            store.SetAsideBroken();

            Assert.IsFalse(store.HasSave);
            Assert.AreEqual("{ lixo", File.ReadAllText(SavePath + ".corrompido"));
        }

        [Test] public void UiSettings_LeOsValoresDoUiJson()
        {
            var s = UiSettings.Load();
            Assert.AreEqual(0.6f, s.LanceDelaySeconds, 1e-6);
            Assert.AreEqual(0.12f, s.FastLanceDelaySeconds, 1e-6);
            Assert.AreEqual(4f, s.ToastSeconds, 1e-6);
        }

        [Test] public void UiSettings_ChaveFaltando_ErroCitaUiJson()
        {
            var path = Path.Combine(dir, "ui.json");
            File.WriteAllText(path, "{ \"LanceDelaySeconds\": 0.6, \"FastLanceDelaySeconds\": 0.12 }");

            var e = Assert.Throws<GameDataException>(() => UiSettings.LoadFromFile(path));

            StringAssert.Contains("ui.json", e.Message);
            StringAssert.Contains("ToastSeconds", e.Message);
        }
    }
}
