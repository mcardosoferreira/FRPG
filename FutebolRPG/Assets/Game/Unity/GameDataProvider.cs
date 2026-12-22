using System.IO;
using Game.Core;
using UnityEngine;

namespace Game.Unity
{
    // Carrega os dados do jogo (JSON) da pasta StreamingAssets/Data, que vai junto com o .exe.
    public static class GameDataProvider
    {
        public static string DataDirectory => Path.Combine(Application.streamingAssetsPath, "Data");

        // Lança GameDataException (mensagem citando o arquivo) se algum dado estiver errado.
        public static GameData Load() => GameDataLoader.LoadFromDirectory(DataDirectory);
    }
}
