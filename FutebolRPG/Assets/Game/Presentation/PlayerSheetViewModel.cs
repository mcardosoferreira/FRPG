using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Ficha de um jogador. Só lê o estado.
    public class PlayerSheetViewModel
    {
        public class AttrLine { public Attr Attr; public string Name; public int Value; }
        public class TraitLine { public string Name, Description; }

        public string Id, Name, PositionName;
        public int Age, Morale, Fatigue;
        public bool IsYouth;
        public List<AttrLine> Attributes = new List<AttrLine>();
        public int Level, Xp;
        // XP total para o próximo nível; 0 se já está no potencial (não sobe mais).
        public int XpForNext;
        public int PotentialLevel;
        public List<TraitLine> Traits = new List<TraitLine>();
        // O "histórico" da v1: o que o jogador ganhou nesta temporada (não há log de XP por rodada).
        public int LevelsThisSeason;
        public List<string> TraitsThisSeason = new List<string>();
        // Ofertas de traço que o jogador ainda não escolheu e que têm opção válida.
        public int PendingTraitOffers;
        public bool HasPendingOffers => PendingTraitOffers > 0;

        // Os 6 atributos que importam para a posição: goleiro usa Reflexo e Posicionamento
        // no lugar de Finalização e Drible. Ordem do enum.
        public static IEnumerable<Attr> AttrsOf(Position pos)
            => ((Attr[])System.Enum.GetValues(typeof(Attr)))
                .Where(a => pos == Position.GOL
                    ? a != Attr.Finalizacao && a != Attr.Drible
                    : a != Attr.Reflexo && a != Attr.Posicionamento);

        // null se o jogador não é do elenco do usuário.
        public static PlayerSheetViewModel From(GameSession g, string playerId)
        {
            var p = g.UserTeam.Find(playerId);
            if (p == null) return null;
            var s = g.State;
            var traitDefs = p.TraitIds.Select(id => g.Data.Traits.TryGetValue(id, out var t) ? t : null);
            int startLevel = s.LevelAtSeasonStart.TryGetValue(p.Id, out var l) ? l : p.Level;
            var startTraits = s.TraitsAtSeasonStart.TryGetValue(p.Id, out var tr) ? tr : new List<string>();

            return new PlayerSheetViewModel
            {
                Id = p.Id,
                Name = p.Name,
                PositionName = Texts.Position(p.Position),
                Age = p.Age,
                Morale = p.Morale,
                Fatigue = p.Fatigue,
                IsYouth = p.IsYouth,
                Attributes = AttrsOf(p.Position)
                    .Select(a => new AttrLine { Attr = a, Name = Texts.Attr(a), Value = p.GetAttr(a) }).ToList(),
                Level = p.Level,
                Xp = p.Xp,
                XpForNext = p.Level >= p.PotentialLevel ? 0 : new ProgressionService(g.Data).XpForLevel(p.Level + 1),
                PotentialLevel = p.PotentialLevel,
                Traits = traitDefs.Where(t => t != null).Select(t => new TraitLine { Name = t.Name, Description = t.Description }).ToList(),
                PendingTraitOffers = TraitChoiceViewModel.LiveOffers(g, p).Count,
                LevelsThisSeason = p.Level - startLevel,
                TraitsThisSeason = p.TraitIds.Where(id => !startTraits.Contains(id))
                    .Select(id => g.Data.Traits.TryGetValue(id, out var t) ? t.Name : id).ToList(),
            };
        }
    }
}
