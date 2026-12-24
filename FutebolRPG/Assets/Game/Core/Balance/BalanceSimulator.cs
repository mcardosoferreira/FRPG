using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Simula temporadas inteiras sem interface e mede cada meta de balance-targets.json.
    // O usuário joga no piloto automático (SeasonAutoPilot); os traços de todos os times
    // são escolhidos pelo ImpactChooser (sempre o de maior impacto estimado).
    public class BalanceSimulator
    {
        readonly GameData _data;

        public BalanceSimulator(GameData data) { _data = data; }

        public BalanceReport Run(int seasons, ulong seed)
        {
            var t = _data.Targets;
            var master = new XorShiftRandom(seed);
            var impact = TraitImpactEstimator.Estimate(_data, t.ImpactMatchesPerTrait, seed);
            var chooser = new ImpactChooser(impact);

            var youthGains = new List<int>();
            var veteranGains = new List<int>();
            int goals = 0, matches = 0, strongestTitles = 0;
            int paWinsA = 0, paWinsB = 0, paMatches = 0;
            var eventsFired = new Dictionary<string, int>();

            for (int s = 0; s < seasons; s++)
            {
                ulong seasonSeed = (ulong)master.Next(1, int.MaxValue);
                var g = GameSession.NewSeason(_data, seasonSeed);
                g.AiTraitChooser = chooser;

                string strongestId = g.State.Teams
                    .OrderByDescending(AverageAttribute).ThenBy(x => x.Id, StringComparer.Ordinal).First().Id;
                var startLevel = g.State.Teams.SelectMany(x => x.Squad).ToDictionary(p => p.Id, p => p.Level);
                var appearances = new Dictionary<string, int>();

                while (!g.IsSeasonOver)
                {
                    PickUserTraits(g, chooser);
                    // Eventos sorteados para esta semana (o piloto automático resolve todos).
                    foreach (var e in g.State.PendingEvents) eventsFired[e.EventId] = (eventsFired.TryGetValue(e.EventId, out var k) ? k : 0) + 1;
                    var week = SeasonAutoPilot.PlayWeek(g, keepTraitOffersPending: true);
                    foreach (var r in new[] { week.UserMatch }.Concat(week.OtherResults))
                    {
                        goals += r.HomeGoals + r.AwayGoals;
                        matches++;
                        foreach (var id in r.Stats.Keys) appearances[id] = (appearances.TryGetValue(id, out var n) ? n : 0) + 1;
                    }
                }
                // Ofertas que sobraram da última rodada também contam.
                PickUserTraits(g, chooser);
                foreach (var team in g.State.Teams.Where(x => !x.IsUserControlled))
                    AiManager.AutoPickTraits(team, _data, master, chooser);

                foreach (var team in g.State.Teams)
                    foreach (var p in team.Squad)
                    {
                        int gained = p.Level - startLevel[p.Id];
                        if (p.IsYouth && team.IsUserControlled) youthGains.Add(gained);
                        else if (!p.IsYouth && p.Age >= t.VeteranMinAge
                                 && appearances.TryGetValue(p.Id, out var apps) && apps >= t.VeteranMinMatches)
                            veteranGains.Add(gained);
                    }
                if (g.Summary().ChampionId == strongestId) strongestTitles++;

                // PA: o mesmo elenco dos dois lados; A usa os PA (SmartController), B não dá ordens.
                var league = LeagueGenerator.Generate(_data, new XorShiftRandom(seasonSeed));
                var baseTeam = league[1 + s % (league.Count - 1)];
                var (formationId, lineup) = AiManager.ChooseLineup(baseTeam, _data);
                baseTeam.FormationId = formationId;
                baseTeam.LineupIds = lineup;
                baseTeam.BenchIds = AiManager.ChooseBench(baseTeam, lineup, _data.Tuning);
                for (int i = 0; i < t.PaMatchesPerSeason; i++)
                {
                    int r = MirrorMatch.Play(MirrorMatch.Copy(baseTeam, "A"), MirrorMatch.Copy(baseTeam, "B"), aHome: i % 2 == 0,
                        _data, (ulong)master.Next(1, int.MaxValue),
                        rng => new SmartController(_data, rng), rng => new PassiveController());
                    if (r > 0) paWinsA++; else if (r < 0) paWinsB++;
                    paMatches++;
                }
            }

            var report = new BalanceReport
            {
                Seasons = seasons,
                MatchesSimulated = matches,
                YouthLevelUps = Average(youthGains),
                VeteranLevelUps = Average(veteranGains),
                GoalsPerMatch = matches == 0 ? 0f : (float)goals / matches,
                PaWinRateGainPoints = MirrorMatch.WinRateGainPoints(paWinsA, paWinsB, paMatches),
                StrongestTeamTitleRate = seasons == 0 ? 0f : (float)strongestTitles / seasons,
                TraitImpact = impact,
            };
            foreach (var kv in eventsFired) report.EventsPerSeason[kv.Key] = seasons == 0 ? 0f : (float)kv.Value / seasons;
            int totalChosen = chooser.TimesChosen.Values.Sum();
            foreach (var kv in chooser.TimesOffered)
            {
                int chosen = chooser.TimesChosen.TryGetValue(kv.Key, out var c) ? c : 0;
                report.TraitTimesOffered[kv.Key] = kv.Value;
                report.TraitTimesChosen[kv.Key] = chosen;
                report.TraitPickRateWhenOffered[kv.Key] = (float)chosen / kv.Value;
                report.TraitPickShare[kv.Key] = totalChosen == 0 ? 0f : (float)chosen / totalChosen;
            }
            return report;
        }

        // Escolhe as ofertas pendentes do time do usuário pela API pública da sessão.
        static void PickUserTraits(GameSession g, ImpactChooser chooser)
        {
            foreach (var p in g.UserTeam.Squad)
            {
                while (p.PendingTraitOffers.Count > 0)
                {
                    var eligible = TraitOffers.Eligible(p, g.Data);
                    var options = p.PendingTraitOffers[0].Where(eligible.Contains).ToList();
                    if (options.Count == 0) { p.PendingTraitOffers.RemoveAt(0); continue; } // nada válido: descarta
                    g.ChooseTrait(p.Id, 0, chooser.Choose(p, options));
                }
            }
        }

        // Média de todos os atributos de todo o elenco (força do time no início da temporada).
        static double AverageAttribute(Team team) => team.Squad.SelectMany(p => p.Attributes.Values).Average();

        static float Average(List<int> values) => values.Count == 0 ? 0f : (float)values.Average();
    }
}
