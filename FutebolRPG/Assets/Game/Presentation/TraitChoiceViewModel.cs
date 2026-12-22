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
        public string NoneAvailableText = ScreenTexts.NoTraitAvailable;
        public string NotFoundText = ScreenTexts.TraitOfferNotFound;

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

        // Posições das ofertas do jogador em que ainda dá para escolher algo. Uma oferta sem nenhuma
        // opção válida continua pendente no Core, mas não leva a lugar nenhum: fica fora das rotas e contagens.
        public static List<int> LiveOffers(GameSession g, Player p)
        {
            var vivas = new List<int>();
            if (p.PendingTraitOffers.Count == 0) return vivas;
            var elegiveis = TraitOffers.Eligible(p, g.Data);
            for (int i = 0; i < p.PendingTraitOffers.Count; i++)
                if (p.PendingTraitOffers[i].Any(elegiveis.Contains)) vivas.Add(i);
            return vivas;
        }

        // Quantas ofertas vivas o elenco do usuário tem.
        public static int LiveOfferCount(GameSession g) => g.UserTeam.Squad.Sum(p => LiveOffers(g, p).Count);

        // A primeira oferta viva do elenco (ordem do elenco), ou null se não há nenhuma.
        public static TraitChoiceTarget FirstPending(GameSession g)
        {
            foreach (var p in g.UserTeam.Squad)
            {
                var vivas = LiveOffers(g, p);
                if (vivas.Count > 0) return new TraitChoiceTarget { PlayerId = p.Id, OfferIndex = vivas[0] };
            }
            return null;
        }

        // A primeira oferta viva deste jogador, ou null (jogador inexistente ou sem oferta viva).
        public static TraitChoiceTarget FirstPending(GameSession g, string playerId)
        {
            var p = playerId == null ? null : g.UserTeam.Find(playerId);
            if (p == null) return null;
            var vivas = LiveOffers(g, p);
            return vivas.Count == 0 ? null : new TraitChoiceTarget { PlayerId = p.Id, OfferIndex = vivas[0] };
        }
    }
}
