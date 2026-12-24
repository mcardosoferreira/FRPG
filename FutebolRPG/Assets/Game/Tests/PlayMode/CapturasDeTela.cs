using System;
using System.Collections;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Presentation;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Game.PlayMode.Tests.TelasDeTeste;

namespace Game.PlayMode.Tests
{
    // Revisão visual: tira fotos (PNG) das telas em 1280×720 e 1920×1080.
    //
    // Não é um teste de regra: só roda quando a variável de ambiente FUTEBOLRPG_CAPTURAS aponta
    // para a pasta das fotos, e com placa de vídeo (a Unity sem -nographics). Sem a variável, fica
    // como "ignorado" e a suíte normal não muda. Para rodar:
    //   $env:FUTEBOLRPG_CAPTURAS = "C:\caminho\das\fotos"
    //   Unity.exe -batchmode -projectPath FutebolRPG -runTests -testPlatform PlayMode
    //             -testFilter CapturasDeTela -testResults resultado.xml -logFile log.txt
    //
    // Como fotografa sem janela: o painel da interface desenha numa RenderTexture do tamanho
    // pedido (uma cópia do PanelSettings, para não mexer no asset do projeto).
    public class CapturasDeTela
    {
        const string VariavelDaPasta = "FUTEBOLRPG_CAPTURAS";
        string pasta, pastaSave;
        RenderTexture alvo;

        [SetUp] public void Preparar()
        {
            pasta = Environment.GetEnvironmentVariable(VariavelDaPasta);
            if (string.IsNullOrEmpty(pasta)) Assert.Ignore("Sem " + VariavelDaPasta + ": as fotos das telas não são tiradas.");
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Sem placa de vídeo (-nographics): não dá para fotografar.");
            Directory.CreateDirectory(pasta);
            pastaSave = Path.Combine(Path.GetTempPath(), "futebolrpg-capturas-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pastaSave);
            GameApp.SaveDirectoryOverride = pastaSave;
        }

        [TearDown] public void Limpar()
        {
            GameApp.SaveDirectoryOverride = null;
            if (alvo != null) { alvo.Release(); UnityEngine.Object.Destroy(alvo); alvo = null; }
            if (pastaSave != null && Directory.Exists(pastaSave)) Directory.Delete(pastaSave, true);
        }

        // Liga a interface a uma RenderTexture largura×altura. O GameApp é religado para montar
        // tudo de novo no painel novo.
        IEnumerator AbrirNoTamanho(int largura, int altura)
        {
            yield return AbrirJogo();
            var app = App;
            var doc = app.GetComponent<UIDocument>();
            alvo = new RenderTexture(largura, altura, 24, RenderTextureFormat.ARGB32);
            alvo.Create();
            var copia = UnityEngine.Object.Instantiate(doc.panelSettings);
            copia.targetTexture = alvo;
            app.enabled = false;
            doc.panelSettings = copia;
            app.enabled = true;
            yield return null;
        }

        // Espera o layout e o desenho, e grava o PNG.
        IEnumerator Foto(string nome)
        {
            for (int i = 0; i < 3; i++) yield return null;
            var anterior = RenderTexture.active;
            RenderTexture.active = alvo;
            var tex = new Texture2D(alvo.width, alvo.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, alvo.width, alvo.height), 0, 0);
            tex.Apply();
            RenderTexture.active = anterior;
            string arquivo = Path.Combine(pasta, $"{nome}-{alvo.width}x{alvo.height}.png");
            File.WriteAllBytes(arquivo, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            Debug.Log("Foto: " + arquivo);
        }

        [UnityTest] public IEnumerator Telas_1280x720() { yield return TodasAsTelas(1280, 720); }

        [UnityTest] public IEnumerator Telas_1920x1080() { yield return TodasAsTelas(1920, 1080); }

        // A escalação em janelas de outras proporções: o nome continua inteiro e as outras colunas cedem espaço.
        [UnityTest] public IEnumerator Escalacao_4x3() { yield return SoEscalacao(1200, 900); }
        [UnityTest] public IEnumerator Escalacao_Estreita() { yield return SoEscalacao(900, 900); }
        [UnityTest] public IEnumerator Escalacao_Larga() { yield return SoEscalacao(1680, 720); }

        IEnumerator SoEscalacao(int largura, int altura)
        {
            yield return AbrirNoTamanho(largura, altura);
            var app = App;
            app.NewSeason(20261220);
            yield return null;
            int i = 0;
            foreach (var p in app.Session.UserTeam.Squad) p.Fatigue = 7 * i++ % 101;
            app.Session.UserTeam.Find(app.Session.UserTeam.LineupIds[3]).Name = "Maximiliano Bartolomeu de Vasconcelos Albuquerque";
            app.Show(ScreenId.Escalacao);
            yield return Foto("20-escalacao");
        }

        IEnumerator TodasAsTelas(int largura, int altura)
        {
            yield return AbrirNoTamanho(largura, altura);
            var app = App;
            yield return Foto("01-inicio");
            // Duas carreiras e um arquivo com problema, para a tela inicial e os slots com conteúdo.
            app.NewGame(app.Data.Names.TeamNames[2], 0);
            app.Save();
            app.Show(ScreenId.Inicio);
            app.NewGame(app.Data.Names.TeamNames[6], 1);
            for (int i = 0; i < 4; i++) SeasonAutoPilot.PlayWeek(app.Session);
            app.Save();
            File.WriteAllText(Path.Combine(pastaSave, Game.Unity.SaveStore.FileName(2)), "ruim");
            app.Show(ScreenId.Inicio);
            yield return Foto("01-inicio-continuar");
            app.Show(ScreenId.Carreiras);
            yield return Foto("01-carregar");
            app.Back();
            app.Show(ScreenId.EscolhaTime);
            Clicar(app.Root.Q<Button>("time-2"));
            yield return Foto("01-times");
            Clicar(app.Root.Q<Button>("escolher"));
            yield return Foto("01-slot-novo");
            app.Show(ScreenId.Inicio);

            app.NewSeason(20261220);
            yield return null;
            var g = app.Session;
            // Garante eventos para fotografar (o sorteio pode não trazer nenhum).
            if (g.State.PendingEvents.Count == 0) g.State.PendingEvents.Add(new ActiveEvent { EventId = "proposta_outro_clube" });
            app.Show(ScreenId.Semana);
            yield return Foto("02-semana-com-eventos");

            Clicar(app.Root.Q<Button>("menu-eventos"));
            yield return Foto("03-evento");
            Clicar(app.Root.Q<Button>("escolha-0"));
            yield return Foto("04-evento-resultado");
            app.Act(() => { while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0); });
            app.Show(ScreenId.Semana);

            app.Show(ScreenId.Elenco);
            yield return Foto("05-elenco");
            app.Show(ScreenId.Jogador, g.UserTeam.Squad.First().Id);
            yield return Foto("06-jogador");
            app.Show(ScreenId.Semana);
            app.Show(ScreenId.Tabela);
            yield return Foto("07-tabela");
            app.Show(ScreenId.Semana);
            g.State.Coach.SkillPoints = 2;
            app.Show(ScreenId.Tecnico);
            yield return Foto("08-tecnico");
            app.Show(ScreenId.Semana);
            app.Show(ScreenId.Escalacao);
            yield return Foto("09-escalacao");
            // Improvisa: troca o zagueiro com o atacante e escolhe um reserva; depois o menu de posição.
            Clicar(app.Root.Q<Button>("slot-2"));
            yield return null;
            Clicar(app.Root.Q<Button>("slot-10"));
            yield return null;
            Clicar(app.Root.Q<Button>("banco-1"));
            yield return Foto("09-escalacao-improviso");
            Clicar(app.Root.Q("elenco").Query<Button>("posicao").AtIndex(2));
            yield return Foto("09-escalacao-menu");
            app.Escape();
            Clicar(app.Root.Q<Button>("formacao-3-5-2"));
            yield return Foto("09-escalacao-352");
            app.Show(ScreenId.Semana);

            // Um jovem a 1 XP de subir: o treino dele dá o cartão "Subiu de nível!" no pós-jogo.
            var prog = new ProgressionService(g.Data);
            var jovem = g.UserTeam.Squad.First(x => x.IsYouth && x.Level < x.PotentialLevel);
            jovem.Xp = prog.XpForLevel(jovem.Level + 1) - 1;
            app.Show(ScreenId.Treino);
            Clicar(app.Root.Q<Button>("confirmar"));
            yield return Foto("10-treino-vagas-livres");
            app.Escape(); // fecha a pergunta sem treinar
            Clicar(app.Root.Q<Button>("automatico"));
            yield return Foto("10-treino");
            app.Act(() => g.SetTraining(new TrainingPlan { Assignments = { [jovem.Id] = Attr.Passe } }));
            app.Act(() => g.ApplyTraining());
            app.Show(ScreenId.Semana);
            yield return Foto("11-semana-pronta");
            app.OpenSettings();
            yield return Foto("11-configuracoes");
            Clicar(app.Root.Q<Button>("voltar-inicio"));
            yield return Foto("11-sair-sem-salvar");
            app.Escape();

            // Partida: primeira pausa, com uma ordem dada e o relato em dia.
            Clicar(app.Root.Q<Button>("jogar"));
            yield return null;
            Clicar(app.Root.Q<Button>("pular"));
            yield return Foto("12-partida-pausa");
            var ordem = app.Root.Q("ordens").Query<Button>().ToList().FirstOrDefault(b => b.enabledSelf);
            if (ordem != null) Clicar(ordem);
            yield return Foto("13-partida-ordem-dada");
            int guarda = 0;
            while (!Visivel(app.Root.Q<Button>("ver-pos-jogo")) && ++guarda < 100)
            {
                Clicar(app.Root.Q<Button>("pular"));
                yield return null;
                if (Visivel(app.Root.Q("painel-decisao")))
                {
                    if (app.Root.Q<Label>("titulo-decisao").text == "Intervalo")
                    {
                        var troca = app.Root.Q<Button>("ordem-substituicao");
                        if (troca != null && troca.enabledSelf)
                        {
                            Clicar(troca);
                            yield return Foto("14-partida-substituicao");
                            Clicar(app.Root.Q<Button>("cancelar-troca"));
                        }
                    }
                    Clicar(app.Root.Q<Button>("continuar-decisao"));
                }
            }
            yield return Foto("15-partida-fim");

            Clicar(app.Root.Q<Button>("ver-pos-jogo"));
            yield return Foto("16-pos-jogo");
            var tracoBotao = app.Root.Q("subidas").Query<Button>().ToList().FirstOrDefault();
            if (tracoBotao != null)
            {
                Clicar(tracoBotao);
                yield return Foto("17-escolha-traco");
                app.Back();
            }
            Clicar(app.Root.Q<Button>("continuar"));
            yield return null;

            // Fim da temporada: o resto da temporada no automático (aqui só importa a foto).
            while (!g.IsSeasonOver) SeasonAutoPilot.PlayWeek(g);
            app.Act(() => { });
            app.Continue();
            yield return Foto("18-fim-de-temporada");
            Clicar(app.Root.Q<Button>("novo-jogo"));
            yield return Foto("19-confirmacao");
        }
    }
}
