using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Lista do elenco do usuário. Só lê o estado.
    public class SquadViewModel
    {
        public class Row
        {
            public string Id, Name, PositionShort;
            public int Age, Level, Morale, Fatigue;
            public bool IsYouth, IsStarter, HasPendingOffer;
            // Os 3 maiores atributos, ex.: "Fin 14 · Dri 12 · Fís 11".
            public string KeyAttrs;
            public List<string> TraitNames = new List<string>();
        }

        public List<Row> Rows = new List<Row>();

        public static SquadViewModel From(GameSession g)
        {
            var team = g.UserTeam;
            var vm = new SquadViewModel();
            // OrderBy é estável: quem empata mantém a ordem do elenco.
            foreach (var p in team.Squad.OrderBy(p => (int)p.Position).ThenByDescending(p => p.Level))
            {
                vm.Rows.Add(new Row
                {
                    Id = p.Id,
                    Name = p.Name,
                    PositionShort = Texts.PositionShort(p.Position),
                    Age = p.Age,
                    Level = p.Level,
                    IsYouth = p.IsYouth,
                    Morale = p.Morale,
                    Fatigue = p.Fatigue,
                    IsStarter = team.LineupIds.Contains(p.Id),
                    KeyAttrs = KeyAttrsText(p),
                    TraitNames = p.TraitIds.Select(id => g.Data.Traits.TryGetValue(id, out var t) ? t.Name : id).ToList(),
                    HasPendingOffer = TraitChoiceViewModel.LiveOffers(g, p).Count > 0,
                });
            }
            return vm;
        }

        // Os 3 maiores atributos da posição; empate: ordem do enum (OrderBy é estável).
        static string KeyAttrsText(Player p)
        {
            var top = PlayerSheetViewModel.AttrsOf(p.Position)
                .OrderByDescending(p.GetAttr)
                .Take(3)
                .Select(a => Texts.AttrShort(a) + " " + p.GetAttr(a));
            return string.Join(" · ", top);
        }
    }
}
