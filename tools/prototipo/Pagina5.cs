using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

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

            // Motivo, quem, destino, vaga, tempo parado e, para quem se desmarca, as nove notas.
            string R(Razao r) => $"[{(int)r.Motivo},{r.Quem},{N(r.Destino.X, 1)},{N(r.Destino.Y, 1)},{N(r.Vaga.X, 1)},{N(r.Vaga.Y, 1)},{N(r.Parado)}{(r.Notas != null ? ",[" + string.Join(",", r.Notas.Select(v => N(v))) + "]" : r.Papel != Papel.Nenhum ? ",0," + (int)r.Papel : "")}]";

            string Jogo(int caso, int jogo)
            {
                var p = Momento5.Jogar(caso, jogo, a);
                var fotos = p.Fotos.Select(f => $"[{N(f.Tempo)},{P(f.Bola)},{(f.Leva >= 0 ? f.Leva : f.Dono)},{(f.Corte ? 1 : 0)},{string.Join(",", f.Jogadores.Select(P))},[{string.Join(",", f.Razoes.Select(R))}]]");
                var eventos = p.Eventos.Select(e => $"[{N(e.Tempo)},{Texto(e.Lance.ToString())},{e.Jogador},{e.Outro},{e.Decisao}{(e.Lance == Lance.Desarme || e.Lance == Lance.Drible ? e.Cos >= 0.5 ? ",1" : e.Cos > -0.5 ? ",2" : ",3" : e.Lance == Lance.Defesa ? e.Cos > 0 ? ",4" : ",5" : "")}]");
                // Corridas com campo livre: começam com espaço à frente e duram enquanto a mesma pessoa segue conduzindo.
                var fichas = Momento5.Casos[caso].fichas(); var corridas = new System.Collections.Generic.List<string>();
                bool Conduz(Decisao d) => d.Opcoes[d.Escolhida].Acao == Acao.Conduzir;
                for (int k = 0; k < p.Decisoes.Count; k++)
                {
                    var d = p.Decisoes[k]; double cheio = 0.999 * a.Gosto(fichas[d.Jogador].Drible);
                    if (!Conduz(d) || d.Opcoes[d.Escolhida].Gosto <= 0 || !d.Opcoes.Any(o => o.Gosto >= cheio)) continue;
                    while (k + 1 < p.Decisoes.Count && p.Decisoes[k + 1].Jogador == d.Jogador && p.Decisoes[k + 1].Tempo - p.Decisoes[k].Tempo < a.EntreDecisoes + 0.1 && Conduz(p.Decisoes[k + 1])) k++;
                    int fim = p.Eventos.FindIndex(e => e.Tempo >= p.Decisoes[k].Tempo - 1e-6);
                    double X(double t) => p.Fotos.Last(f => f.Tempo <= t + 1e-6).Jogadores[d.Jogador].X;
                    double anda = (X(fim < 0 ? p.Fotos[p.Fotos.Count - 1].Tempo : p.Eventos[fim].Tempo) - X(d.Tempo)) * Avaliador.Frente(d.Jogador / 5);
                    if (anda >= 6) corridas.Add($"[{N(d.Tempo)},{d.Jogador},{N(anda, 0)},{Texto(fim < 0 ? "" : p.Eventos[fim].Lance.ToString())}]");
                }
                // Todas as opções, da maior nota vista para a menor: a primeira é a escolhida.
                var decisoes = p.Decisoes.Select(d =>
                {
                    var ops = d.Opcoes.OrderByDescending(o => o.Vista).Select(o =>
                    {
                        // Quem quase não atrapalha fica fora da conta mostrada.
                        var contas = o.Contas.Where(c => o.Acao == Acao.Chutar || c[2] < 0.995).Select(c => $"[{string.Join(",", c.Select(v => N(v, 3)))}]");
                        return $"[{(int)o.Acao},{o.Para},{P(o.Ponto)},{N(o.Chance, 4)},{N(o.Nota, 4)},{N(o.Vista, 4)},{N(o.Ganho, 4)},{N(o.Perda, 4)},[{string.Join(",", contas)}],{(o.Enfiado ? 1 : 0)},{N(o.Gosto, 4)}]";
                    });
                    return $"[{N(d.Tempo)},{d.Jogador},[{string.Join(",", ops)}],[{string.Join(",", d.Fora.Select(Texto))}]]";
                });
                string Time(NumerosDoTime t) => $"[{t.Gols},{t.Chutes},{t.NoAlvo},{t.Passes},{t.Certos},{t.Disputas},{t.Dribles},{N(t.Posse, 1)},{t.Enfiados},{t.EnfiadosCertos},{t.Rebatidas},{t.Rebatidas + t.Encaixadas},{t.Falhas},{t.Escanteios}]";
                return $"{{\"pa\":[{string.Join(",", p.Paradas.Select(x => $"[{N(x.de, 5)},{N(x.ate, 5)}]"))}],\"co\":[{string.Join(",", corridas)}],\"f\":[{string.Join(",", fotos)}],\"e\":[{string.Join(",", eventos)}],\"d\":[{string.Join(",", decisoes)}],\"t\":[{Time(p.Times[0])},{Time(p.Times[1])}]}}";
            }

            var casos = Momento5.Casos.Select((c, i) => $"{{\"nome\":{Texto(c.nome)},\"jogos\":[{string.Join(",", Enumerable.Range(0, Momento5.JogosDo(i)).Select(k => Jogo(i, k)))}]}}");
            string contas = $"{{\"posse\":{N(a.GostoPelaPosse, 4)},\"gostoChute\":{N(a.GostoPeloChute, 4)},\"chuteCerto\":{N(a.ChuteDaCerto, 4)},\"marcaA\":{N(a.MarcaA)},\"colaAte\":{N(a.ColaAte)},\"afrouxa\":{N(a.Afrouxa)},\"cerco\":{N(a.DistanciaDoCerco)},\"linhaPressao\":{N(a.LinhaDePressao)},"
                + $"\"firmeza\":{N(a.Firmeza)},\"recompoe\":{N(a.Recompoe)},\"ficaAtras\":{N(a.FicaAtras)},\"riscoConducao\":{N(a.RiscoDaConducao)},\"corridaDura\":{N(a.CorridaDura)},\"corridaPausa\":{N(a.CorridaPausa)},\"corridas\":{a.Corridas},\"antecipa\":{N(a.Antecipa)},\"arriscaDe\":{N(a.ArriscaDe)},\"cobertura\":{N(a.Cobertura)},\"areaCobertura\":{N(a.AreaDaCobertura)},\"saiNosPes\":{N(a.SaiNosPes)},\"goleiroEspera\":{N(a.GoleiroEspera)},\"passeBom\":{N(a.PasseBomDoGoleiro)},\"esperaFora\":{N(a.EsperaNaBolaFora)},\"longeEscanteio\":{N(a.LongeDoEscanteio)}}}";

            string dados = $"{{\"campo\":[{N(a.CampoX)},{N(a.CampoY)}],\"gol\":{N(a.LarguraDoGol)},\"vagas\":[{string.Join(",", Vagas.Select(Texto))}],\"versao\":{Texto(Momento5.Versao(a))},\"k\":{contas},\"casos\":[{string.Join(",", casos)}]}}";
            string pasta = Path.GetDirectoryName(Path.GetFullPath(arquivo));
            Directory.CreateDirectory(pasta);
            File.WriteAllText(arquivo, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pagina5.html")).Replace("/*DADOS*/null", dados), new UTF8Encoding(false));
            Console.WriteLine("Página pronta: " + Path.GetFullPath(arquivo));
        }
    }
}
