using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Onde cada slot da formação fica no campo (coordenadas de 0 a 1, tela do campo vertical).
    // x: 0 = esquerda, 1 = direita. y: 0 = gol adversário (topo), 1 = nosso gol (fundo).
    // São números visuais, não de jogo: ficam todos aqui, num lugar só.
    public static class PitchLayout
    {
        // A altura (y) de cada posição: o goleiro é o mais fundo e o atacante o mais à frente.
        // O lateral fica um pouco mais à frente do zagueiro.
        public static float LineY(Position p)
        {
            switch (p)
            {
                case Position.GOL: return 0.90f;
                case Position.ZAG: return 0.74f;
                case Position.LAT: return 0.66f;
                case Position.VOL: return 0.54f;
                case Position.MEI: return 0.38f;
                case Position.ATA: return 0.16f;
                default: return 0.5f;
            }
        }

        // Um ponto por slot, na mesma ordem. Quem joga na mesma posição se espalha pela largura,
        // na ordem em que aparece na formação (o primeiro fica à esquerda). Dois laterais vão para as pontas.
        public static List<(float x, float y)> Points(IReadOnlyList<Position> slots)
        {
            var points = new List<(float x, float y)>();
            for (int i = 0; i < slots.Count; i++)
            {
                var pos = slots[i];
                int total = slots.Count(p => p == pos);
                int order = slots.Take(i).Count(p => p == pos); // quantos iguais vieram antes
                points.Add((X(pos, order, total), LineY(pos)));
            }
            return points;
        }

        static float X(Position pos, int order, int total)
        {
            if (pos == Position.LAT && total == 2) return order == 0 ? 0.10f : 0.90f;
            return (order + 1f) / (total + 1f);
        }
    }
}
