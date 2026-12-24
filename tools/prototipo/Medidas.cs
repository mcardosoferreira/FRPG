using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Game.Core;

namespace FutebolRPG.Prototipo
{
    // Médias de muitos jogos 5×5 e a conferência das regras.
    public static class Medidas
    {
        public const ulong Semente = 2026;
        static readonly CultureInfo Pt = CultureInfo.InvariantCulture;

        public static readonly (string nome, Action<Ficha, int> muda)[] Atributos =
        {
            ("Passe", (f, v) => f.Passe = v), ("Drible", (f, v) => f.Drible = v), ("Defesa", (f, v) => f.Defesa = v),
            ("Finalização", (f, v) => f.Finalizacao = v), ("Físico", (f, v) => f.Fisico = v), ("Mentalidade", (f, v) => f.Mentalidade = v),
            ("Reflexo", (f, v) => f.Reflexo = v), ("Posicionamento", (f, v) => f.Posicionamento = v),
        };

        public static Ficha[] Iguais() => Enumerable.Range(0, 10).Select(_ => new Ficha()).ToArray();

        // Muda um atributo do time 0 inteiro.
        public static Ficha[] Com(string atributo, int valor)
        {
            var f = Iguais();
            var muda = Atributos.First(x => x.nome == atributo).muda;
            for (int i = 0; i < 5; i++) muda(f[i], valor);
            return f;
        }

        public class Media
        {
            public NumerosDoTime[] Soma = { new NumerosDoTime(), new NumerosDoTime() };
            public int Jogos; public double MaiorEspera, Saldo, ErroDoSaldo;
            public List<(double prevista, bool certo)> Passes = new List<(double, bool)>(), Chutes = new List<(double, bool)>();
            public double PorJogo(Func<NumerosDoTime, double> f) => (f(Soma[0]) + f(Soma[1])) / Jogos;
        }

        public static Media Medir(Ficha[] fichas, AjustesJogo a, int jogos)
        {
            var ps = new Partida[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) },
                i => ps[i] = SimuladorDeJogo.Jogar(fichas, a, new XorShiftRandom(Semente + (ulong)i)));
            var m = new Media { Jogos = jogos };
            double quadrados = 0;
            foreach (var p in ps)
            {
                for (int t = 0; t < 2; t++)
                {
                    var s = m.Soma[t]; var x = p.Times[t];
                    s.Gols += x.Gols; s.Chutes += x.Chutes; s.NoAlvo += x.NoAlvo; s.Defesas += x.Defesas; s.Passes += x.Passes; s.Certos += x.Certos;
                    s.Disputas += x.Disputas; s.Dribles += x.Dribles; s.Decisoes += x.Decisoes; s.Posse += x.Posse; s.Perda += x.Perda;
                }
                double d = p.Times[0].Gols - p.Times[1].Gols;
                m.Saldo += d; quadrados += d * d;
                m.MaiorEspera = Math.Max(m.MaiorEspera, p.MaiorEspera);
                m.Passes.AddRange(p.PassesPrevistos); m.Chutes.AddRange(p.ChutesPrevistos);
            }
            m.Saldo /= jogos;
            m.ErroDoSaldo = Math.Sqrt((quadrados / jogos - m.Saldo * m.Saldo) / jogos);
            return m;
        }

        public static string N(double v, int casas = 2) => v.ToString("F" + casas, Pt);

        static void Calibracao(string nome, List<(double prevista, bool certo)> l)
        {
            Console.WriteLine($"  {nome}: previsto -> aconteceu");
            foreach (var g in l.GroupBy(x => Math.Min(4, (int)(x.prevista * 5))).OrderBy(g => g.Key))
                Console.WriteLine($"    {N(g.Average(x => x.prevista) * 100, 0),3}% -> {N(g.Average(x => x.certo ? 100.0 : 0), 0),3}%  ({g.Count()})");
        }

        public static void Resumo(Media m)
        {
            Console.WriteLine($"  Por jogo: {N(m.PorJogo(x => x.Gols))} gols, {N(m.PorJogo(x => x.Chutes), 1)} chutes ({N(m.PorJogo(x => x.NoAlvo), 1)} no alvo), "
                + $"{N(m.PorJogo(x => x.Passes), 1)} passes ({N(100 * m.PorJogo(x => x.Certos) / m.PorJogo(x => x.Passes), 0)}% certos), "
                + $"{N(m.PorJogo(x => x.Disputas), 1)} disputas ({N(100 * m.PorJogo(x => x.Dribles) / m.PorJogo(x => x.Disputas), 0)}% para quem tem a bola), "
                + $"{N(m.PorJogo(x => x.Decisoes), 0)} decisões, bola com dono {N(m.PorJogo(x => x.Posse) / 3, 0)}% do tempo");
        }

        public static int Conferir(int jogos)
        {
            var a = new AjustesJogo();
            int falhas = 0;
            void Ver(string regra, bool ok, string medida) { if (!ok) falhas++; Console.WriteLine($"{(ok ? "OK    " : "FALHOU")} {regra}: {medida}"); }

            var relogio = Stopwatch.StartNew();
            for (int i = 0; i < 40; i++) SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom((ulong)i));
            double ms = relogio.Elapsed.TotalMilliseconds / 40;

            var igual = Medir(Iguais(), a, jogos);
            Resumo(igual);
            Calibracao("Passe", igual.Passes);
            Calibracao("Chute", igual.Chutes);

            Ver("Mesma semente, mesmo jogo", Assinatura(a) == Assinatura(a), Assinatura(a).ToString("x16"));
            Ver("Times iguais, sem lado favorecido", Math.Abs(igual.Saldo) < 3 * igual.ErroDoSaldo, $"saldo {N(igual.Saldo)} ± {N(igual.ErroDoSaldo)} gol");
            Ver("A bola nunca fica esquecida", igual.MaiorEspera < 15, $"maior tempo sem dono {N(igual.MaiorEspera, 1)} s");
            var um = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente), true);
            Ver("Toda escolha é a maior nota vista", um.Decisoes.All(d => d.Opcoes.All(o => o.Vista <= d.Opcoes[d.Escolhida].Vista)), $"{um.Decisoes.Count} decisões registradas em um jogo");
            bool placares = Enumerable.Range(0, 200).All(i =>
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i));
                int Do(int time) => p.Eventos.Count(e => (e.Lance == Lance.Gol && e.Jogador / 5 == time) || (e.Lance == Lance.GolContra && e.Jogador / 5 != time));
                return Do(0) == p.Times[0].Gols && Do(1) == p.Times[1].Gols;
            });
            Ver("Os lances registrados explicam o placar", placares, "200 jogos conferidos");
            var fino = Medir(Iguais(), new AjustesJogo { Passo = 0.125 }, jogos / 2);
            Ver("Passo menor não muda o tipo de jogo", Math.Abs(fino.PorJogo(x => x.Gols) / igual.PorJogo(x => x.Gols) - 1) < 0.25, $"gols {N(igual.PorJogo(x => x.Gols))} com 0,25 s e {N(fino.PorJogo(x => x.Gols))} com 0,125 s");

            Media Forte(string n) => Medir(Com(n, 15), a, jogos);
            double Certos(NumerosDoTime x) => (double)x.Certos / x.Passes;
            Media m = Forte("Passe"); Ver("Mais Passe acerta mais passes", Certos(m.Soma[0]) > Certos(m.Soma[1]), $"{N(100 * Certos(m.Soma[0]), 1)}% contra {N(100 * Certos(m.Soma[1]), 1)}%");
            Mostrar("Passe", m);
            double Drib(NumerosDoTime x) => (double)x.Dribles / x.Disputas;
            m = Forte("Drible"); Ver("Mais Drible ganha mais disputas", Drib(m.Soma[0]) > Drib(m.Soma[1]), $"{N(100 * Drib(m.Soma[0]), 1)}% contra {N(100 * Drib(m.Soma[1]), 1)}%"); Mostrar("Drible", m);
            m = Forte("Defesa"); Ver("Mais Defesa toma mais a bola", Drib(m.Soma[1]) < Drib(m.Soma[0]), $"adversário ganha {N(100 * Drib(m.Soma[1]), 1)}% em vez de {N(100 * Drib(m.Soma[0]), 1)}%"); Mostrar("Defesa", m);
            double Conv(NumerosDoTime x) => (double)x.Gols / x.Chutes;
            m = Forte("Finalização"); Ver("Mais Finalização converte mais", Conv(m.Soma[0]) > Conv(m.Soma[1]), $"{N(100 * Conv(m.Soma[0]), 1)}% contra {N(100 * Conv(m.Soma[1]), 1)}%"); Mostrar("Finalização", m);
            m = Forte("Reflexo"); Ver("Mais Reflexo sofre menos gols", m.Saldo > 2 * m.ErroDoSaldo, $"{N((double)m.Soma[1].Gols / jogos)} contra {N((double)m.Soma[0].Gols / jogos)} por jogo"); Mostrar("Reflexo", m);
            m = Forte("Posicionamento"); Ver("Mais Posicionamento sofre menos gols", m.Saldo > 2 * m.ErroDoSaldo, $"{N((double)m.Soma[1].Gols / jogos)} contra {N((double)m.Soma[0].Gols / jogos)} por jogo"); Mostrar("Posicionamento", m);
            double Perda(NumerosDoTime x) => 1000 * x.Perda / x.Decisoes;
            m = Forte("Mentalidade"); Ver("Mais Mentalidade escolhe melhor", Perda(m.Soma[0]) < Perda(m.Soma[1]), $"perde {N(Perda(m.Soma[0]), 1)} contra {N(Perda(m.Soma[1]), 1)} milésimos de nota por decisão"); Mostrar("Mentalidade", m);
            m = Forte("Físico"); Ver("Mais Físico melhora o saldo", m.Saldo > 2 * m.ErroDoSaldo, $"{N(m.Saldo)} gol por jogo"); Mostrar("Físico", m);
            Ver("Rápido o bastante", ms < 100, $"{N(ms, 1)} ms por jogo de 5 minutos, em um núcleo");

            Console.WriteLine(falhas == 0 ? "Todas as regras passaram." : $"{falhas} regra(s) falharam.");
            return falhas == 0 ? 0 : 1;
        }

        // De onde e com que frequência cada ação acontece, para achar o que está torto.
        public static void Diagnostico(int jogos)
        {
            var a = new AjustesJogo(); var conta = new Dictionary<string, List<double>>();
            void Mais(string k, double v) { if (!conta.TryGetValue(k, out var l)) conta[k] = l = new List<double>(); l.Add(v); }
            for (int i = 0; i < jogos; i++)
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i), true);
                foreach (var d in p.Decisoes)
                {
                    var o = d.Opcoes[d.Escolhida]; var f = p.Fotos[(int)Math.Round(d.Tempo / a.Passo)];
                    Mais(o.Acao + (d.Jogador % 5 == 0 ? " (goleiro)" : ""), (o.Ponto - f.Jogadores[d.Jogador]).Tamanho);
                }
                foreach (var e in p.Eventos)
                {
                    Mais("evento " + e.Lance, 0);
                    if (e.Decisao >= 0 && p.Decisoes[e.Decisao].Opcoes[p.Decisoes[e.Decisao].Escolhida].Acao == Acao.Chutar && e.Lance != Lance.Chute)
                    {
                        var c = p.Decisoes[e.Decisao]; var f0 = p.Fotos[(int)Math.Round(c.Tempo / a.Passo)]; var g = new Vetor(c.Jogador < 5 ? a.CampoX : 0, a.CampoY / 2);
                        double dist = (g - f0.Jogadores[c.Jogador]).Tamanho; int goleiro = c.Jogador < 5 ? 5 : 0;
                        Mais($"chute de {(int)(dist / 8) * 8:00} m -> {e.Lance}", (f0.Jogadores[goleiro] - g).Tamanho);
                    }
                    if (e.Decisao < 0 || (e.Lance != Lance.Passe && e.Lance != Lance.PasseErrado && e.Lance != Lance.ParaFora)) continue;
                    var d = p.Decisoes[e.Decisao]; var o = d.Opcoes[d.Escolhida];
                    if (o.Acao != Acao.Passar || o.Chance < 0.85) continue;
                    var antes = p.Fotos[(int)Math.Round(d.Tempo / a.Passo)];
                    string de = e.Lance == Lance.ParaFora ? "saiu" : e.Lance == Lance.Passe ? (e.Outro == o.Para ? "alvo" : "outro companheiro") : "adversário vaga " + e.Outro % 5;
                    Mais("passe fácil -> " + de, (o.Ponto - antes.Jogadores[d.Jogador]).Tamanho);
                }
            }
            foreach (var k in conta.OrderBy(k => k.Key)) Console.WriteLine($"  {k.Key}: {N((double)k.Value.Count / jogos, 1)} por jogo, distância média {N(k.Value.Average(), 1)} m");
            Resumo(Medir(Iguais(), a, jogos));
            var m = Medir(Iguais(), a, jogos); Calibracao("Passe", m.Passes); Calibracao("Chute", m.Chutes);
        }

        // O valor real de ter a bola em cada lugar: com que frequência o time (e o adversário) marca nos segundos seguintes.
        public static void Valores(int jogos)
        {
            var a = new AjustesJogo(); const double janela = 12;
            var linhas = new List<(int d, bool livre, bool nosso, bool deles)>();
            for (int i = 0; i < jogos; i++)
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i), true);
                var gols = p.Eventos.Where(e => e.Lance == Lance.Gol || e.Lance == Lance.GolContra)
                    .Select(e => (e.Tempo, time: e.Lance == Lance.Gol ? e.Jogador / 5 : 1 - e.Jogador / 5)).ToList();
                foreach (var f in p.Fotos)
                {
                    if (f.Dono < 0 || f.Dono % 5 == 0) continue;
                    int time = f.Dono / 5; var eu = f.Jogadores[f.Dono];
                    double d = (eu - new Vetor(time == 0 ? a.CampoX : 0, a.CampoY / 2)).Tamanho;
                    double perto = Enumerable.Range(0, 10).Where(k => k / 5 != time).Min(k => (f.Jogadores[k] - eu).Tamanho);
                    var g = gols.FirstOrDefault(x => x.Tempo >= f.Tempo && x.Tempo < f.Tempo + janela);
                    bool houve = gols.Any(x => x.Tempo >= f.Tempo && x.Tempo < f.Tempo + janela);
                    linhas.Add(((int)(d / 6) * 6, perto > 3, houve && g.time == time, houve && g.time != time));
                }
            }
            Console.WriteLine("  distância do gol: marca / sofre em 12 s (livre | marcado); saldo medido e crença em uso");
            foreach (var g in linhas.GroupBy(x => x.d).OrderBy(g => g.Key))
            {
                string S(bool livre) { var l = g.Where(x => x.livre == livre).ToList(); return l.Count == 0 ? "-" : $"{N(100 * l.Average(x => x.nosso ? 1.0 : 0), 0)}/{N(100 * l.Average(x => x.deles ? 1.0 : 0), 0)}% ({l.Count})"; }
                Console.WriteLine($"  {g.Key,2} m: {S(true)} | {S(false)}; {N(100 * g.Average(x => (x.nosso ? 1.0 : 0) - (x.deles ? 1.0 : 0)), 0)}%, {N(100 * a.Crencas[Math.Min(g.Key / 6, a.Crencas.Length - 1)], 0)}%");
            }
        }

        static void Mostrar(string nome, Media m) => Console.WriteLine($"         {nome} 15 contra 10: saldo {(m.Saldo >= 0 ? "+" : "")}{N(m.Saldo)} ± {N(m.ErroDoSaldo)} gol por jogo");

        public static ulong Assinatura(AjustesJogo a)
        {
            ulong h = 14695981039346656037UL;
            void Junta(double v) { unchecked { h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(v)) * 1099511628211UL; } }
            for (int i = 0; i < 6; i++)
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom((ulong)i), true);
                foreach (var f in p.Fotos) { Junta(f.Bola.X); Junta(f.Bola.Y); foreach (var j in f.Jogadores) { Junta(j.X); Junta(j.Y); } }
                foreach (var d in p.Decisoes) foreach (var o in d.Opcoes) Junta(o.Vista);
            }
            return h;
        }
    }
}
