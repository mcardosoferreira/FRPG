using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core;

namespace FutebolRPG.Prototipo
{
    // Um instante de um jogo da página, escrito como T1-J1-1:23.45-942d: times, jogo, minuto e versão do simulador.
    // A versão existe porque qualquer mudança nas regras muda os jogos, e o código deixaria de apontar para o mesmo lance.
    public static class Momento5
    {
        static readonly CultureInfo Pt = CultureInfo.InvariantCulture;

        public static readonly (string nome, Func<Ficha[]> fichas)[] Casos =
            new (string, Func<Ficha[]>)[] { ("Times iguais (tudo 10)", Medidas.Iguais) }
            .Concat(new[] { "Físico", "Drible", "Passe", "Inteligência" }.Select(x => ($"Azul com {x} 18", (Func<Ficha[]>)(() => Medidas.Com(x, 18))))).ToArray();
        // Uma partida de cada: cinco ao todo.
        public static int JogosDo(int caso) => 1;

        // Aumentar gera partidas novas com as mesmas regras. Entra na versão, para um código antigo não apontar para outro jogo.
        const ulong Lote = 4;
        public static string Versao(AjustesJogo a) => (Medidas.Assinatura(a) ^ Lote << 48).ToString("x16").Substring(0, 4);
        // Cada partida tem o seu sorteio. Com o mesmo sorteio em casos diferentes, todas começavam iguais.
        public static Partida Jogar(int caso, int jogo, AjustesJogo a)
            => SimuladorDeJogo.Jogar(Casos[caso].fichas(), a, new XorShiftRandom(Medidas.Semente + Lote * 1000000 + (ulong)(caso * 1000 + jogo)), true);

        static string Nome(int j) => $"{j % 5 + 1} {(j < 5 ? "azul" : "laranja")}";
        static string N(double v, int casas = 1) => v.ToString("F" + casas, Pt);

        // Escreve a situação, a decisão que valia naquele instante e a conta de cada opção.
        public static int Mostrar(string codigo)
        {
            var a = new AjustesJogo();
            var m = System.Text.RegularExpressions.Regex.Match(codigo.Trim(), @"^T(\d)-J(\d)-(\d+):(\d\d(?:\.\d+)?)(?:-([0-9a-f]{4}))?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            int caso = m.Success ? int.Parse(m.Groups[1].Value) - 1 : -1, jogo = m.Success ? int.Parse(m.Groups[2].Value) - 1 : -1;
            if (caso < 0 || caso >= Casos.Length || jogo < 0 || jogo >= JogosDo(caso)) { Console.Error.WriteLine("Código inválido. Exemplo: T1-J1-1:23.45-" + Versao(a)); return 2; }
            if (m.Groups[5].Success && !m.Groups[5].Value.Equals(Versao(a), StringComparison.OrdinalIgnoreCase))
            { Console.Error.WriteLine($"Este código é da versão {m.Groups[5].Value}; o simulador agora é {Versao(a)} e os jogos mudaram."); return 1; }
            double t = int.Parse(m.Groups[3].Value) * 60 + double.Parse(m.Groups[4].Value, Pt);

            var p = Jogar(caso, jogo, a);
            var f = p.Fotos.Last(x => x.Tempo <= t + 1e-6 || x == p.Fotos[0]);
            Console.WriteLine($"{Casos[caso].nome}, jogo {jogo + 1}, {N(t, 2)} s. Bola em ({N(f.Bola.X)}; {N(f.Bola.Y)}), {(f.Dono >= 0 ? "com " + Nome(f.Dono) : "sem dono")}.");
            Console.WriteLine("Posições: " + string.Join("  ", Enumerable.Range(0, 10).Select(j => $"{Nome(j)} ({N(f.Jogadores[j].X)}; {N(f.Jogadores[j].Y)})")));
            for (int j = 0; j < 10; j++)
            {
                var r = f.Razoes[j];
                Console.WriteLine($"  {Nome(j)}: {r.Motivo}{(r.Quem >= 0 ? " " + Nome(r.Quem) : "")}, vai para ({N(r.Destino.X)}; {N(r.Destino.Y)}), vaga ({N(r.Vaga.X)}; {N(r.Vaga.Y)}){(r.Parado > 0 ? $", parado por {N(r.Parado, 2)} s" : "")}{(r.Notas == null ? "" : ", notas " + string.Join(" ", r.Notas.Select(v => N(v, 2))))}");
            }
            Console.WriteLine("Lances em volta: " + string.Join("  ", p.Eventos.Where(e => Math.Abs(e.Tempo - t) <= 3).Select(e => $"{N(e.Tempo, 2)} {e.Lance} {Nome(e.Jogador)}{(e.Outro >= 0 ? " / " + Nome(e.Outro) : "")}")));
            var d = p.Decisoes.LastOrDefault(x => x.Tempo <= t + 1e-6);
            if (d == null) return 0;
            Console.WriteLine($"Decisão em {N(d.Tempo, 2)} s, de {Nome(d.Jogador)}:");
            foreach (var o in d.Opcoes.OrderByDescending(x => x.Vista))
            {
                string conta = o.Acao == Acao.Chutar ? $"no gol {N(100 * o.Contas[0][0])}%, goleiro tira {N(100 * o.Contas[0][1])}, sem bloqueio {N(100 * o.Contas[0][2])}%"
                    : string.Join(", ", o.Contas.Select(c => c[0] < 0 ? $"não sai do campo {N(100 * c[2], 0)}%" : $"{Nome((int)c[0])} {N(100 * c[2], 0)}% (folga {N(c[1], 2)} {(o.Acao == Acao.Passar ? "m" : "s")})"));
                Console.WriteLine($"  {(o == d.Opcoes[d.Escolhida] ? "*" : " ")} {o.Acao}{(o.Para >= 0 ? " " + (o.Para % 5 + 1) : "")} ({N(o.Ponto.X)}; {N(o.Ponto.Y)}): chance {N(100 * o.Chance)}%, ganho {N(100 * o.Ganho)}, perda {N(100 * o.Perda)}{(o.Gosto > 0 ? $", gosto {N(100 * o.Gosto)}" : "")}, nota {N(100 * o.Nota)}, vista {N(100 * o.Vista)} | {conta}");
            }
            foreach (var x in d.Fora) Console.WriteLine("    fora: " + x);
            return 0;
        }
    }
}
