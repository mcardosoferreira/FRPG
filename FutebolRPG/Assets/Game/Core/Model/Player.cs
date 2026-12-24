using System;
using System.Collections.Generic;

namespace Game.Core
{
    public class Player
    {
        public const int MinAttr = 1, MaxAttr = 20;
        public const int MinMeter = 0, MaxMeter = 100;

        public string Id;
        public string Name;
        public int Age;
        public Position Position;
        // Qual imagem (cabeça) é a do jogador, de 1 a FaceAssigner.FaceCount. 0 = ainda sem imagem (save antigo).
        public int FaceId;
        public Dictionary<Attr, int> Attributes = new Dictionary<Attr, int>();
        public int Level = 1;
        public int Xp;
        public int PotentialLevel;
        public List<string> TraitIds = new List<string>();
        public int Morale = 70;
        public int Fatigue;
        public bool IsYouth;
        public Attr? TrainingFocus;
        // Ofertas de traço ainda não escolhidas (cada oferta = lista de ids de traço).
        public List<List<string>> PendingTraitOffers = new List<List<string>>();

        public int GetAttr(Attr a) => Attributes.TryGetValue(a, out var v) ? v : 0;

        // Atributo sempre fica entre 1 e 20.
        public void AddAttr(Attr a, int delta)
        {
            Attributes[a] = Math.Max(MinAttr, Math.Min(MaxAttr, GetAttr(a) + delta));
        }

        // Moral e fadiga sempre ficam entre 0 e 100.
        public void AddMorale(int delta) => Morale = Math.Max(MinMeter, Math.Min(MaxMeter, Morale + delta));
        public void AddFatigue(int delta) => Fatigue = Math.Max(MinMeter, Math.Min(MaxMeter, Fatigue + delta));
    }
}
