using System.Collections.Generic;
using Newtonsoft.Json;

namespace Game.Core
{
    // Em que parte da semana a temporada está.
    public enum WeekPhase { Semana, Partida, FimDeTemporada }

    // Tudo o que a temporada precisa para continuar depois de salvar e carregar.
    // Só dados (campos públicos); as regras ficam em GameSession.
    public class SeasonState
    {
        // Versão do formato do save. Mudou o formato? Suba este número; o Load recusa versões que não conhece.
        // 2: elenco de 23 e banco de reservas (BenchIds).
        public const int CurrentSaveVersion = 3;
        // A versão mais antiga que ainda abre. Carreiras com elenco de 18 (versão 1) não abrem mais.
        public const int OldestSaveVersion = 2;
        // Versão gravada no arquivo (GameSession grava ao salvar; save sem versão = desconhecido).
        public int SaveVersion;
        // Ano da temporada. Saves de antes deste campo também são do primeiro ano.
        public const int FirstYear = 2026;
        public int Year = FirstYear;
        public ulong Seed;
        // Estado do gerador aleatório no momento do save (GameSession grava antes de salvar).
        public RandomState Rng = new RandomState();
        public List<Team> Teams = new List<Team>();
        public string UserTeamId;
        public Coach Coach = new Coach();
        // Rodadas do turno e returno; cada rodada é a lista de jogos.
        public List<List<Fixture>> Schedule = new List<List<Fixture>>();
        // Rodadas já jogadas (0 no começo; igual a Schedule.Count no fim).
        public int CurrentRound;
        public LeagueTable Table = new LeagueTable();
        // Eventos da semana que o usuário ainda não resolveu.
        public List<ActiveEvent> PendingEvents = new List<ActiveEvent>();
        // Objetivo da diretoria: terminar entre os N primeiros.
        public int ObjectiveTopN;
        public WeekPhase Phase;
        public int LosingStreak;
        public int WinningStreak;
        // Minutos jogados na temporada, por id de jogador (ausente = 0).
        public Dictionary<string, int> MinutesThisSeason = new Dictionary<string, int>();
        // Última rodada em que cada evento saiu, por id de evento.
        public Dictionary<string, int> EventLastRound = new Dictionary<string, int>();
        // Treino escolhido para esta semana (null = todos descansam).
        public TrainingPlan PendingTraining;
        // O treino (e a recuperação semanal de fadiga) desta semana já foi aplicado?
        // Garante que ele roda uma vez só por semana.
        public bool TrainingDoneThisWeek;
        // Subidas de nível do time do usuário nesta semana antes da partida (treino e eventos).
        // Ficam no save para o pós-jogo mostrar todas, mesmo com save e load no meio da semana.
        public List<LevelUp> WeekLevelUps = new List<LevelUp>();
        // Nível e traços de cada jogador do usuário no início da temporada (para o resumo final).
        public Dictionary<string, int> LevelAtSeasonStart = new Dictionary<string, int>();
        public Dictionary<string, List<string>> TraitsAtSeasonStart = new Dictionary<string, List<string>>();

        // Calculado a partir de Teams; não vai para o save.
        [JsonIgnore]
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
