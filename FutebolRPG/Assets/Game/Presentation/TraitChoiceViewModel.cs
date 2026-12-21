using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Qual oferta de traço a tela de escolha abre: o jogador e a posição da oferta na lista dele.
    public sealed class TraitChoiceTarget
    {
        public string PlayerId;
        public int OfferIndex;
    }

    // Uma oferta de traço (3 cartas). Só lê o estado; a escolha é feita com GameSession.ChooseTrait.
    public class TraitChoiceViewModel
    {
        public class Option
        {
            public string TraitId, Name, Description, PositionsText;
            // false = o jogador não pode mais receber este traço (ganhou outro que o exclui, ou já o tem).
            public bool Eligible;
        }

        // false se o jogador ou a oferta não existem mais (a tela mostra NotFoundText e deixa sair).
        public bool Found;
        public string PlayerName = "";
        public List<Option> Options = new List<Option>();
        // Nenhuma opção vale agora (ou a oferta veio vazia). A oferta continua pendente.
        public bool NoneAvailable;
        public string NoneAvailableText = "Nenhum traço disponível para ele agora";
        public string NotFoundText = "Oferta de traço não encontrada.";

        public static TraitChoiceViewModel From(GameSession g, string playerId, int offerIndex)
        {
            var vm = new TraitChoiceViewModel();
            var p = playerId == null ? null : g.UserTeam.Find(playerId);
            if (p == null || offerIndex < 0 || offerIndex >= p.PendingTraitOffers.Count) return vm;

            vm.Found = true;
            vm.PlayerName = p.Name;
            var elegiveis = TraitOffers.Eligible(p, g.Data);
            foreach (var id in p.PendingTraitOffers[offerIndex])
            {
                if (!g.Data.Traits.TryGetValue(id, out var def)) continue; // traço que não existe mais nos dados
                vm.Options.Add(new Option
                {
                    TraitId = id,
                    Name = def.Name,
                    Description = def.Description,
                    PositionsText = string.Join(", ", def.Positions.Select(Texts.Position)),
                    Eligible = elegiveis.Contains(id),
                });
            }
            vm.NoneAvailable = !vm.Options.Any(o => o.Eligible);
            return vm;
        }

        // A primeira oferta pendente do elenco (ordem do elenco), ou null se não há nenhuma.
        public static TraitChoiceTarget FirstPending(GameSession g)
        {
            foreach (var p in g.UserTeam.Squad)
                if (p.PendingTraitOffers.Count > 0)
                    return new TraitChoiceTarget { PlayerId = p.Id, OfferIndex = 0 };
            return null;
        }
    }
}
