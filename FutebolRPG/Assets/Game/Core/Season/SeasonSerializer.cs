using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Game.Core
{
    // Save da temporada em JSON (Newtonsoft). Enums vão como texto ("Semana", "ATA"...),
    // para o arquivo ser legível e não quebrar se a ordem de um enum mudar.
    public static class SeasonSerializer
    {
        static JsonSerializerSettings Settings() => new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            Converters = { new StringEnumConverter() },
            // Listas e dicionários do JSON substituem os criados no construtor (nada de juntar os dois).
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        public static string ToJson(SeasonState s) => JsonConvert.SerializeObject(s, Settings());

        public static SeasonState FromJson(string json)
        {
            var s = JsonConvert.DeserializeObject<SeasonState>(json, Settings());
            if (s == null) throw new JsonSerializationException("Save vazio.");
            return s;
        }
    }
}
