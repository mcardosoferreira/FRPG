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
        // O lateral fica na linha do volante: são cinco linhas iguais, para caber o cartão com os atributos.
        public static float LineY(Position p)
        {
            switch (p)
            {
                case Position.GOL: return 0.90f;
                case Position.ZAG: return 0.70f;
                case Position.LAT: return 0.50f;
                case Position.VOL: return 0.50f;
                case Position.MEI: return 0.30f;
                case Position.ATA: return 0.10f;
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

        // ---------- A bola na partida (campo na horizontal) ----------

        // Quantas faixas iguais dividem o comprimento do campo: uma por BallZone.
        const int ZoneBands = 5;
        // Até onde a bola se afasta da linha do meio (na largura), para nunca sair do campo.
        const float BallSpread = 0.3f;
        // Um "vaivém" fixo, de -1 a 1, escolhido pelo minuto: a bola muda de altura sem sorteio.
        static readonly float[] BallWave = { 0f, 0.8f, -0.6f, 0.4f, -1f, 0.6f, -0.3f, 1f, -0.8f, 0.2f };

        // Onde desenhar a bola, de 0 a 1. x: comprimento do campo, 0 = gol do mandante (AreaCasa)
        // e 1 = gol do visitante (AreaFora); cada zona é o centro da sua faixa.
        // y: largura, vem só do minuto (mesmo minuto, mesmo lugar) e fica entre 0.2 e 0.8.
        public static (float x, float y) Ball(BallZone zone, int minute)
        {
            float x = ((int)zone + 0.5f) / ZoneBands;
            int index = ((minute % BallWave.Length) + BallWave.Length) % BallWave.Length; // minuto negativo não quebra
            float y = 0.5f + BallSpread * BallWave[index];
            return (x, y);
        }

        static float X(Position pos, int order, int total)
        {
            if (pos == Position.LAT && total == 2) return order == 0 ? 0.12f : 0.88f;
            // Dois volantes ficam entre os laterais, sem encostar neles.
            if (pos == Position.VOL && total == 2) return order == 0 ? 0.373f : 0.627f;
            return (order + 1f) / (total + 1f);
        }
    }
}
