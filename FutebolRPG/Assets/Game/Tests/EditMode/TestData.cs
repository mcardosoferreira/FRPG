using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace Game.Core.Tests
{
    // Ajudantes compartilhados pelos testes.
    public static class TestData
    {
        // A partir da pasta deste arquivo, para os testes rodarem no Unity e fora dele.
        public static string DataDir => Path.GetFullPath(Path.Combine(ThisFolder(), "..", "..", "..", "StreamingAssets", "Data"));

        static string ThisFolder([CallerFilePath] string file = "") => Path.GetDirectoryName(file);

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

        // Partida entre os times 0 e 1 de uma liga gerada com a semente, técnicos padrão,
        // escalação automática no 4-4-2. tuningOverride muda o tuning antes de tudo;
        // setupOverride mexe nos times e técnicos antes de a simulação começar.
        public static (MatchSimulation sim, GameData data) Match(int seed, Action<Tuning> tuningOverride = null,
                                                                 Action<MatchSetup> setupOverride = null)
        {
            var data = TestData.Load();
            tuningOverride?.Invoke(data.Tuning);
            var teams = LeagueGenerator.Generate(data, new XorShiftRandom((ulong)seed));
            var formation = data.Formations["4-4-2"];
            var setup = new MatchSetup { Home = teams[0], Away = teams[1], HomeCoach = new Coach(), AwayCoach = new Coach() };
            setupOverride?.Invoke(setup);
            AutoLineup.Apply(setup.Home, formation, data.Tuning);
            AutoLineup.Apply(setup.Away, formation, data.Tuning);
            return (new MatchSimulation(setup, data, new XorShiftRandom((ulong)seed)), data);
        }

        // Uma semana inteira no automático: eventos (escolha 0), traços (primeira opção válida),
        // treino e escalação automáticos, partida com SmartController nos dois lados e pós-jogo.
        public static PostMatchReport PlayWeekAuto(GameSession g, bool keepTraitOffersPending = false)
            => SeasonAutoPilot.PlayWeek(g, keepTraitOffersPending);
    }
}
