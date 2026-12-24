using System;
using System.Collections.Generic;
using Game.Core;

namespace FutebolRPG.Prototipo
{
    public enum Acao { Passar, Conduzir, Chutar, Afastar }

    // Uma opção de quem está com a bola.
    public class Opcao
    {
        public Acao Acao;
        public int Para = -1;   // quem recebe o passe
        public Vetor Ponto;     // alvo do passe, da condução ou do chute
        public double Chance;   // de dar certo
        public double Nota;     // valor da opção pelas contas do jogo
        public double Vista;    // a nota que o jogador enxergou, com o engano da Mentalidade
    }

    public class Decisao
    {
        public double Tempo;
        public int Jogador;
        public List<Opcao> Opcoes = new List<Opcao>();
        public int Escolhida;
    }

    // Lista as opções, dá nota a cada uma e escolhe a maior nota vista.
    // Nota = chance × valor se der certo − (1 − chance) × valor para o adversário se der errado.
    public class Avaliador
    {
        // Oito direções de condução; 0,7071 evita seno e cosseno.
        static readonly Vetor[] Direcoes =
        {
            new Vetor(1, 0), new Vetor(0.7071, 0.7071), new Vetor(0.7071, -0.7071), new Vetor(0, 1),
            new Vetor(0, -1), new Vetor(-0.7071, 0.7071), new Vetor(-0.7071, -0.7071), new Vetor(-1, 0),
        };

        readonly AjustesJogo _a;
        readonly Jogador[] _todos;
        public Avaliador(AjustesJogo a, Jogador[] todos) { _a = a; _todos = todos; }

        public Decisao Decidir(Jogador j, double agora, IRandom rng)
        {
            var d = new Decisao { Tempo = agora, Jogador = j.Id };
            foreach (var c in _todos)
                if (c.Time == j.Time && c != j) d.Opcoes.Add(Passe(j, c, agora));
            if (!j.Goleiro)
            {
                foreach (var dir in Direcoes)
                {
                    var ponto = j.Corpo.Posicao + new Vetor(dir.X * Frente(j.Time), dir.Y) * _a.Conducao;
                    if (ponto.X > 1 && ponto.X < _a.CampoX - 1 && ponto.Y > 1 && ponto.Y < _a.CampoY - 1) d.Opcoes.Add(Conducao(j, ponto, agora));
                }
                d.Opcoes.Add(Chute(j));
            }
            for (int i = 0; i < d.Opcoes.Count; i++)
            {
                var o = d.Opcoes[i];
                o.Vista = o.Nota + SimuladorDePasse.Normal(rng) * _a.Engano(j.Ficha.Mentalidade);
                if (o.Vista > d.Opcoes[d.Escolhida].Vista) d.Escolhida = i;
            }
            return d;
        }

        // ---------- Valor do lugar ----------

        public static int Frente(int time) => time == 0 ? 1 : -1;
        public Vetor GolDe(int time) => new Vetor(time == 0 ? 0 : _a.CampoX, _a.CampoY / 2); // o gol que o time defende
        public Vetor GolContra(int time) => GolDe(1 - time);

        public double Valor(Vetor p, int time)
        {
            double faixa = Math.Max(0, ((p - GolContra(time)).Tamanho - 3) / 6);
            int i = Math.Min((int)faixa, _a.Crencas.Length - 2);
            return _a.Crencas[i] + (_a.Crencas[i + 1] - _a.Crencas[i]) * Math.Min(1, faixa - i);
        }

        // Com marcador em cima, o mesmo lugar vale um pouco menos.
        double ValorLivre(Vetor p, int time)
        {
            double perto = 6;
            foreach (var j in _todos) if (j.Time != time) perto = Math.Min(perto, (j.Corpo.Posicao - p).Tamanho);
            return Valor(p, time) * (1 - _a.PesoDoEspaco * (1 - perto / 6));
        }

        // Chance de um erro com desvio padrão 1 ficar abaixo de x. Imita a curva normal usando só raiz.
        static double Curva(double x) { x *= 0.8; return 0.5 * (1 + x / Math.Sqrt(Math.Sqrt(1 + x * x * x * x))); }

        double Nota(double chance, Vetor ponto, int time)
            => chance * ValorLivre(ponto, time) - (1 - chance) * Valor(ponto, 1 - time);

        // ---------- Opções ----------

        Opcao Passe(Jogador j, Jogador c, double agora)
        {
            // Mira um pouco à frente de quem está correndo.
            var de = j.Corpo.Posicao;
            var ponto = c.Corpo.Posicao + c.Corpo.Velocidade * 0.5;
            ponto = new Vetor(Math.Max(1, Math.Min(_a.CampoX - 1, ponto.X)), Math.Max(1, Math.Min(_a.CampoY - 1, ponto.Y)));
            double chance = ChanceDoPasse(j, c, de, ponto, agora);
            return new Opcao { Acao = Acao.Passar, Para = c.Id, Ponto = ponto, Chance = chance, Nota = Nota(chance, ponto, j.Time) };
        }

        // Compara, ao longo do caminho, quando a bola passa e quando cada adversário chega.
        // Quanto maior o erro esperado do toque, menos vale uma folga pequena.
        double ChanceDoPasse(Jogador j, Jogador c, Vetor de, Vetor ponto, double agora)
        {
            var reto = ponto - de;
            double distancia = reto.Tamanho;
            if (distancia < 2) return 0.05;
            var bola = new Bola(de, reto.Direcao, Bola.ForcaPara(distancia, _a.VelocidadeNaChegada, _a.FreioDaBola), _a.FreioDaBola);
            double erro = 0.3 + _a.Desvio(j.Ficha.Passe) * distancia / 2.5;
            double recebe = bola.Parada;
            for (double t = 0.1; t < bola.Parada; t += 0.1)
                if (c.Corpo.TempoAte(bola.Em(t), _a.Alcance) + _a.Reacao <= t) { recebe = t; break; }
            double chance = 1;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                double espera = Math.Max(_a.Reacao, m.ParadoAte - agora), folga = 9;
                for (double t = 0.1; t <= recebe + 0.05; t += 0.1)
                    {
                    double corrida = m.Corpo.TempoAte(bola.Em(t), _a.Alcance);
                    folga = Math.Min(folga, (corrida > 0 ? corrida + espera : 0) - t); // quem já está no caminho não precisa reagir
                }
                chance *= Curva(folga / erro);
            }
            return chance;
        }

        Opcao Conducao(Jogador j, Vetor ponto, double agora)
        {
            double meu = j.Corpo.TempoAte(ponto, 0) / _a.RitmoComBola, chance = 1;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                double folga = m.Corpo.TempoAte(ponto, _a.AlcanceDoDesarme) + Math.Max(0, m.ParadoAte - agora) - meu;
                chance *= 1 - (1 - Curva(folga / 0.4)) * ChanceDeDesarme(m, j);
            }
            return new Opcao { Acao = Acao.Conduzir, Ponto = ponto, Chance = chance, Nota = Nota(chance, ponto, j.Time) };
        }

        // O goleiro que sai nos pés usa Posicionamento no lugar de Defesa.
        public double ChanceDeDesarme(Jogador marcador, Jogador dono)
            => Math.Max(0.05, Math.Min(0.95, _a.Desarme + _a.PesoDaDisputa * ((marcador.Goleiro ? marcador.Ficha.Posicionamento : marcador.Ficha.Defesa) - dono.Ficha.Drible)));

        // Examina os dois cantos e fica com o melhor.
        Opcao Chute(Jogador j)
        {
            var gol = GolContra(j.Time);
            Opcao melhor = null;
            foreach (int lado in new[] { -1, 1 })
            {
                var canto = new Vetor(gol.X, gol.Y + lado * (_a.LarguraDoGol / 2 - _a.MiraDoCanto));
                double chance = ChanceDoChute(j, canto);
                if (melhor == null || chance > melhor.Chance) melhor = new Opcao { Acao = Acao.Chutar, Ponto = canto, Chance = chance };
            }
            if (melhor.Chance < _a.ChanceMinimaDeChute) melhor.Acao = Acao.Afastar; // sem chance de gol, é um chutão
            melhor.Nota = melhor.Chance - (1 - melhor.Chance) * Valor(GolDe(1 - j.Time), 1 - j.Time);
            return melhor;
        }

        // A bola cai em volta da mira, com o erro da Finalização. Conta a parte que cai dentro do gol
        // e fora do alcance do goleiro, descontando quem pode bloquear no caminho.
        double ChanceDoChute(Jogador j, Vetor canto)
        {
            var de = j.Corpo.Posicao;
            var reto = canto - de;
            Vetor direcao = reto.Direcao, lateral = direcao.Lado;
            double distancia = reto.Tamanho, erro = Math.Max(0.05, _a.Chute(j.Ficha.Finalizacao) * distancia);
            double Entre(double a, double b) => b <= a ? 0 : Curva(b / erro) - Curva(a / erro);

            var gol = GolContra(j.Time);
            double t1 = (new Vetor(gol.X, gol.Y - _a.LarguraDoGol / 2) - canto).Escalar(lateral);
            double t2 = (new Vetor(gol.X, gol.Y + _a.LarguraDoGol / 2) - canto).Escalar(lateral);
            double de1 = Math.Min(t1, t2), ate1 = Math.Max(t1, t2);
            double entra = Entre(de1, ate1), livre = 1;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                var ate = m.Corpo.Posicao - de;
                double aoLongo = ate.Escalar(direcao);
                if (aoLongo <= 0.3 || aoLongo >= distancia + 0.5) continue;
                double quando = aoLongo / _a.ForcaDoChute, escala = distancia / aoLongo; // leva para a linha do gol
                double meio = ate.Escalar(lateral) * escala;
                double alcance = (m.Goleiro ? AlcanceDoGoleiro(m, quando) + Corrida(m, quando) : _a.AlcanceDoBloqueio) * escala;
                if (m.Goleiro) entra -= Entre(Math.Max(de1, meio - alcance), Math.Min(ate1, meio + alcance));
                else livre *= 1 - Entre(meio - alcance, meio + alcance);
            }
            return Math.Max(0, entra) * livre * _a.ChuteDaCerto;
        }

        // Quanto o goleiro ainda corre na direção da bola antes de saltar.
        double Corrida(Jogador g, double depois)
        {
            double t = Math.Max(0, depois - _a.Reacao);
            return Math.Min(g.Corpo.Aceleracao * t * t / 2, g.Corpo.Maxima * t);
        }

        // Até onde o goleiro chega saltando, tanto tempo depois do chute.
        public double AlcanceDoGoleiro(Jogador g, double depois)
            => Math.Min(_a.AlcanceMaximo, _a.AlcanceParado + _a.Salto * Math.Max(0, depois - _a.ReacaoGoleiro(g.Ficha.Reflexo)));
    }
}
