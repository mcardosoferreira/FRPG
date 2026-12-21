using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Treino da semana. Mexe só no rascunho (Assignments); quem confirma é a tela,
    // com g.SetTraining(ToPlan()) + g.ApplyTraining().
    public class TrainingViewModel
    {
        public class Row
        {
            public string Id, Name, PositionShort;
            public int Level, Fatigue;
            // Os atributos que o jogador pode treinar (os da posição dele).
            public List<Attr> Options = new List<Attr>();
        }

        readonly GameSession g;
        readonly Dictionary<string, Attr> assignments = new Dictionary<string, Attr>();

        public int Slots => CoachService.TrainingSlotsFor(g.State.Coach, g.Data);
        public IReadOnlyDictionary<string, Attr> Assignments => assignments;


        // O treino desta semana já foi aplicado (ou a temporada acabou): nada mais muda.
        public bool Done => g.State.TrainingDoneThisWeek || g.IsSeasonOver;
        public TrainingViewModel(GameSession g)
        {
            this.g = g;
        }

        // Os jogadores com nível e fadiga de AGORA: lido da sessão a cada chamada, para a lista
        // não ficar velha depois que o treino é aplicado.
        public List<Row> Rows => g.UserTeam.Squad.Select(p => new Row
        {
            Id = p.Id,
            Name = p.Name,
            PositionShort = Texts.PositionShort(p.Position),
            Level = p.Level,
            Fatigue = p.Fatigue,
            Options = PlayerSheetViewModel.AttrsOf(p.Position).ToList(),
        }).ToList();

        // Pode clicar neste foco do jogador? Com o treino feito, nada mexe. Quem já está com
        // este foco pode sair; senão precisa caber (vaga livre) e o atributo ser da posição.
        public bool CanToggle(string playerId, Attr focus)
        {
            if (FrozenReason() != null) return false;
            if (assignments.TryGetValue(playerId, out var atual) && atual == focus) return true;
            var p = g.UserTeam.Find(playerId);
            return p != null && CanAssign(playerId, out _) && PlayerSheetViewModel.AttrsOf(p.Position).Contains(focus);
        }

        const string FullReason = "Todas as vagas estão ocupadas.";

        // Aviso para a tela mostrar: por que o treino não muda ou por que não cabe mais ninguém (null = nada a avisar).
        public string Note => FrozenReason() ?? (assignments.Count >= Slots ? FullReason : null);

        // Por que não dá para mexer no treino (null = dá).
        string FrozenReason()
        {
            if (g.State.TrainingDoneThisWeek) return "O treino desta semana já foi feito.";
            if (g.IsSeasonOver) return "A temporada acabou.";
            return null;
        }

        // Pode pôr esse jogador no treino? Quem já está nele pode trocar de foco mesmo com tudo cheio.
        public bool CanAssign(string playerId, out string reason)
        {
            reason = FrozenReason();
            if (reason != null) return false;
            if (g.UserTeam.Find(playerId) == null)
            {
                reason = "Jogador fora do elenco.";
                return false;
            }
            if (!assignments.ContainsKey(playerId) && assignments.Count >= Slots)
            {
                reason = FullReason;
                return false;
            }
            return true;
        }

        // Recusado (sem vaga, treino feito, atributo que a posição não treina): não muda nada.
        public void Assign(string playerId, Attr focus)
        {
            if (!CanAssign(playerId, out _)) return;
            var p = g.UserTeam.Find(playerId);
            if (!PlayerSheetViewModel.AttrsOf(p.Position).Contains(focus)) return;
            assignments[playerId] = focus;
        }

        public void Remove(string playerId)
        {
            if (FrozenReason() != null) return;
            assignments.Remove(playerId);
        }

        // Treino automático: troca o rascunho pelo plano da IA.
        public void Auto()
        {
            if (FrozenReason() != null) return;
            assignments.Clear();
            foreach (var par in AiManager.AutoTrainingPlan(g.UserTeam, Slots).Assignments)
                assignments[par.Key] = par.Value;
        }

        public bool CanConfirm => FrozenReason() == null;
        public string ConfirmBlockedReason => FrozenReason();

        public TrainingPlan ToPlan() => new TrainingPlan { Assignments = new Dictionary<string, Attr>(assignments) };
    }
}
