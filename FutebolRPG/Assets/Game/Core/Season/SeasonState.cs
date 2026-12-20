using System.Collections.Generic;

namespace Game.Core
{
    // Estado da temporada. A Task 9 completa esta classe; aqui ficam os campos que os eventos usam.
    public class SeasonState
    {
        public List<Team> Teams = new List<Team>();
        public string UserTeamId;
        public Coach Coach = new Coach();
        public int CurrentRound;
        public int LosingStreak;
        public int WinningStreak;
        // Minutos jogados na temporada, por id de jogador (ausente = 0).
        public Dictionary<string, int> MinutesThisSeason = new Dictionary<string, int>();
        // Última rodada em que cada evento saiu, por id de evento.
        public Dictionary<string, int> EventLastRound = new Dictionary<string, int>();

        public Team UserTeam
        {
            get
            {
                foreach (var t in Teams) if (t.Id == UserTeamId) return t;
                return null;
            }
        }
    }
}
