using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public static class LeagueGenerator
    {
        const int TeamCount = 8;
        const int Tiers = 4;
        const int UserTeamIndex = 0, UserTeamTier = 2;

        // Composição fixa do elenco (soma 23 = SquadSize).
        static readonly (Position pos, int count)[] SquadShape =
        {
            (Position.GOL, 3), (Position.ZAG, 4), (Position.LAT, 4),
            (Position.VOL, 4), (Position.MEI, 4), (Position.ATA, 4),
        };

        // Atributos em que cada posição é mais forte (recebem PositionAttrBonus).
        // Também usado pela escalação automática (AutoLineup).
        internal static Attr[] KeyAttrs(Position p)
        {
            switch (p)
            {
                case Position.GOL: return new[] { Attr.Reflexo, Attr.Posicionamento };
                case Position.ZAG: return new[] { Attr.Defesa, Attr.Fisico };
                case Position.LAT: return new[] { Attr.Defesa, Attr.Passe };
                case Position.VOL: return new[] { Attr.Passe, Attr.Mentalidade };
                case Position.MEI: return new[] { Attr.Passe, Attr.Drible };
                default: return new[] { Attr.Finalizacao, Attr.Drible };
            }
        }

        // userTeam: o time escolhido pelo jogador; cada time tem então a força dele (names.json).
        // null (simulações e testes): times e forças sorteados, com o do usuário sempre no nível 2.
        public static List<Team> Generate(GameData data, IRandom rng, string userTeam = null)
        {
            var t = data.Tuning;
            int shapeTotal = 0;
            foreach (var s in SquadShape) shapeTotal += s.count;
            if (t.SquadSize != shapeTotal)
                throw new InvalidOperationException("SquadSize (" + t.SquadSize + ") não bate com a composição do elenco (" + shapeTotal + ").");

            var teamNames = new List<string>(data.Names.TeamNames);
            int[] tiers;
            if (userTeam == null)
            {
                tiers = DrawTiers(rng);
                Shuffle(teamNames, rng);
            }
            else
            {
                if (!teamNames.Remove(userTeam)) throw new ArgumentException("Time desconhecido: " + userTeam);
                Shuffle(teamNames, rng);
                teamNames.Insert(UserTeamIndex, userTeam);
                tiers = teamNames.Select(n => data.Names.TeamTiers[Array.IndexOf(data.Names.TeamNames, n)]).ToArray();
            }
            var usedNames = new HashSet<string>();

            var teams = new List<Team>();
            for (int ti = 0; ti < TeamCount; ti++)
            {
                var team = new Team
                {
                    Id = "t" + ti,
                    Name = teamNames[ti],
                    StrengthTier = tiers[ti],
                    IsUserControlled = ti == UserTeamIndex,
                };
                int m = 0;
                foreach (var (pos, count) in SquadShape)
                    for (int k = 0; k < count; k++)
                        team.Squad.Add(MakePlayer(data, rng, team, team.Id + "p" + m++, pos, usedNames));

                if (team.IsUserControlled) MarkYouth(team, t, rng);
                teams.Add(team);
            }
            return teams;
        }

        // Dois times por nível; o time do usuário (índice 0) fica no nível 2.
        static int[] DrawTiers(IRandom rng)
        {
            var rest = new List<int>();
            for (int tier = 1; tier <= Tiers; tier++)
                for (int i = 0; i < TeamCount / Tiers; i++)
                    if (!(tier == UserTeamTier && i == 0)) rest.Add(tier);
            Shuffle(rest, rng);
            var result = new int[TeamCount];
            result[UserTeamIndex] = UserTeamTier;
            for (int i = 1; i < TeamCount; i++) result[i] = rest[i - 1];
            return result;
        }

        static Player MakePlayer(GameData data, IRandom rng, Team team, string id, Position pos, HashSet<string> usedNames)
        {
            var t = data.Tuning;
            var p = new Player
            {
                Id = id,
                Name = UniqueName(data.Names, rng, usedNames),
                Position = pos,
                Age = rng.Next(t.VeteranAgeMin, t.VeteranAgeMax + 1),
                PotentialLevel = rng.Next(t.VeteranPotentialMin, t.VeteranPotentialMax + 1),
            };
            // Veterano começa abaixo do teto de potencial, para ainda poder subir de nível.
            int headroom = rng.Next(t.VeteranLevelHeadroomMin, t.VeteranLevelHeadroomMax + 1);
            p.Level = Math.Max(1, p.PotentialLevel - headroom);
            int tierBase = t.BaseAttributeTier1 + (team.StrengthTier - 1) * t.AttributePerTier;
            var key = KeyAttrs(pos);
            foreach (Attr a in Enum.GetValues(typeof(Attr)))
            {
                int v = tierBase + rng.Next(-t.AttributeSpread, t.AttributeSpread + 1);
                if (Array.IndexOf(key, a) >= 0) v += t.PositionAttrBonus;
                p.Attributes[a] = Math.Max(Player.MinAttr, Math.Min(Player.MaxAttr, v));
            }
            return p;
        }

        // Transforma YouthCount jogadores de linha (sem goleiros) em jovens da base.
        static void MarkYouth(Team team, Tuning t, IRandom rng)
        {
            var candidates = new List<Player>();
            foreach (var p in team.Squad) if (p.Position != Position.GOL) candidates.Add(p);
            Shuffle(candidates, rng);
            for (int i = 0; i < t.YouthCount; i++)
            {
                var p = candidates[i];
                p.IsYouth = true;
                p.Age = t.YouthAge;
                p.Level = t.YouthStartLevel;
                p.PotentialLevel = t.YouthPotentialLevel;
            }
        }

        static string UniqueName(NamePool names, IRandom rng, HashSet<string> used)
        {
            // Tenta sortear um nome ainda não usado; depois de muitas tentativas, aceita o último.
            string full = null;
            for (int tries = 0; tries < 100; tries++)
            {
                full = names.FirstNames[rng.Next(0, names.FirstNames.Length)] + " " + names.LastNames[rng.Next(0, names.LastNames.Length)];
                if (used.Add(full)) return full;
            }
            return full;
        }

        // Embaralhamento Fisher-Yates com o IRandom injetado.
        static void Shuffle<T>(IList<T> list, IRandom rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                var tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }
    }
}
