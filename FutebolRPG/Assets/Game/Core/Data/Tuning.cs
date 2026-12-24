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
        // Quantos traços diferentes cada oferta de subida de nível mostra (menos, se não houver elegíveis)
        public int TraitOfferSize { get; set; }
        // Treino e recuperação
        public int TrainingSlots { get; set; }
        public int FatigueRecoveryRest { get; set; }
        // Times do computador: quem treina ainda recupera este tanto
        public int FatigueRecoveryTrained { get; set; }
        // Time do usuário: quem treina cansa este tanto (não recupera)
        public int FatigueGainTrained { get; set; }
        // Quem não jogou descansa durante a rodada: fração da fadiga que some (1 = toda)
        public float MatchRestOut { get; set; }
        public float MatchRestBench { get; set; }
        // Moral volta toda semana em direção à base, até este tanto de pontos (0 = desliga)
        public int MoraleBaseline { get; set; }
        public int MoraleWeeklyRecovery { get; set; }
        // Eventos
        public int EventsPerWeekMin { get; set; }
        public int EventsPerWeekMax { get; set; }
        public int EventCooldownRounds { get; set; }
        // Pontos de habilidade
        public int SkillPointsPerWin { get; set; }
        public int SkillPointsPerObjective { get; set; }
        // Geração da liga
        public int SquadSize { get; set; }
        // Vagas no banco de reservas
        public int BenchSize { get; set; }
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
        // Partida: relógio e momentos de decisão
        public int MatchMinutes { get; set; }
        public int HalftimeMinute { get; set; }
        public int FinalStretchMinute { get; set; }
        // Partida: limites de toda chance (nenhum lance é certeza nem impossível)
        public float ChanceMin { get; set; }
        public float ChanceMax { get; set; }
        // Partida: chance base de a construção da jogada passar pela defesa
        public float BuildUpBaseChance { get; set; }
        // Partida: perda na disputa de posse por jogador a menos em campo
        public float ShortHandedPenalty { get; set; }
        // Partida: fadiga extra por lance de quem está pressionando
        public int PressExtraFatigue { get; set; }
        public int MaxSubstitutions { get; set; }
        // Fora de posição: fração perdida em todos os atributos na partida (0,05 = 5%).
        // Vizinha, distante e qualquer troca que envolva o gol. Ver PositionRules.
        public float OutOfPositionNear { get; set; }
        public float OutOfPositionFar { get; set; }
        public float OutOfPositionKeeper { get; set; }
        // Abaixo disso o time não leva mais cartão vermelho (a partida não pode acabar sem time)
        public int MinPlayersOnField { get; set; }
        public int MoraleGainOnGoal { get; set; }
        public int MoraleLossOnConcede { get; set; }
        // Técnico: soma Tatica + LeituraDeJogo que dá exatamente BaseActionPoints
        public int CoachAttrNeutralSum { get; set; }
        public int MinActionPoints { get; set; }
        // Nota do jogador na partida
        public float RatingBase { get; set; }
        public float RatingPerGoal { get; set; }
        public float RatingPerTackle { get; set; }
        public float RatingPerSave { get; set; }
        public float RatingSentOffPenalty { get; set; }
        public float RatingMin { get; set; }
        public float RatingMax { get; set; }
        // IA do técnico (SmartController)
        public int AiSubFatigueThreshold { get; set; }
        public int AiSpeechMoraleThreshold { get; set; }
        // Traços e jogadas especiais
        // Fração das finalizações que são pênalti, e quanto o pênalti soma na chance de gol
        public float PenaltyShareOfShots { get; set; }
        public float PenaltyGoalBonus { get; set; }
        // Fração das finalizações (fora pênalti) que vêm de bola aérea
        public float AerialShareOfShots { get; set; }
        // Chance extra de cartão no lance de quem tem o traço de agressividade
        public float AggressionCardRiskBonus { get; set; }
        // Minutos mínimos em campo juntos para a dupla ganhar um jogo de entrosamento
        public int PartnershipMinMinutes { get; set; }
        // Temporada
        // Objetivo da diretoria: terminar entre os N primeiros
        public int ObjectiveTopN { get; set; }
        // Moral de todo o elenco depois do resultado (vitória, empate, derrota)
        public int MoraleAfterWin { get; set; }
        public int MoraleAfterDraw { get; set; }
        public int MoraleAfterLoss { get; set; }
        // Moral de quem não entrou em campo na rodada (soma ao do resultado)
        public int MoraleNoMinutes { get; set; }
        // IA: acima desta fadiga o jogador só é escalado se não houver outro
        public int AiLineupMaxFatigue { get; set; }
    }
}
