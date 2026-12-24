using System.Collections.Generic;

namespace Game.Core
{
    public enum TraitEffectType
    {
        PenaltyAccuracy, NoLateFatigue, TeamMoraleShield, AggressionWithCardRisk, ClutchWhenLosing,
        LongShot, AerialDuel, Interception, PlaymakerVision, SaveReflex, FastLearner, CounterAttack
    }

    public class TraitDef
    {
        public string Id;
        public string Name;
        public string Description;
        public Position[] Positions;
        public TraitEffectType Effect;
        public float Value;
        public string[] ExcludesTraitIds;
    }

    public enum SynergyType { TraitPair, Partnership }

    public class SynergyDef
    {
        public string Id;
        public string Name;
        public SynergyType Type;
        public string TraitA;
        public string TraitB;
        public Position[] PositionGroup;
        public int MinGamesTogether;
        public float Value;
    }

    public enum ConditionType { Always, TeamMoraleBelow, LosingStreakAtLeast, WinningStreakAtLeast, YouthWithoutMinutes, PlayerMoraleBelow }
    public enum EffectTarget { Team, SubjectPlayer, Coach }
    public enum EffectStat { Morale, Attribute, Xp, SkillPoints }

    public class EventCondition
    {
        public ConditionType Type;
        public int Value;
    }

    public class EventEffect
    {
        public EffectTarget Target;
        public EffectStat Stat;
        public Attr? Attribute;
        public int Amount;
    }

    public class EventChoice
    {
        public string Text;
        public List<EventEffect> Effects = new List<EventEffect>();
    }

    public class EventDef
    {
        public string Id;
        public string Title;
        public string Text;
        public EventCondition Condition;
        public List<EventChoice> Choices = new List<EventChoice>();
    }

    public enum SkillEffectType { ExtraActionPoints, SpeechMoraleBonus, OrderEffectBonus, RevealOpponentLineup, HalftimeFatigueRecovery, TrainingSlotBonus }

    public class SkillDef
    {
        public string Id;
        public string Branch; // "Motivador" ou "Estrategista"
        public string Name;
        public string Description;
        public string RequiresId;
        public int Cost;
        public SkillEffectType Effect;
        public int Value;
    }

    public enum OrderType { Pressionar, Recuar, AtacarPelosLados, Substituicao, Discurso }

    public class OrderDef
    {
        public string Id;
        public string Name;
        public int PaCost;
        public OrderType Type;
        public float Value;
    }

    public class FormationDef
    {
        public string Id;
        public string Name;
        public Position[] Slots; // 11 posições
    }

    public class NamePool
    {
        public string[] FirstNames;
        public string[] LastNames;
        public string[] TeamNames;
        // Força (1 a 4) de cada time de TeamNames, na mesma ordem. Vale quando o jogador escolhe o time.
        public int[] TeamTiers;
    }
}
