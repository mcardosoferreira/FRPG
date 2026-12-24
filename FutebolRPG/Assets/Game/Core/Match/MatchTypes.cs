using System.Collections.Generic;

namespace Game.Core
{
    // Quem joga. Técnico null = time sem técnico (0 PA).
    public class MatchSetup
    {
        public Team Home;
        public Team Away;
        public Coach HomeCoach;
        public Coach AwayCoach;
    }

    public enum DecisionKind { Inicio, AposSofrerGol, Intervalo, RetaFinal }

    // Pausa em que os técnicos de Sides podem dar ordens.
    public class DecisionPoint
    {
        public DecisionKind Kind;
        public int Minute;
        public List<Side> Sides = new List<Side>();
    }

    public enum OrderResult { Ok, NotEnoughPoints, NoDecisionOpen, SideNotDeciding, InvalidArgs }

    // Argumentos da substituição (as outras ordens não usam).
    public class OrderArgs
    {
        public string PlayerOutId;
        public string PlayerInId;
    }

    public enum LogKind { Lance, Gol, Defesa, Cartao, Expulsao, Traco, Sinergia, Ordem, Substituicao, Intervalo, Fim }

    // Onde a bola está no campo. "Casa" é o campo de defesa do mandante.
    public enum BallZone { AreaCasa, MeioCasa, Centro, MeioFora, AreaFora }

    // Zonas derivadas do lado que ataca (nunca sorteadas).
    public static class BallZones
    {
        // Construção da jogada: o mandante ataca pelo meio do campo do visitante e vice-versa.
        public static BallZone Build(Side attack) => attack == Side.Home ? BallZone.MeioFora : BallZone.MeioCasa;

        // Finalização: a bola chega à área do time que sofre o ataque.
        public static BallZone Finish(Side attack) => attack == Side.Home ? BallZone.AreaFora : BallZone.AreaCasa;
    }

    // Uma linha do relato da partida.
    public class MatchLogEntry
    {
        public int Minute;
        public LogKind Kind;
        public Side Side;
        public string PlayerId;
        public string TraitId;
        public string SynergyId;
        public string Text;
        // Onde a bola estava neste momento (para o campo 2D).
        public BallZone Zone;
    }

    public class PlayerMatchStats
    {
        public int Minutes;
        public int Goals;
        public int Tackles;
        public int Saves;
        public bool SentOff;
        public float Rating;
        // Fadiga com que entrou em campo (o descanso de quem veio do banco conta sobre ela).
        public int FatigueAtEntry;
    }

    public class MatchResult
    {
        public string HomeId;
        public string AwayId;
        public int HomeGoals;
        public int AwayGoals;
        // Chave: id do jogador. Só quem entrou em campo.
        public Dictionary<string, PlayerMatchStats> Stats = new Dictionary<string, PlayerMatchStats>();
        public List<MatchLogEntry> Log = new List<MatchLogEntry>();
        // Pares do mesmo time que jogaram juntos tempo suficiente (ids em ordem alfabética).
        // A Task 9 soma +1 em Team.PartnershipGames para cada um.
        public List<(string, string)> PartnershipsPlayed = new List<(string, string)>();
    }

    // Etapa do lance em que o contexto está sendo usado.
    internal enum LanceStage { Construcao, Finalizacao }

    // Tudo o que um lance precisa saber, montado antes de sortear o resultado.
    // Os traços (TraitRules) leem o contexto, somam nos bônus e chamam Sim.LogTrait.
    internal class LanceContext
    {
        public MatchSimulation Sim;
        public int Minute;
        public LanceStage Stage;
        public Side AttackSide;
        public Side DefendSide;
        public Player Attacker;   // quem conduz a jogada
        public Player Defender;   // quem tenta desarmar
        public Player Shooter;    // quem finaliza (etapa Finalizacao)
        public Player Keeper;     // quem defende o chute (etapa Finalizacao)
        // Modificadores somados direto na chance da etapa (ex.: +0.05 = +5 pontos percentuais).
        public float BuildUpBonus;
        public float GoalBonus;
        // Chance extra de cartão neste lance (traço agressivo).
        public float CardBonus;
        // Tipo da finalização (sorteado pelo LanceResolver).
        public bool IsPenalty;
        public bool IsAerial;
    }

    // Estado de um lado durante a partida.
    internal class SideState
    {
        public Side Side;
        public Team Team;
        public Coach Coach;
        public List<string> OnField = new List<string>();
        // Em que posição cada um joga nesta partida: a da vaga na formação, não a de origem.
        public Dictionary<string, Position> Roles = new Dictionary<string, Position>();
        // Todos que já entraram em campo (titulares e reservas que entraram).
        public HashSet<string> Played = new HashSet<string>();
        public Dictionary<string, int> EnteredAt = new Dictionary<string, int>();
        public Dictionary<string, int> LeftAt = new Dictionary<string, int>();
        public HashSet<string> Booked = new HashSet<string>(); // já têm amarelo
        public int ActionPoints;
        public int SubsUsed;
        public int Goals;
        public bool HasConceded;
        public OrderDef Tactic; // ordem tática ativa até o próximo momento de decisão deste lado
        public int StartingCount;

        public OrderType? TacticType => Tactic?.Type;
    }
}
