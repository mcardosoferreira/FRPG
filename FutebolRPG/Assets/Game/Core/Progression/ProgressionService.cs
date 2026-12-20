using System;
using System.Collections.Generic;

namespace Game.Core
{
    public class LevelUp
    {
        public string PlayerId;
        public int NewLevel;
        public Attr AttributeRaised;
        public int PointsGained;
        public List<string> TraitOffer = new List<string>();
    }

    // Experiência e níveis.
    public class ProgressionService
    {
        readonly GameData data;

        public ProgressionService(GameData data) { this.data = data; }

        static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        // XP acumulado para chegar ao nível n.
        public int XpForLevel(int level)
            => level <= 1 ? 0 : Round(data.Tuning.XpBase * Math.Pow(level - 1, data.Tuning.XpExponent));

        // XP de uma partida: minutos jogados + lances de destaque. Jovem ganha mais.
        public int MatchXp(PlayerMatchStats s, bool isYouth)
        {
            var t = data.Tuning;
            double xp = s.Minutes * t.XpPerMinute + s.Goals * t.XpGoal + s.Tackles * t.XpTackle + s.Saves * t.XpSave;
            if (isYouth) xp *= t.YouthXpMultiplier;
            return Round(xp);
        }

        // Soma o XP (já com o bônus de "Aprendiz rápido") e sobe quantos níveis couberem.
        // No PotentialLevel o XP continua acumulando, mas o nível não sobe.
        public List<LevelUp> AwardXp(Player p, int xp, IRandom rng)
        {
            var ups = new List<LevelUp>();
            if (xp <= 0) return ups;
            p.Xp += Round(xp * (1 + FastLearnerBonus(p)));

            while (p.Level < p.PotentialLevel && p.Xp >= XpForLevel(p.Level + 1))
            {
                p.Level++;
                var attr = p.TrainingFocus ?? LeagueGenerator.KeyAttrs(p.Position)[0];
                int before = p.GetAttr(attr);
                p.AddAttr(attr, data.Tuning.AttributePointsPerLevel);
                var offer = TraitOffers.Create(p, data, rng);
                if (offer.Count > 0) p.PendingTraitOffers.Add(offer);
                ups.Add(new LevelUp
                {
                    PlayerId = p.Id, NewLevel = p.Level, AttributeRaised = attr,
                    PointsGained = p.GetAttr(attr) - before, TraitOffer = new List<string>(offer)
                });
            }
            return ups;
        }

        double FastLearnerBonus(Player p)
        {
            double bonus = 0;
            foreach (var id in p.TraitIds)
                if (data.Traits.TryGetValue(id, out var t) && t.Effect == TraitEffectType.FastLearner) bonus += t.Value;
            return bonus;
        }
    }
}
