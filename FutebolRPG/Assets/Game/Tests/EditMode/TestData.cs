using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Core.Tests
{
    // Ajudantes compartilhados pelos testes.
    public static class TestData
    {
        public static string DataDir => Path.Combine(Application.streamingAssetsPath, "Data");

        public static GameData Load() => GameDataLoader.LoadFromDirectory(DataDir);

        // Copia a pasta Data para uma pasta temporária. Quem chamar deve apagar com DeleteTemp.
        public static string CopyDataToTemp()
        {
            var dir = Path.Combine(Path.GetTempPath(), "futebolrpg-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(DataDir, "*.json"))
                File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            return dir;
        }

        public static void DeleteTemp(string dir)
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    public static class TestFactory
    {
        // Meio-campista com todos os atributos em 10.
        public static Player Player(string id = "p1")
        {
            var p = new Player { Id = id, Name = "Jogador " + id, Age = 25, Position = Position.MEI };
            foreach (Attr a in Enum.GetValues(typeof(Attr))) p.Attributes[a] = 10;
            return p;
        }
    }
}
