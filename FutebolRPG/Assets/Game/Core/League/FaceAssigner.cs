using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>
    /// Escolhe a imagem (cabeça) de cada jogador. Dentro de um time ninguém repete enquanto houver imagem livre;
    /// times diferentes usam as mesmas imagens. Usa um gerador próprio, então não muda nenhum outro sorteio do jogo.
    /// </summary>
    public static class FaceAssigner
    {
        // Quantas imagens existem (Game/UI/Faces/rosto-01.png a rosto-23.png).
        public const int FaceCount = 23;
        // As imagens estão em ordem de idade aparente: jovens até a 7, adultos até a 16, veteranos daí em diante.
        static readonly int[] AgeGroupEnds = { 7, 16, FaceCount };

        // Só mexe em quem ainda não tem imagem: serve para a carreira nova e para um save anterior às imagens.
        public static void FillMissing(IReadOnlyList<Team> teams, ulong seed)
        {
            for (int i = 0; i < teams.Count; i++)
                FillMissing(teams[i], new XorShiftRandom(unchecked(seed + (ulong)i)));
        }

        static void FillMissing(Team team, IRandom rng)
        {
            var missing = team.Squad.Where(p => !IsValid(p.FaceId)).ToList();
            if (missing.Count == 0) return;

            var taken = new HashSet<int>(team.Squad.Select(p => p.FaceId));
            var free = new List<int>();
            int start = 1;
            foreach (int end in AgeGroupEnds)
            {
                var group = Enumerable.Range(start, end - start + 1).Where(f => !taken.Contains(f)).ToList();
                Shuffle(group, rng);
                free.AddRange(group);
                start = end + 1;
            }
            // Mais jogadores do que imagens livres: as imagens recomeçam.
            if (free.Count == 0) free.AddRange(Enumerable.Range(1, FaceCount));

            // Os mais novos ficam com as imagens mais jovens.
            var byAge = missing.OrderBy(p => p.Age).ToList();
            for (int i = 0; i < byAge.Count; i++) byAge[i].FaceId = free[i % free.Count];
        }

        static bool IsValid(int faceId) => faceId >= 1 && faceId <= FaceCount;

        static void Shuffle(List<int> list, IRandom rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
