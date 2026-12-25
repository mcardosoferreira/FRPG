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
            ("Finalização", (f, v) => f.Finalizacao = v), ("Físico", (f, v) => f.Fisico = v), ("Inteligência", (f, v) => f.Inteligencia = v),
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
            public int Jogos; public double MaiorEspera, Saldo, ErroDoSaldo, Parado;
            public List<(double prevista, bool certo)> Passes = new List<(double, bool)>(), Chutes = new List<(double, bool)>();
            public double PorJogo(Func<NumerosDoTime, double> f) => (f(Soma[0]) + f(Soma[1])) / Jogos;
        }

        public static Media Medir(Ficha[] fichas, AjustesJogo a, int jogos, int primeiro = 0)
        {
            var ps = new Partida[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) },
                i => ps[i] = SimuladorDeJogo.Jogar(fichas, a, new XorShiftRandom(Semente + (ulong)(primeiro + i))));
            var m = new Media { Jogos = jogos };
            double quadrados = 0;
            foreach (var p in ps)
            {
                for (int t = 0; t < 2; t++)
                {
                    var s = m.Soma[t]; var x = p.Times[t];
                    s.Gols += x.Gols; s.Chutes += x.Chutes; s.Chutoes += x.Chutoes; s.NoAlvo += x.NoAlvo; s.Defesas += x.Defesas; s.Passes += x.Passes; s.Certos += x.Certos; s.Enfiados += x.Enfiados; s.EnfiadosCertos += x.EnfiadosCertos; s.Corridas += x.Corridas;
                    s.Encaixadas += x.Encaixadas; s.Rebatidas += x.Rebatidas; s.Falhas += x.Falhas; s.Escanteios += x.Escanteios; s.GolsDeEscanteio += x.GolsDeEscanteio; s.Disputas += x.Disputas; s.Dribles += x.Dribles; s.Decisoes += x.Decisoes; s.Posse += x.Posse; s.Perda += x.Perda;
                }
                double d = p.Times[0].Gols - p.Times[1].Gols;
                m.Saldo += d; quadrados += d * d;
                m.Parado += p.Paradas.Sum(x => x.ate - x.de) / jogos;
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
            Console.WriteLine($"  Por jogo: {N(m.PorJogo(x => x.Gols))} gols, {N(m.PorJogo(x => x.Chutes), 1)} chutes ({N(m.PorJogo(x => x.NoAlvo), 1)} no alvo), {N(m.PorJogo(x => x.Chutoes), 1)} chutões, "
                + $"{N(m.PorJogo(x => x.Passes), 1)} passes ({N(100 * m.PorJogo(x => x.Certos) / m.PorJogo(x => x.Passes), 0)}% certos), "
                + $"{N(m.PorJogo(x => x.Enfiados), 1)} enfiados ({N(100 * m.PorJogo(x => x.EnfiadosCertos) / Math.Max(0.001, m.PorJogo(x => x.Enfiados)), 0)}% certos) em {N(m.PorJogo(x => x.Corridas), 1)} corridas, "
                + $"{N(m.PorJogo(x => x.Disputas), 1)} disputas ({N(100 * m.PorJogo(x => x.Dribles) / m.PorJogo(x => x.Disputas), 0)}% para quem tem a bola), "
                + $"{N(m.PorJogo(x => x.Decisoes), 0)} decisões, bola com dono {N(m.PorJogo(x => x.Posse) / 3, 0)}% do tempo, "
                + $"{N(m.PorJogo(x => x.Escanteios), 1)} escanteios ({N(m.PorJogo(x => x.GolsDeEscanteio))} gol), relógio parado por {N(m.Parado, 0)} s");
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
            // Daqui em diante, jogos que não serviram para ajustar os números.
            const int novos = 100000;
            var lados = Medir(Iguais(), a, jogos * 4, novos);
            Ver("Times iguais, sem lado favorecido", Math.Abs(lados.Saldo) < 3 * lados.ErroDoSaldo, $"saldo {N(lados.Saldo)} ± {N(lados.ErroDoSaldo)} gol");
            var com = Devolucoes(a, 200); var sem = Devolucoes(new AjustesJogo { GoleiroSemDevolucao = false }, 200);
            Ver("Goleiro não recebe devolução", com.proibidas == 0 && sem.proibidas > 0 && com.legais > 0,
                $"{com.proibidas} em 200 jogos (sem a regra, {sem.proibidas}); passes permitidos ao goleiro: {com.legais}");
            double firme = Trocas(a, 100), solto = Trocas(new AjustesJogo { Firmeza = 0 }, 100);
            Ver("Quem procura espaço não fica trocando de ideia", firme < solto / 2, $"muda de lugar em {N(100 * firme, 1)}% das reavaliações (sem firmeza, {N(100 * solto, 1)}%)");
            double foge = Escapadas(a, 200, novos), fugia = Escapadas(new AjustesJogo { ChegaComABola = false, FreioNaBola = 0, Freio = 0 }, 200, novos);
            Ver("Quem está na linha da bola não foge dela", foge < fugia / 2, $"deixa passar {N(foge)} vez por jogo (sem a regra, {N(fugia)})");
            var fr = Freadas(a, 200, novos); var fv = Freadas(new AjustesJogo { Freio = 0 }, 200, novos);
            Ver("Quem perde o lance não vai parar longe", fr.passe < 0.75 * fv.passe && fr.bote < 0.75 * fv.bote,
                $"depois de perder o passe, anda mais {N(fr.passe, 1)} m; o bote, {N(fr.bote, 1)} m (com o freio igual à arrancada, {N(fv.passe, 1)} e {N(fv.bote, 1)} m)");
            Ver("Tempo de chegada previsto bate com a corrida", ErroDaChegada(a) < 0.05, $"maior diferença {N(ErroDaChegada(a), 3)} s");
            var dom = Dominios(a, 200, novos);
            Ver("Com a frente livre, dominam mais para a frente", dom[0].frente > 0.5 && dom[0].tras < 0.25, $"frente {N(100 * dom[0].frente, 0)}%, lado {N(100 * dom[0].lado, 0)}%, trás {N(100 * dom[0].tras, 0)}%; com adversário à frente: {N(100 * dom[1].frente, 0)}%, {N(100 * dom[1].lado, 0)}%, {N(100 * dom[1].tras, 0)}%");
            Ver("Chutão é exceção", igual.PorJogo(x => x.Chutoes) < 0.2 * igual.PorJogo(x => x.Passes), $"{N(igual.PorJogo(x => x.Chutoes), 1)} por jogo, contra {N(igual.PorJogo(x => x.Passes), 1)} passes");
            var vz = FrenteVazia(a, 300, novos); var va = FrenteVazia(new AjustesJogo { GostoPelaConducao = 0, PasseVeCorrida = false, SoOMaisPerigoso = false, BordaDaConducao = 0.4 }, 300, novos);
            Ver("Com a frente vazia, conduzem para a frente mais do que tocam", vz.conduz > vz.toca && vz.toca < va.toca, $"conduzem {N(100 * vz.conduz, 0)}%, tocam {N(100 * vz.toca, 0)}% (sem a regra, {N(100 * va.conduz, 0)}% e {N(100 * va.toca, 0)}%)");
            double cl = CampoLivre(a, 200, novos), cs = CampoLivre(new AjustesJogo { CorreNoCampoLivre = false, GostoPelaConducao = 0 }, 200, novos);
            Ver("Com campo livre até o gol, quase sempre conduzem", cl > 0.9 && cl > cs, $"de 13 a 30 m do gol, conduzem para a frente em {N(100 * cl, 0)}% das decisões (sem a regra, {N(100 * cs, 0)}%)");
            var bt = Botes(a, 300, novos);
            Ver("Desarme por trás é mais difícil que de lado, e de lado mais que de frente", bt.tras < bt.lado && bt.lado < bt.frente, $"toma a bola em {N(100 * bt.frente, 0)}% de frente, {N(100 * bt.lado, 0)}% de lado e {N(100 * bt.tras, 0)}% por trás");
            Ver("Quem perde o bote espera para dar outro", bt.menor > a.PerdeuADisputa - 1e-6, $"menor intervalo do mesmo marcador: {N(bt.menor)} s");
            double lento = DemoraMais(a, 200, novos, 1), lentoAntes = DemoraMais(new AjustesJogo { DominioMaximo = 0.5 }, 200, novos, 1);
            Ver("Quem recebe um passe decide em até 1 segundo", lento == 0 && lentoAntes > 0, $"{N(100 * lento, 0)}% passam de 1 s (com o domínio de antes, {N(100 * lentoAntes, 0)}%)");
            Rebatidas(a, jogos, novos, Ver);
            BolaFora(a, jogos, novos, Ver);
            var tc = Tortos(a, 1500, novos);
            Ver("Chutão é muito menos preciso que o passe", tc.chutao > 2 * tc.passe, $"desvio típico em 10 m: {N(tc.chutao, 1)} m, contra {N(tc.passe, 1)} m do passe; {N(100 * tc.nossa, 0)}% ficam com o time, em {tc.quantos} chutões");
            var tf = Tortos(a, 1500, novos, "Finalização");
            Ver("Finalização não muda o chutão", Math.Abs(tf.chutao / tc.chutao - 1) < 0.2, $"{N(tf.chutao, 1)} m com Finalização 20, contra {N(tc.chutao, 1)} m com 10");
            Ver("Cada ponto de atributo muda alguma coisa", CadaPonto(a), "os 19 aumentos, de 1 a 20, nas quinze medidas");
            Ver("A bola nunca fica esquecida", igual.MaiorEspera < 15, $"maior tempo sem dono {N(igual.MaiorEspera, 1)} s");
            var um = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente), true);
            var inicios = Enumerable.Range(0, Momento5.Casos.Length).SelectMany(c => Enumerable.Range(0, Momento5.JogosDo(c)).Select(k => string.Join(" ", Momento5.Jogar(c, k, a).Eventos.Take(5).Select(e => $"{e.Lance}{e.Jogador}/{e.Outro}")))).ToList();
            Ver("As partidas da página começam diferentes", inicios.Distinct().Count() == inicios.Count, $"{inicios.Distinct().Count()} inícios diferentes em {inicios.Count} partidas");
            Ver("Toda escolha é a maior nota vista", um.Decisoes.All(d => d.Opcoes.All(o => o.Vista <= d.Opcoes[d.Escolhida].Vista)), $"{um.Decisoes.Count} decisões registradas em um jogo");
            bool placares = Enumerable.Range(0, 200).All(i =>
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i));
                int Do(int time) => p.Eventos.Count(e => (e.Lance == Lance.Gol && e.Jogador / 5 == time) || (e.Lance == Lance.GolContra && e.Jogador / 5 != time));
                return Do(0) == p.Times[0].Gols && Do(1) == p.Times[1].Gols;
            });
            Ver("Os lances registrados explicam o placar", placares, "200 jogos conferidos");
            double usado = lados.PorJogo(x => x.Gols), fino = Medir(Iguais(), new AjustesJogo { Passo = a.Passo / 2 }, jogos * 4, novos).PorJogo(x => x.Gols);
            Ver("Passo menor não muda o resultado", Math.Abs(fino / usado - 1) < 0.1, $"gols {N(usado)} com 1/32 s e {N(fino)} com 1/64 s, diferença de {N(100 * Math.Abs(fino / usado - 1), 0)}%");

            var saldos = new List<(string nome, double saldo, double erro)>();
            Media Forte(string n, int vezes = 2) { var f = Medir(Com(n, 15), a, jogos * vezes, novos); saldos.Add((n, f.Saldo, f.ErroDoSaldo)); return f; }
            double Certos(NumerosDoTime x) => (double)x.Certos / x.Passes;
            // Quem passa melhor arrisca passes mais difíceis, e a porcentagem do jogo não mostra a melhora.
            // Por isso a regra compara as mesmas escolhas, mudando só o toque.
            Media m = Medir(Com("Passe", 15), new AjustesJogo { EscolheComPasse = 10 }, jogos * 2, novos);
            Ver("Com as mesmas escolhas, mais Passe acerta mais", Certos(m.Soma[0]) > Certos(m.Soma[1]), $"{N(100 * Certos(m.Soma[0]), 1)}% contra {N(100 * Certos(m.Soma[1]), 1)}%");
            // Passe, Defesa, Reflexo e Inteligência podem pesar pouco no saldo: com poucos jogos, o efeito some no acaso.
            m = Forte("Passe", 8); Console.WriteLine($"         Escolhendo cada um do seu jeito: {N(100 * Certos(m.Soma[0]), 1)}% contra {N(100 * Certos(m.Soma[1]), 1)}%"); Mostrar("Passe", m);
            double Enf(NumerosDoTime t) => (double)t.EnfiadosCertos / Math.Max(1, t.Enfiados);
            Ver("Mais Passe acerta mais passes enfiados", Enf(m.Soma[0]) > Enf(m.Soma[1]), $"{N(100 * Enf(m.Soma[0]), 1)}% de {N((double)m.Soma[0].Enfiados / m.Jogos, 1)} contra {N(100 * Enf(m.Soma[1]), 1)}% de {N((double)m.Soma[1].Enfiados / m.Jogos, 1)} por jogo");
            Ver("Nem toda corrida recebe a bola", m.Soma[0].Corridas > m.Soma[0].Enfiados && m.Soma[1].Corridas > m.Soma[1].Enfiados, $"{N((double)m.Soma[0].Corridas / m.Jogos, 1)} corridas por time em cada jogo");
            double Drib(NumerosDoTime x) => (double)x.Dribles / x.Disputas;
            m = Forte("Drible"); Ver("Mais Drible ganha mais disputas", Drib(m.Soma[0]) > Drib(m.Soma[1]), $"{N(100 * Drib(m.Soma[0]), 1)}% contra {N(100 * Drib(m.Soma[1]), 1)}%"); Mostrar("Drible", m);
            m = Forte("Defesa", 6); Ver("Mais Defesa toma mais a bola", Drib(m.Soma[1]) < Drib(m.Soma[0]), $"adversário ganha {N(100 * Drib(m.Soma[1]), 1)}% em vez de {N(100 * Drib(m.Soma[0]), 1)}%"); Mostrar("Defesa", m);
            double Conv(NumerosDoTime x) => (double)x.Gols / x.Chutes;
            m = Forte("Finalização"); Ver("Mais Finalização converte mais", Conv(m.Soma[0]) > Conv(m.Soma[1]), $"{N(100 * Conv(m.Soma[0]), 1)}% contra {N(100 * Conv(m.Soma[1]), 1)}%"); Mostrar("Finalização", m);
            m = Forte("Reflexo", 6); Ver("Mais Reflexo sofre menos gols", m.Saldo > 2 * m.ErroDoSaldo, $"{N((double)m.Soma[1].Gols / m.Jogos)} contra {N((double)m.Soma[0].Gols / m.Jogos)} por jogo"); Mostrar("Reflexo", m);
            m = Forte("Posicionamento"); Ver("Mais Posicionamento sofre menos gols", m.Saldo > 2 * m.ErroDoSaldo, $"{N((double)m.Soma[1].Gols / m.Jogos)} contra {N((double)m.Soma[0].Gols / m.Jogos)} por jogo"); Mostrar("Posicionamento", m);
            double Perda(NumerosDoTime x) => 1000 * x.Perda / x.Decisoes;
            m = Forte("Inteligência", 6); Ver("Mais Inteligência escolhe melhor", Perda(m.Soma[0]) < Perda(m.Soma[1]), $"perde {N(Perda(m.Soma[0]), 1)} contra {N(Perda(m.Soma[1]), 1)} milésimos de nota por decisão"); Mostrar("Inteligência", m);
            m = Forte("Físico"); Ver("Mais Físico melhora o saldo", m.Saldo > 2 * m.ErroDoSaldo, $"{N(m.Saldo)} gol por jogo"); Mostrar("Físico", m);
            var ritmos = new[] { 1, 5, 10, 15, 20 }.Select(a.RitmoComBola).ToArray(); var soltos = new[] { 1, 10, 15, 20 }.Select(a.RitmoLivre).ToArray();
            Ver("Com campo livre conduz mais rápido, sem passar de quem corre sem a bola", Enumerable.Range(1, 20).All(d => a.RitmoLivre(d) > a.RitmoComBola(d) && a.RitmoLivre(d) < 1), string.Join(" ", soltos.Select(r => N(100 * r, 0) + "%")) + " da velocidade sem a bola, com Drible 1, 10, 15 e 20");
            Ver("Com a bola corre menos, e mais Drible corre mais", ritmos.All(r => r < 1) && ritmos.Zip(ritmos.Skip(1), (x, y) => x < y).All(x => x), string.Join(" ", ritmos.Select(r => N(100 * r, 0) + "%")) + " da velocidade sem a bola");
            Ver("Todo atributo ajuda a vencer", saldos.All(s => s.saldo > 2 * s.erro), "o que menos ajuda é " + saldos.OrderBy(s => s.saldo).First().nome);
            var maior = saldos.OrderByDescending(s => s.saldo).First();
            double outros = saldos.Where(s => s.nome != maior.nome).Average(s => s.saldo);
            Ver("Nenhum atributo manda sozinho", maior.saldo < 3 * outros, $"o maior é {maior.nome}, {N(maior.saldo / outros, 1)} vezes a média dos outros (limite 3)");
            Ver("Rápido o bastante", ms < 100, $"{N(ms, 1)} ms por jogo de 5 minutos, em um núcleo");

            Console.WriteLine(falhas == 0 ? "Todas as regras passaram." : $"{falhas} regra(s) falharam.");
            return falhas == 0 ? 0 : 1;
        }

        public static void Chutao()
        {
            foreach (var com in new[] { null, "Finalização", "Passe" }) { var t = Tortos(new AjustesJogo(), 1500, 100000, com); Console.WriteLine($"{com ?? "todos 10"}{(com == null ? "" : " 20")}: chutão {N(t.chutao)} m em 10, passe {N(t.passe)} m, com o time {N(100 * t.nossa, 0)}%, {t.quantos} chutões"); }
        }

        // Frente vazia: nenhum adversário de 0 a 10 m à frente, numa faixa de 4 m para cada lado, e o gol a mais de 13 m.
        static (double conduz, double toca) FrenteVazia(AjustesJogo a, int jogos, ulong desde)
        {
            int todas = 0, conduz = 0, toca = 0; object trava = new object();
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + desde + (ulong)i), true); int n = 0, c = 0, t = 0;
                foreach (var d in p.Decisoes)
                {
                    int time = d.Jogador / 5, s = Avaliador.Frente(time); if (d.Jogador % 5 == 0 || d.Cobranca) continue;
                    var f = p.Fotos[(int)Math.Round(d.Tempo / a.Pensar)]; var eu = f.Jogadores[d.Jogador];
                    if ((new Vetor(time == 0 ? a.CampoX : 0, a.CampoY / 2) - eu).Tamanho < 13) continue;
                    if (!Enumerable.Range(0, 10).Where(q => q / 5 != time).All(q => { var v = f.Jogadores[q] - eu; return v.X * s < 0 || v.X * s > 10 || Math.Abs(v.Y) > 4; })) continue;
                    var o = d.Opcoes[d.Escolhida]; n++;
                    if (o.Acao == Acao.Passar) t++; else if (o.Acao == Acao.Conduzir && (o.Ponto.X - eu.X) * s > a.Conducao / 2) c++;
                }
                lock (trava) { todas += n; conduz += c; toca += t; }
            });
            return ((double)conduz / Math.Max(1, todas), (double)toca / Math.Max(1, todas));
        }

        static Partida[] Gravadas(AjustesJogo a, int jogos, ulong desde)
        {
            var ps = new Partida[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i => ps[i] = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + desde + (ulong)i), true));
            return ps;
        }

        // De 13 a 30 m do gol, sem adversário de linha no caminho: em quantas decisões conduz para a frente.
        static double CampoLivre(AjustesJogo a, int jogos, ulong desde)
        {
            int todas = 0, conduz = 0;
            foreach (var p in Gravadas(a, jogos, desde))
                foreach (var d in p.Decisoes)
                {
                    int time = d.Jogador / 5; if (d.Jogador % 5 == 0 || d.Cobranca) continue;
                    var f = p.Fotos[(int)Math.Round(d.Tempo / a.Pensar)]; var eu = f.Jogadores[d.Jogador];
                    var v = new Vetor(time == 0 ? a.CampoX : 0, a.CampoY / 2) - eu; if (v.Tamanho < 13 || v.Tamanho > 30) continue;
                    if (Enumerable.Range(0, 10).Any(q => { if (q / 5 == time || q % 5 == 0) return false; var w = f.Jogadores[q] - eu; double ao = w.Escalar(v.Direcao); return ao > 0 && ao < v.Tamanho && Math.Abs(w.Escalar(v.Direcao.Lado)) < a.FaixaLivre; })) continue;
                    var o = d.Opcoes[d.Escolhida]; todas++;
                    if (o.Acao == Acao.Conduzir && (o.Ponto.X - eu.X) * Avaliador.Frente(time) > a.Conducao / 2) conduz++;
                }
            return (double)conduz / Math.Max(1, todas);
        }

        // Quantas vezes o marcador toma a bola, pelo lado de onde vem, e o menor tempo entre perder um bote e disputar de novo.
        static (double frente, double lado, double tras, double menor) Botes(AjustesJogo a, int jogos, ulong desde)
        {
            var n = new int[3]; var tomou = new int[3]; double menor = 99;
            foreach (var p in Gravadas(a, jogos, desde))
            {
                var perdeu = new double[10]; for (int i = 0; i < 10; i++) perdeu[i] = -99;
                foreach (var e in p.Eventos)
                {
                    if (e.Lance != Lance.Drible && e.Lance != Lance.Desarme) continue;
                    int marcador = e.Lance == Lance.Drible ? e.Outro : e.Jogador, k = e.Cos >= 0.5 ? 0 : e.Cos > -0.5 ? 1 : 2;
                    menor = Math.Min(menor, e.Tempo - perdeu[marcador]);
                    n[k]++; if (e.Lance == Lance.Desarme) tomou[k]++; else perdeu[marcador] = e.Tempo;
                }
            }
            double Parte(int k) => (double)tomou[k] / Math.Max(1, n[k]);
            return (Parte(0), Parte(1), Parte(2), menor);
        }

        // De quem recebe um passe e chega a decidir, quantos levam mais do que este tempo. O goleiro não conta: ele segura a bola.
        static double DemoraMais(AjustesJogo a, int jogos, ulong desde, double limite)
        {
            int todos = 0, demoram = 0;
            foreach (var p in Gravadas(a, jogos, desde))
                for (int i = 0; i < p.Eventos.Count; i++)
                {
                    var e = p.Eventos[i]; if (e.Lance != Lance.Passe || e.Outro % 5 == 0) continue;
                    var d = p.Decisoes.FirstOrDefault(x => x.Tempo >= e.Tempo - 1e-9); if (d == null || d.Jogador != e.Outro) continue;
                    if (p.Eventos.Skip(i + 1).TakeWhile(x => x.Tempo < d.Tempo).Any(x => x.Lance != Lance.Drible)) continue; // perdeu a bola e a recuperou
                    todos++; if (d.Tempo - e.Tempo > limite + 1e-6) demoram++;
                }
            return (double)demoram / Math.Max(1, todos);
        }

        // Quanto a bola sai torta de um chutão e de um passe, em metros a cada 10, e quantos chutões ficam com o time.
        static (double chutao, double passe, double nossa, int quantos) Tortos(AjustesJogo a, int jogos, ulong desde, string com = null)
        {
            double sc = 0, sp = 0; int nc = 0, np = 0, nossas = 0;
            object trava = new object();
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                var fichas = Iguais(); if (com != null) foreach (var f in fichas) Atributos.First(x => x.nome == com).muda(f, 20);
                var p = SimuladorDeJogo.Jogar(fichas, a, new XorShiftRandom(Semente + desde + (ulong)i), true);
                foreach (var d in p.Decisoes)
                {
                    var o = d.Opcoes[d.Escolhida]; if (o.Acao != Acao.Afastar && o.Acao != Acao.Passar) continue;
                    double torto = 10 * d.Torto;
                    lock (trava)
                    {
                        if (o.Acao == Acao.Passar) { sp += torto * torto; np++; continue; }
                        sc += torto * torto; nc++;
                        var pega = p.Fotos.FirstOrDefault(f => f.Tempo > d.Tempo && f.Dono >= 0); if (pega != null && pega.Dono / 5 == d.Jogador / 5) nossas++;
                    }
                }
            });
            return (Math.Sqrt(sc / Math.Max(1, nc)), Math.Sqrt(sp / Math.Max(1, np)), (double)nossas / Math.Max(1, nc), nc);
        }

        // Todo ponto conta: de um nível para o seguinte, cada medida muda sempre para o mesmo lado.
        static double Rebate(Media m) => m.PorJogo(x => x.Rebatidas) / m.PorJogo(x => x.Rebatidas + x.Encaixadas);

        // O que o goleiro faz com a bola que alcança, e para onde ela vai.
        public static void Rebatidas(AjustesJogo a, int jogos, int desde, Action<string, bool, string> ver)
        {
            var igual = Medir(Iguais(), a, jogos, desde);
            ver("O goleiro rebate a maioria das bolas", Rebate(igual) > 0.7 && Rebate(igual) < 0.8, $"rebate {N(100 * Rebate(igual), 1)}% de {N(igual.PorJogo(x => x.Rebatidas + x.Encaixadas), 1)} por jogo (futsal real: 71 a 76%)");
            Vetor vinha = new Vetor(1, 0), cheio = SimuladorDeJogo.Rebote(vinha, vinha.Lado, 0, a), ponta = SimuladorDeJogo.Rebote(vinha, vinha.Lado, 1, a), meio = SimuladorDeJogo.Rebote(vinha, vinha.Lado, 0.6, a);
            ver("Bola em cheio volta, e na ponta dos dedos segue", cheio.X < 0 && ponta.X > 0 && ponta.Tamanho > cheio.Tamanho && meio.Y > Math.Abs(meio.X), $"em cheio volta com {N(100 * cheio.Tamanho, 0)}% da velocidade; na ponta segue com {N(100 * ponta.Tamanho, 0)}%; entre as duas, sai para o lado");
            var perto = new[] { 1, 10, 20 }.Select(r => Avaliador.Queima(a, r, 10).Chance).ToArray(); double tampado = Avaliador.Queima(new AjustesJogo { MeioCorpo = a.AlcanceParado, EsticaEm = 0.001 }, 20, 10).Chance;
            ver("À queima-roupa, o goleiro não tampa o gol inteiro", perto.All(c => c > 0.25) && perto[0] > perto[2] && tampado < 0.01, $"a 3,7 m do gol e 1,2 m do goleiro, chance de {string.Join(", ", perto.Select(c => N(100 * c, 0) + "%"))} com Reflexo 1, 10 e 20 (sem a regra, {N(100 * tampado, 0)}%)");
            Media Todos(int fin) { var f = Iguais(); foreach (var x in f) x.Finalizacao = fin; return Medir(f, a, jogos / 2, desde); }
            double fraco = Rebate(Todos(1)), forte = Rebate(Todos(20));
            ver("Chute forte é mais difícil de encaixar", fraco < Rebate(igual) && Rebate(igual) < forte, $"rebate {N(100 * fraco, 0)}%, {N(100 * Rebate(igual), 0)}% e {N(100 * forte, 0)}% com Finalização 1, 10 e 20 ({N(a.ForcaDoChute(1), 0)}, {N(a.ForcaDoChute(10), 1)} e {N(a.ForcaDoChute(20), 0)} m/s)");
            // A falha é rara demais para contar nos jogos: aqui ela acontece 100 vezes mais.
            var muito = new AjustesJogo { FalhaNo1 = 100 * a.FalhaNo1, FalhaNo20 = 100 * a.FalhaNo20 };
            bool certo = true; string achou = "";
            foreach (int r in new[] { 1, 10, 20 })
            {
                var f = Iguais(); f[0].Reflexo = f[5].Reflexo = r; var m = Medir(f, muito, jogos, desde);
                double vezes = m.PorJogo(x => x.Rebatidas) * jogos, parte = m.PorJogo(x => x.Falhas) * jogos / vezes, devia = muito.Falha(r);
                certo &= Math.Abs(parte - devia) < 3 * Math.Sqrt(devia * (1 - devia) / vezes); achou += $" Reflexo {r}: {N(parte, 2)}% (devia {N(devia, 2)}%);";
            }
            ver("O goleiro falha na medida do Reflexo", certo, "com a chance multiplicada e dividida por 100," + achou.TrimEnd(';'));
            int falhas = 0, semGol = 0, direto = 0, rebatidas = 0;
            foreach (var aj in new[] { a, muito })
                for (int i = 0; i < jogos / 2; i++)
                {
                    var e = SimuladorDeJogo.Jogar(Iguais(), aj, new XorShiftRandom(Semente + (ulong)(desde + i))).Eventos;
                    for (int k = 0; k + 1 < e.Count; k++)
                    {
                        if (e[k].Lance == Lance.Falha) { falhas++; if (e[k + 1].Lance != Lance.Gol || e[k + 1].Jogador != e[k].Outro) semGol++; }
                        else if (e[k].Cos == -1 && (e[k].Lance == Lance.Defesa || e[k].Lance == Lance.Bloqueio || e[k].Lance == Lance.Recuperacao)) { rebatidas++; if (e[k + 1].Lance == Lance.GolContra && e[k + 1].Jogador == e[k].Jogador) direto++; }
                    }
                }
            ver("Rebatida só entra direto por falha do goleiro", semGol == 0 && direto == 0 && falhas > 0, $"{falhas} falhas provocadas, {falhas - semGol} viraram gol de quem chutou; das outras {rebatidas} rebatidas, entraram {direto}");
        }

        // Tiro de meta, escanteio e relógio parado, conferidos nas posições gravadas de cada jogo.
        static void BolaFora(AjustesJogo a, int jogos, int desde, Action<string, bool, string> ver)
        {
            var ps = Gravadas(a, jogos, (ulong)desde);
            int escanteios = 0, errados = 0, metas = 0, naoBuscou = 0, foraDoLugar = 0, cobrancas = 0, desarrumadas = 0, tempoEsgotado = 0, pertoDaBola = 0, doisToques = 0, andou = 0, foraDoTempo = 0, soPasse = 0; double maior = 0;
            foreach (var p in ps)
            {
                var ev = p.Eventos; Foto Em(double t) => p.Fotos[(int)Math.Round(t / a.Pensar)];
                if (Math.Abs(p.Relogio(p.Fotos[p.Fotos.Count - 1].Tempo) - a.Duracao) > 1e-9) foraDoTempo++;
                foreach (var (de, ate) in p.Paradas) maior = Math.Max(maior, ate - de);
                if (p.Fotos.Any(f => f.Dono >= 0 && p.Espera(f.Tempo) > 0 && p.Paradas.All(q => q.ate != f.Tempo))) andou++; // parado com a bola em jogo
                for (int i = 0; i < ev.Count; i++)
                {
                    var e = ev[i];
                    if (e.Lance == Lance.ParaFora)
                    {
                        // Volta ao jogo com a cobrança, com o goleiro no lugar ou, no lateral, quando alguém pega a bola.
                        var x = i + 1 < ev.Count ? ev[i + 1].Lance : Lance.Saida; bool fundo = x == Lance.Escanteio || x == Lance.TiroDeMeta;
                        // O relógio para no passo em que ela sai e, na linha de fundo, só anda na cobrança ou com o goleiro no lugar.
                        var parou = p.Paradas.FirstOrDefault(q => q.de >= e.Tempo - 1e-9 && q.de <= e.Tempo + a.Passo + 1e-9);
                        bool acabou = p.Relogio(e.Tempo) > a.Duracao - a.Passo - 1e-9; // saiu no último passo: o jogo termina ali
                        if (!acabou && (parou.ate <= parou.de || fundo && Math.Abs(parou.ate - ev.Skip(i).First(q => q.Lance == Lance.CobraEscanteio || q.Lance == Lance.Repoe).Tempo) > 1e-9)) andou++;
                        if (!fundo) continue;
                        var n = ev[i + 1]; var foto = p.Fotos.First(f => f.Tempo >= e.Tempo - 1e-9); int lado = foto.Bola.X < a.CampoX / 2 ? 0 : 1; // o gol daquele lado
                        bool defesa = e.Jogador / 5 == lado;
                        if (x == Lance.Escanteio)
                        {
                            escanteios++;
                            bool alto = foto.Bola.Y < a.CampoY / 2; int certo = (1 - lado) == 0 ? (alto ? 2 : 3) : 5 + (alto ? 3 : 2);
                            if (!defesa || n.Jogador != certo) errados++;
                        }
                        else { metas++; if (defesa || n.Jogador != lado * 5) errados++; }
                    }
                    else if (e.Lance == Lance.Repoe || e.Lance == Lance.CobraEscanteio)
                    {
                        int saiu = i - 1; while (ev[saiu].Lance != Lance.ParaFora) saiu--;
                        var f = Em(e.Tempo); var antes = p.Fotos[p.Fotos.IndexOf(f) - 1]; bool esgotou = e.Tempo - ev[saiu].Tempo >= a.EsperaNaBolaFora - 1e-9;
                        bool todos = Enumerable.Range(0, 10).All(j => (f.Jogadores[j] - antes.Razoes[j].Destino).Tamanho <= a.NoLugar + 1e-6);
                        if (!todos) { if (esgotou) tempoEsgotado++; else desarrumadas++; }
                        // Alguém precisa ter pegado a bola atrás da linha.
                        if (!p.Fotos.Any(q => q.Tempo >= ev[saiu].Tempo && q.Tempo <= e.Tempo && q.Leva == e.Jogador && (q.Bola.X < 0 || q.Bola.X > a.CampoX))) naoBuscou++;
                        if (e.Lance == Lance.Repoe)
                        {
                            if (!esgotou && Enumerable.Range(0, 10).Any(j => j / 5 == 0 ? f.Jogadores[j].X > a.CampoX / 2 : f.Jogadores[j].X < a.CampoX / 2)) foraDoLugar++;
                            continue;
                        }
                        cobrancas++;
                        if (Enumerable.Range(0, 10).Any(j => j / 5 != e.Jogador / 5 && (f.Jogadores[j] - f.Jogadores[e.Jogador]).Tamanho < a.LongeDoEscanteio - 1e-6)) pertoDaBola++;
                        var d = p.Decisoes.First(q => q.Tempo >= e.Tempo - 1e-9); if (d.Cobranca && d.Jogador == e.Jogador && d.Opcoes.All(o => o.Acao == Acao.Passar)) soPasse++;
                        var toque = ev.Skip(i + 1).FirstOrDefault(q => q.Lance == Lance.Passe || q.Lance == Lance.PasseErrado || q.Lance == Lance.Recuperacao || q.Lance == Lance.ParaFora);
                        if (toque.Tempo > 0 && (toque.Lance == Lance.Recuperacao ? toque.Jogador : toque.Outro) == e.Jogador) doisToques++;
                    }
                }
            }
            double porJogo = (double)escanteios / jogos;
            double gols = ps.Sum(p => p.Times.Sum(t => t.GolsDeEscanteio));
            ver("Saem tantos escanteios quanto no futsal", porJogo >= 1.5 && porJogo <= 3.5, $"{N(porJogo, 1)} por jogo (futsal real: cerca de 2,3); {N(100 * gols / Math.Max(1, escanteios), 1)}% viram gol antes de o time perder a bola (real: 3,1%)");
            ver("Escanteio só com último toque da defesa, cobrado pelo ala daquele lado", errados == 0 && escanteios > 0 && metas > 0, $"{escanteios} escanteios e {metas} tiros de meta conferidos, {errados} errados");
            ver("Alguém busca a bola atrás da linha de fundo", naoBuscou == 0, $"{naoBuscou} vezes sem ninguém buscar");
            ver("A bola só volta com todos nos lugares, ou depois da espera", desarrumadas == 0 && foraDoLugar == 0, $"{desarrumadas + foraDoLugar} fora do lugar antes da hora; em {tempoEsgotado} de {metas + cobrancas}, os {N(a.EsperaNaBolaFora, 0)} s acabaram antes");
            ver("Na cobrança, a defesa fica longe da bola e quem cobra só passa, uma vez", pertoDaBola == 0 && doisToques == 0 && soPasse == cobrancas, $"{cobrancas} cobranças: {pertoDaBola} com defensor perto, {doisToques} com dois toques, {cobrancas - soPasse} sem passe");
            ver("O relógio para com a bola fora, e todo jogo tem 5 minutos", andou == 0 && foraDoTempo == 0, $"andou em {andou} bolas fora; {foraDoTempo} jogos fora do tempo; parado por {N(ps.Average(p => p.Paradas.Sum(x => x.ate - x.de)), 0)} s por jogo, no máximo {N(maior, 1)} s seguidos");
        }

        // Para quem o escanteio vai e no que dá, com a nota de cada escolha.
        public static void Cobrancas(int jogos, string[] trocas)
        {
            var a = Trocar(trocas); var conta = new Dictionary<string, double[]>(); int n = 0, gols = 0, chutes = 0;
            foreach (var p in Gravadas(a, jogos, 200000))
                for (int i = 0; i < p.Eventos.Count; i++)
                {
                    if (p.Eventos[i].Lance != Lance.CobraEscanteio) continue;
                    n++; var e = p.Eventos[i]; var d = p.Decisoes.First(q => q.Tempo >= e.Tempo - 1e-9); int cobra = e.Jogador % 5;
                    string Quem(Opcao o) => (o.Para % 5 == 4 ? "1a trave" : o.Para % 5 == 0 ? "goleiro" : o.Para % 5 == 1 ? "recuado" : "2a trave") + (o.Enfiado ? " enfiado" : "");
                    var seg = p.Eventos.Skip(i + 1).TakeWhile(q => p.Relogio(q.Tempo) - p.Relogio(e.Tempo) < 6 && q.Lance != Lance.Saida).ToList();
                    bool chuta = seg.Any(q => q.Lance == Lance.Chute && q.Jogador / 5 == e.Jogador / 5), faz = seg.Any(q => q.Lance == Lance.Gol && q.Jogador / 5 == e.Jogador / 5); if (chuta) chutes++; if (faz) gols++;
                    foreach (var o in d.Opcoes)
                    {
                        if (!conta.TryGetValue(Quem(o), out var v)) conta[Quem(o)] = v = new double[7];
                        v[0]++; v[1] += o.Chance; v[2] += o.Ganho; v[3] += o.Nota; if (o != d.Opcoes[d.Escolhida]) continue;
                        v[4]++; if (seg.Count > 0 && seg[0].Lance == Lance.Passe) v[5]++; if (chuta) v[6]++;
                    }
                }
            Console.WriteLine($"{string.Join(" ", trocas)}  {n} cobranças; em 6 s: {N(100.0 * chutes / n, 1)}% chutam, {N(100.0 * gols / n, 1)}% fazem gol");
            foreach (var g in conta.OrderByDescending(x => x.Value[4])) { var v = g.Value; Console.WriteLine($"   {g.Key,-18} opção em {N(100 * v[0] / n, 0),3}%  chance {N(100 * v[1] / v[0], 0),3}%  ganho {N(100 * v[2] / v[0], 1),5}  nota {N(100 * v[3] / v[0], 1),5}  escolhida {N(100 * v[4] / n, 0),3}%  chega {N(100 * v[5] / Math.Max(1, v[4]), 0),3}%  chuta {N(100 * v[6] / Math.Max(1, v[4]), 0),3}%"); }
        }

        public static int ConferirBolaFora(int jogos)
        {
            int falhas = 0; var a = new AjustesJogo();
            BolaFora(a, jogos, 100000, (regra, ok, medida) => { if (!ok) falhas++; Console.WriteLine($"{(ok ? "OK    " : "FALHOU")} {regra}: {medida}"); });
            return falhas == 0 ? 0 : 1;
        }

        public static int ConferirRebatidas(int jogos)
        {
            int falhas = 0;
            Rebatidas(new AjustesJogo(), jogos, 100000, (regra, ok, medida) => { if (!ok) falhas++; Console.WriteLine($"{(ok ? "OK    " : "FALHOU")} {regra}: {medida}"); });
            return falhas == 0 ? 0 : 1;
        }

        static bool CadaPonto(AjustesJogo a)
        {
            var medidas = new Func<int, double>[] { a.Velocidade, a.Aceleracao, n => -a.Desvio(n), n => -a.ErroDeForca(n), n => -a.DesvioDoChutao(n), n => -a.ErroDoChutao(n),
                a.RitmoComBola, a.RitmoLivre, n => a.PesoDaDisputa * n, n => -a.Chute(n), a.ForcaDoChute, n => -a.ReacaoGoleiro(n), n => -a.Falha(n), n => -a.GoleiroMal(n), n => -a.Engano(n) };
            return medidas.All(m => Enumerable.Range(1, 19).All(n => m(n + 1) > m(n)));
        }

        // Passes de propósito para o goleiro, separados pela regra da devolução.
        // Refaz a conta só com o registro do jogo, sem olhar o que o simulador anotou no goleiro.
        static (int proibidas, int legais) Devolucoes(AjustesJogo a, int jogos)
        {
            int proibidas = 0, legais = 0;
            for (int i = 0; i < jogos; i++)
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i));
                var preso = new bool[2]; int k = 0;
                void Toque(int jogador) => preso[1 - jogador / 5] = false;
                for (int n = 0; n < p.Decisoes.Count; n++)
                {
                    var d = p.Decisoes[n];
                    for (; k < p.Eventos.Count && p.Eventos[k].Tempo <= d.Tempo && p.Eventos[k].Decisao < n; k++)
                    {
                        var e = p.Eventos[k];
                        if (e.Lance == Lance.Gol || e.Lance == Lance.GolContra) { preso[0] = preso[1] = false; continue; }
                        Toque(e.Jogador);
                        if (e.Lance == Lance.Passe || e.Lance == Lance.PasseErrado) Toque(e.Outro);
                    }
                    Toque(d.Jogador);
                    var o = d.Opcoes[d.Escolhida]; int time = d.Jogador / 5;
                    if (o.Acao != Acao.Passar) continue;
                    if (o.Para % 5 == 0) { if (preso[time]) proibidas++; else legais++; }
                    if (d.Jogador % 5 == 0) preso[time] = true;
                }
            }
            return (proibidas, legais);
        }

        // De quem já vinha se desmarcando, em que parte das reavaliações o destino pula mais de 3 metros.
        static double Trocas(AjustesJogo a, int jogos)
        {
            var pulos = new int[jogos]; var total = new int[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                var fotos = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i), true).Fotos;
                for (int n = 1; n < fotos.Count; n++)
                    for (int j = 0; j < 10; j++)
                    {
                        var antes = fotos[n - 1].Razoes[j]; var agora = fotos[n].Razoes[j];
                        if (antes.Motivo != Motivo.Desmarca || agora.Motivo != Motivo.Desmarca) continue;
                        total[i]++; if ((agora.Destino - antes.Destino).Tamanho > 3) pulos[i]++;
                    }
            });
            return (double)pulos.Sum() / total.Sum();
        }

        // O mesmo jogo com o jogador cada vez mais firme no lugar que escolheu.
        public static void Firmezas(string[] trocas)
        {
            foreach (double firmeza in new[] { 0, 0.1, 0.2, 0.3, 0.45, 0.6 })
            {
                var a = Trocar(trocas); a.Firmeza = firmeza;
                Console.WriteLine($"  firmeza {N(firmeza)}: troca de lugar em {N(100 * Trocas(a, 100), 1)}% das reavaliações"); Resumo(Medir(Iguais(), a, 2000));
            }
        }

        // O lance em que o time passou a ter a bola.
        static bool Ganhou(Evento e, int time)
        {
            if (e.Lance == Lance.PasseErrado) return e.Outro / 5 == time;
            return e.Jogador / 5 == time && (e.Lance == Lance.Saida || e.Lance == Lance.Desarme || e.Lance == Lance.Defesa || e.Lance == Lance.Recuperacao);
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
                    var o = d.Opcoes[d.Escolhida]; var f = p.Fotos[(int)Math.Round(d.Tempo / a.Pensar)];
                    Mais(o.Acao + (d.Jogador % 5 == 0 ? " (goleiro)" : ""), (o.Ponto - f.Jogadores[d.Jogador]).Tamanho);
                }
                // Como nasce cada gol: o último lance antes do chute e onde o time ganhou a bola.
                for (int g = 0; g < p.Eventos.Count; g++)
                {
                    if (p.Eventos[g].Lance != Lance.Gol) continue;
                    int time = p.Eventos[g].Jogador / 5, k = g - 1;
                    while (k > 0 && (p.Eventos[k].Lance == Lance.Chute || p.Eventos[k].Lance == Lance.Chutao)) k--;
                    var antes = p.Eventos[k];
                    Mais("gol depois de " + antes.Lance, p.Eventos[g].Tempo - antes.Tempo);
                    while (k > 0 && !Ganhou(p.Eventos[k], time)) k--;
                    var foto = p.Fotos[Math.Min(p.Fotos.Count - 1, (int)Math.Round(p.Eventos[k].Tempo / a.Pensar))];
                    double ataque = time == 0 ? a.CampoX - foto.Bola.X : foto.Bola.X;
                    Mais("gol com a bola ganha " + (ataque < 17 ? "perto do gol" : ataque < 33 ? "no meio" : "atrás") + ", por " + p.Eventos[k].Lance, p.Eventos[g].Tempo - p.Eventos[k].Tempo);
                }
                foreach (var e in p.Eventos)
                {
                    Mais("evento " + e.Lance, 0);
                    if (e.Decisao >= 0 && p.Decisoes[e.Decisao].Opcoes[p.Decisoes[e.Decisao].Escolhida].Acao == Acao.Chutar && e.Lance != Lance.Chute)
                    {
                        var c = p.Decisoes[e.Decisao]; var f0 = p.Fotos[(int)Math.Round(c.Tempo / a.Pensar)]; var g = new Vetor(c.Jogador < 5 ? a.CampoX : 0, a.CampoY / 2);
                        double dist = (g - f0.Jogadores[c.Jogador]).Tamanho; int goleiro = c.Jogador < 5 ? 5 : 0;
                        Mais($"chute de {(int)(dist / 8) * 8:00} m -> {e.Lance}", (f0.Jogadores[goleiro] - g).Tamanho);
                    }
                    if (e.Decisao < 0 || (e.Lance != Lance.Passe && e.Lance != Lance.PasseErrado && e.Lance != Lance.ParaFora)) continue;
                    var d = p.Decisoes[e.Decisao]; var o = d.Opcoes[d.Escolhida];
                    if (o.Acao != Acao.Passar || o.Chance < 0.85) continue;
                    var antes = p.Fotos[(int)Math.Round(d.Tempo / a.Pensar)];
                    string de = e.Lance == Lance.ParaFora ? "saiu" : e.Lance == Lance.Passe ? (e.Outro == o.Para ? "alvo" : "outro companheiro") : "adversário vaga " + e.Outro % 5;
                    Mais("passe fácil -> " + de, (o.Ponto - antes.Jogadores[d.Jogador]).Tamanho);
                }
            }
            foreach (var k in conta.OrderBy(k => k.Key)) Console.WriteLine($"  {k.Key}: {N((double)k.Value.Count / jogos, 1)} por jogo, distância média {N(k.Value.Average(), 1)} m");
            Resumo(Medir(Iguais(), a, jogos));
            var m = Medir(Iguais(), a, jogos * 4); Calibracao("Passe", m.Passes); Calibracao("Chute", m.Chutes);
        }

        // Joga, mede o que cada situação rendeu e usa isso como crença na rodada seguinte, até estabilizar.
        public static void Calibrar(int rodadas, int jogos, string[] trocas)
        {
            var a = Trocar(trocas); var c = a.Crencas;
            for (int r = 1; r <= rodadas; r++)
            {
                var soma = new Dictionary<(string, int), (double v, int n)>();
                var trava = new object();
                ulong inicio = Semente + (ulong)(r * jogos);
                Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, k =>
                {
                    var linhas = Situacoes(SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(inicio + (ulong)k), true), a);
                    lock (trava) foreach (var l in linhas) { soma.TryGetValue((l.nome, l.faixa), out var s); soma[(l.nome, l.faixa)] = (s.v + l.rendeu, s.n + 1); }
                });
                double maior = 0;
                double Novo(string nome, int faixa, double velho)
                {
                    if (!soma.TryGetValue((nome, faixa), out var s)) return velho;
                    double peso = 0.6 * s.n / (s.n + 300.0); // com poucos casos, muda pouco
                    double novo = velho + peso * (s.v / s.n - velho);
                    maior = Math.Max(maior, Math.Abs(novo - velho));
                    return novo;
                }
                foreach (var (nome, lista) in new[] { ("Recebe", c.Recebe), ("RecebeMarcado", c.RecebeMarcado), ("Conduz", c.Conduz), ("ConduzMarcado", c.ConduzMarcado), ("Rouba", c.Rouba) })
                    for (int i = 0; i < lista.Length; i++) lista[i] = Novo(nome, i, lista[i]);
                c.GoleiroRecebe = Novo("GoleiroRecebe", 0, c.GoleiroRecebe); c.ChuteErrado = Novo("ChuteErrado", 0, c.ChuteErrado); c.Chutao = Novo("Chutao", 0, c.Chutao); c.Escanteio = Novo("Escanteio", 0, c.Escanteio);
                Console.WriteLine($"  rodada {r}: maior mudança {N(maior, 3)}");
            }
            foreach (var (nome, lista) in new[] { ("Recebe", c.Recebe), ("RecebeMarcado", c.RecebeMarcado), ("Conduz", c.Conduz), ("ConduzMarcado", c.ConduzMarcado), ("Rouba", c.Rouba) })
                Console.WriteLine($"        public double[] {nome} = {{ {string.Join(", ", lista.Select(v => N(v, 3)))} }};");
            Console.WriteLine($"        public double GoleiroRecebe = {N(c.GoleiroRecebe, 3)}, ChuteErrado = {N(c.ChuteErrado, 3)}, Chutao = {N(c.Chutao, 3)};");
            Console.WriteLine($"        public double Escanteio = {N(c.Escanteio, 3)};");
            Resumo(Medir(Iguais(), a, 500));
        }

        static List<(string nome, int faixa, double rendeu)> Situacoes(Partida p, AjustesJogo a)
        {
            const double janela = 12;
            var linhas = new List<(string, int, double)>();
            var gols = p.Eventos.Where(e => e.Lance == Lance.Gol || e.Lance == Lance.GolContra).Select(e => (Tempo: p.Relogio(e.Tempo), time: e.Lance == Lance.Gol ? e.Jogador / 5 : 1 - e.Jogador / 5)).ToList();
            // Os 12 segundos são de jogo: não correm com a bola fora.
            double Rendeu(double assistido, int time) { double t = p.Relogio(assistido); foreach (var g in gols) if (g.Tempo >= t && g.Tempo < t + janela) return g.time == time ? 1 : -1; return 0; }
            void Mais(string nome, double t, int quem, bool separa)
            {
                if (p.Relogio(t) > a.Duracao - janela) return; // sem tempo para ver no que deu
                var f = p.Fotos[Math.Min(p.Fotos.Count - 1, (int)Math.Round(t / a.Pensar))];
                int time = quem / 5; var eu = f.Jogadores[quem];
                double d = (eu - new Vetor(time == 0 ? a.CampoX : 0, a.CampoY / 2)).Tamanho;
                double perto = Enumerable.Range(0, 10).Where(k => k / 5 != time).Min(k => (f.Jogadores[k] - eu).Tamanho);
                linhas.Add((nome + (separa && perto < 3 ? "Marcado" : ""), Math.Min(8, (int)(d / 6)), Rendeu(t, time)));
            }
            foreach (var e in p.Eventos)
            {
                if (e.Lance == Lance.Passe && e.Decisao >= 0 && p.Decisoes[e.Decisao].Cobranca && e.Outro % 5 != 0)
                {
                    var onde = p.Fotos[Math.Min(p.Fotos.Count - 1, (int)Math.Round(e.Tempo / a.Pensar))].Jogadores[e.Outro];
                    if ((onde - new Vetor(e.Outro < 5 ? a.CampoX : 0, a.CampoY / 2)).Tamanho < a.PertoNoEscanteio) { if (p.Relogio(e.Tempo) <= a.Duracao - janela) linhas.Add(("Escanteio", 0, Rendeu(e.Tempo, e.Outro / 5))); }
                    else Mais("Recebe", e.Tempo, e.Outro, true);
                }
                else if (e.Lance == Lance.Passe) { if (e.Outro % 5 == 0) { if (p.Relogio(e.Tempo) <= a.Duracao - janela) linhas.Add(("GoleiroRecebe", 0, Rendeu(e.Tempo, e.Outro / 5))); } else Mais("Recebe", e.Tempo, e.Outro, true); }
                else if (e.Lance == Lance.PasseErrado) Mais("Rouba", e.Tempo, e.Outro, false);
                else if (e.Lance == Lance.Desarme) Mais("Rouba", e.Tempo, e.Jogador, false);
                else if (p.Relogio(e.Tempo) > a.Duracao - janela) continue;
                else if (e.Lance == Lance.Chutao) linhas.Add(("Chutao", 0, Rendeu(e.Tempo, e.Jogador / 5)));
                else if (e.Lance == Lance.Defesa || e.Lance == Lance.Bloqueio) linhas.Add(("ChuteErrado", 0, Rendeu(e.Tempo, e.Outro / 5)));
                else if (e.Lance == Lance.ParaFora && e.Decisao >= 0 && p.Decisoes[e.Decisao].Opcoes[p.Decisoes[e.Decisao].Escolhida].Acao == Acao.Chutar) linhas.Add(("ChuteErrado", 0, Rendeu(e.Tempo, e.Jogador / 5)));
            }
            // Quem conduziu e continuou com a bola até a decisão seguinte.
            for (int i = 1; i < p.Decisoes.Count; i++)
            {
                Decisao antes = p.Decisoes[i - 1], d = p.Decisoes[i];
                if (antes.Jogador == d.Jogador && antes.Opcoes[antes.Escolhida].Acao == Acao.Conduzir && d.Tempo - antes.Tempo <= a.EntreDecisoes + 0.01) Mais("Conduz", d.Tempo, d.Jogador, true);
            }
            return linhas;
        }

        // A nota de cada ação contra o que ela rendeu: gols feitos menos sofridos nos 12 segundos seguintes.
        public static void Rendimento(int jogos)
        {
            var a = new AjustesJogo(); const double janela = 12;
            var ps = new Partida[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) },
                i => ps[i] = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i), true));
            var linhas = new List<(string acao, double nota, double rendeu)>();
            foreach (var p in ps)
            {
                var gols = p.Eventos.Where(e => e.Lance == Lance.Gol || e.Lance == Lance.GolContra).Select(e => (Tempo: p.Relogio(e.Tempo), time: e.Lance == Lance.Gol ? e.Jogador / 5 : 1 - e.Jogador / 5)).ToList();
                foreach (var d in p.Decisoes)
                {
                    int time = d.Jogador / 5; var o = d.Opcoes[d.Escolhida];
                    var eu = p.Fotos[(int)Math.Round(d.Tempo / a.Pensar)].Jogadores[d.Jogador];
                    double x = time == 0 ? eu.X : a.CampoX - eu.X, dx = (o.Ponto.X - eu.X) * (time == 0 ? 1 : -1);
                    string onde = x < 17 ? "1 defesa" : x < 33 ? "2 meio" : "3 ataque", rumo = o.Acao == Acao.Passar || o.Acao == Acao.Conduzir ? (dx > 1 ? " à frente" : dx < -1 ? " para trás" : " de lado") : "";
                    double rendeu = 0, t = p.Relogio(d.Tempo);
                    foreach (var g in gols) if (g.Tempo >= t && g.Tempo < t + janela) { rendeu = g.time == time ? 1 : -1; break; }
                    linhas.Add(($"{onde}, {(d.Jogador % 5 == 0 ? "goleiro " : "")}{o.Acao}{rumo}", o.Nota, rendeu));
                }
            }
            Console.WriteLine("  ação: nota média -> rendeu");
            foreach (var g in linhas.GroupBy(x => x.acao).Where(g => g.Count() > jogos / 4).OrderBy(g => g.Key))
                Console.WriteLine($"    {g.Key}: {N(100 * g.Average(x => x.nota), 1)} -> {N(100 * g.Average(x => x.rendeu), 1)} ± {N(100 / Math.Sqrt(g.Count()) * Math.Sqrt(g.Average(x => x.rendeu * x.rendeu)), 1)}  ({N((double)g.Count() / jogos, 1)} por jogo)");
        }

        static AjustesJogo Trocar(string[] trocas)
        {
            var a = new AjustesJogo();
            foreach (var t in trocas)
            {
                var partes = t.Split('=');
                var campo = typeof(AjustesJogo).GetField(partes[0]) ?? throw new ArgumentException("Ajuste desconhecido: " + partes[0]);
                campo.SetValue(a, campo.FieldType == typeof(bool) ? partes[1] == "1" : campo.FieldType == typeof(int) ? int.Parse(partes[1]) : (object)double.Parse(partes[1], Pt));
            }
            return a;
        }

        // Resumo e saldo de cada atributo com alguns ajustes trocados, para testar uma ideia sem editar o código.
        public static void Saldos(string[] trocas)
        {
            var a = Trocar(trocas);
            Console.WriteLine(string.Join(" ", trocas));
            Resumo(Medir(Iguais(), a, 4000));
            Console.WriteLine("  " + string.Join("  ", Atributos.Select(x => { var m = Medir(Com(x.nome, 15), a, 4000); return $"{x.nome} {(m.Saldo >= 0 ? "+" : "")}{N(m.Saldo)}"; })) + "  (± 0.03)");
        }

        // Para que lado os jogadores levam a bola enquanto dominam, com e sem adversário a menos de 6 m à frente.
        public static (double frente, double lado, double tras, double metros, int n)[] Dominios(AjustesJogo a, int jogos, int primeiro = 0)
        {
            var r = new (double frente, double lado, double tras, double metros, int n)[2];
            var todos = new List<(int k, double dx, double dy)>[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                var l = todos[i] = new List<(int, double, double)>();
                var f = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)(primeiro + i)), true).Fotos;
                for (int x = 0; x < f.Count; x++)
                {
                    int d = f[x].Dono; if (d < 0 || f[x].Razoes[d].Motivo != Motivo.Domina) continue;
                    int y = x; while (y + 1 < f.Count && f[y + 1].Dono == d && f[y].Razoes[d].Motivo == Motivo.Domina) y++;
                    int s = d < 5 ? 1 : -1; var de = f[x].Jogadores[d]; bool livre = true;
                    for (int m = 0; m < 10; m++)
                    {
                        if (m / 5 == d / 5) continue;
                        var ate = f[x].Jogadores[m] - de; double ao = ate.X * s;
                        if (ate.Tamanho < 2.5 || (ate.Tamanho < 6 && ao > 0 && Math.Abs(ate.Y) < ao)) livre = false;
                    }
                    var foi = f[y].Jogadores[d] - de; l.Add((livre ? 0 : 1, foi.X * s, Math.Abs(foi.Y))); x = y;
                }
            });
            foreach (var (k, dx, dy) in todos.SelectMany(l => l))
            {
                double h = Math.Sqrt(dx * dx + dy * dy), c = h < 0.2 ? 0 : dx / h;
                if (c > 0.38) r[k].frente++; else if (c < -0.38) r[k].tras++; else r[k].lado++;
                r[k].metros += dx; r[k].n++;
            }
            for (int k = 0; k < 2; k++) { double n = Math.Max(1, r[k].n); r[k] = (r[k].frente / n, r[k].lado / n, r[k].tras / n, r[k].metros / n, r[k].n); }
            return r;
        }

        // Quantos metros ainda anda, para o lado em que corria, quem perdeu o lance em velocidade e precisava voltar.
        public static (double passe, double bote, int passes, int botes) Freadas(AjustesJogo a, int jogos, int primeiro = 0)
        {
            var todas = new List<(bool passe, double anda)>[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                var l = todas[i] = new List<(bool, double)>();
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)(primeiro + i)), true);
                var f = p.Fotos; const int olha = 8; // 2 segundos
                foreach (var e in p.Eventos)
                {
                    bool passe = e.Lance == Lance.Passe || e.Lance == Lance.PasseErrado;
                    if (!passe && e.Lance != Lance.Drible) continue;
                    int x = (int)Math.Floor(e.Tempo / a.Pensar + 1e-6); // a última foto antes do lance
                    if (x < 1 || x + 1 + olha >= f.Count) continue;
                    for (int j = 0; j < 10; j++)
                    {
                        if (j % 5 == 0) continue;
                        var m = f[x].Razoes[j].Motivo;
                        if (passe ? j == e.Outro || (m != Motivo.NaBola && m != Motivo.RecebePasse) : j != e.Outro) continue;
                        var de = f[x + 1].Jogadores[j]; var v = (f[x].Jogadores[j] - f[x - 1].Jogadores[j]) * (1 / a.Pensar);
                        if (v.Tamanho < 5 || (f[x + 1].Razoes[j].Destino - de).Escalar(v.Direcao) >= 0) continue;
                        double longe = 0; bool vale = true;
                        for (int y = x + 1; y <= x + 1 + olha; y++)
                        {
                            if (f[y].Corte || f[y].Dono == j || p.Espera(f[y].Tempo) > 0) { vale = false; break; }
                            longe = Math.Max(longe, (f[y].Jogadores[j] - de).Escalar(v.Direcao));
                        }
                        if (vale) l.Add((passe, longe));
                    }
                }
            });
            var t = todas.SelectMany(l => l).ToList(); var ps = t.Where(q => q.passe).ToList(); var bs = t.Where(q => !q.passe).ToList();
            return (ps.Average(q => q.anda), bs.Average(q => q.anda), ps.Count, bs.Count);
        }

        // Os jogadores decidem com o tempo previsto: ele precisa valer também para quem corre para o lado errado e freia.
        static double ErroDaChegada(AjustesJogo a)
        {
            double pior = 0;
            foreach (int fisico in new[] { 1, 10, 20 })
                foreach (double d in new[] { 2.0, 5, 10, 20 })
                    foreach (double inicial in new[] { 0.0, 4, -3, -7 })
                    {
                        Corredor Novo() => new Corredor(new Vetor(0, 0), fisico, a) { Velocidade = new Vetor(inicial, 0) };
                        double previsto = Novo().TempoAte(new Vetor(d, 0), 0), t = 0; const double passo = 1.0 / 256;
                        var c = Novo(); while (c.Posicao.X < d) { c.Andar(new Vetor(d + 1000, 0), passo); t += passo; }
                        pior = Math.Max(pior, Math.Max(Math.Abs(previsto - t), Math.Abs(Novo().Avanca(new Vetor(d, 0), t) - d) / 10));
                    }
            return pior;
        }

        // Quantas vezes por jogo alguém que ia na bola já estava na linha dela, à frente, e mesmo assim a deixou passar.
        public static double Escapadas(AjustesJogo a, int jogos, int primeiro = 0)
        {
            var escapou = new int[jogos];
            Parallel.For(0, jogos, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                var f = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)(primeiro + i)), true).Fotos;
                for (int j = 0; j < 10; j++)
                {
                    bool naLinha = false;
                    for (int x = 0; x + 1 < f.Count; x++)
                    {
                        var m = f[x].Razoes[j].Motivo;
                        var anda = f[x + 1].Bola - f[x].Bola;
                        if (f[x].Dono >= 0 || f[x + 1].Dono >= 0 || f[x].Corte || f[x + 1].Corte || (m != Motivo.NaBola && m != Motivo.RecebePasse) || anda.Tamanho < 0.5) { naLinha = false; continue; }
                        var ate = f[x].Jogadores[j] - f[x].Bola;
                        double frente = ate.Escalar(anda.Direcao), lado = Math.Abs(ate.Escalar(anda.Direcao.Lado));
                        if (naLinha && frente < 0) { escapou[i]++; naLinha = false; }
                        if (frente > 1.5 && lado < 0.8) naLinha = true;
                    }
                }
            });
            return (double)escapou.Sum() / jogos;
        }

        public static void MostrarDominios(string[] trocas)
        {
            var a = Trocar(trocas); var r = Dominios(a, 300); var m = Medir(Iguais(), a, 2000);
            Console.WriteLine($"{string.Join(" ", trocas)}\n    deixa passar a bola que vinha nele {N(Escapadas(a, 300))} vez por jogo\n    " + string.Join(" | ", r.Select((x, k) => $"{(k == 0 ? "frente livre" : "frente ocupada")} ({x.n}): frente {N(100 * x.frente, 0)}%, lado {N(100 * x.lado, 0)}%, trás {N(100 * x.tras, 0)}%, {N(x.metros, 1)} m"))
                + $"\n    {N(m.PorJogo(x => x.Gols))} gols, {N(m.PorJogo(x => x.Chutes), 1)} chutes, {N(m.PorJogo(x => x.Passes), 0)} passes ({N(100 * m.PorJogo(x => x.Certos) / m.PorJogo(x => x.Passes), 0)}%), {N(m.PorJogo(x => x.Disputas), 1)} disputas");
        }

        // Só os números do jogo, para comparar com partidas reais.
        public static void Numeros(string[] trocas)
        {
            var m = Medir(Iguais(), Trocar(trocas), 3000);
            double chutes = m.PorJogo(x => x.Chutes), alvo = m.PorJogo(x => x.NoAlvo), gols = m.PorJogo(x => x.Gols);
            Resumo(m); Calibracao("Passe", m.Passes);
            Console.WriteLine($"  {N(gols)} gols, {N(chutes, 1)} chutes, {N(alvo, 1)} no alvo ({N(100 * alvo / chutes, 0)}%), {N(100 * gols / chutes, 1)}% dos chutes viram gol, o goleiro rebate {N(100 * Rebate(m), 1)}%  {string.Join(" ", trocas)}");
        }

        // O mesmo jogo com passos cada vez menores: os números deveriam ficar parecidos.
        public static void Passos(int jogos, string[] trocas)
        {
            foreach (double passo in new[] { 0.25, 0.125, 0.0625, 0.03125, 0.015625 })
            {
                var a = Trocar(trocas); a.Passo = passo;
                var relogio = Stopwatch.StartNew(); var m = Medir(Iguais(), a, jogos);
                Console.WriteLine($"  passo {passo.ToString(Pt)} s, {N(relogio.Elapsed.TotalMilliseconds / jogos, 1)} ms por jogo em paralelo, erro nos gols ± {N(Math.Sqrt(m.PorJogo(x => x.Gols) / jogos))}"); Resumo(m);
            }
        }

        // Em que situação o jogador dá um chutão: de onde veio a bola, quem está perto e o que mais ele podia fazer.
        public static void Chutoes(int jogos)
        {
            var a = new AjustesJogo(); var conta = new Dictionary<string, List<double[]>>();
            for (int i = 0; i < jogos; i++)
            {
                var p = SimuladorDeJogo.Jogar(Iguais(), a, new XorShiftRandom(Semente + (ulong)i), true);
                for (int k = 0; k < p.Eventos.Count; k++)
                {
                    var e = p.Eventos[k]; if (e.Lance != Lance.Chutao) continue;
                    var d = p.Decisoes[e.Decisao]; int time = e.Jogador / 5;
                    var f = p.Fotos[(int)Math.Round(e.Tempo / a.Pensar)]; var eu = f.Jogadores[e.Jogador];
                    double perto = Enumerable.Range(0, 10).Where(q => q / 5 != time).Min(q => (f.Jogadores[q] - eu).Tamanho);
                    double Melhor(Acao x) => d.Opcoes.Where(o => o.Acao == x).Select(o => o.Chance).DefaultIfEmpty(0).Max();
                    var depois = k + 1 < p.Eventos.Count ? p.Eventos[k + 1] : e;
                    var linha = new[] { perto, Melhor(Acao.Passar), Melhor(Acao.Conduzir), time == 0 ? eu.X : a.CampoX - eu.X, depois.Tempo - e.Tempo };
                    foreach (var nome in new[] { "todos", "veio de " + (k > 0 ? p.Eventos[k - 1].Lance.ToString() : "-"), "depois: " + depois.Lance + (depois.Jogador / 5 == time ? " do mesmo time" : " do adversário") + (depois.Jogador % 5 == 0 ? " (goleiro)" : "") })
                    { if (!conta.TryGetValue(nome, out var l)) conta[nome] = l = new List<double[]>(); l.Add(linha); }
                }
            }
            Console.WriteLine("  chutões: por jogo | marcador a (m) | melhor passe | melhor condução | metros do próprio gol | segundos até o lance seguinte");
            foreach (var g in conta.OrderByDescending(x => x.Value.Count).Where(x => x.Value.Count > jogos / 4))
                Console.WriteLine($"    {g.Key}: {N((double)g.Value.Count / jogos, 1)} | {string.Join(" | ", Enumerable.Range(0, 5).Select(c => N(g.Value.Average(x => x[c]))))}");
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
