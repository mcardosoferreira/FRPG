using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Os times para começar uma carreira, do mais forte ao mais fraco.
    public class TeamChoiceViewModel
    {
        public const int MaxStrength = 4;

        public class Row
        {
            public string Name;
            public int Strength; // 1 a MaxStrength
            public string StrengthText;
        }

        public List<Row> Rows = new List<Row>();

        public static TeamChoiceViewModel From(GameData data)
        {
            var vm = new TeamChoiceViewModel();
            for (int i = 0; i < data.Names.TeamNames.Length; i++)
                vm.Rows.Add(new Row
                {
                    Name = data.Names.TeamNames[i],
                    Strength = data.Names.TeamTiers[i],
                    StrengthText = ScreenTexts.Strength(data.Names.TeamTiers[i]),
                });
            vm.Rows = vm.Rows.OrderByDescending(r => r.Strength).ThenBy(r => r.Name, System.StringComparer.Ordinal).ToList();
            return vm;
        }
    }
}
