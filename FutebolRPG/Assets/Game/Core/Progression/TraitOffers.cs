using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Ofertas de traço ao subir de nível.
    public static class TraitOffers
    {
        // Traço elegível = posição compatível, jogador ainda não tem, e nenhum dos dois lados se exclui
        // (nem o que o jogador já tem exclui o candidato, nem o candidato exclui o que ele tem).
        // Ordenado por id para o sorteio não depender da ordem do Dictionary.
        // Público só para leitura: a interface usa para marcar quais opções de uma oferta ainda valem.
        public static List<string> Eligible(Player p, GameData data)
        {
            var owned = p.TraitIds.Where(id => data.Traits.ContainsKey(id)).Select(id => data.Traits[id]).ToList();
            return data.Traits.Values
                .Where(t => Array.IndexOf(t.Positions, p.Position) >= 0
                            && !p.TraitIds.Contains(t.Id)
                            && !owned.Any(o => Excludes(o, t.Id) || Excludes(t, o.Id)))
                .Select(t => t.Id)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();
        }

        static bool Excludes(TraitDef t, string otherId)
            => t.ExcludesTraitIds != null && Array.IndexOf(t.ExcludesTraitIds, otherId) >= 0;

        // Oferta do jogo: até TraitOfferSize (tuning.json) traços distintos.
        public static List<string> Create(Player p, GameData data, IRandom rng)
            => Create(p, data, rng, data.Tuning.TraitOfferSize);

        // Sorteia até 'count' traços distintos. Com menos elegíveis, a oferta é menor; com 0, vazia.
        public static List<string> Create(Player p, GameData data, IRandom rng, int count)
        {
            var pool = Eligible(p, data);
            var offer = new List<string>();
            while (offer.Count < count && pool.Count > 0)
            {
                int i = rng.Next(0, pool.Count);
                offer.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return offer;
        }

        // Escolhe um traço de uma oferta pendente: o jogador o recebe e a oferta some.
        public static void Choose(Player p, int offerIndex, string traitId)
        {
            if (offerIndex < 0 || offerIndex >= p.PendingTraitOffers.Count)
                throw new ArgumentException("Oferta inexistente: " + offerIndex);
            var offer = p.PendingTraitOffers[offerIndex];
            if (!offer.Contains(traitId))
                throw new ArgumentException("Traço fora da oferta: " + traitId);
            if (p.TraitIds.Contains(traitId))
                throw new ArgumentException("Jogador já tem o traço: " + traitId);
            p.TraitIds.Add(traitId);
            p.PendingTraitOffers.RemoveAt(offerIndex);
        }
    }
}
