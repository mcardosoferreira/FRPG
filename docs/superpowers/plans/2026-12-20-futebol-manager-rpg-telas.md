# Futebol Manager RPG — Plano 2: Telas e jogo jogável

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Transformar o núcleo do Plano 1 num jogo que o usuário joga na Unity e num `.exe` do Windows. O plano cobre as 12 telas da seção 8 do spec, o save em arquivo com salvamento automático e o campo 2D com a bola.

**Architecture:** Três assemblies novos sobre o `Game.Core`.
- `Game.Presentation`: C# puro, sem `UnityEngine`. Decide *o que* cada tela mostra: textos em pt-BR, botões ligados ou desligados e o motivo, e o andamento da partida lance a lance. É testado em EditMode.
- `Game.Unity`: adaptadores de arquivo. Carrega os dados de `StreamingAssets`, guarda o save em `persistentDataPath` e lê as configurações da interface.
- `Game.UI`: telas em UI Toolkit (UXML + USS) e um `GameApp` (MonoBehaviour) que só liga cada elemento visual ao seu view model.

Os testes EditMode cobrem a apresentação e o save. Um teste PlayMode joga uma temporada inteira pela mesma API que os botões usam.

**Tech Stack:** Unity 6000.4.10f1, UI Toolkit (UXML/USS, `UIDocument`, `PanelSettings`, `Painter2D`), C#, Unity Test Framework (EditMode e PlayMode), Newtonsoft Json, PowerShell.

**Spec:** `docs/superpowers/specs/2026-12-20-futebol-manager-rpg-design.md`. A seção 8 lista as telas e a seção 5 as regras que elas mostram. A seção 7 trata de save, visual e plataforma.

**Base:** o branch `futebol-manager-rpg-nucleo` (Plano 1 concluído, 151 testes). O trabalho vai para um branch novo, `futebol-manager-rpg-telas`, criado a partir dele.

## Global Constraints

- Todas as Global Constraints do Plano 1 continuam valendo: Unity 6000.4.10f1, `Game.Core` sem `UnityEngine`, `IRandom` injetado, nenhum número de ajuste no código, pt-BR, código legível, atributos entre 1 e 20, moral e fadiga entre 0 e 100, 8 times e 14 rodadas, só PC Windows.
- **`Game.Presentation` tem `noEngineReferences: true`.** Toda regra de tela vive ali e tem teste:
  - o que aparece;
  - quando um botão fica desligado e com qual motivo;
  - qual mensagem mostrar.
  Os scripts de `Game.UI` só leem view models e repassam cliques. Não têm `if` de regra de jogo.
- **Só UI Toolkit** (UXML + USS). Nada de uGUI/Canvas nem TextMeshPro em Canvas.
- **Nenhuma tela chama o `GameSession` de um jeito que possa lançar exceção no caminho normal.** O view model confere as pré-condições antes. Se mesmo assim sair uma exceção, o `GameApp` a captura, mostra a mensagem num aviso e o jogo continua. Fechar o jogo nunca é a resposta.
- **Estilo "Prancheta Viva"** (`docs/arte/filosofia-prancheta-viva.md`):
  - Cores fixas em variáveis USS: `--lousa: #0E1B17` (fundo), `--cal: #2C4A3F` (linhas e painéis), `--giz: #ECE6D6` (texto), `--traco: #E2A73E` (traço, conquista e subida de nível), `--tensao: #C4573D` (gol sofrido, cartão, perigo e erro), `--estrategia: #86AEBD` (PA, ordens e técnico).
  - Cada acento só aparece com o sentido dele.
  - Fontes: Big Shoulders (números grandes e placar), Instrument Sans (texto), Instrument Serif Italic (anotações) e JetBrains Mono (rótulos pequenos e números de tabela). Copiar de `docs/interativo/fonts/`, junto com os arquivos de licença OFL.
- Resolução de referência **1920×1080**, com `PanelSettings` em *Scale With Screen Size*. A interface precisa continuar legível em 1280×720.
- Mouse. `Esc` volta à tela anterior (no hub, não faz nada). Nenhuma outra tecla é obrigatória.
- **Save:**
  - Um único arquivo, `Application.persistentDataPath/temporada.json`.
  - A escrita é atômica: grava em `.tmp`, a versão anterior vira `.bak` e só então o `.tmp` assume o lugar.
  - Salva automaticamente depois de toda ação que muda o estado fora da partida (nova temporada, evento resolvido, treino, traço escolhido, habilidade comprada, escalação, fim da rodada). O spec pede "pelo menos ao fim de cada semana".
  - Durante a partida não salva, porque o Core recusa.
- Os números de ritmo da interface (atraso entre lances etc.) ficam em `StreamingAssets/Data/ui.json`, nunca no código.
- Uma semana precisa levar poucos minutos reais (anti-objetivo do spec). O treino e a escalação têm botão "Automático", e a partida tem "pular até a próxima decisão".
- Comando de teste: `powershell -File tools/run-tests.ps1 [-Filter X] [-Platform EditMode|PlayMode]`. O parâmetro `-Platform` entra na Task 2. A suíte do Plano 1 tem que continuar passando em todas as tasks.

## Review Focus

1. **Fechar o jogo no meio da partida e abrir de novo:** o jogo volta à semana, antes da partida, com o save válido. A partida recomeça do zero, e nada se perde nem se duplica (Task 2 e Task 10).
2. **Save corrompido, vazio ou de versão mais nova:** a tela inicial mostra a mensagem do Core em pt-BR e oferece "Nova temporada". Ao começar uma nova, o arquivo ruim é guardado como `temporada.json.corrompido` e não é apagado. O jogo não fecha (Task 2 e Task 4).
3. **Oferta de traço sem nenhuma opção válida:** a tela mostra "Nenhum traço disponível para ele agora" e deixa seguir. A oferta fica pendente e não trava o pós-jogo nem a semana (Task 9).
4. **Momento de decisão sem saída:**
   - Com 0 PA, sem substituições restantes, com um jogador expulso ou sem reservas, cada ordem aparece desligada com o motivo.
   - "Continuar" sempre funciona.
   - Uma ordem recusada pelo Core mostra a mensagem e não gasta PA (Task 7).
5. **Fim da temporada:** depois da 14ª rodada, "Continuar" na tela inicial abre o Fim de temporada. Nenhuma tela lê `CurrentFixture`, que é `null` nesse momento. "Nova temporada" funciona dali (Task 9 e Task 10).

---

## Mapa de arquivos

```
FutebolRPG/Assets/
  Game/Core/Match/MatchTypes.cs, MatchSimulation.cs, LanceResolver.cs   (modificado: zona da bola, Task 1)
  Game/Presentation/Game.Presentation.asmdef
    Texts.cs              nomes pt-BR de posição, atributo, fase, mensagens de OrderResult/UnlockResult
    AppFlow.cs            ScreenId e para onde ir ao abrir, depois da partida, no fim da temporada
    WeekHubViewModel.cs, SquadViewModel.cs, PlayerSheetViewModel.cs, TableViewModel.cs
    EventViewModel.cs, TrainingViewModel.cs, CoachViewModel.cs, LineupViewModel.cs
    MatchPlayer.cs        andamento da partida para a tela (lance a lance, decisões, ordens)
    PostMatchViewModel.cs (+ TraitChoiceViewModel), SeasonEndViewModel.cs
  Game/Unity/Game.Unity.asmdef
    GameDataProvider.cs, SaveStore.cs, UiSettings.cs
  Game/UI/Game.UI.asmdef
    GameApp.cs            MonoBehaviour: carrega dados, guarda a sessão, troca de tela, salva, mostra avisos
    Screens/<Nome>Screen.cs + <Nome>.uxml  (uma por tela da seção 8)
    Widgets/PitchElement.cs (campo 2D com Painter2D), Widgets/MeterBar.cs (barra de moral/fadiga/XP)
    Theme/Theme.uss, Theme/PanelSettings.asset, Fonts/*.ttf + OFL
  Game/Editor/ProjectSetupCli.cs   (cria a cena Main e o PanelSettings; Task 2)
  Game/Editor/BuildCli.cs          (build Windows; Task 10)
  Game/Tests/App/Game.App.Tests.asmdef        (EditMode: Presentation, Unity, contratos de UXML)
  Game/Tests/PlayMode/Game.PlayMode.Tests.asmdef
  Scenes/Main.unity
  StreamingAssets/Data/ui.json
tools/run-tests.ps1                (modificado: -Platform)
Builds/                            (gerado, no .gitignore)
```

---

### Task 1: Zona da bola no relato da partida

O campo 2D precisa saber onde a bola está em cada entrada do relato. O Core ainda não informa isso.

**Files:**
- Modify: `Game/Core/Match/MatchTypes.cs`, `Game/Core/Match/MatchSimulation.cs`, `Game/Core/Match/LanceResolver.cs`
- Test: `Game/Tests/EditMode/MatchTests.cs`

**Interfaces:**
- Produces: `public enum BallZone { AreaCasa, MeioCasa, Centro, MeioFora, AreaFora }` ("Casa" é o campo de defesa do mandante). Produces: `MatchLogEntry.Zone` (`BallZone`).
- Produces: `internal void MatchSimulation.SetBall(BallZone z)`. O `AddLog` carimba a zona atual em cada entrada.
- Produces: `public static class BallZones { public static BallZone Build(Side attack); public static BallZone Finish(Side attack); }`
  - Construção: o mandante atacando fica em `MeioFora` e o visitante em `MeioCasa`.
  - Finalização: o mandante fica em `AreaFora` e o visitante em `AreaCasa`.
  - Início da partida, intervalo, ordens e substituições ficam em `Centro`.

**Regra que não pode quebrar:** a zona é derivada, não sorteada. Nenhuma chamada nova a `IRandom`. O resultado de qualquer semente tem que continuar idêntico.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void Zona_GolDoMandante_NaAreaDoVisitante()
{
    var (sim, _) = TestFactory.Match(seed: 3);
    MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
    foreach (var e in sim.Log.Where(e => e.Kind == LogKind.Gol))
        Assert.AreEqual(e.Side == Side.Home ? BallZone.AreaFora : BallZone.AreaCasa, e.Zone, e.Text);
}

[Test] public void Zona_PausasEOrdens_NoCentro()
{
    var (sim, _) = TestFactory.Match(seed: 3);
    MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
    foreach (var e in sim.Log.Where(e => e.Kind == LogKind.Intervalo || e.Kind == LogKind.Fim))
        Assert.AreEqual(BallZone.Centro, e.Zone);
}

[Test] public void Zona_NaoMudaOResultado()
{
    // Impressão de cada partida: "casa-fora|" + quantidade de entradas + "|" + soma dos Text.Length.
    // Gravada para as sementes 1..20 ANTES de mexer no Core (rodando este mesmo cálculo) e colada aqui.
    string[] antes = { /* 20 strings gravadas antes da mudança */ };
    for (int seed = 1; seed <= 20; seed++)
    {
        var (sim, _) = TestFactory.Match(seed: seed);
        MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
        string agora = $"{sim.HomeGoals}-{sim.AwayGoals}|{sim.Log.Count}|{sim.Log.Sum(e => e.Text.Length)}";
        Assert.AreEqual(antes[seed - 1], agora, "semente " + seed);
    }
}
```

- [ ] **Step 2: Run and see the tests fail.** `powershell -File tools/run-tests.ps1 -Filter MatchTests` should fail to compile, because `Zone` doesn't exist yet. Before changing the Core, record the fingerprints for `Zona_NaoMudaOResultado`.
- [ ] **Step 3: Implement.** Use `SetBall` at the start of each lance stage in `LanceResolver`, before its `AddLog`, and `SetBall(Centro)` in the pauses and orders.
- [ ] **Step 4: Run the tests.** `powershell -File tools/run-tests.ps1` should show the whole suite passing. `Reports/partida.txt` from `MatchReportCli -seed 1` must stay byte-for-byte identical to the copy saved before the change.
- [ ] **Step 5: Commit.** `Partida: zona da bola em cada entrada do relato`

---

### Task 2: Assemblies, cena, tema, dados e save em arquivo

**Files:**
- Create: `Game/Presentation/Game.Presentation.asmdef` (refs `Game.Core`; `noEngineReferences: true`)
- Create: `Game/Unity/Game.Unity.asmdef` (refs `Game.Core`), `GameDataProvider.cs`, `SaveStore.cs`, `UiSettings.cs`, `StreamingAssets/Data/ui.json`
- Create: `Game/UI/Game.UI.asmdef` (refs Core, Presentation, Unity), `GameApp.cs` (esqueleto), `Theme/Theme.uss`, `Fonts/*`
- Create: `Game/Editor/ProjectSetupCli.cs`, `Scenes/Main.unity` (gerada pelo CLI), `Theme/PanelSettings.asset`
- Create: `Game/Tests/App/Game.App.Tests.asmdef`, `SaveStoreTests.cs`; `Game/Tests/PlayMode/Game.PlayMode.Tests.asmdef`, `BootTests.cs`
- Modify: `tools/run-tests.ps1` (parâmetro `-Platform`, padrão `EditMode`), `.gitignore` (`Builds/`)

**Interfaces:**
- Produces: `public static class GameDataProvider { public static GameData Load(); }`. Lê `Path.Combine(Application.streamingAssetsPath, "Data")` com o `GameDataLoader` do Core.
- Produces: `public class SaveStore`
  - `SaveStore(string directory)`.
  - `bool HasSave`.
  - `void Write(string json)`: atômica, grava em `.tmp`, o arquivo anterior vira `.bak` e o `.tmp` toma o lugar com `File.Replace` ou `File.Move`.
  - `LoadResult TryLoad(GameData data)`.
  - `void SetAsideBroken()`: renomeia para `temporada.json.corrompido`.
  - Produces: `public class LoadResult { public GameSession Session; public string Error; }`. `Error` é a mensagem em pt-BR (a do Core quando houver), nunca um stack trace.
  - `public const string FileName = "temporada.json";`
- Produces: `public class UiSettings { public float LanceDelaySeconds; public float FastLanceDelaySeconds; public float ToastSeconds; public static UiSettings Load(); }`. O `ui.json` vem com `0.6`, `0.12` e `4`. Se faltar uma chave, o carregamento falha com uma mensagem que cita `ui.json`, como no `GameDataLoader`.
- Produces: `ProjectSetupCli.CreateMainScene()` (`-executeMethod FutebolRPG.EditorTools.ProjectSetupCli.CreateMainScene`).
  - Cria `PanelSettings.asset` (Scale With Screen Size, 1920×1080, match 0.5, tema `Theme.uss`).
  - Cria `Main.unity` com um GameObject `App` contendo `UIDocument` e `GameApp`.
  - Põe a cena em `EditorBuildSettings`.
  - Pode rodar de novo sem duplicar nada.

- [ ] **Step 1: Write the failing tests.** `SaveStoreTests` usa uma pasta temporária nova em cada teste e a apaga no `TearDown`.

```csharp
[Test] public void Gravar_E_Carregar_DevolveAMesmaTemporada()
{
    var data = TestData.Load(); var g = GameSession.NewSeason(data, 7);
    var store = new SaveStore(dir); store.Write(g.Save());
    var r = store.TryLoad(data);
    Assert.IsNull(r.Error); Assert.AreEqual(g.Save(), r.Session.Save());
}
[Test] public void Gravar_DuasVezes_GuardaAAnteriorComoBak()
{   // segunda escrita: .bak tem o conteúdo da primeira; não sobra .tmp
}
[Test] public void ArquivoCorrompido_DevolveErroEmPortugues_SemExcecao()
{   File.WriteAllText(Path.Combine(dir, SaveStore.FileName), "{ isso não é json");
    var r = new SaveStore(dir).TryLoad(TestData.Load());
    Assert.IsNull(r.Session); StringAssert.Contains("save", r.Error.ToLowerInvariant());
}
[Test] public void ArquivoVazio_E_VersaoNova_DevolvemErro() { /* "" e SaveVersion = 99 */ }
[Test] public void SemArquivo_HasSaveFalso_TryLoadComErro() { }
[Test] public void SepararCorrompido_RenomeiaSemApagar() { }
[Test] public void UiSettings_ChaveFaltando_ErroCitaUiJson() { }
```

`BootTests` (PlayMode) carrega `Main` e confere duas coisas: que existe um `UIDocument` com `rootVisualElement` não vazio e que não houve `LogType.Exception`.

- [ ] **Step 2: Run and see the tests fail.** `powershell -File tools/run-tests.ps1 -Filter SaveStoreTests` should fail to compile.
- [ ] **Step 3: Implement.**
  - Implement `SaveStore`, `GameDataProvider`, `UiSettings`, the asmdefs, `Theme.uss` (palette variables and fonts only) and `ProjectSetupCli`.
  - Add the `-Platform` parameter to `run-tests.ps1`.
  - If PlayMode fails with `-nographics`, the script drops `-nographics` only for PlayMode. Record that in the script.
  - At this stage `GameApp` just shows a placeholder label, "Futebol RPG", over the `--lousa` background.
- [ ] **Step 4: Generate the scene and run the tests.**
  - Run `Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG -executeMethod FutebolRPG.EditorTools.ProjectSetupCli.CreateMainScene -logFile -`.
  - Then run `run-tests.ps1` (EditMode, the whole suite) and `run-tests.ps1 -Platform PlayMode -Filter BootTests`. Both should pass.
- [ ] **Step 5: Commit.** `Interface: assemblies, cena Main, tema e save em arquivo`

---

### Task 3: Textos, fluxo de telas e view models de leitura

**Files:**
- Create: `Game/Presentation/{Texts,AppFlow,WeekHubViewModel,SquadViewModel,PlayerSheetViewModel,TableViewModel}.cs`
- Test: `Game/Tests/App/{TextsTests,AppFlowTests,ReadViewModelTests}.cs`

**Interfaces:**
- Produces: `public static class Texts`
  - `string Position(Position p)`: "Goleiro", "Zagueiro", "Lateral", "Volante", "Meia", "Atacante".
  - `string PositionShort(Position p)`: "GOL" … "ATA".
  - `string Attr(Attr a)`: "Finalização", "Passe", "Drible", "Defesa", "Físico", "Mentalidade", "Reflexo", "Posicionamento".
  - `string Order(OrderResult r)`: `Ok` → "", `NotEnoughPoints` → "Pontos de ação insuficientes.", `NoDecisionOpen` → "Só dá para dar ordens nas pausas.", `SideNotDeciding` → "Agora é a vez do adversário decidir.", `InvalidArgs` → "Essa ordem não vale agora.".
  - `string Unlock(UnlockResult r)`: `AlreadyUnlocked` → "Você já tem essa habilidade.", `MissingRequirement` → "Desbloqueie antes a habilidade anterior do ramo.", `NotEnoughPoints` → "Pontos de habilidade insuficientes.", `UnknownSkill` → "Habilidade desconhecida.".
- Produces: `public enum ScreenId { Inicio, Semana, Elenco, Jogador, Treino, Evento, Escalacao, Partida, PosJogo, Tabela, Tecnico, FimDeTemporada }`
- Produces: `public static class AppFlow`
  - `ScreenId OnOpen(GameSession g)`: `null` → `Inicio`; `IsSeasonOver` → `FimDeTemporada`; caso contrário → `Semana`.
  - `ScreenId AfterPostMatch(GameSession g)`: `IsSeasonOver` → `FimDeTemporada`; caso contrário → `Semana`.
- Produces: `public class WeekHubViewModel` com `static From(GameSession g)`. Campos:
  - `Round` (1-based) e `TotalRounds`;
  - `OpponentName`, `IsHome`, `OpponentPosition` e `OpponentLineup` (lista de nomes, vazia se o técnico não tiver a habilidade que revela a escalação, via `CoachService.CanSeeOpponentLineup`);
  - `UserPosition`, `ObjectiveText` ("Diretoria: terminar entre os 4 primeiros");
  - `PendingEvents`, `PendingTraitOffers` (soma de todo o elenco), `SkillPoints` e `TrainingDone`;
  - `CanPlay` e `PlayBlockedReason`: "Resolva os eventos da semana." quando há eventos, "Escalação inválida: …" quando o `SetLineup`/validação do Core recusaria. Caso contrário, `null`.
- Produces: `SquadViewModel.From(GameSession g)` → `Rows`: `Id, Name, PositionShort, Age, Level, IsYouth, Morale, Fatigue, IsStarter, KeyAttrs (as 3 maiores, "Fin 14 · Dri 12 · Fís 11"), TraitNames, HasPendingOffer`. Ordenadas por posição (GOL→ATA) e depois por nível, decrescente.
- Produces: `PlayerSheetViewModel.From(GameSession g, string playerId)`:
  - todos os atributos da posição;
  - `Level`, `Xp`, `XpForNext`, `PotentialLevel`;
  - `Traits` (nome + descrição);
  - `LevelsThisSeason` e `TraitsThisSeason`, a partir de `LevelAtSeasonStart` e `TraitsAtSeasonStart`.

  Este é o "histórico" que a v1 mostra: os níveis e traços ganhos na temporada. **Decisão deste plano:** não há log de XP por rodada, para não mudar o save.
- Produces: `TableViewModel.From(GameSession g)` → linhas `Pos, TeamName, P, J, V, E, D, GP, GC, SG, IsUser`, na ordem de `LeagueTable.Standings()`.

- [ ] **Step 1: Write the failing tests.**

```csharp
[Test] public void Texts_CobreTodosOsValoresDosEnums()
{
    foreach (Position p in Enum.GetValues(typeof(Position))) Assert.IsNotEmpty(Texts.Position(p));
    foreach (Attr a in Enum.GetValues(typeof(Attr))) Assert.IsNotEmpty(Texts.Attr(a));
    foreach (OrderResult r in Enum.GetValues(typeof(OrderResult))) Assert.IsNotNull(Texts.Order(r));
    foreach (UnlockResult r in Enum.GetValues(typeof(UnlockResult))) Assert.IsNotNull(Texts.Unlock(r));
}
[Test] public void AppFlow_SemSessao_Inicio_FimDeTemporada_E_Semana() { }
[Test] public void Hub_ComEventoPendente_NaoPodeJogar_ComMotivo()
{
    var g = GameSession.NewSeason(TestData.Load(), 7);
    Assume.That(g.State.PendingEvents.Count, Is.GreaterThan(0));
    var vm = WeekHubViewModel.From(g);
    Assert.IsFalse(vm.CanPlay); Assert.AreEqual("Resolva os eventos da semana.", vm.PlayBlockedReason);
}
[Test] public void Hub_SemEventos_PodeJogar_E_MostraAdversarioDaRodada() { }
[Test] public void Hub_EscalacaoAdversaria_SoComHabilidade() { }
[Test] public void Hub_NoFimDaTemporada_NaoLeCurrentFixture() { /* temporada jogada via SeasonAutoPilot; From não lança */ }
[Test] public void Elenco_OrdemPorPosicao_E_MarcaTitulares() { }
[Test] public void Ficha_NiveisETracosDaTemporada_DepoisDeSubir() { /* AutoPilot 3 semanas; confere contra State */ }
[Test] public void Tabela_MesmaOrdemDoCore_MarcaUsuario() { }
```

`Hub_ComEventoPendente…` usa `Assume`, mas não pode ficar dependendo da semente. Procure nos testes uma semente em que o sorteio dê evento na primeira semana e deixe-a fixa.

- [ ] **Step 2: Run and see the tests fail.** `-Filter "TextsTests;AppFlowTests;ReadViewModelTests"` should fail to compile.
- [ ] **Step 3: Implement.** The view models only read state. No view model changes the session.
- [ ] **Step 4: Run the tests.** Everything in EditMode should pass.
- [ ] **Step 5: Commit.** `Apresentação: textos, fluxo de telas e view models de leitura`

---

### Task 4: Telas de leitura — Início, Hub da semana, Elenco, Ficha e Tabela

Primeiro marco jogável: o usuário aperta Play, começa ou continua uma temporada e navega pelo time.

**Files:**
- Create: `Game/UI/Screens/{Inicio,Semana,Elenco,Jogador,Tabela}{.uxml,Screen.cs}`, `Game/UI/Widgets/MeterBar.cs`
- Modify: `Game/UI/GameApp.cs` (troca de tela, pilha para o `Esc`, avisos, nova temporada, continuar, salvar)
- Test: `Game/Tests/App/UxmlContractTests.cs`, `Game/Tests/PlayMode/NavigationTests.cs`

**Interfaces:**
- Produces: `public interface IScreen { ScreenId Id { get; } VisualElement Build(VisualTreeAsset uxml); void Refresh(GameApp app, object arg); }`
- Produces: `GameApp`
  - `GameSession Session`, `GameData Data`, `UiSettings Ui`.
  - `void Show(ScreenId id, object arg = null)`, `void Back()`.
  - `void Toast(string message, bool isError = false)`.
  - `void Act(Action change)`: roda a mudança, captura exceções, mostra o aviso, salva se a fase for `Semana` e chama `Refresh` na tela atual.
  - `void NewSeason()`: usa uma semente do relógio, gerada aqui na camada Unity, nunca no Core.
  - `void Continue()`.
- Telas:
  - **Início:** "Nova temporada" e "Continuar". "Continuar" fica desligado sem save. Com save ruim, mostra `LoadResult.Error`, e "Nova temporada" chama `SaveStore.SetAsideBroken()` antes de criar. Se já houver um save válido, pede confirmação antes de substituir.
  - **Hub:**
    - Mostra a rodada, o adversário com o mando, a posição na tabela e o objetivo da diretoria.
    - Tem botões para Eventos (com o número de pendentes), Treino, Escalação, Elenco, Técnico (com os pontos de habilidade) e Tabela.
    - "Jogar partida" fica desligado com o `PlayBlockedReason` visível. Até a Task 8, mostra "Em breve".
  - **Elenco:** lista com barras de moral e fadiga. A marca âmbar aparece em quem tem oferta de traço pendente. Clicar abre a Ficha.
  - **Ficha:**
    - Atributos em barras de 1 a 20.
    - XP até o próximo nível.
    - Traços com a descrição.
    - Os níveis e traços ganhos na temporada.
  - **Tabela:** a linha do usuário em destaque.

- [ ] **Step 1: Write the failing tests.**
  - `UxmlContractTests`: para cada UXML, `AssetDatabase.LoadAssetAtPath<VisualTreeAsset>` + `CloneTree()`, e então `Q<Button>("nova-temporada")`, `Q<Button>("continuar")`, `Q<Label>("adversario")`, `Q<Button>("jogar")`, `Q<Label>("motivo-bloqueio")`, `Q<ListView>("lista-elenco")`, `Q<ListView>("lista-tabela")` etc. não são nulos. Os nomes ficam definidos neste teste e são o contrato entre UXML e script.
  - `NavigationTests` (PlayMode):
    - Carrega `Main` e aponta o `SaveStore` para uma pasta temporária (`GameApp.SaveDirectoryOverride`, só para testes).
    - Chama `NewSeason()`, confere que a tela é `Semana`, abre `Elenco` e a `Ficha` do primeiro jogador, faz `Back()` duas vezes e volta a `Semana`.
    - Confere que nenhuma `LogType.Exception` apareceu.
  - Também em `NavigationTests`: `SaveRuim_TelaInicialMostraErro_NovaTemporadaFunciona` (Review Focus 2).
- [ ] **Step 2: Run and see the tests fail.**
- [ ] **Step 3: Implement the screens.**
  - Use the USS classes from `Theme.uss` (`.titulo-placar`, `.rotulo`, `.anotacao`, `.painel`, `.botao`, `.botao--primario`, `.acento-traco`, `.acento-tensao`, `.acento-estrategia`).
  - A disabled button shows its reason in a `Label` beside it, not only in a tooltip.
- [ ] **Step 4: Run the tests.** EditMode and PlayMode should pass.
- [ ] **Step 5: Milestone for the user.** Open the project in Unity, open `Scenes/Main` and press Play. The report says what to try.
- [ ] **Step 6: Commit.** `Interface: início, hub da semana, elenco, ficha e tabela`

---

### Task 5: Semana — Eventos, Treino e Técnico

**Files:**
- Create: `Game/Presentation/{EventViewModel,TrainingViewModel,CoachViewModel}.cs`, `Game/UI/Screens/{Evento,Treino,Tecnico}{.uxml,Screen.cs}`
- Test: `Game/Tests/App/WeekActionTests.cs`, `UxmlContractTests.cs` (nomes novos)

**Interfaces:**
- Produces: `EventViewModel.From(GameSession g, int pendingIndex)`.
  - Campos: `Title`, `Text`, `SubjectName` (ou `null`) e `Choices` (lista de textos).
  - **Decisão deste plano:** as consequências **não** aparecem antes da escolha, para manter a tensão do evento. Elas aparecem depois, num resumo ("Moral do elenco +4").
  - `static List<string> DescribeOutcome(EventDef e, int choice, GameData data)`: um item por efeito, em pt-BR.
  - O resolver é `g.ResolveEvent(i, c)`. As subidas de nível que ele devolve aparecem num aviso âmbar.
- Produces: `TrainingViewModel`.
  - `TrainingViewModel(GameSession g)`.
  - `int Slots` (`CoachService.TrainingSlotsFor`).
  - `IReadOnlyDictionary<string, Attr> Assignments`.
  - `bool CanAssign(string playerId, out string reason)`: falso com "Todas as vagas estão ocupadas." quando cheio, e com "O treino desta semana já foi feito." quando `TrainingDoneThisWeek`.
  - `void Assign(string playerId, Attr focus)` e `void Remove(string playerId)`.
  - `void Auto()` (`AiManager.AutoTrainingPlan`).
  - `TrainingPlan ToPlan()`.
  - A tela confirma com `g.SetTraining(plan)` seguido de `g.ApplyTraining()`, dentro de `GameApp.Act`.
  - O foco oferecido em cada jogador são só os atributos da posição dele.
- Produces: `CoachViewModel.From(GameSession g)`.
  - Campos: `Tatica`, `Carisma`, `LeituraDeJogo`, `SkillPoints`, `ActionPointsPerMatch` e `TrainingSlots`.
  - `Branches` contém "Motivador" e "Estrategista", cada um com `Nodes` na ordem de pré-requisito: `Id, Name, Description, Cost, Unlocked, CanUnlock, BlockedReason`.
  - O `BlockedReason` usa as mensagens de `Texts.Unlock`, calculadas sem chamar `Unlock`.

- [ ] **Step 1: Write the failing tests.**

```csharp
[Test] public void Treino_NaoPassaDasVagas_ComMotivo() { }
[Test] public void Treino_Automatico_PreencheAteAsVagas_SoComAtributosDaPosicao() { }
[Test] public void Treino_DepoisDeAplicado_NaoAceitaMais() { }
[Test] public void Evento_ResumoDaEscolha_UmItemPorEfeito_EmPortugues() { /* todos os eventos de events.json */ }
[Test] public void Evento_ResolverTodos_LiberaAPartidaNoHub() { }
[Test] public void Tecnico_NoComPreRequisitoFaltando_BloqueadoComMotivoDoTexts() { }
[Test] public void Tecnico_CanUnlockBateComOResultadoDoCore() { /* para todo nó: CanUnlock == (Unlock numa cópia carregada do save == Ok) */ }
```

- [ ] **Step 2: Run and see the tests fail.**
- [ ] **Step 3: Implement the view models and screens.**
  - Hub → Eventos: show the pending events one at a time; after the last one, return to the hub.
  - Treino: list of players. Each row has a focus selector, a slot counter ("3/4 vagas") and the "Automático" and "Confirmar treino" buttons.
  - Técnico: two columns, one per branch. Nodes are linked by a line; unlocked nodes use `--estrategia` and blocked ones `--cal`.
- [ ] **Step 4: Run the tests.** EditMode passes. Also run `NavigationTests` with a new path: resolve the events, then train, then check that the hub allows playing.
- [ ] **Step 5: Commit.** `Interface: eventos, treino e técnico`

---

### Task 6: Escalação e formação

**Files:**
- Create: `Game/Presentation/LineupViewModel.cs`, `Game/UI/Screens/Escalacao{.uxml,Screen.cs}`
- Test: `Game/Tests/App/LineupTests.cs`

**Interfaces:**
- Produces: `LineupViewModel`.
  - `LineupViewModel(GameSession g)`.
  - `string FormationId` e `IReadOnlyList<FormationDef> Formations`.
  - `IReadOnlyList<Slot> Slots`. Cada `Slot` tem `Index`, `Position` e `PlayerId` (ou `null`).
  - `IReadOnlyList<string> Bench`.
  - `void SetFormation(string id)`: mantém quem ainda cabe nos novos slots pela posição e manda o resto para o banco.
  - `void Put(int slotIndex, string playerId)`: troca de lugar se o jogador já estiver em outro slot.
  - `void Clear(int slotIndex)` e `void Auto()` (`AiManager.ChooseLineup`).
  - `string Validate()`: `null` quando está ok. Caso contrário, devolve a mensagem em pt-BR ("Faltam 2 jogadores.", "Mesmo jogador em dois lugares.", ou a mensagem do Core).
  - `List<string> Warnings()`, para jogador fora de posição ("Lucas (MEI) jogando de ZAG") e fadiga ≥ `Tuning.AiLineupMaxFatigue` ("Bruno está cansado: 72").
  - A tela confirma com `g.SetLineup(FormationId, ids)` dentro de `Act`.
  - O limite de fadiga vem do tuning. Jogador fora de posição é permitido, só gera o aviso, e a validação final é a do Core.

- [ ] **Step 1: Write the failing tests.** Cobrir:
  - `TrocarFormacao_MantemQuemCabe`;
  - `Put_JogadorJaEscalado_TrocaDeLugar`;
  - `Validate_Incompleta_MensagemComQuantos`;
  - `Avisos_ForaDePosicao_E_Cansado`;
  - `Automatico_SempreValida`;
  - `Confirmar_SetLineupNoCore_SemExcecao` (passa a escalação confirmada ao Core e depois `StartUserMatch` não lança).
- [ ] **Step 2: Run and see the tests fail.**
- [ ] **Step 3: Implement.**
  - The screen shows the pitch drawn with `PitchElement` (Task 8 completes it; here use only the lines) with 11 slots placed by formation.
  - Clicking a slot opens the list of eligible players, with position, morale and fatigue. The bench sits on the side.
  - The opponent's lineup appears only with the skill that reveals it.
- [ ] **Step 4: Run the tests.**
- [ ] **Step 5: Commit.** `Interface: escalação e formação`

---

### Task 7: `MatchPlayer` — andamento da partida para a tela

**Files:**
- Create: `Game/Presentation/MatchPlayer.cs`
- Test: `Game/Tests/App/MatchPlayerTests.cs`

**Interfaces:**
- Consumes: `GameSession.StartUserMatch()`, `UserSide`, `CreateAiController()`, `FinishRound(sim)`, `MatchSimulation.{Advance, PendingDecision, ApplyOrder, ContinueAfterDecision, Log, ActionPoints, OnField, CanEnter, IsFinished}`.
- Produces: `public class MatchPlayer`
  - `MatchPlayer(GameSession g)`: chama `StartUserMatch`.
  - `MatchSimulation Sim`, `Side UserSide`, `string HomeName`, `string AwayName`.
  - `MatchStep Next()`: avança até o próximo ponto em que a tela precisa parar. Quando a decisão aberta inclui o lado do computador, o `SmartController` decide na hora. Se a decisão é só do computador, o `MatchPlayer` chama `ContinueAfterDecision` e segue sozinho.
  - `bool AwaitingUser`.
  - `IReadOnlyList<OrderOption> Options()`.
  - `string Order(string orderId, OrderArgs args = null)`: devolve `null` quando deu certo; caso contrário, a mensagem de `Texts.Order` ou do motivo calculado.
  - `void Continue()` e `bool IsFinished`.
  - `PostMatchReport Finish()`: chama `FinishRound(Sim)` uma vez só; uma segunda chamada lança `InvalidOperationException`.
- Produces: `public class MatchStep { public List<MatchLogEntry> NewEntries; public DecisionPoint Decision; public bool Finished; }`. `NewEntries` traz só as entradas novas desde o último `Next`.
- Produces: `public class OrderOption { public string OrderId; public string Name; public int Cost; public bool Enabled; public string DisabledReason; public bool NeedsSubstitution; }`
  - `DisabledReason` (o primeiro motivo que se aplica, em pt-BR):
    1. "Pontos de ação insuficientes."
    2. "Sem substituições restantes." (`Tuning.MaxSubstitutions`)
    3. "Ninguém no banco pode entrar."
    4. "Essa ordem tática já está ativa."
- Produces: `IReadOnlyList<string> SubstitutionOutCandidates()` (quem está em campo) e `SubstitutionInCandidates()` (quem `CanEnter`).

- [ ] **Step 1: Write the failing tests.**

```csharp
// ReadyWeek(seed): helper deste arquivo — NewSeason, resolve todos os eventos com a escolha 0, mantém a escalação inicial.
[Test] public void Partida_SemOrdens_ChegaAoFim_E_FechaARodada()
{
    var g = ReadyWeek(seed: 7);           // eventos resolvidos, escalação válida
    var mp = new MatchPlayer(g);
    while (!mp.IsFinished) { var s = mp.Next(); if (mp.AwaitingUser) mp.Continue(); }
    var report = mp.Finish();
    Assert.AreEqual(1, g.State.CurrentRound); Assert.IsNotNull(report.UserMatch);
}
[Test] public void Partida_ParaSoNasDecisoesDoUsuario() { /* toda parada com AwaitingUser tem UserSide em Decision.Sides */ }
[Test] public void Partida_EntradasNovas_SemRepetir_E_SemPerder() { /* soma de NewEntries == Sim.Log */ }
[Test] public void Ordem_SemPA_DesligadaComMotivo_E_NaoGasta() { }
[Test] public void Ordem_RecusadaPeloCore_DevolveMensagem_SemMudarPA() { }
[Test] public void Substituicao_SemBanco_OuSemTrocas_Desligada() { }
[Test] public void Finish_DuasVezes_Lanca() { }
[Test] public void MesmaSemente_MesmasDecisoes_MesmoPlacar() { /* determinismo pela tela */ }
```

- [ ] **Step 2: Run and see the tests fail.**
- [ ] **Step 3: Implement.** `Options()` computes each reason from the simulation's state; it never calls `ApplyOrder` to find out.
- [ ] **Step 4: Run the tests.**
- [ ] **Step 5: Commit.** `Apresentação: MatchPlayer para a tela da partida`

---

### Task 8: Tela da partida — relato, campo 2D e painel de PA

**Files:**
- Create: `Game/UI/Widgets/PitchElement.cs`, `Game/UI/Screens/Partida{.uxml,Screen.cs}`
- Modify: `Game/UI/Screens/SemanaScreen.cs` ("Jogar partida" abre a Partida)
- Test: `UxmlContractTests.cs`, `Game/Tests/PlayMode/MatchScreenTests.cs`

**Interfaces:**
- Produces: `public class PitchElement : VisualElement`
  - Desenha o campo com `generateVisualContent` + `Painter2D`: linhas em `--cal`, círculo central, áreas e a bola em `--giz`.
  - `void SetBall(BallZone z, int minute)`. O x vem da zona (cinco faixas iguais). O y vem de uma variação determinística pelo minuto, sem `Random`, para a bola não ficar sempre na mesma linha.
  - `void SetSlots(IReadOnlyList<(float x, float y, string label)>)`, usado também pela escalação.
- Tela:
  - **Placar** grande em Big Shoulders, com o minuto.
  - **Relato:** uma entrada por vez, a cada `UiSettings.LanceDelaySeconds`; com "Rápido", a cada `FastLanceDelaySeconds`.
  - **Cores das entradas:**
    - `Traco` e `Sinergia` em `--traco`, com o ⚡ do Core;
    - `Gol` do usuário em `--giz` em negrito;
    - `Gol` sofrido, `Cartao` e `Expulsao` em `--tensao`;
    - `Ordem` em `--estrategia`.
  - **Botões:** "Rápido" e "Pular até a próxima decisão", que mostra tudo de uma vez.
  - **Pausa de decisão:** abre o painel de PA com o tipo da pausa ("Intervalo", "Depois do gol sofrido", "Reta final", "Início"), os PA restantes, as `Options()` e "Continuar".
    - Opção desligada mostra o motivo em texto pequeno.
    - Substituição abre a escolha de quem sai e de quem entra.
    - O resultado da ordem (erro ou "Ordem dada") aparece no painel.
  - **Fim:** o botão "Ver pós-jogo" chama `Finish()` dentro de `Act` e mostra o PosJogo.
  - O `Esc` fica desligado durante a partida. Se a janela fechar, a partida se perde e o save continua o de antes dela (Review Focus 1).

- [ ] **Step 1: Write the failing tests.**
  - `MatchScreenTests` (PlayMode): nova temporada → resolver eventos (`Act` + `ResolveEvent`) → `Show(Partida)`.
  - Em cada pausa, aperta "Pular até a próxima decisão" e "Continuar" via `ClickEvent` nos botões.
  - Confere que chega ao fim, que "Ver pós-jogo" leva ao PosJogo e que não houve exceção.
  - `UxmlContractTests` ganha `placar`, `relato`, `painel-decisao`, `continuar-decisao`, `pular`, `rapido` e `ver-pos-jogo`.
- [ ] **Step 2: Run and see the tests fail.**
- [ ] **Step 3: Implement.** Pacing goes in a coroutine or in the `schedule.Execute` of UI Toolkit, with the delays from `UiSettings`. Don't put pacing numbers in the code.
- [ ] **Step 4: Run the tests.**
- [ ] **Step 5: Milestone for the user.** A full match is playable in Unity.
- [ ] **Step 6: Commit.** `Interface: partida com relato, campo 2D e decisões`

---

### Task 9: Pós-jogo, subida de nível e fim de temporada

**Files:**
- Create: `Game/Presentation/{PostMatchViewModel,SeasonEndViewModel}.cs`, `Game/UI/Screens/{PosJogo,FimDeTemporada}{.uxml,Screen.cs}`
- Test: `Game/Tests/App/PostMatchTests.cs`

**Interfaces:**
- Produces: `PostMatchViewModel.From(GameSession g, PostMatchReport r)`.
  - `ScoreLine` ("Serrano 2 × 1 Litoral") e `Result` (Vitória/Empate/Derrota).
  - `Ratings`: o elenco do usuário que jogou, com `Name`, `Minutes`, `Rating` (uma casa decimal), `Goals` e `XpGained`.
  - `LevelUps`: `PlayerName`, `NewLevel`, `AttributeRaisedText` ("+2 Finalização") e `OfferIndex`.
  - `OtherResults`: a rodada inteira.
  - `TableTop`: a tabela atual, com a variação de posição do usuário.
- Produces: `TraitChoiceViewModel.From(GameSession g, string playerId, int offerIndex)`. Campos:
  - `Options`, com `TraitId`, `Name`, `Description` e `Eligible`;
  - `NoneAvailable`, que é verdadeiro quando nenhuma opção é elegível, com o texto "Nenhum traço disponível para ele agora". A oferta fica pendente (Review Focus 3).
  - A escolha é feita com `g.ChooseTrait` dentro de `Act`.
- Produces: `SeasonEndViewModel.From(GameSession g)`, sobre `g.Summary()`. Campos: `ChampionName`, `UserFinalPosition`, `ObjectiveMet` e o texto da diretoria; `Table`; `Players`, a evolução de cada jogador do usuário (níveis ganhos e traços novos, com nome pt-BR), ordenada por níveis ganhos, decrescente.
- Telas:
  - **PosJogo:** resultado, notas, XP e cartões de "Subiu de nível!" em `--traco`.
    - Cada cartão abre a escolha de traço com 3 cartas. Cada carta mostra o nome, a descrição e as posições.
    - "Escolher depois" mantém a oferta pendente. Ela aparece no elenco e no hub.
    - "Continuar" segue `AppFlow.AfterPostMatch`.
  - **FimDeTemporada:** campeão, posição final, objetivo cumprido ou não, e a lista "A história do seu elenco" (níveis e traços de cada um), que é a recompensa do spec. O botão "Nova temporada" pede confirmação.
- A partir daqui, o hub e o elenco também abrem a escolha de traço para ofertas pendentes.

- [ ] **Step 1: Write the failing tests.**
  - `PosJogo_SubidasDaSemana_IncluemTreinoEventoEPartida`;
  - `EscolhaDeTraco_SemOpcaoValida_NoneAvailable_E_NaoTrava`: monta um jogador com todos os traços elegíveis já obtidos;
  - `EscolhaDeTraco_Escolher_RemoveAOferta_E_Salva`;
  - `FimDeTemporada_DadosBatemComSummary`;
  - `FimDeTemporada_NaoLeCurrentFixture`.
- [ ] **Step 2: Run and see the tests fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the tests.**
- [ ] **Step 5: Commit.** `Interface: pós-jogo, escolha de traço e fim de temporada`

---

### Task 10: Temporada inteira pela interface, acabamento e build do Windows

**Files:**
- Create: `Game/Tests/PlayMode/FullSeasonTests.cs`, `Game/Editor/BuildCli.cs`
- Modify: telas que o teste e a revisão visual apontarem

**Interfaces:**
- Produces: `BuildCli.Run` (`-executeMethod FutebolRPG.EditorTools.BuildCli.Run`).
  - Gera `Builds/Windows/FutebolRPG.exe` com a cena `Main`, plataforma `StandaloneWindows64`, nome do produto "Futebol RPG" e janela 1600×900 redimensionável.
  - Termina com código de saída 0 só se o build der certo.

- [ ] **Step 1: Write the failing test.** `FullSeasonTests.TemporadaInteira_PelaInterface` (PlayMode, `[Timeout(600000)]`):
  - Nova temporada com uma semente fixa (via `GameApp.NewSeason(ulong seed)`, que só existe para testes).
  - 14 vezes, usando só a API das telas (os view models e `GameApp.Act`, nunca o `SeasonAutoPilot`):
    - resolver os eventos com a escolha 0;
    - treino automático e confirmar;
    - escalação automática e confirmar;
    - jogar com o `MatchPlayer`, dando uma ordem em cada pausa em que alguma opção estiver ligada;
    - no pós-jogo, escolher a primeira opção elegível de cada oferta.
  - Confere:
    - que a tela final é `FimDeTemporada`;
    - que `Session.IsSeasonOver` é verdadeiro;
    - que o arquivo de save existe e carrega;
    - que não houve exceção nem `LogType.Error`.
  - Junto: `FecharNoMeioDaPartida_ReabreNaSemanaAntesDoJogo` (Review Focus 1).
    - Iniciar a partida, destruir o `GameApp` e criar outro apontando para a mesma pasta.
    - Conferir que `Continue()` leva à `Semana` da mesma rodada e que `StartUserMatch` funciona.
- [ ] **Step 2: Run and fix.**
  - `powershell -File tools/run-tests.ps1 -Platform PlayMode -Filter FullSeasonTests`.
  - Fix in the presentation whatever breaks, with the right test in the right task's fixture.
- [ ] **Step 3: Visual check at 1280×720 and 1920×1080.**
  - Use a capture in the editor (`ScreenCapture` in PlayMode) of the Hub, the Partida in a pause and the PosJogo with a level-up. Save the captures in `Reports/telas/`.
  - Fix text that overflows or gets cut off.
  - Confirm that each accent color only appears with its meaning.
- [ ] **Step 4: Build.**
  - Run `Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG -executeMethod FutebolRPG.EditorTools.BuildCli.Run -logFile -`. It should exit with code 0, and `Builds/Windows/FutebolRPG.exe` should exist.
  - Run the whole suite in both modes and check that it passes.
- [ ] **Step 5: Milestone for the user.** Open `FutebolRPG.exe` and play the season. The report lists the 3 low-morale events that still never fire, as a reminder for playtesting.
- [ ] **Step 6: Commit.** `Jogo: temporada completa pela interface e build do Windows`

---

## Fora deste plano (fica para depois)

- Som, animação dos jogadores no campo e arte final.
- Várias temporadas e carreira (o fim de temporada oferece só "Nova temporada").
- Configurações (volume, resolução) além da janela redimensionável.
- Pontos que estão em aberto desde o Plano 1 e são de balanceamento (dados), para o usuário decidir jogando: os eventos de moral baixa que nunca acontecem, a escolha 3 de "crise da torcida" e o "Aprendiz rápido".
