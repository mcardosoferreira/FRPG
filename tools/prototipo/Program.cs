using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;

namespace FutebolRPG.Prototipo
{
    // Uso:
    //   conferir          confere as regras do protótipo
    //   pagina [arquivo]  gera a página que mostra o passe (padrão: Reports/passe.html)
    //   conferir5 [jogos], pagina5 [arquivo], assinatura5: o mesmo para o jogo 5×5
    //   momento5 <código> a situação e as contas de um instante copiado da página, como T1-J1-1:23.45-942d
    //   diagnostico5      o que acontece nos jogos 5×5 e quanto rende cada ação
    //   calibrar5 [vezes] mede as crenças dos jogadores, para copiar em AjustesJogo.cs
    //   passos5 [Ajuste=valor ...]  o mesmo jogo com passos menores
    //   firmeza5 [Ajuste=valor ...] quanto quem procura espaço troca de ideia, e o efeito no jogo
    //   numeros5 [Ajuste=valor ...] gols e chutes, para comparar com partidas reais
    //   dominio5 [Ajuste=valor ...] para que lado os jogadores dominam a bola
    //   saldos5 [Ajuste=valor ...]  vantagem de cada atributo, trocando ajustes só nesta medição
    //   assinatura        um número que resume muitos passes, para comparar ambientes
    // Sai com 0 se deu certo, 1 se uma regra falhou e 2 se o comando está errado.
    static class Program
    {
        const ulong Semente = 2026;
        static readonly CultureInfo Ponto = CultureInfo.InvariantCulture;

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string comando = args.Length > 0 ? args[0] : "";
            if (comando == "conferir" && args.Length == 1) return Conferir();
            if (comando == "pagina" && args.Length <= 2) { Pagina(args.Length > 1 ? args[1] : Path.Combine("Reports", "passe.html")); return 0; }
            if (comando == "assinatura" && args.Length == 1) { Console.WriteLine(Assinatura(new Ajustes()).ToString("x16")); return 0; }
            if (comando == "calibrar5" && args.Length >= 1) { Medidas.Calibrar(args.Length > 1 ? int.Parse(args[1]) : 8, 500, args.Skip(2).ToArray()); return 0; }
            if (comando == "passos5") { Medidas.Passos(2000, args.Skip(1).ToArray()); return 0; }
            if (comando == "saldos5") { Medidas.Saldos(args.Skip(1).ToArray()); return 0; }
            if (comando == "firmeza5") { Medidas.Firmezas(args.Skip(1).ToArray()); return 0; }
            if (comando == "dominio5") { Medidas.MostrarDominios(args.Skip(1).ToArray()); return 0; }
            if (comando == "numeros5") { Medidas.Numeros(args.Skip(1).ToArray()); return 0; }
            if (comando == "conferir5" && args.Length <= 2) return Medidas.Conferir(args.Length > 1 ? int.Parse(args[1]) : 1000);
            if (comando == "rebatidas5" && args.Length <= 2) return Medidas.ConferirRebatidas(args.Length > 1 ? int.Parse(args[1]) : 1000);
            if (comando == "cobrancas5") { Medidas.Cobrancas(1000, args.Skip(1).ToArray()); return 0; }
            if (comando == "bolafora5" && args.Length <= 2) return Medidas.ConferirBolaFora(args.Length > 1 ? int.Parse(args[1]) : 1000);
            if (comando == "pagina5" && args.Length <= 2) { Pagina5.Gerar(args.Length > 1 ? args[1] : Path.Combine("Reports", "5x5.html")); return 0; }
            if (comando == "momento5" && args.Length == 2) return Momento5.Mostrar(args[1]);
            if (comando == "chutao5") { Medidas.Chutao(); return 0; }
            if (comando == "diagnostico5") { Medidas.Diagnostico(200); Medidas.Rendimento(1000); Medidas.Chutoes(200); return 0; }
            if (comando == "assinatura5" && args.Length == 1) { Console.WriteLine(Medidas.Assinatura(new AjustesJogo()).ToString("x16")); return 0; }
            Console.Error.WriteLine("Comandos: conferir | pagina [arquivo] | assinatura | conferir5 [jogos] | rebatidas5 [jogos] | bolafora5 [jogos] | cobrancas5 | pagina5 [arquivo] | momento5 <código> | diagnostico5 | calibrar5 | passos5 | firmeza5 | numeros5 | dominio5 | saldos5 | assinatura5");
            return 2;
        }

        // ---------- Medidas ----------

        class Media { public double Completo, Interceptado, Saiu, Solta, Desvio; }

        static Media Medir(Cena c, Ajustes a, int quantos)
        {
            var m = new Media();
            for (int i = 0; i < quantos; i++)
            {
                var r = SimuladorDePasse.Simular(c, a, new XorShiftRandom(Semente + (ulong)i));
                if (r.Fim == Fim.Completo) m.Completo++;
                else if (r.Fim == Fim.Interceptado) m.Interceptado++;
                else if (r.Fim == Fim.Saiu) m.Saiu++;
                else m.Solta++;
                m.Desvio += r.Desvio;
            }
            m.Completo /= quantos; m.Interceptado /= quantos; m.Saiu /= quantos; m.Solta /= quantos; m.Desvio /= quantos;
            return m;
        }

        // ---------- conferir ----------

        static int Conferir()
        {
            var a = new Ajustes();
            int falhas = 0;
            void Ver(string regra, bool ok, string medida)
            {
                if (!ok) falhas++;
                Console.WriteLine($"{(ok ? "OK    " : "FALHOU")} {regra}: {medida}");
            }
            string Lista(IEnumerable<double> v, string formato) => string.Join(" ", v.Select(x => x.ToString(formato, Ponto)));

            double pior = 0;
            foreach (int fisico in new[] { 1, 10, 20 })
                foreach (double d in new[] { 2.0, 5, 10, 20, 40 })
                    foreach (double inicial in new[] { 0.0, 4, -3 })
                    {
                        var c = new Corredor(new Vetor(0, 0), fisico, a) { Velocidade = new Vetor(inicial, 0) };
                        double previsto = c.TempoAte(new Vetor(d, 0), 0);
                        pior = Math.Max(pior, Math.Abs(previsto - Cronometrar(c, d, a.Passo)));
                    }
            Ver("Tempo de chegada previsto bate com a corrida simulada", pior < 0.05, $"maior diferença {pior.ToString("0.000", Ponto)} s");

            var bola = new Bola(new Vetor(0, 0), new Vetor(1, 0), Bola.ForcaPara(20, a.VelocidadeNaChegada, a.FreioDaBola), a.FreioDaBola);
            double quando = (Bola.ForcaPara(20, a.VelocidadeNaChegada, a.FreioDaBola) - a.VelocidadeNaChegada) / a.FreioDaBola;
            Ver("Passe sem erro chega ao alvo", Math.Abs(bola.Em(quando).X - 20) < 1e-6, $"20 m em {quando.ToString("0.00", Ponto)} s");

            var niveis = new[] { 1, 5, 10, 15, 20 };
            const int n = 20000;
            var passe = niveis.Select(v => Medir(new Cena { Passe = v }, a, n)).ToList();
            Ver("Mais Passe reduz o desvio", Desce(passe.Select(m => m.Desvio)), Lista(passe.Select(m => m.Desvio), "0.00") + " m");
            Ver("Mais Passe completa mais", Sobe(passe.Select(m => m.Completo)), Lista(passe.Select(m => m.Completo * 100), "0.0") + " %");
            var marcador = niveis.Select(v => Medir(new Cena { FisicoMarcador = v }, a, n)).ToList();
            Ver("Marcador mais rápido intercepta mais", Sobe(marcador.Select(m => m.Interceptado)), Lista(marcador.Select(m => m.Interceptado * 100), "0.0") + " %");
            var recebedor = niveis.Select(v => Medir(new Cena { FisicoRecebedor = v }, a, n)).ToList();
            Ver("Recebedor mais rápido completa mais", Sobe(recebedor.Select(m => m.Completo)), Lista(recebedor.Select(m => m.Completo * 100), "0.0") + " %");
            Ver("Todo passe termina", passe.Concat(marcador).Concat(recebedor).All(m => m.Solta == 0), "nenhuma bola esquecida em campo");

            Ver("Mesma semente, mesmo passe", Assinatura(a) == Assinatura(a), Assinatura(a).ToString("x16"));

            var normal = Medir(new Cena(), a, n);
            var fino = Medir(new Cena(), new Ajustes { Passo = 0.05 }, n);
            Ver("O tamanho do passo quase não muda o resultado", Math.Abs(normal.Interceptado - fino.Interceptado) < 0.03,
                $"interceptados: {(normal.Interceptado * 100).ToString("0.0", Ponto)} % com 0,25 s e {(fino.Interceptado * 100).ToString("0.0", Ponto)} % com 0,05 s");

            Console.WriteLine(falhas == 0 ? "Todas as regras passaram." : $"{falhas} regra(s) falharam.");
            return falhas == 0 ? 0 : 1;
        }

        static double Cronometrar(Corredor c, double distancia, double passo)
        {
            for (int i = 0; ; i++)
            {
                double antes = c.Posicao.X;
                c.Andar(new Vetor(distancia + 1000, 0), passo);
                if (c.Posicao.X >= distancia) return (i + (distancia - antes) / (c.Posicao.X - antes)) * passo;
            }
        }

        static bool Sobe(IEnumerable<double> v) { var l = v.ToList(); return l.Skip(1).Zip(l, (b, a) => b > a).All(x => x); }
        static bool Desce(IEnumerable<double> v) => Sobe(v.Reverse());

        // Junta os bits de tempos e posições: qualquer diferença, por menor que seja, muda o número.
        static ulong Assinatura(Ajustes a)
        {
            ulong h = 14695981039346656037UL;
            void Junta(double v) { unchecked { h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(v)) * 1099511628211UL; } }
            for (int i = 0; i < 2000; i++)
            {
                var c = new Cena { Passe = 1 + i % 20, FisicoMarcador = 1 + i / 20 % 20, FisicoRecebedor = 1 + i / 7 % 20 };
                var r = SimuladorDePasse.Simular(c, a, new XorShiftRandom((ulong)i), true);
                Junta((int)r.Fim); Junta(r.Tempo);
                foreach (var q in r.Quadros) { Junta(q.Bola.X); Junta(q.Bola.Y); Junta(q.Recebedor.X); Junta(q.Marcador.Y); }
            }
            return h;
        }

        // ---------- pagina ----------

        static void Pagina(string arquivo)
        {
            var a = new Ajustes();
            var niveis = new[] { 5, 10, 15, 20 };
            const int passes = 20, amostra = 5000;
            string N(double v) => Math.Round(v, 3).ToString(Ponto);
            string P(Vetor v) => N(v.X) + "," + N(v.Y);
            string Pl(Plano p) => $"[{P(p.Ponto)},{N(p.Bola)},{N(p.Jogador)},{(p.Alcanca ? 1 : 0)}]";

            var casos = new List<string>();
            foreach (int passe in niveis) foreach (int marcador in niveis) foreach (int recebedor in niveis)
            {
                var c = new Cena { Passe = passe, FisicoMarcador = marcador, FisicoRecebedor = recebedor };
                var m = Medir(c, a, amostra);
                var jogos = Enumerable.Range(0, passes).Select(i =>
                {
                    var r = SimuladorDePasse.Simular(c, a, new XorShiftRandom(Semente + (ulong)i), true);
                    var quadros = r.Quadros.Select(q => $"[{N(q.Tempo)},{P(q.Bola)},{P(q.Recebedor)},{P(q.Marcador)},{Pl(q.PlanoRecebedor)},{Pl(q.PlanoMarcador)}]");
                    return $"{{\"fim\":\"{r.Fim}\",\"desvio\":{N(r.Desvio)},\"forca\":{N(r.ErroDeForca)},\"q\":[{string.Join(",", quadros)}]}}";
                });
                casos.Add($"\"{passe}-{marcador}-{recebedor}\":{{\"m\":[{N(m.Completo)},{N(m.Interceptado)},{N(m.Saiu)},{N(m.Desvio)}],\"p\":[{string.Join(",", jogos)}]}}");
            }
            var cena = new Cena();
            string dados = $"{{\"niveis\":[{string.Join(",", niveis)}],\"amostra\":{amostra},\"passador\":[{P(cena.Passador)}],\"alvo\":[{P(cena.Recebedor)}],\"alcance\":{N(a.Alcance)},\"casos\":{{{string.Join(",", casos)}}}}}";
            string modelo = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pagina.html"));
            string pasta = Path.GetDirectoryName(Path.GetFullPath(arquivo));
            Directory.CreateDirectory(pasta);
            File.WriteAllText(arquivo, modelo.Replace("/*DADOS*/null", dados), new UTF8Encoding(false));
            Console.WriteLine("Página pronta: " + Path.GetFullPath(arquivo));
        }
    }
}
