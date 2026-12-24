using System;

namespace FutebolRPG.Prototipo
{
    public class Corredor
    {
        public Vetor Posicao, Velocidade;
        public readonly double Maxima, Aceleracao;

        public Corredor(Vetor posicao, int fisico, Ajustes a)
        {
            Posicao = posicao; Maxima = a.Velocidade(fisico); Aceleracao = a.Aceleracao(fisico);
        }

        // Muda a velocidade na direção do alvo, até onde a aceleração deixa, e anda um passo.
        // parar: freia a tempo de ficar no alvo; sem isso, passa por ele correndo.
        public void Andar(Vetor alvo, double passo, double ritmo = 1, bool parar = false, double giro = 1)
        {
            var falta = alvo - Posicao;
            double rapidez = Maxima * ritmo;
            if (parar) rapidez = Math.Min(rapidez, Math.Min(falta.Tamanho / passo, 0.9 * Math.Sqrt(2 * Aceleracao * falta.Tamanho)));
            var desejada = falta.Tamanho < 0.05 ? new Vetor(0, 0) : falta.Direcao * rapidez;
            var mudanca = desejada - Velocidade;
            double limite = Aceleracao * giro * passo;
            var nova = mudanca.Tamanho <= limite ? desejada : Velocidade + mudanca.Direcao * limite;
            // O giro só ajuda a frear e a virar: ganhar velocidade continua no ritmo normal.
            double teto = Velocidade.Tamanho + Aceleracao * passo;
            if (giro > 1 && nova.Tamanho > teto) nova = nova.Direcao * teto;
            Posicao += (Velocidade + nova) * (passo / 2);
            Velocidade = nova;
        }

        // Quantos metros ele avança na direção do ponto neste tempo, saindo com a velocidade que já tem.
        public double Avanca(Vetor ponto, double tempo)
        {
            if (tempo <= 0) return 0;
            double v = Velocidade.Escalar((ponto - Posicao).Direcao), acelerando = (Maxima - v) / Aceleracao;
            if (tempo <= acelerando) return v * tempo + Aceleracao * tempo * tempo / 2;
            return v * acelerando + Aceleracao * acelerando * acelerando / 2 + Maxima * (tempo - acelerando);
        }

        // Com a velocidade que já tem, só alcança a tempo o que estiver neste círculo: quem corre de lado precisa virar.
        public bool Consegue(Vetor ponto, double tempo, double folga, double giro = 1)
            => tempo >= 0 && (ponto - (Posicao + Velocidade * tempo)).Tamanho <= folga + Aceleracao * giro * tempo * tempo / 2;

        // Tempo previsto para chegar a menos de "folga" metros do ponto: acelera até a máxima e mantém.
        // Só conta a velocidade na direção do ponto; quem corre para o outro lado precisa frear antes.
        // ritmo: fração da velocidade máxima, para quem corre com a bola. A arrancada é a mesma, como em Andar.
        public double TempoAte(Vetor ponto, double folga, double ritmo = 1)
        {
            var falta = ponto - Posicao;
            double d = falta.Tamanho - folga;
            if (d <= 0) return 0;
            double maxima = Maxima * ritmo, v = Math.Min(maxima, Velocidade.Escalar(falta.Direcao));
            double acelerando = (maxima * maxima - v * v) / (2 * Aceleracao);
            if (d <= acelerando) return (Math.Sqrt(v * v + 2 * Aceleracao * d) - v) / Aceleracao;
            return (maxima - v) / Aceleracao + (d - acelerando) / maxima;
        }
    }

    // Bola rasteira: anda em linha reta e perde velocidade até parar.
    public class Bola
    {
        readonly Vetor _origem, _direcao;
        readonly double _forca, _freio;

        public Bola(Vetor origem, Vetor direcao, double forca, double freio)
        {
            _origem = origem; _direcao = direcao; _forca = forca; _freio = freio;
        }

        public double Parada => _forca / _freio; // segundos até parar

        public Vetor Em(double t)
        {
            if (t > Parada) t = Parada;
            return _origem + _direcao * (_forca * t - _freio * t * t / 2);
        }

        public static double ForcaPara(double distancia, double chegada, double freio)
            => Math.Sqrt(chegada * chegada + 2 * freio * distancia);
    }
}
