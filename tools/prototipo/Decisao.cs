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
        public bool Enfiado;    // passe no espaço, e não no pé
        public Vetor Ponto;     // alvo do passe, da condução ou do chute
        public double Chance;   // de dar certo
        public double Nota;     // valor da opção pelas contas do jogo
        public double Vista;    // a nota que o jogador enxergou, com o engano da Inteligência
        public double Ganho;    // o que rende se der certo
        public double Perda;    // o que custa se der errado
        public double Gosto;    // condução para a frente: o que a nota sobe por estilo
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
        public bool Cobranca; // cobrança de escanteio: só pode passar
        public double Torto; // quanto o toque saiu para o lado, em metros a cada metro; só registro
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
        bool _cobranca;
        public Avaliador(AjustesJogo a, Jogador[] todos, bool detalhar = false) { _a = a; _todos = todos; _detalhar = detalhar; }

        public Decisao Decidir(Jogador j, double agora, IRandom rng, bool cobranca = false)
        {
            var d = new Decisao { Tempo = agora, Jogador = j.Id, Cobranca = cobranca };
            _cobranca = cobranca;
            foreach (var c in _todos)
            {
                if (c.Time != j.Time || c == j) continue;
                if (!(c.SemDevolucao && _a.GoleiroSemDevolucao)) {
                    d.Opcoes.Add(Passe(j, c, agora));
                    if (_a.PasseEnfiado && !c.Goleiro) { var o = Enfiado(j, c, agora); if (o != null) d.Opcoes.Add(o); }
                }
                else if (_detalhar) d.Fora.Add("Passar para o 1: o goleiro não pode receber a bola de volta");
            }
            if (cobranca) { if (_detalhar) d.Fora.Add("Conduzir e chutar: na cobrança do escanteio, só pode passar"); }
            else if (!j.Goleiro)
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
                bool vale = chute.Chance >= _a.ChanceMinimaDeChute || (j.Corpo.Posicao - GolContra(j.Time)).Tamanho <= _a.ArriscaDe;
                if (vale) d.Opcoes.Add(chute); else if (Apertado(j)) d.Opcoes.Add(Chutao(j));
                if (_detalhar)
                {
                    if (fora > 0) d.Fora.Add(fora == 1 ? "Conduzir: 1 direção sairia do campo" : $"Conduzir: {fora} direções sairiam do campo");
                    if (!vale) d.Fora.Add($"Chutar: a mais de {Medidas.N(_a.ArriscaDe, 0)} m do gol, com chance abaixo de {Medidas.N(100 * _a.ChanceMinimaDeChute, 1).Replace('.', ',')}%");
                    if (!vale && !Apertado(j)) d.Fora.Add("Dar um chutão: só com adversário por perto");
                }
            }
            for (int i = 0; i < d.Opcoes.Count; i++)
            {
                var o = d.Opcoes[i];
                o.Vista = o.Nota + SimuladorDePasse.Normal(rng) * _a.Engano(j.Ficha.Inteligencia);
                if (o.Vista > d.Opcoes[d.Escolhida].Vista) d.Escolhida = i;
            }
            return d;
        }

        // Para onde levar a bola enquanto ainda a domina: a melhor condução, sem sorteio. Sem nenhuma, fica onde está.
        public Vetor Espaco(Jogador j, double agora, double demora)
        {
            if (_a.DominioOrientado) return Orientado(j, agora, demora);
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

        // Domínio orientado: para cada direção, onde ele estará quando puder decidir, e quem o alcança até lá.
        // O que rende é seguir naquela direção; o risco é só o do tempo em que ainda domina.
        Vetor Orientado(Jogador j, double agora, double demora)
        {
            Vetor melhor = j.Corpo.Posicao; double nota = double.MinValue;
            foreach (var dir in Direcoes)
            {
                var ponto = j.Corpo.Posicao + new Vetor(dir.X * Frente(j.Time), dir.Y) * _a.Conducao;
                if (!Dentro(ponto)) continue;
                double chance = MantemABola(j, ponto, demora, _a.FreioNoDominio, agora, out var onde, null);
                double n = chance * Valor(_a.Crencas.Conduz, _a.Crencas.ConduzMarcado, ponto, j.Time) - (1 - chance) * Perda(onde, j.Time);
                if (n > nota) { nota = n; melhor = ponto; }
            }
            return melhor;
        }

        // De 0 a 1: quantos metros livres há naquela direção, até EspacoCheio.
        double Livre(Jogador j, Vetor para)
        {
            var rumo = (para - j.Corpo.Posicao).Direcao; double livre = _a.EspacoCheio;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time || m.Goleiro) continue;
                var w = m.Corpo.Posicao - j.Corpo.Posicao; double ao = w.Escalar(rumo);
                if (ao > 0.5 && ao < livre && Math.Abs(w.Escalar(rumo.Lado)) < _a.FaixaLivre) livre = ao;
            }
            return livre / _a.EspacoCheio;
        }

        // Nenhum adversário de linha no caminho entre ele e o gol.
        public bool CampoLivre(Jogador j)
        {
            var v = GolContra(j.Time) - j.Corpo.Posicao; var rumo = v.Direcao;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time || m.Goleiro) continue;
                var w = m.Corpo.Posicao - j.Corpo.Posicao; double ao = w.Escalar(rumo);
                if (ao > 0 && ao < v.Tamanho && Math.Abs(w.Escalar(rumo.Lado)) < _a.FaixaLivre) return false;
            }
            return true;
        }

        // Fração da velocidade máxima com a bola: maior indo para a frente com campo livre.
        public double Ritmo(Jogador j, Vetor para)
            => _a.CorreNoCampoLivre && !j.Goleiro && (para - j.Corpo.Posicao).Direcao.X * Frente(j.Time) >= 0.5 && CampoLivre(j)
                ? _a.RitmoLivre(j.Ficha.Drible) : _a.RitmoComBola(j.Ficha.Drible);

        // Até onde leva a bola antes de alguém de linha o alcançar, passando pelo ponto e seguindo para o gol.
        Vetor AteOnde(Jogador j, Vetor ponto, double agora)
        {
            var c = new Corredor(j.Corpo.Posicao, j.Ficha.Fisico, _a) { Velocidade = j.Corpo.Velocidade };
            var gol = GolContra(j.Time); var fim = c.Posicao; bool passou = false; double ritmo = Ritmo(j, ponto);
            for (double t = 0.125; t <= _a.TempoDaCorrida; t += 0.125)
            {
                if ((ponto - c.Posicao).Tamanho < 0.6) passou = true;
                c.Andar(passou ? gol : ponto, 0.125, ritmo);
                foreach (var m in _todos)
                    if (m.Time != j.Time && !m.Goleiro && m.Corpo.TempoAte(c.Posicao, _a.AlcanceDoDesarme) + Math.Max(0, m.ParadoAte - agora) <= t) return fim;
                fim = c.Posicao;
                if ((gol - fim).Tamanho <= _a.FimDaCorrida) break;
            }
            return fim;
        }

        // Leva a bola na direção do ponto por este tempo: onde chega, e a chance de nenhum adversário tomá-la até lá.
        double MantemABola(Jogador j, Vetor ponto, double tempo, double freio, double agora, out Vetor onde, List<double[]> contas)
        {
            var c = new Corredor(j.Corpo.Posicao, j.Ficha.Fisico, _a) { Velocidade = j.Corpo.Velocidade };
            for (double t = 0; t < tempo - 1e-9; t += 0.125) c.Andar(ponto, 0.125, Ritmo(j, ponto), false, freio);
            onde = c.Posicao;
            double chance = 1, pior = 1;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                double folga = m.Corpo.TempoAte(onde, _a.AlcanceDoDesarme) + Math.Max(0, m.ParadoAte - agora) - tempo;
                double cos = (onde - j.Corpo.Posicao).Direcao.Escalar((m.Corpo.Posicao - onde).Direcao);
                double passa = 1 - (1 - Curva(folga / _a.BordaDaConducao)) * ChanceDeDesarme(m, j, cos);
                chance *= passa; pior = Math.Min(pior, passa);
                contas?.Add(new[] { m.Id, folga, passa, cos });
            }
            return _a.SoOMaisPerigoso ? pior : chance;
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

        double Receber(Vetor p, int time) => _cobranca && (p - GolContra(time)).Tamanho < _a.PertoNoEscanteio ? _a.Crencas.Escanteio
            : Valor(_a.Crencas.Recebe, _a.Crencas.RecebeMarcado, p, time);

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
            double chance = ChanceDoPasse(j, c, de, ponto, _a.VelocidadeNaChegada, agora, out _, out var ondePerde, out var contas);
            double vale = c.Goleiro ? _a.Crencas.GoleiroRecebe : Receber(ponto, j.Time);
            double perda = Perda(ondePerde, j.Time);
            return new Opcao { Acao = Acao.Passar, Para = c.Id, Ponto = ponto, Chance = chance, Ganho = vale, Perda = perda, Contas = contas, Nota = chance * vale - (1 - chance) * perda };
        }

        // Os espaços que contam como área aberta para um companheiro: à frente, nas diagonais e dos lados.
        public IEnumerable<Vetor> Espacos(Jogador c)
        {
            for (int i = 0; i < 5; i++)
                foreach (double longe in Distancias)
                {
                    var p = c.Corpo.Posicao + new Vetor(Direcoes[i].X * Frente(c.Time), Direcoes[i].Y) * longe;
                    if (Dentro(p)) yield return p;
                }
        }
        static readonly double[] Distancias = { 5, 8, 11 };

        // Quantos segundos o jogador chega ao ponto antes do adversário mais rápido (negativo: chega depois).
        public double Folga(Jogador c, Vetor p, double espera)
        {
            double deles = double.MaxValue;
            foreach (var m in _todos) if (m.Time != c.Time) deles = Math.Min(deles, m.Corpo.TempoAte(p, _a.Alcance));
            return deles - espera - c.Corpo.TempoAte(p, _a.Alcance);
        }

        // O melhor passe no espaço para este companheiro, ou nada se ele não chega antes em lugar nenhum.
        // Quem já está correndo recebe na direção da corrida; os outros disparam quando a bola sai.
        Opcao Enfiado(Jogador j, Jogador c, double agora)
        {
            Opcao melhor = null;
            void Ver(Vetor ponto)
            {
                if (!Dentro(ponto) || (ponto - j.Corpo.Posicao).Tamanho < 4 || Folga(c, ponto, 0) < 0) return;
                double chance = ChanceDoPasse(j, c, j.Corpo.Posicao, ponto, _a.ChegadaNoEspaco, agora, out var recebe, out var ondePerde, out var contas);
                double vale = Receber(recebe, j.Time), perda = Perda(ondePerde, j.Time), nota = chance * vale - (1 - chance) * perda;
                if (melhor == null || nota > melhor.Nota) melhor = new Opcao { Acao = Acao.Passar, Enfiado = true, Para = c.Id, Ponto = ponto, Chance = chance, Ganho = vale, Perda = perda, Contas = contas, Nota = nota };
            }
            if (c.CorreAte > agora)
            {
                var corre = c.CorrePara - c.Corpo.Posicao;
                for (double s = 3; s <= corre.Tamanho + 3; s += 2) Ver(c.Corpo.Posicao + corre.Direcao * s);
            }
            else foreach (var p in Espacos(c)) Ver(p);
            return melhor;
        }

        // Compara, ao longo do caminho, quanto falta para cada adversário alcançar a bola quando ela passa.
        // O toque pode desviar para o lado dele, e o desvio cresce com a distância e com um Passe baixo.
        double ChanceDoPasse(Jogador j, Jogador c, Vetor de, Vetor ponto, double chegada, double agora, out Vetor recebe, out Vetor perda, out List<double[]> contas)
        {
            perda = recebe = ponto; contas = _detalhar ? new List<double[]>() : null;
            var reto = ponto - de;
            double distancia = reto.Tamanho;
            if (distancia < 2) return 0.05;
            var bola = new Bola(de, reto.Direcao, Bola.ForcaPara(distancia, chegada, _a.FreioDaBola), _a.FreioDaBola);
            double desvio = _a.Desvio(_a.EscolheComPasse > 0 ? _a.EscolheComPasse : j.Ficha.Passe), quando = -1;
            for (double t = 0.1; t < bola.Parada; t += 0.1)
            {
                var b = bola.Em(t);
                // O limite é a linha, e não 1 m antes dela: senão, quem toca de perto da linha acha que todo passe sai.
                if (b.X < 0 || b.Y < 0 || b.X > _a.CampoX || b.Y > _a.CampoY) break;
                if (c.Corpo.TempoAte(b, _a.Alcance) + _a.Reacao <= t && c.Corpo.Consegue(b, t, _a.Alcance, _a.FreioNaBola)) { quando = t; break; }
            }
            if (quando < 0) return 0.05; // a bola sai ou para antes de ele chegar
            recebe = bola.Em(quando);
            double chance = 1, maisPerigoso = 1;
            foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                double espera = Math.Max(_a.Reacao, m.ParadoAte - agora), passa = 1, falta = 99;
                for (double t = 0.1; t <= quando + 0.05; t += 0.1)
                {
                    var b = bola.Em(t);
                    var onde = _a.PasseVeCorrida && m.ParadoAte <= agora ? m.Corpo.Posicao + m.Corpo.Velocidade * Math.Min(t, espera) : m.Corpo.Posicao;
                    double longe = (b - onde).Tamanho - _a.Alcance;
                    if (longe > 0) longe -= Math.Max(0, m.Corpo.Avanca(b, t - espera));
                    double x = longe / (_a.Largada + desvio * (b - de).Tamanho);
                    double livre = Curva(x);
                    if (livre < passa) { passa = livre; falta = longe; }
                    if (passa < maisPerigoso) { maisPerigoso = passa; perda = b; }
                }
                chance *= passa;
                contas?.Add(new[] { m.Id, falta, passa });
            }
            // O mesmo desvio pode levar a bola para fora antes de ele chegar.
            double lado = _a.Largada / 4 + desvio * (recebe - de).Tamanho, dentro = 1;
            dentro *= Curva((Math.Min(recebe.Y, _a.CampoY - recebe.Y) + _a.Alcance / 2) / (0.1 + lado * Math.Abs(reto.Direcao.X)));
            dentro *= Curva((Math.Min(recebe.X, _a.CampoX - recebe.X) + _a.Alcance / 2) / (0.1 + lado * Math.Abs(reto.Direcao.Y)));
            contas?.Add(new[] { -1.0, 0, dentro });
            return chance * dentro;
        }

        Opcao Conducao(Jogador j, Vetor ponto, double agora)
        {
            var contas = _detalhar ? new List<double[]>() : null;
            double meu = j.Corpo.TempoAte(ponto, 0, _a.RitmoComBola(j.Ficha.Drible)), chance = 1;
            if (_a.RiscoDaConducao > 0) chance = MantemABola(j, ponto, _a.RiscoDaConducao, 1, agora, out _, contas);
            else foreach (var m in _todos)
            {
                if (m.Time == j.Time) continue;
                double folga = m.Corpo.TempoAte(ponto, _a.AlcanceDoDesarme) + Math.Max(0, m.ParadoAte - agora) - meu;
                double passa = 1 - (1 - Curva(folga / 0.4)) * ChanceDeDesarme(m, j, 0);
                chance *= passa;
                contas?.Add(new[] { m.Id, folga, passa });
            }
            double vale = Valor(_a.Crencas.Conduz, _a.Crencas.ConduzMarcado, ponto, j.Time);
            bool avanca = (ponto.X - j.Corpo.Posicao.X) * Frente(j.Time) > _a.Conducao / 2;
            if (avanca && _a.CorreNoCampoLivre)
            {
                var fim = AteOnde(j, ponto, agora); var gol = GolContra(j.Time);
                if ((gol - fim).Tamanho < (gol - ponto).Tamanho) vale = Math.Max(vale, Valor(_a.Crencas.Conduz, _a.Crencas.ConduzMarcado, fim, j.Time));
            }
            double perda = Perda(j.Corpo.Posicao, j.Time), gosto = avanca ? _a.Gosto(j.Ficha.Drible) * Livre(j, ponto) : 0;
            return new Opcao { Acao = Acao.Conduzir, Ponto = ponto, Chance = chance, Ganho = vale, Perda = perda, Contas = contas, Gosto = gosto, Nota = chance * vale - (1 - chance) * perda + gosto };
        }

        // O goleiro que sai nos pés usa Posicionamento no lugar de Defesa.
        public double ChanceDeDesarme(Jogador marcador, Jogador dono, double cos)
            => Math.Max(0.05, Math.Min(0.95, _a.Direcao(cos) * (_a.Desarme + _a.PesoDaDisputa * ((marcador.Goleiro ? marcador.Ficha.Posicionamento : marcador.Ficha.Defesa) - dono.Ficha.Drible))));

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
            melhor.Ganho = 1;
            melhor.Perda = -_a.Crencas.ChuteErrado; // chute que não entra ainda rende um pouco
            melhor.Nota = melhor.Chance + (1 - melhor.Chance) * _a.Crencas.ChuteErrado + _a.GostoPeloChute;
            return melhor;
        }

        // Para a frente, nas diagonais e quase de lado.
        static readonly Vetor[] DirecoesDoChutao =
            { new Vetor(1, 0), new Vetor(0.866, 0.5), new Vetor(0.866, -0.5), new Vetor(0.5, 0.866), new Vetor(0.5, -0.866) };

        // Escolhe a direção olhando nove bolas possíveis em cada uma: reta ou torta, fraca ou forte.
        // A nota é a crença medida, igual para todas: a direção só diz para onde ele tenta mandar.
        Opcao Chutao(Jogador j)
        {
            var de = j.Corpo.Posicao;
            double desvio = _a.DesvioDoChutao(j.Ficha.Passe), erro = _a.ErroDoChutao(j.Ficha.Passe), melhor = double.MinValue;
            var o = new Opcao { Acao = Acao.Afastar, Ganho = _a.Crencas.Chutao, Perda = _a.GostoPelaPosse, Nota = _a.Crencas.Chutao - _a.GostoPelaPosse, Contas = _detalhar ? new List<double[]>() : null };
            foreach (var dir in DirecoesDoChutao)
            {
                var reto = new Vetor(dir.X * Frente(j.Time), dir.Y);
                double soma = 0; int nossas = 0;
                for (int l = -1; l <= 1; l++)
                    for (int f = -1; f <= 1; f++)
                    {
                        var (rende, nossa) = Cai(j, (reto + reto.Lado * (l * desvio)).Direcao, _a.ForcaDoChutao * (1 + f * erro));
                        soma += rende; if (nossa) nossas++;
                    }
                if (soma <= melhor) continue;
                melhor = soma; o.Chance = nossas / 9.0;
                // Até onde a bola iria sem erro nenhum, sem passar da linha.
                double ate = _a.ForcaDoChutao * _a.ForcaDoChutao / (2 * _a.FreioDaBola);
                o.Ponto = de + reto * Math.Min(ate, AteALinha(de, reto));
            }
            return o;
        }

        double AteALinha(Vetor de, Vetor dir)
        {
            double x = dir.X > 0 ? (_a.CampoX - de.X) / dir.X : dir.X < 0 ? -de.X / dir.X : double.MaxValue;
            double y = dir.Y > 0 ? (_a.CampoY - de.Y) / dir.Y : dir.Y < 0 ? -de.Y / dir.Y : double.MaxValue;
            return Math.Max(0, Math.Min(x, y));
        }

        // Onde uma dessas bolas termina, quem fica com ela e quanto isso rende.
        (double rende, bool nossa) Cai(Jogador j, Vetor dir, double forca)
        {
            var de = j.Corpo.Posicao;
            double linha = AteALinha(de, dir), ate = Math.Min(linha, forca * forca / (2 * _a.FreioDaBola));
            foreach (var m in _todos)
            {
                var v = m.Corpo.Posicao - de; double aoLongo = v.Escalar(dir);
                if (m.Time != j.Time && aoLongo > 0 && aoLongo < ate && Math.Abs(v.Escalar(dir.Lado)) < _a.AlcanceDoBloqueio) return (-Perda(m.Corpo.Posicao, j.Time), false);
            }
            var p = de + dir * ate;
            if (ate >= linha) return (-Perda(p, j.Time), false); // saiu: a bola é deles
            double meu = double.MaxValue, deles = double.MaxValue;
            foreach (var m in _todos)
            {
                if (m == j) continue;
                double t = m.Corpo.TempoAte(p, _a.Alcance);
                if (m.Time == j.Time) meu = Math.Min(meu, t); else deles = Math.Min(deles, t);
            }
            return meu < deles ? (ValorDoLugar(p, j.Time), true) : (-Perda(p, j.Time), false);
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
                double quando = aoLongo / _a.ForcaDoChute(j.Ficha.Finalizacao), escala = distancia / aoLongo; // leva para a linha do gol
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

        // Até onde o goleiro chega, tanto tempo depois do chute: estica o corpo cada vez mais rápido e depois salta.
        public double AlcanceDoGoleiro(Jogador g, double depois)
        {
            double reage = _a.ReacaoGoleiro(g.Ficha.Reflexo), estica = Math.Max(reage, _a.EsticaEm), parte = Math.Min(1, depois / estica);
            double Saltando(double t) => Math.Min(_a.AlcanceMaximo, _a.AlcanceParado + _a.Salto * Math.Max(0, t - reage));
            return parte >= 1 ? Saltando(depois) : _a.MeioCorpo + (Saltando(estica) - _a.MeioCorpo) * parte * parte;
        }

        // Só para testes: chute a 3,7 m do gol, com o goleiro 1,2 m à frente da bola e ninguém mais por perto.
        public static Opcao Queima(AjustesJogo a, int reflexo, int finalizacao)
        {
            Jogador Em(int id, double x, double y, Ficha f) => new Jogador { Id = id, Time = id / 5, Vaga = id % 5, Ficha = f, Corpo = new Corredor(new Vetor(x, y), f.Fisico, a) };
            var chuta = Em(4, a.CampoX - 3.7, a.CampoY / 2 + 2, new Ficha { Finalizacao = finalizacao });
            return new Avaliador(a, new[] { chuta, Em(5, a.CampoX - 2.5, a.CampoY / 2 + 2.1, new Ficha { Reflexo = reflexo }) }, true).Chute(chuta);
        }
    }
}
