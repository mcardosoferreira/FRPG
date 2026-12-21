using System.IO;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Game.Unity
{
    // Números de ritmo da interface. Ficam em StreamingAssets/Data/ui.json, nunca no código.
    public class UiSettings
    {
        public const string FileName = "ui.json";

        // Pausa entre um lance e o próximo na partida.
        public float LanceDelaySeconds { get; set; }
        // Pausa entre lances quando o jogador pede para pular até a próxima decisão.
        public float FastLanceDelaySeconds { get; set; }
        // Quanto tempo um aviso fica na tela.
        public float ToastSeconds { get; set; }

        public static UiSettings Load() => LoadFromFile(Path.Combine(GameDataProvider.DataDirectory, FileName));

        // Lança GameDataException citando ui.json se o arquivo faltar, não for JSON ou não tiver uma chave.
        public static UiSettings LoadFromFile(string path)
        {
            JObject json;
            try
            {
                json = JObject.Parse(File.ReadAllText(path));
            }
            catch (IOException e)
            {
                throw new GameDataException($"Não foi possível ler {FileName}", e);
            }
            catch (JsonException e)
            {
                throw new GameDataException($"{FileName} não é um JSON válido", e);
            }

            // Toda propriedade precisa estar no arquivo (senão o valor viraria 0 sem aviso).
            foreach (var prop in typeof(UiSettings).GetProperties())
            {
                if (!json.ContainsKey(prop.Name))
                    throw new GameDataException($"Chave ausente em {FileName}: {prop.Name}");
            }

            var settings = json.ToObject<UiSettings>();
            foreach (var prop in typeof(UiSettings).GetProperties())
            {
                if ((float)prop.GetValue(settings) <= 0)
                    throw new GameDataException($"Em {FileName}, {prop.Name} precisa ser maior que zero");
            }
            return settings;
        }
    }
}
