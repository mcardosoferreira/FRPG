using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;

namespace Game.Unity
{
    // O que há num slot: vazio, uma carreira que abriu, ou a mensagem do arquivo que não abriu.
    public class SlotContent
    {
        public int Slot;
        public bool IsEmpty;
        public GameSession Session;
        public string Error;
    }

    // Os slots de carreira: cada um é um arquivo (carreira-1.json, carreira-2.json...) na mesma pasta.
    // Slots contam a partir de 0 no código e de 1 na tela e no nome do arquivo.
    public class SaveSlots
    {
        public const int Count = 3;
        // O save único de antes dos slots, e o nome que a cópia dele recebe depois de ir para o slot 1.
        public const string OldFileName = "temporada.json";
        public const string OldFileKeptName = "temporada-antes-dos-slots.json";

        readonly string directory;
        readonly SaveStore[] stores = new SaveStore[Count];

        public SaveSlots(string directory)
        {
            this.directory = directory;
            for (int i = 0; i < Count; i++) stores[i] = new SaveStore(directory, i);
        }

        public SaveStore this[int slot] => stores[slot];

        // Leva o save único para o slot 1, uma vez só. O original não é apagado: muda de nome.
        // Com o slot 1 já ocupado não faz nada.
        public void ImportOldSave()
        {
            string old = Path.Combine(directory, OldFileName);
            if (!File.Exists(old) || stores[0].HasSave) return;
            File.Copy(old, stores[0].FilePath);
            string kept = Path.Combine(directory, OldFileKeptName);
            if (File.Exists(kept)) File.Replace(old, kept, null);
            else File.Move(old, kept);
        }

        public List<SlotContent> ReadAll(GameData data)
        {
            var list = new List<SlotContent>();
            for (int i = 0; i < Count; i++)
            {
                if (!stores[i].HasSave)
                {
                    list.Add(new SlotContent { Slot = i, IsEmpty = true });
                    continue;
                }
                var r = stores[i].TryLoad(data);
                list.Add(new SlotContent { Slot = i, Session = r.Session, Error = r.Error });
            }
            return list;
        }

        // Entre as carreiras que abrem, a usada por último (salva ou carregada). -1 = nenhuma.
        public int MostRecent(IEnumerable<SlotContent> slots)
        {
            int best = -1;
            var bestTime = DateTime.MinValue;
            foreach (var s in slots)
            {
                if (s.Session == null) continue;
                var time = stores[s.Slot].LastUsedUtc;
                if (best >= 0 && time <= bestTime) continue;
                best = s.Slot;
                bestTime = time;
            }
            return best;
        }
    }
}
