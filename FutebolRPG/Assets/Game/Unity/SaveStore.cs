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

    // Guarda uma carreira num arquivo (o do slot dela) dentro de uma pasta.
    // No jogo a pasta é Application.persistentDataPath; nos testes, uma pasta temporária.
    public class SaveStore
    {
        public static string FileName(int slot) => "carreira-" + (slot + 1) + ".json";
        const string TempSuffix = ".tmp";
        const string BackupSuffix = ".bak";
        const string BrokenSuffix = ".corrompido";

        readonly string directory;
        readonly int slot;

        public SaveStore(string directory, int slot = 0)
        {
            this.slot = slot;
            this.directory = directory;
        }

        public string FilePath => Path.Combine(directory, FileName(slot));

        public bool HasSave => File.Exists(FilePath);

        // Escrita atômica: se o jogo fechar no meio, sobra o arquivo antigo inteiro, nunca um pedaço.
        // 1) grava tudo em carreira-N.json.tmp;
        // 2) o arquivo atual vira carreira-N.json.bak;
        // 3) o .tmp assume o nome do arquivo.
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

        // Guarda o save ruim como carreira-N.json.corrompido (não apaga), para liberar o slot.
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

        // Quando a carreira foi salva ou carregada pela última vez: é a data do próprio arquivo.
        public DateTime LastUsedUtc => File.GetLastWriteTimeUtc(FilePath);

        // Marca como a carreira usada agora. Se o arquivo não deixar, só a ordem do "Continuar" fica como estava.
        public void MarkUsed()
        {
            try { File.SetLastWriteTimeUtc(FilePath, DateTime.UtcNow); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        // Apaga a carreira do slot e a versão anterior dela. Um .corrompido guardado à parte fica.
        public void Delete()
        {
            File.Delete(FilePath);
            File.Delete(FilePath + BackupSuffix);
        }

        static LoadResult Fail(string message) => new LoadResult { Error = message };
    }
}
