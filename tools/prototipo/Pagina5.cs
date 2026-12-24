using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;

namespace FutebolRPG.Prototipo
{
    // Gera a página do 5×5: alguns jogos gravados, com as notas de cada decisão.
    public static class Pagina5
    {
        static readonly string[] Vagas = { "Goleiro", "Fixo", "Ala", "Ala", "Pivô" };

        public static void Gerar(string arquivo)
        {
            var a = new AjustesJogo();
            string N(double v, int casas = 2) => Math.Round(v, casas).ToString(CultureInfo.InvariantCulture);
            string P(Vetor v) => N(v.X) + "," + N(v.Y);
            string Texto(string t) => "\"" + t + "\"";

            string Jogo(Ficha[] fichas, ulong semente)
            {
                var p = SimuladorDeJogo.Jogar(fichas, a, new XorShiftRandom(semente), true);
                var fotos = p.Fotos.Select(f => $"[{N(f.Tempo)},{P(f.Bola)},{f.Dono},{(f.Corte ? 1 : 0)},{string.Join(",", f.Jogadores.Select(P))}]");
                var eventos = p.Eventos.Select(e => $"[{N(e.Tempo)},{Texto(e.Lance.ToString())},{e.Jogador},{e.Outro},{e.Decisao}]");
                // Só as cinco melhores vistas de cada decisão, da maior para a menor, e a melhor pelas contas do jogo.
                var decisoes = p.Decisoes.Select(d =>
                {
                    double melhor = d.Opcoes.Max(o => o.Nota);
                    var ops = d.Opcoes.OrderByDescending(o => o.Vista).ToList();
                    var mostra = ops.Take(5).Concat(ops.Skip(5).Where(o => o.Nota == melhor)).Select(o => $"[{(int)o.Acao},{o.Para},{P(o.Ponto)},{N(o.Chance)},{N(o.Nota, 3)},{N(o.Vista, 3)}]");
                    return $"[{N(d.Tempo)},{d.Jogador},[{string.Join(",", mostra)}]]";
                });
                string Time(NumerosDoTime t) => $"[{t.Gols},{t.Chutes},{t.NoAlvo},{t.Passes},{t.Certos},{t.Disputas},{t.Dribles},{N(t.Posse, 1)}]";
                return $"{{\"f\":[{string.Join(",", fotos)}],\"e\":[{string.Join(",", eventos)}],\"d\":[{string.Join(",", decisoes)}],\"t\":[{Time(p.Times[0])},{Time(p.Times[1])}]}}";
            }

            var casos = new List<string>();
            void Caso(string nome, Ficha[] fichas) => casos.Add($"{{\"nome\":{Texto(nome)},\"jogos\":[{string.Join(",", Enumerable.Range(0, 3).Select(i => Jogo(fichas, Medidas.Semente + (ulong)i)))}]}}");
            Caso("Times iguais (tudo 10)", Medidas.Iguais());
            foreach (string atributo in new[] { "Físico", "Drible", "Passe", "Mentalidade" }) Caso($"Azul com {atributo} 18", Medidas.Com(atributo, 18));

            string dados = $"{{\"campo\":[{N(a.CampoX)},{N(a.CampoY)}],\"gol\":{N(a.LarguraDoGol)},\"vagas\":[{string.Join(",", Vagas.Select(Texto))}],\"casos\":[{string.Join(",", casos)}]}}";
            string pasta = Path.GetDirectoryName(Path.GetFullPath(arquivo));
            Directory.CreateDirectory(pasta);
            File.WriteAllText(arquivo, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pagina5.html")).Replace("/*DADOS*/null", dados), new UTF8Encoding(false));
            Console.WriteLine("Página pronta: " + Path.GetFullPath(arquivo));
        }
    }
}
