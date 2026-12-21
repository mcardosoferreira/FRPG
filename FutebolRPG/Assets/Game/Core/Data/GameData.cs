using System.Collections.Generic;

namespace Game.Core
{
    public class GameData
    {
        public Dictionary<string, TraitDef> Traits = new Dictionary<string, TraitDef>();
        public List<SynergyDef> Synergies = new List<SynergyDef>();
        public List<EventDef> Events = new List<EventDef>();
        public Dictionary<string, SkillDef> Skills = new Dictionary<string, SkillDef>();
        public Dictionary<string, OrderDef> Orders = new Dictionary<string, OrderDef>();
        public Dictionary<string, FormationDef> Formations = new Dictionary<string, FormationDef>();
        public Tuning Tuning;
        public BalanceTargets Targets;
        public NamePool Names;
    }
}
