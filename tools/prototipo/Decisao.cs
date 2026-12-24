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
        public double Ganho;    // o que rende se der certo
        public double Perda;    // o que custa se der errado
        // Só nos jogos gravados, para mostrar a conta. Passe e condução: um por adversário que atrapalha
        // { quem, folga em segundos, chance de não atrapalhar }. Chute: um só { cai no gol, o goleiro tira, passa pelos marcadores }.
        public List<double[]> Contas;
    }

    public class Decisao
    {
        public double Tempo;
        public int Jogador;
        public List<Opcao> Opcoes = new List<Opcao>();
        public int Escolhida;
        public List<string> Fora = new List<string>(); // nos jogos gravados: o que não entrou na lista e por quê
    }

    // Lista as opções, dá nota a cada uma e escolhe a maior nota vista.
    // Nota = chance × o que rende se der certo − (1 − chance) × o que o adversário ganha se der errado.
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
        readonly bool _detalhar;
        public Avaliador(AjustesJogo a, Jogador[] todos, bool detalhar = false) { _a = a; _todos = todos; _detalhar = detalhar; }

        public Decisao Decidir(Jogador j, double agora, IRandom rng)
        {
            var d = new Decisao { Tempo = agora, Jogador = j.Id };
            foreach (var c in _todos)
            {
                if (c.Time != j.Time || c == j) continue;
                if (!(c.SemDevolucao && _a.GoleiroSemDevolucao)) d.Opcoes.Add(Passe(j, c, agora));
                else if (_detalhar) d.Fora.Add("Passar para o 1: o goleiro não pode receber a bola de volta");
            }
            if (!j.Goleiro)
            {
                int fora = 0;
                foreach (var dir in Direcoes)
                {
                    var ponto = j.Corpo.Posicao + new Vetor(dir.X * Frente(j.Time), dir.Y) * _a.Conducao;
                    if (Dentro(ponto)) d.Opcoes.Add(Conducao(j, ponto, agora));
                    else fora++;
                }
                // Chutão, só apertado. Sem esta regra, todos afastam a bola e as crenças aprendem que tê-la atrás não vale nada.
                var chute = Chute(j);
                if (chute.Acao == Acao.Chutar || Apertado(j)) d.Opcoes.Add(chute);
                if (_detalhar)
                {
                    if (fora > 0) d.Fora.Add(fora == 1 ? "Conduzir: 1 direção sairia do campo" : $"Conduzir: {fora} direções sairiam do campo");
                    if (chute.Acao == Acao.Afastar) d.Fora.Add($"Chutar: a mais de {Medidas.N(_a.ArriscaDe, 0)} m do gol, com chance abaixo de {Medidas.N(100 * _a.ChanceMinimaDeChute, 1).Replace('.', ',')}%");
                    if (chute.Acao == Acao.Afastar && !Apertado(j)) d.Fora.Add("Afastar: só com adversário por perto");
                }
            }
            for (int i = 0; i < d.Opcoes.Count; i++)
            {
                var o = d.Opcoes[i];
                o.Vista = o.Nota + SimuladorDePasse.Normal(rng) * _a.Engano(j.Ficha.Mentalidade);
                if (o.Vista > d.Opcoes[d.Escolhida].Vista) d.Escolhida = i;
            }
            return d;
        }

        // Para onde levar a bola enquanto ainda a domina: a melhor condução, sem sorteio. Sem nenhuma, fica onde está.
        public Vetor Espaco(Jogador j, double agora)
        {
            Opcao melhor = null;
            foreach (var dir in Direcoes)
            {
                var ponto = j.Corpo.Posicao + new Vetor(dir.X * Frente(j.Time), dir.Y) * _a.Conducao;
                if (!Dentro(ponto)) continue;
                var o = Conducao(j, ponto, agora);
                if (melhor == null || o.Nota > melhor.Nota) melhor = o;
            }
            return melhor?.Ponto ?? j.Corpo.Posicao;
        }

        bool Dentro(Vetor p) => p.X > 1 && p.X < _a.CampoX - 1 && p.Y > 1 && p.Y < _a.CampoY - 1;

        bool Apertado(Jogador j)
        {
            foreach (var m in _todos) if (m.Time != j.Time && (m.Corpo.Posicao - j.Corpo.Posicao).Tamanho < _a.Pressao) return true;
            return false;
        }

        // ---------- Valor do lugar ----------

        public static int Frente(int time) => time == 0 ? 1 : -1;
        public Vetor GolDe(int time) => new Vetor(time == 0 ? 0 : _a.CampoX, _a.CampoY / 2); // o gol que o time defende
        public Vetor GolContra(int time) => GolDe(1 - time);

        // Faixa de 6 metros, com passagem suave de uma para a outra.
        static double Ler(double[] crencas, double distancia)
        {
            double faixa = Math.Max(0, (distancia - 3) / 6);
            int i = Math.Min((int)faixa, crencas.Length - 2);
            return crencas[i] + (crencas[i + 1] - crencas[i]) * Math.Min(1, faixa - i);
        }

        // Mistura as duas listas conforme a distância do adversário mais próximo do ponto.
        double Valor(double[] livre, double[] marcado, Vetor p, int time)
        {
            double perto = double.MaxValue, d = (p - GolContra(time)).Tamanho;
            foreach (var j in _todos) if (j.Time != time) perto = Math.Min(perto, (j.Corpo.Posicao - p).Tamanho);
            double solto = Math.Max(0, Math.Min(1, (perto - _a.Marcado) / (_a.Livre - _a.Marcado)));
            return solto * Ler(livre, d) + (1 - solto) * Ler(marcado, d);
        }

        // O que o adversário ganha tomando a bola naquele ponto.
        double Perda(Vetor p, int time) => _a.GostoPelaPosse + Ler(_a.Crencas.Rouba, (p - GolDe(time)).Tamanho);

        // Só para comparar lugares sem a bola.
        public double ValorDoLugar(Vetor p, int time) => Ler(_a.Crencas.Recebe, (p - GolContra(time)).Tamanho);

        // Chance de um erro com desvio padrão 1 ficar abaixo de x. Imita a curva normal usando só raiz.
        static double Curva(double x) { x *= 0.8; return 0.5 * (1 + x / Math.Sqrt(Math.Sqrt(1 + x * x * x * x))); }

        // ---------- Opções ----------

        Opcao Passe(Jogador j, Jogador c, double agora)
        {
            // Mira um pouco à frente de quem está correndo.
            var de = j.Corpo.Posicao;
            var ponto = c.Corpo.Posicao + c.Corpo.Velocidade * 0.5;
            ponto = new Vetor(Math.Max(1, Math.Min(_a.CampoX - 1, ponto.X)), Math.Max(1, Math.Min(_a.CampoY - 1, ponto.Y)));
            double chance = ChanceDoPasse(j, c, de, ponto, agora, out var ondePerde, out var contas);
            double vale = c.Goleiro ? _a.Crencas.GoleiroRecebe : Valor(_a.Crencas.Recebe, _a.Crencas.RecebeMarcado, ponto, j.Time);
            double perda = Perda(ondePerde, j.Time);
            return new Opcao { Acao = Acao.Passar, Para = c.Id, Ponto = ponto, Chance = chance, Ganho = vale, Perda = perda, Contas = contas, Nota = chance * vale - (1 - chance) * perda };
        }

        // Compara, ao longo do caminho, quando a bola passa e quando cada adversário chega.
        // Quanto maior o erro esperado do toque, menos vale uma folga pequena.
        double ChanceDoPasse(Jogador j, Jogador c, Vetor de, Vetor ponto, double agora, out Vetor perda, out List<double[]> contas)
        {
            perda = ponto; contas = _detalhar ? new List<double[]>() : null;
            var reto = ponto - de;
            double distancia = reto.Tamanho;
            if (distancia < 2) return 0.05;
            var bola = new Bola(de, reto.Direcao, Bola.ForcaPara(distancia, _a.VelocidadeNaChegada, _a.FreioDaBola), _a.FreioDaBola);
            double erro = 0.3 + _a.Desvio(_a.EscolheComPasse > 0 ? _a.EscolheComPasse : j.Ficha.Passe) * distancia / 2.5;
            double recebe = bola.Parada;
            for (double t = 0.1; t < bola.Parada; t += 0.1)
                if (c.Corpo.TempoAte(bola.Em(t), _a.Alcance) + _a.Reacao <= t) { recebe = t; break; }
            double chance = 1, maisPerigoso = 9;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                double espera = Math.Max(_a.Reacao, m.ParadoAte - agora), folga = 9;
                for (double t = 0.1; t <= recebe + 0.05; t += 0.1)
                {
                    double corrida = m.Corpo.TempoAte(bola.Em(t), _a.Alcance);
                    folga = Math.Min(folga, (corrida > 0 ? corrida + espera : 0) - t); // quem já está no caminho não precisa reagir
                    if (folga < maisPerigoso) { maisPerigoso = folga; perda = bola.Em(t); }
                }
                double passa = Curva(folga / erro);
                chance *= passa;
                contas?.Add(new[] { m.Id, folga, passa });
            }
            return chance;
        }

        Opcao Conducao(Jogador j, Vetor ponto, double agora)
        {
            var contas = _detalhar ? new List<double[]>() : null;
            double meu = j.Corpo.TempoAte(ponto, 0, _a.RitmoComBola(j.Ficha.Drible)), chance = 1;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                double folga = m.Corpo.TempoAte(ponto, _a.AlcanceDoDesarme) + Math.Max(0, m.ParadoAte - agora) - meu;
                double passa = 1 - (1 - Curva(folga / 0.4)) * ChanceDeDesarme(m, j);
                chance *= passa;
                contas?.Add(new[] { m.Id, folga, passa });
            }
            double vale = Valor(_a.Crencas.Conduz, _a.Crencas.ConduzMarcado, ponto, j.Time);
            double perda = Perda(j.Corpo.Posicao, j.Time);
            return new Opcao { Acao = Acao.Conduzir, Ponto = ponto, Chance = chance, Ganho = vale, Perda = perda, Contas = contas, Nota = chance * vale - (1 - chance) * perda };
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
                double chance = ChanceDoChute(j, canto, out var contas);
                if (melhor == null || chance > melhor.Chance) melhor = new Opcao { Acao = Acao.Chutar, Ponto = canto, Chance = chance, Contas = contas };
            }
            if (melhor.Chance < _a.ChanceMinimaDeChute && (j.Corpo.Posicao - gol).Tamanho > _a.ArriscaDe) melhor.Acao = Acao.Afastar; // sem chance de gol, é um chutão
            melhor.Ganho = melhor.Acao == Acao.Afastar ? _a.Crencas.Chutao : 1;
            melhor.Perda = melhor.Acao == Acao.Afastar ? _a.GostoPelaPosse : -_a.Crencas.ChuteErrado; // chute que não entra ainda rende um pouco
            if (melhor.Acao == Acao.Afastar && _detalhar) melhor.Contas = new List<double[]>();
            melhor.Nota = melhor.Acao == Acao.Afastar ? _a.Crencas.Chutao - _a.GostoPelaPosse : melhor.Chance + (1 - melhor.Chance) * _a.Crencas.ChuteErrado + _a.GostoPeloChute;
            return melhor;
        }

        // A bola cai em volta da mira, com o erro da Finalização. Conta a parte que cai dentro do gol
        // e fora do alcance do goleiro, descontando quem pode bloquear no caminho.
        double ChanceDoChute(Jogador j, Vetor canto, out List<double[]> contas)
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
            double entra = Entre(de1, ate1), noGol = entra, livre = 1;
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
            contas = _detalhar ? new List<double[]> { new[] { noGol, noGol - Math.Max(0, entra), livre } } : null;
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
