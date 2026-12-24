using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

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
            RequireAllTuningKeys(dir);
            RequireMinNotAboveMax(data.Tuning);
            Validate(data);
            return data;
        }

        // Toda chave de Tuning precisa existir em tuning.json (senão o valor viraria 0 sem aviso).
        static void RequireAllTuningKeys(string dir)
        {
            var json = JObject.Parse(File.ReadAllText(Path.Combine(dir, "tuning.json")));
            foreach (var prop in typeof(Tuning).GetProperties())
                if (!json.ContainsKey(prop.Name))
                    throw new GameDataException($"Chave ausente em tuning.json: {prop.Name}");
        }

        // Pares de faixa (XxxMin e XxxMax, ex.: EventsPerWeekMin/EventsPerWeekMax): o mínimo não passa do máximo.
        static void RequireMinNotAboveMax(Tuning t)
        {
            foreach (var min in typeof(Tuning).GetProperties().Where(p => p.Name.EndsWith("Min", StringComparison.Ordinal)))
            {
                var max = typeof(Tuning).GetProperty(min.Name.Substring(0, min.Name.Length - 3) + "Max");
                if (max == null) continue;
                double a = Convert.ToDouble(min.GetValue(t)), b = Convert.ToDouble(max.GetValue(t));
                if (a > b)
                    throw new GameDataException($"Em tuning.json, {min.Name} ({a}) é maior que {max.Name} ({b})");
            }
        }

        // Regras de conteúdo que não dá para deixar só nos testes.
        static void Validate(GameData d)
        {
            foreach (var t in d.Traits.Values)
            {
                if (t.Positions == null || t.Positions.Length == 0)
                    throw new GameDataException($"Traço '{t.Id}' sem Positions em traits.json");
                if (t.ExcludesTraitIds == null) t.ExcludesTraitIds = new string[0]; // opcional
            }
            foreach (var f in d.Formations.Values)
                if (f.Slots == null || f.Slots.Length != 11 || f.Slots.Count(s => s == Position.GOL) != 1)
                    throw new GameDataException($"Formação '{f.Id}' precisa de 11 posições com exatamente 1 GOL em formations.json");
            ValidateSkills(d);
            var eventIds = new HashSet<string>();
            foreach (var e in d.Events)
            {
                if (string.IsNullOrEmpty(e.Id) || !eventIds.Add(e.Id))
                    throw new GameDataException($"Evento sem id ou com id repetido ('{e.Id}') em events.json");
                if (e.Condition == null || e.Choices == null || e.Choices.Count < 2 || e.Choices.Count > 3)
                    throw new GameDataException($"Evento '{e.Id}' precisa de Condition e de 2 ou 3 escolhas em events.json");
                foreach (var c in e.Choices)
                {
                    if (c.Effects == null || c.Effects.Count == 0)
                        throw new GameDataException($"Evento '{e.Id}' tem escolha sem efeitos em events.json");
                    foreach (var fx in c.Effects)
                    {
                        if (fx.Stat == EffectStat.Attribute && fx.Attribute == null)
                            throw new GameDataException($"Evento '{e.Id}': efeito de atributo sem Attribute em events.json");
                        if ((fx.Target == EffectTarget.Coach) != (fx.Stat == EffectStat.SkillPoints))
                            throw new GameDataException($"Evento '{e.Id}': SkillPoints vale só para o técnico (e o técnico só recebe SkillPoints) em events.json");
                        if (fx.Target == EffectTarget.SubjectPlayer && !EventDeck.HasSubject(e.Condition.Type))
                            throw new GameDataException($"Evento '{e.Id}': efeito no jogador-alvo exige condição com jogador em events.json");
                    }
                }
            }
            var g = d.Targets;
            if (g.YouthLevelUps == null || g.VeteranLevelUps == null || g.GoalsPerMatch == null
                || g.PaWinRateGainPoints == null || g.StrongestTeamTitleRate == null)
                throw new GameDataException("Faixa ausente em balance-targets.json");
            // Número ausente no JSON vira 0; nestas chaves 0 não faz sentido, então é erro de dados.
            if (g.MaxTraitImpactVsMedian <= 0)
                throw new GameDataException("MaxTraitImpactVsMedian ausente ou não positivo em balance-targets.json");
            if (g.SimulationSeasons <= 0)
                throw new GameDataException("SimulationSeasons ausente ou não positivo em balance-targets.json");
            var n = d.Names;
            if (n.FirstNames == null || n.FirstNames.Length == 0 || n.LastNames == null || n.LastNames.Length == 0)
                throw new GameDataException("FirstNames/LastNames ausentes em names.json");
            if (n.TeamNames == null || n.TeamNames.Length != 8)
                throw new GameDataException("names.json precisa de exatamente 8 TeamNames");
            if (n.TeamTiers == null || n.TeamTiers.Length != n.TeamNames.Length || n.TeamTiers.Any(x => x < 1 || x > 4))
                throw new GameDataException("names.json precisa de TeamTiers com um valor de 1 a 4 para cada time");
        }

        static void ValidateSkills(GameData d)
        {
            foreach (var branch in new[] { "Motivador", "Estrategista" })
                if (d.Skills.Values.Count(s => s.Branch == branch) != 6)
                    throw new GameDataException($"O ramo '{branch}' precisa de exatamente 6 habilidades em skills.json");
            foreach (var s in d.Skills.Values)
            {
                if (s.Branch != "Motivador" && s.Branch != "Estrategista")
                    throw new GameDataException($"Habilidade '{s.Id}' com ramo inválido '{s.Branch}' em skills.json");
                if (string.IsNullOrEmpty(s.Name) || string.IsNullOrEmpty(s.Description))
                    throw new GameDataException($"Habilidade '{s.Id}' sem Name/Description em skills.json");
                if (s.Cost < 1 || s.Cost > 3)
                    throw new GameDataException($"Habilidade '{s.Id}' com custo fora de 1 a 3 em skills.json");
                if (s.Value <= 0)
                    throw new GameDataException($"Habilidade '{s.Id}' com Value menor que 1 em skills.json");
                if (!string.IsNullOrEmpty(s.RequiresId) && !d.Skills.ContainsKey(s.RequiresId))
                    throw new GameDataException($"Habilidade '{s.Id}' exige '{s.RequiresId}', que não existe em skills.json");
                // Subindo pelos requisitos nunca se passa de Skills.Count passos; mais que isso é ciclo.
                var cur = s; int steps = 0;
                while (!string.IsNullOrEmpty(cur.RequiresId))
                {
                    if (++steps > d.Skills.Count) throw new GameDataException($"Habilidade '{s.Id}' está em um ciclo de requisitos em skills.json");
                    cur = d.Skills[cur.RequiresId];
                }
            }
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
