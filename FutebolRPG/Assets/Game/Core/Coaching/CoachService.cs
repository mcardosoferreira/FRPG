using System;
using System.Linq;

namespace Game.Core
{
    public enum UnlockResult { Ok, AlreadyUnlocked, MissingRequirement, NotEnoughPoints, UnknownSkill }

    // Regras do técnico: gasto de pontos de habilidade e efeitos das habilidades no jogo.
    // Todo valor vem de skills.json ou tuning.json.
    public static class CoachService
    {
        public static UnlockResult Unlock(Coach c, string skillId, GameData data)
        {
            if (c == null || skillId == null || !data.Skills.TryGetValue(skillId, out var skill)) return UnlockResult.UnknownSkill;
            if (c.UnlockedSkillIds.Contains(skillId)) return UnlockResult.AlreadyUnlocked;
            if (!string.IsNullOrEmpty(skill.RequiresId) && !c.UnlockedSkillIds.Contains(skill.RequiresId))
                return UnlockResult.MissingRequirement;
            if (c.SkillPoints < skill.Cost) return UnlockResult.NotEnoughPoints;
            c.SkillPoints -= skill.Cost;
            c.UnlockedSkillIds.Add(skillId);
            return UnlockResult.Ok;
        }

        // PA = BaseActionPoints + (Tatica + LeituraDeJogo - CoachAttrNeutralSum) / CoachAttrPerExtraPoint + habilidades.
        // Divisão com arredondamento para baixo: os degraus ficam simétricos em volta do neutro.
        public static int ActionPointsFor(Coach c, GameData data)
        {
            if (c == null) return 0;
            var t = data.Tuning;
            int fromAttributes = FloorDiv(c.Tatica + c.LeituraDeJogo - t.CoachAttrNeutralSum, t.CoachAttrPerExtraPoint);
            int pa = t.BaseActionPoints + fromAttributes + SumOf(c, data, SkillEffectType.ExtraActionPoints);
            return Math.Max(t.MinActionPoints, pa);
        }

        public static int TrainingSlotsFor(Coach c, GameData data)
            => data.Tuning.TrainingSlots + SumOf(c, data, SkillEffectType.TrainingSlotBonus);

        // Value da habilidade é em porcentagem: 15 => ordens 15% mais fortes.
        public static double OrderEffectMultiplier(Coach c, GameData data)
            => 1.0 + SumOf(c, data, SkillEffectType.OrderEffectBonus) / 100.0;

        // Moral extra que o discurso dá a cada jogador em campo.
        public static int SpeechMoraleBonus(Coach c, GameData data) => SumOf(c, data, SkillEffectType.SpeechMoraleBonus);

        // Fadiga que cada jogador em campo perde no intervalo.
        public static int HalftimeFatigueRecovery(Coach c, GameData data) => SumOf(c, data, SkillEffectType.HalftimeFatigueRecovery);

        public static bool CanSeeOpponentLineup(Coach c, GameData data)
            => c != null && c.UnlockedSkillIds.Any(id => data.Skills.TryGetValue(id, out var s) && s.Effect == SkillEffectType.RevealOpponentLineup);

        static int SumOf(Coach c, GameData data, SkillEffectType effect)
        {
            if (c == null) return 0;
            int sum = 0;
            foreach (var id in c.UnlockedSkillIds) // lista, ordem estável
                if (data.Skills.TryGetValue(id, out var s) && s.Effect == effect) sum += s.Value;
            return sum;
        }

        internal static int FloorDiv(int a, int b)
        {
            int q = a / b;
            return (a % b != 0 && ((a < 0) != (b < 0))) ? q - 1 : q;
        }
    }
}
