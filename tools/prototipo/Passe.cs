using System;
using System.Collections.Generic;
using Game.Core;

namespace FutebolRPG.Prototipo
{
    public enum Fim { Completo, Interceptado, Saiu, Solta }

    // Para onde o jogador corre e por quê: o ponto em que espera alcançar a bola.
    public struct Plano
    {
        public Vetor Ponto;
        public double Bola;    // quando a bola passa ali, contado do toque
        public double Jogador; // quando ele chega ali, contado do toque
        public bool Alcanca;   // false = a bola passa antes; ele corre para onde ela vai parar
    }

    // A situação num instante, para mostrar e para depurar.
    public struct Quadro
    {
        public double Tempo;
        public Vetor Bola, Recebedor, Marcador;
        public Plano PlanoRecebedor, PlanoMarcador;
    }

    public class Resultado
    {
        public Fim Fim;
        public double Tempo;
        public double Desvio;      // metros entre o alvo e onde a bola passou na altura dele
        public double ErroDeForca; // fração: 0,1 = saiu 10% mais forte
        public List<Quadro> Quadros;
    }

    // Um passe rasteiro para o pé do recebedor, com um marcador por perto.
    // O sorteio só entra no toque. Depois, fica com a bola quem chegar primeiro.
    public static class SimuladorDePasse
    {
        const double PassoDaBusca = 0.05; // de quanto em quanto tempo o jogador examina o caminho da bola

        public static Resultado Simular(Cena cena, Ajustes a, IRandom rng, bool gravar = false)
        {
            // Os dois sorteios são sempre feitos, nesta ordem: com a mesma semente, mudar um atributo
            // mantém a mesma sorte, e a diferença no resultado vem só do atributo.
            double lado = Normal(rng) * a.Desvio(cena.Passe);
            double forca = Normal(rng) * a.ErroDeForca(cena.Passe);

            var reto = cena.Recebedor - cena.Passador;
            double distancia = reto.Tamanho;
            var direcao = (reto.Direcao + reto.Direcao.Lado * lado).Direcao;
            double ideal = Bola.ForcaPara(distancia, a.VelocidadeNaChegada, a.FreioDaBola);
            var bola = new Bola(cena.Passador, direcao, ideal * Math.Max(0.1, 1 + forca), a.FreioDaBola);

            var recebedor = new Corredor(cena.Recebedor, cena.FisicoRecebedor, a);
            var marcador = new Corredor(cena.Marcador, cena.FisicoMarcador, a);
            var r = new Resultado { Fim = Fim.Solta, Desvio = Math.Abs(lado) * distancia, ErroDeForca = forca };
            if (gravar) r.Quadros = new List<Quadro>();

            int passos = (int)Math.Ceiling(a.TempoMaximo / a.Passo);
            for (int i = 0; i < passos; i++)
            {
                double t = i * a.Passo;
                var planoR = Planejar(recebedor, bola, t, a);
                var planoM = Planejar(marcador, bola, t, a);
                Vetor b0 = bola.Em(t), r0 = recebedor.Posicao, m0 = marcador.Posicao;
                if (gravar) r.Quadros.Add(new Quadro { Tempo = t, Bola = b0, Recebedor = r0, Marcador = m0, PlanoRecebedor = planoR, PlanoMarcador = planoM });

                if (t + 1e-9 >= a.Reacao)
                {
                    recebedor.Andar(planoR.Ponto, a.Passo);
                    marcador.Andar(planoM.Ponto, a.Passo);
                }
                var b1 = bola.Em(t + a.Passo);
                Vetor r1 = recebedor.Posicao, m1 = marcador.Posicao;

                // Em que parte do passo (0 a 1) cada coisa acontece; infinito = não acontece.
                double chegaR = Contato(r0 - b0, r1 - b1, a.Alcance);
                double chegaM = Contato(m0 - b0, m1 - b1, a.Alcance);
                double sai = Saida(b0, b1, a);
                double primeiro = Math.Min(sai, Math.Min(chegaR, chegaM));
                if (primeiro > 1) continue;

                // Chegada exatamente igual: a bola fica com quem já era o dono do passe.
                r.Fim = primeiro == chegaR ? Fim.Completo : primeiro == chegaM ? Fim.Interceptado : Fim.Saiu;
                r.Tempo = t + primeiro * a.Passo;
                if (gravar)
                    r.Quadros.Add(new Quadro { Tempo = r.Tempo, Bola = b0 + (b1 - b0) * primeiro, Recebedor = r0 + (r1 - r0) * primeiro,
                                               Marcador = m0 + (m1 - m0) * primeiro, PlanoRecebedor = planoR, PlanoMarcador = planoM });
                return r;
            }
            r.Tempo = passos * a.Passo;
            return r;
        }

        // O primeiro ponto do caminho da bola a que o jogador chega antes dela, ou junto.
        static Plano Planejar(Corredor c, Bola bola, double agora, Ajustes a)
        {
            double espera = Math.Max(0, a.Reacao - agora);
            for (int k = 0; agora + k * PassoDaBusca < bola.Parada; k++)
            {
                double t = agora + k * PassoDaBusca;
                var ponto = bola.Em(t);
                double chega = agora + espera + c.TempoAte(ponto, a.Alcance);
                if (chega <= t) return new Plano { Ponto = ponto, Bola = t, Jogador = chega, Alcanca = true };
            }
            var fim = bola.Em(bola.Parada);
            return new Plano { Ponto = fim, Bola = bola.Parada, Jogador = agora + espera + c.TempoAte(fim, a.Alcance), Alcanca = false };
        }

        // Quando a distância entre jogador e bola cai para o alcance, com os dois andando reto dentro do passo.
        internal static double Contato(Vetor antes, Vetor depois, double alcance)
        {
            double c = antes.Escalar(antes) - alcance * alcance;
            if (c <= 0) return 0;
            var anda = depois - antes;
            double a = anda.Escalar(anda), b = antes.Escalar(anda);
            double delta = b * b - a * c;
            if (a < 1e-12 || b >= 0 || delta < 0) return double.PositiveInfinity;
            double s = (-b - Math.Sqrt(delta)) / a;
            return s <= 1 ? s : double.PositiveInfinity;
        }

        internal static double Saida(Vetor antes, Vetor depois, Ajustes a)
        {
            double Cruza(double p, double q, double max)
                => q < 0 ? p / (p - q) : q > max ? (max - p) / (q - p) : double.PositiveInfinity;
            return Math.Min(Cruza(antes.X, depois.X, a.CampoX), Cruza(antes.Y, depois.Y, a.CampoY));
        }

        // Número em torno de 0, com desvio padrão 1. Soma de 12 sorteios: evita logaritmo e cosseno.
        internal static double Normal(IRandom rng)
        {
            double soma = -6;
            for (int i = 0; i < 12; i++) soma += rng.NextDouble();
            return soma;
        }
    }
}
