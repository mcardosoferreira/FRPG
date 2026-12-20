using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Game.Core
{
    // Erro de dados; a mensagem sempre cita o nome do arquivo.
    public class GameDataException : Exception
    {
        public GameDataException(string message, Exception inner = null) : base(message, inner) { }
    }

    public static class GameDataLoader
    {
        public static GameData LoadFromDirectory(string dir)
        {
            var traits = Read<List<TraitDef>>(dir, "traits.json");
            var skills = Read<List<SkillDef>>(dir, "skills.json");
            var orders = Read<List<OrderDef>>(dir, "orders.json");
            var formations = Read<List<FormationDef>>(dir, "formations.json");
            var data = new GameData
            {
                Traits = ToDictionary(traits, t => t.Id, "traits.json"),
                Synergies = Read<List<SynergyDef>>(dir, "synergies.json"),
                Events = Read<List<EventDef>>(dir, "events.json"),
                Skills = ToDictionary(skills, s => s.Id, "skills.json"),
                Orders = ToDictionary(orders, o => o.Id, "orders.json"),
                Formations = ToDictionary(formations, f => f.Id, "formations.json"),
                Tuning = Read<Tuning>(dir, "tuning.json"),
                Targets = Read<BalanceTargets>(dir, "balance-targets.json"),
                Names = Read<NamePool>(dir, "names.json"),
            };
            return data;
        }

        static T Read<T>(string dir, string fileName) where T : class
        {
            var path = Path.Combine(dir, fileName);
            if (!File.Exists(path)) throw new GameDataException($"Arquivo de dados não encontrado: {fileName}");
            try
            {
                var settings = new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };
                settings.Converters.Add(new StringEnumConverter());
                var value = JsonConvert.DeserializeObject<T>(File.ReadAllText(path), settings);
                if (value == null) throw new GameDataException($"Arquivo de dados vazio: {fileName}");
                return value;
            }
            catch (JsonException e)
            {
                throw new GameDataException($"Arquivo de dados inválido ({fileName}): {e.Message}", e);
            }
        }

        static Dictionary<string, T> ToDictionary<T>(List<T> items, Func<T, string> key, string fileName)
        {
            var dict = new Dictionary<string, T>();
            foreach (var item in items)
            {
                var id = key(item);
                if (string.IsNullOrEmpty(id)) throw new GameDataException($"Item sem id em {fileName}");
                if (dict.ContainsKey(id)) throw new GameDataException($"Id repetido '{id}' em {fileName}");
                dict[id] = item;
            }
            return dict;
        }
    }
}
