using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Tela do técnico: atributos, pontos de habilidade e as árvores dos dois ramos.
    // CanUnlock e BlockedReason são calculados aqui, SEM chamar CoachService.Unlock
    // (comprar de verdade muda o estado). Um teste confere que batem com o Core.
    public class CoachViewModel
    {
        public class Node
        {
            public string Id, Name, Description;
            public int Cost;
            // Nome da habilidade anterior do ramo (null na primeira).
            public string RequiresName;
            public bool Unlocked, CanUnlock;
            // null quando dá para comprar.
            public string BlockedReason;
        }

        public class Branch
        {
            public string Name;
            // Na ordem de pré-requisito: cada nó vem depois do que ele exige.
            public List<Node> Nodes = new List<Node>();
        }

        public int Tatica, Carisma, LeituraDeJogo, SkillPoints, ActionPointsPerMatch, TrainingSlots;
        public List<Branch> Branches = new List<Branch>();

        static readonly string[] BranchNames = { "Motivador", "Estrategista" };

        public static CoachViewModel From(GameSession g)
        {
            var c = g.State.Coach;
            var vm = new CoachViewModel
            {
                Tatica = c.Tatica,
                Carisma = c.Carisma,
                LeituraDeJogo = c.LeituraDeJogo,
                SkillPoints = c.SkillPoints,
                ActionPointsPerMatch = CoachService.ActionPointsFor(c, g.Data),
                TrainingSlots = CoachService.TrainingSlotsFor(c, g.Data),
            };
            foreach (var name in BranchNames)
                vm.Branches.Add(BuildBranch(name, g));
            return vm;
        }

        static Branch BuildBranch(string name, GameSession g)
        {
            var branch = new Branch { Name = name };
            var pending = g.Data.Skills.Values.Where(s => s.Branch == name).ToList();
            var placed = new HashSet<string>();
            // Põe um nó só depois do que ele exige. Se um dado estiver quebrado (pré-requisito
            // que não existe no ramo), o que sobrar entra no fim em vez de sumir.
            while (pending.Count > 0)
            {
                var next = pending.FirstOrDefault(s => string.IsNullOrEmpty(s.RequiresId) || placed.Contains(s.RequiresId))
                           ?? pending[0];
                pending.Remove(next);
                placed.Add(next.Id);
                branch.Nodes.Add(MakeNode(next, g));
            }
            return branch;
        }

        static Node MakeNode(SkillDef s, GameSession g)
        {
            var c = g.State.Coach;
            // Mesma ordem de checagem do CoachService.Unlock.
            UnlockResult result;
            if (c.UnlockedSkillIds.Contains(s.Id)) result = UnlockResult.AlreadyUnlocked;
            else if (!string.IsNullOrEmpty(s.RequiresId) && !c.UnlockedSkillIds.Contains(s.RequiresId)) result = UnlockResult.MissingRequirement;
            else if (c.SkillPoints < s.Cost) result = UnlockResult.NotEnoughPoints;
            else result = UnlockResult.Ok;

            string requires = null;
            if (!string.IsNullOrEmpty(s.RequiresId) && g.Data.Skills.TryGetValue(s.RequiresId, out var req)) requires = req.Name;
            return new Node
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                Cost = s.Cost,
                RequiresName = requires,
                Unlocked = result == UnlockResult.AlreadyUnlocked,
                CanUnlock = result == UnlockResult.Ok,
                BlockedReason = result == UnlockResult.Ok ? null : Texts.Unlock(result),
            };
        }
    }
}
