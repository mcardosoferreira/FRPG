namespace Game.Core
{
    // Todos os números de ajuste do jogo. Valores em tuning.json; nada aqui é fixo.
    public class Tuning
    {
        // Partida
        public int LancesPerMatch { get; set; }
        public float HomeAdvantage { get; set; }
        public float BaseGoalChance { get; set; }
        public float AttributeWeight { get; set; }
        public float MoraleWeight { get; set; }
        public int FatiguePerLance { get; set; }
        public int FatigueLateThreshold { get; set; }
        public float FatiguePenaltyPerPoint { get; set; }
        public float CardChancePerLance { get; set; }
        public float RedCardShareOfCards { get; set; }
        public float OrderBaseEffect { get; set; }
        // Técnico
        public int BaseActionPoints { get; set; }
        public int CoachAttrPerExtraPoint { get; set; }
        // Progressão
        public int XpBase { get; set; }
        public float XpExponent { get; set; }
        public float XpPerMinute { get; set; }
        public int XpGoal { get; set; }
        public int XpTackle { get; set; }
        public int XpSave { get; set; }
        public int XpTrainingSession { get; set; }
        public float YouthXpMultiplier { get; set; }
        public int AttributePointsPerLevel { get; set; }
        // Treino e recuperação
        public int TrainingSlots { get; set; }
        public int FatigueRecoveryRest { get; set; }
        public int FatigueRecoveryTrained { get; set; }
        // Eventos
        public int EventsPerWeekMin { get; set; }
        public int EventsPerWeekMax { get; set; }
        public int EventCooldownRounds { get; set; }
        // Pontos de habilidade
        public int SkillPointsPerWin { get; set; }
        public int SkillPointsPerObjective { get; set; }
        // Geração da liga
        public int SquadSize { get; set; }
        public int YouthCount { get; set; }
        public int YouthPotentialLevel { get; set; }
        public int YouthStartLevel { get; set; }
        public int VeteranPotentialMin { get; set; }
        public int VeteranPotentialMax { get; set; }
        // Idades e atributos base na geração (atributo = base do nível + bônus de posição ± sorteio)
        public int VeteranLevelHeadroomMin { get; set; }
        public int VeteranLevelHeadroomMax { get; set; }
        public int YouthAge { get; set; }
        public int VeteranAgeMin { get; set; }
        public int VeteranAgeMax { get; set; }
        public int BaseAttributeTier1 { get; set; }
        public int AttributePerTier { get; set; }
        public int AttributeSpread { get; set; }
        public int PositionAttrBonus { get; set; }
        // IA
        public float AutoPickNoise { get; set; }
    }
}
