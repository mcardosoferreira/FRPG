using System;
using System.IO;
using Game.Core;

namespace Game.Unity
{
    // Resultado de tentar abrir o save: ou a sessão, ou a mensagem de erro em pt-BR (nunca os dois).
    public class LoadResult
    {
        public GameSession Session;
        public string Error;
    }

    // Guarda a temporada num único arquivo (temporada.json) dentro de uma pasta.
    // No jogo a pasta é Application.persistentDataPath; nos testes, uma pasta temporária.
    public class SaveStore
    {
        public const string FileName = "temporada.json";
        const string TempSuffix = ".tmp";
        const string BackupSuffix = ".bak";
        const string BrokenSuffix = ".corrompido";

        readonly string directory;

        public SaveStore(string directory)
        {
            this.directory = directory;
        }

        public string FilePath => Path.Combine(directory, FileName);

        public bool HasSave => File.Exists(FilePath);

        // Escrita atômica: se o jogo fechar no meio, sobra o arquivo antigo inteiro, nunca um pedaço.
        // 1) grava tudo em temporada.json.tmp;
        // 2) o temporada.json atual vira temporada.json.bak;
        // 3) o .tmp assume o nome temporada.json.
        public void Write(string json)
        {
            Directory.CreateDirectory(directory);
            string tmp = FilePath + TempSuffix;
            File.WriteAllText(tmp, json);
            if (File.Exists(FilePath))
                File.Replace(tmp, FilePath, FilePath + BackupSuffix);
            else
                File.Move(tmp, FilePath);
        }

        // Nunca lança exceção: qualquer problema vira uma mensagem em pt-BR para a tela inicial.
        public LoadResult TryLoad(GameData data)
        {
            if (!HasSave) return Fail("Nenhum save encontrado.");

            string json;
            try
            {
                json = File.ReadAllText(FilePath);
            }
            catch (Exception)
            {
                return Fail("Não foi possível ler o arquivo de save.");
            }

            if (string.IsNullOrWhiteSpace(json)) return Fail("O arquivo de save está vazio.");

            try
            {
                return new LoadResult { Session = GameSession.Load(data, json) };
            }
            catch (InvalidOperationException e)
            {
                // O Core já explica o problema em pt-BR (versão desconhecida, save inválido...).
                return Fail(e.Message);
            }
            catch (Exception)
            {
                // JSON quebrado (JsonException do Newtonsoft) ou qualquer outra surpresa: a mensagem
                // original é em inglês e técnica, então a tela mostra uma explicação simples.
                return Fail("O arquivo de save está corrompido e não pôde ser lido.");
            }
        }

        // Guarda o save ruim como temporada.json.corrompido (não apaga), para liberar uma nova temporada.
        // Se já houver um .corrompido de antes, ele é substituído pelo mais recente.
        public void SetAsideBroken()
        {
            if (!HasSave) return;
            string broken = FilePath + BrokenSuffix;
            if (File.Exists(broken))
                File.Replace(FilePath, broken, null);
            else
                File.Move(FilePath, broken);
        }

        static LoadResult Fail(string message) => new LoadResult { Error = message };
    }
}
