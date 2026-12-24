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
        public void Andar(Vetor alvo, double passo, double ritmo = 1, bool parar = false)
        {
            var falta = alvo - Posicao;
            double rapidez = Maxima * ritmo;
            if (parar) rapidez = Math.Min(rapidez, Math.Min(falta.Tamanho / passo, 0.9 * Math.Sqrt(2 * Aceleracao * falta.Tamanho)));
            var desejada = falta.Tamanho < 0.05 ? new Vetor(0, 0) : falta.Direcao * rapidez;
            var mudanca = desejada - Velocidade;
            double limite = Aceleracao * passo;
            var nova = mudanca.Tamanho <= limite ? desejada : Velocidade + mudanca.Direcao * limite;
            Posicao += (Velocidade + nova) * (passo / 2);
            Velocidade = nova;
        }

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
