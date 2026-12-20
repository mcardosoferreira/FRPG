# Futebol Manager RPG — Plano 1: Núcleo do jogo

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Construir todas as regras do jogo (liga, partida, traços, progressão, treino, eventos, técnico, temporada, save e balanceamento) como um núcleo C# testado, com relatórios em texto que o usuário pode ler a cada etapa.

**Architecture:** Um projeto Unity 6 com o assembly `Game.Core` em C# puro (sem `UnityEngine`), dirigido por dados em JSON e por um gerador aleatório com semente e estado salvável. Os testes EditMode rodam a Unity em modo batch. Ferramentas de editor em `Game.EditorTools` geram relatórios `.txt`, que são o marco visível de cada etapa.

**Tech Stack:** Unity 6000.4.10f1, C# (.NET Standard 2.1), Unity Test Framework (NUnit), Newtonsoft Json (`com.unity.nuget.newtonsoft-json`), Git, PowerShell.

**Spec:** `docs/superpowers/specs/2026-12-20-futebol-manager-rpg-design.md`

**Escopo deste plano:** seções 2 a 7 do spec, exceto as telas. **Plano 2 (depois deste):** telas em UI Toolkit (seção 8), save em arquivo via `Application.persistentDataPath` e o jogo jogável na Unity.

## Global Constraints

- Unity **6000.4.10f1**, executável `C:\Program Files\Unity\Hub\Editor\6000.4.10f1\Editor\Unity.exe`. A Unity não pode estar aberta no mesmo projeto enquanto os testes rodam em batch.
- `Game.Core` tem `noEngineReferences: true`. Nada nele usa `UnityEngine`.
- Toda aleatoriedade do Core passa por `IRandom`, injetado. Nunca usar `System.Random`, `UnityEngine.Random` ou `Guid.NewGuid()` dentro do Core.
- **Nenhum número de ajuste fica fixo no código.** Ficam em `tuning.json`. As metas de balanceamento ficam em `balance-targets.json`.
- Interface, nomes de traços, eventos e textos de relato em **português do Brasil**. Identificadores de código em inglês ou português sem acento, mas consistentes com este plano.
- Código legível para quem está aprendendo: nomes claros, e comentário curto onde a regra não é óbvia.
- Atributos de jogador sempre entre **1 e 20**. Moral e fadiga sempre entre **0 e 100**.
- Liga fictícia: **8 times**, **14 rodadas** (turno e returno), nenhum nome real de clube ou jogador.
- PC Windows apenas.

## Review Focus

1. **Expulsão:** um time com jogador expulso continua a partida com 10 (ou menos) e a simulação não quebra; substituir um expulso é recusado.
2. **Poucos traços elegíveis:** quando sobram menos de 3 traços que o jogador pode receber, a oferta tem menos opções, sem repetição. Com 0, não há oferta e o nível sobe normalmente.
3. **Efeitos que estouram limites:** evento, treino ou traço que levaria atributo acima de 20 (ou abaixo de 1) ou moral acima de 100 (ou abaixo de 0) é limitado à faixa.
4. **Salvar no meio da semana:** salvar com eventos pendentes e ofertas de traço não escolhidas, e carregar, restaura tudo, e a sequência aleatória continua idêntica.
5. **Ordens inválidas:** ordem sem pontos de ação suficientes, fora de um momento de decisão ou com substituição inválida é recusada sem mudar nada no estado.

---

## Mapa de arquivos

Raiz do repositório = pasta de trabalho. Projeto Unity em `FutebolRPG/`.

```
FutebolRPG/
  Packages/manifest.json                      (modificado: test-framework, newtonsoft)
  Assets/Game/Core/Game.Core.asmdef
  Assets/Game/Core/Random/        IRandom.cs, XorShiftRandom.cs, RandomState.cs
  Assets/Game/Core/Model/         Enums.cs, Player.cs, Team.cs, Coach.cs
  Assets/Game/Core/Data/          Definitions.cs, Tuning.cs, BalanceTargets.cs, GameData.cs, GameDataLoader.cs
  Assets/Game/Core/League/        LeagueGenerator.cs, Schedule.cs, LeagueTable.cs
  Assets/Game/Core/Match/         MatchSimulation.cs, MatchTypes.cs, LanceResolver.cs, Controllers.cs, MatchRunner.cs
  Assets/Game/Core/Traits/        TraitRules.cs, SynergyRules.cs
  Assets/Game/Core/Progression/   ProgressionService.cs, TraitOffers.cs, Training.cs
  Assets/Game/Core/Events/        EventDeck.cs, EventResolver.cs
  Assets/Game/Core/Coaching/      CoachService.cs
  Assets/Game/Core/Season/        SeasonState.cs, GameSession.cs, AiManager.cs, SeasonSerializer.cs
  Assets/Game/Core/Balance/       BalanceSimulator.cs, TraitImpactEstimator.cs
  Assets/Game/Editor/Game.EditorTools.asmdef, MatchReportCli.cs, SeasonReportCli.cs, BalanceReportCli.cs
  Assets/Game/Tests/EditMode/Game.Core.Tests.asmdef, TestData.cs, *Tests.cs
  Assets/StreamingAssets/Data/    traits.json, synergies.json, events.json, skills.json, orders.json,
                                  formations.json, tuning.json, balance-targets.json, names.json
tools/run-tests.ps1
Reports/                         (gerado, no .gitignore)
```

Comando padrão de teste (criado na Task 1):
`powershell -File tools/run-tests.ps1 -Filter <NomeDaClasseDeTeste>` → imprime `PASSED n / FAILED n` e as falhas, com código de saída 0 se tudo passou.

---

### Task 1: Projeto, repositório e gerador aleatório

**Files:**
- Create: `FutebolRPG/` (via `-createProject`), `.gitignore`, `tools/run-tests.ps1`
- Modify: `FutebolRPG/Packages/manifest.json`
- Create: `Assets/Game/Core/Game.Core.asmdef`, `Assets/Game/Core/Random/{IRandom,XorShiftRandom,RandomState}.cs`
- Test: `Assets/Game/Tests/EditMode/Game.Core.Tests.asmdef`, `RandomTests.cs`

**Interfaces:**
- Produces: `interface IRandom { int Next(int minInclusive, int maxExclusive); double NextDouble(); }`
- Produces: `class XorShiftRandom : IRandom { XorShiftRandom(ulong seed); RandomState GetState(); void SetState(RandomState s); }`, `class RandomState { ulong S0; ulong S1; }` (campos públicos, serializáveis)

- [ ] **Step 1: Criar o projeto e o repositório**

Run: `& "C:\Program Files\Unity\Hub\Editor\6000.4.10f1\Editor\Unity.exe" -batchmode -quit -nographics -createProject FutebolRPG -logFile -` e depois `git init`.
`.gitignore` na raiz: `FutebolRPG/[Ll]ibrary/`, `FutebolRPG/[Tt]emp/`, `FutebolRPG/[Oo]bj/`, `FutebolRPG/[Ll]ogs/`, `FutebolRPG/[Uu]ser[Ss]ettings/`, `FutebolRPG/[Bb]uild*/`, `*.csproj`, `*.sln`, `Reports/`, `TestResults/`.

- [ ] **Step 2: Adicionar pacotes**

Em `manifest.json`, adicionar `"com.unity.test-framework": "1.6.0"` e `"com.unity.nuget.newtonsoft-json": "3.2.1"`. Se a Unity recusar a versão, usar a que o log do Package Manager indicar e anotar no commit.

- [ ] **Step 3: Assemblies**

`Game.Core.asmdef`: `name: "Game.Core"`, `noEngineReferences: true`, `overrideReferences: true`, `precompiledReferences: ["Newtonsoft.Json.dll"]`.
`Game.Core.Tests.asmdef`: `name: "Game.Core.Tests"`, referências `Game.Core`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`; `includePlatforms: ["Editor"]`; `optionalUnityReferences`/`defineConstraints: ["UNITY_INCLUDE_TESTS"]`; `precompiledReferences: ["nunit.framework.dll", "Newtonsoft.Json.dll"]`, `overrideReferences: true`.

- [ ] **Step 4: Script de testes `tools/run-tests.ps1`**

Parâmetro `-Filter` (opcional). Roda `Unity.exe -batchmode -nographics -projectPath FutebolRPG -runTests -testPlatform EditMode [-testFilter $Filter] -testResults TestResults/results.xml -logFile TestResults/unity.log` (sem `-quit`). Lê o XML NUnit (`test-run` → atributos `passed`, `failed`) e imprime `PASSED x / FAILED y` mais nome e mensagem de cada falha. Se o XML não existir, imprime as linhas `error CS` do log e sai com código 1. Sai com 0 só se `failed == 0` e `passed > 0`.

- [ ] **Step 5: Escrever o teste que falha**

```csharp
public class RandomTests {
    [Test] public void MesmaSemente_MesmaSequencia() {
        var a = new XorShiftRandom(42); var b = new XorShiftRandom(42);
        for (int i = 0; i < 100; i++) Assert.AreEqual(a.Next(0, 1000), b.Next(0, 1000));
    }
    [Test] public void EstadoRestaurado_ContinuaIgual() {
        var a = new XorShiftRandom(7); a.Next(0, 10);
        var s = a.GetState(); var esperado = a.Next(0, 1000);
        var b = new XorShiftRandom(1); b.SetState(s);
        Assert.AreEqual(esperado, b.Next(0, 1000));
    }
    [Test] public void Next_RespeitaLimites() {
        var r = new XorShiftRandom(3);
        for (int i = 0; i < 10000; i++) { var v = r.Next(5, 8); Assert.That(v, Is.InRange(5, 7)); }
        for (int i = 0; i < 10000; i++) Assert.That(r.NextDouble(), Is.GreaterThanOrEqualTo(0).And.LessThan(1));
    }
    [Test] public void SementeZero_NaoTravaEmZero() {
        var r = new XorShiftRandom(0);
        Assert.That(Enumerable.Range(0, 50).Select(_ => r.Next(0, 1000)).Distinct().Count(), Is.GreaterThan(10));
    }
}
```

- [ ] **Step 6: Rodar e ver falhar**

Run: `powershell -File tools/run-tests.ps1 -Filter RandomTests` → Expected: falha de compilação (`XorShiftRandom` não existe), script sai com 1.

- [ ] **Step 7: Implementar `XorShiftRandom`** (xorshift128+; semente expandida com splitmix64 para que a semente 0 funcione)

- [ ] **Step 8: Rodar e ver passar** → `PASSED 4 / FAILED 0`

- [ ] **Step 9: Commit** — `git add -A && git commit -m "Projeto Unity, script de testes e gerador aleatório com semente"`

---

### Task 2: Modelo e carregamento de dados

**Files:**
- Create: `Core/Model/{Enums,Player,Team,Coach}.cs`, `Core/Data/{Definitions,Tuning,BalanceTargets,GameData,GameDataLoader}.cs`
- Create: os 9 arquivos em `Assets/StreamingAssets/Data/` (conteúdo desta task abaixo; `traits`, `synergies`, `events` e `skills` começam como `[]` e são preenchidos nas Tasks 5, 7 e 8)
- Test: `TestData.cs`, `ModelTests.cs`, `GameDataLoaderTests.cs`

**Interfaces:**
- Produces (Model):
  - `enum Position { GOL, ZAG, LAT, VOL, MEI, ATA }`
  - `enum Attr { Finalizacao, Passe, Drible, Defesa, Fisico, Mentalidade, Reflexo, Posicionamento }` (goleiros usam Reflexo e Posicionamento no lugar de Finalizacao e Drible)
  - `enum Side { Home, Away }`
  - `class Player { string Id; string Name; int Age; Position Position; Dictionary<Attr,int> Attributes; int Level = 1; int Xp; int PotentialLevel; List<string> TraitIds; int Morale = 70; int Fatigue; bool IsYouth; Attr? TrainingFocus; List<List<string>> PendingTraitOffers; int GetAttr(Attr a); void AddAttr(Attr a, int delta); void AddMorale(int delta); void AddFatigue(int delta); }` — `Add*` limitam às faixas das Global Constraints.
  - `class Team { string Id; string Name; int StrengthTier; List<Player> Squad; string FormationId; List<string> LineupIds; bool IsUserControlled; Dictionary<string,int> PartnershipGames; Player Find(string id); }` — chave de `PartnershipGames` = os dois ids em ordem alfabética unidos por `|`.
  - `class Coach { int Tatica = 10; int Carisma = 10; int LeituraDeJogo = 10; int SkillPoints; List<string> UnlockedSkillIds; }`
- Produces (Data):
  - `class TraitDef { string Id; string Name; string Description; Position[] Positions; TraitEffectType Effect; float Value; string[] ExcludesTraitIds; }`
  - `enum TraitEffectType { PenaltyAccuracy, NoLateFatigue, TeamMoraleShield, AggressionWithCardRisk, ClutchWhenLosing, LongShot, AerialDuel, Interception, PlaymakerVision, SaveReflex, FastLearner, CounterAttack }`
  - `class SynergyDef { string Id; string Name; SynergyType Type; string TraitA; string TraitB; Position[] PositionGroup; int MinGamesTogether; float Value; }`, `enum SynergyType { TraitPair, Partnership }`
  - `class EventDef { string Id; string Title; string Text; EventCondition Condition; List<EventChoice> Choices; }`, `class EventCondition { ConditionType Type; int Value; }`, `enum ConditionType { Always, TeamMoraleBelow, LosingStreakAtLeast, WinningStreakAtLeast, YouthWithoutMinutes, PlayerMoraleBelow }`, `class EventChoice { string Text; List<EventEffect> Effects; }`, `class EventEffect { EffectTarget Target; EffectStat Stat; Attr? Attribute; int Amount; }`, `enum EffectTarget { Team, SubjectPlayer, Coach }`, `enum EffectStat { Morale, Attribute, Xp, SkillPoints }`
  - `class SkillDef { string Id; string Branch; string Name; string Description; string RequiresId; int Cost; SkillEffectType Effect; int Value; }`, `enum SkillEffectType { ExtraActionPoints, SpeechMoraleBonus, OrderEffectBonus, RevealOpponentLineup, HalftimeFatigueRecovery, TrainingSlotBonus }` — `Branch` é `"Motivador"` ou `"Estrategista"`.
  - `class OrderDef { string Id; string Name; int PaCost; OrderType Type; float Value; }`, `enum OrderType { Pressionar, Recuar, AtacarPelosLados, Substituicao, Discurso }`
  - `class FormationDef { string Id; string Name; Position[] Slots; }` (11 posições)
  - `class Tuning` — uma propriedade por chave de `tuning.json` (abaixo).
  - `class BalanceTargets { Range YouthLevelUps; Range VeteranLevelUps; Range GoalsPerMatch; Range PaWinRateGainPoints; Range StrongestTeamTitleRate; float MaxTraitPickRateWhenOffered; }`, `class Range { float Min; float Max; bool Contains(float v); }`
  - `class NamePool { string[] FirstNames; string[] LastNames; string[] TeamNames; }`
  - `class GameData { Dictionary<string,TraitDef> Traits; List<SynergyDef> Synergies; List<EventDef> Events; Dictionary<string,SkillDef> Skills; Dictionary<string,OrderDef> Orders; Dictionary<string,FormationDef> Formations; Tuning Tuning; BalanceTargets Targets; NamePool Names; }`
  - `static class GameDataLoader { GameData LoadFromDirectory(string dir); }` — lança `GameDataException` com o nome do arquivo quando um arquivo falta ou é inválido. Enums em JSON como texto (`StringEnumConverter`).
- Produces (tests): `static class TestData { GameData Load(); }` — carrega de `Path.Combine(Application.streamingAssetsPath, "Data")`.

**Conteúdo inicial dos dados:**
- `formations.json`: `4-4-2`, `4-3-3`, `3-5-2` (11 slots cada, 1 GOL).
- `orders.json`: `pressionar` (2 PA), `recuar` (1), `atacar-pelos-lados` (2), `substituicao` (1), `discurso` (1).
- `tuning.json` (valores iniciais; serão ajustados na Task 10):
  `LancesPerMatch 24, HomeAdvantage 0.05, BaseGoalChance 0.30, AttributeWeight 0.04, MoraleWeight 0.004, FatiguePerLance 3, FatigueLateThreshold 60, FatiguePenaltyPerPoint 0.006, CardChancePerLance 0.02, RedCardShareOfCards 0.12, OrderBaseEffect 0.06, BaseActionPoints 3, CoachAttrPerExtraPoint 8, XpBase 100, XpExponent 1.5, XpPerMinute 0.6, XpGoal 25, XpTackle 6, XpSave 8, XpTrainingSession 35, YouthXpMultiplier 1.6, AttributePointsPerLevel 2, TrainingSlots 6, FatigueRecoveryRest 35, FatigueRecoveryTrained 15, EventsPerWeekMin 1, EventsPerWeekMax 2, EventCooldownRounds 4, SkillPointsPerWin 1, SkillPointsPerObjective 2, SquadSize 18, YouthCount 3, YouthPotentialLevel 12, YouthStartLevel 1, VeteranPotentialMin 3, VeteranPotentialMax 7, AutoPickNoise 0.15`
- `balance-targets.json`: exatamente as metas do spec — `YouthLevelUps {3,4}`, `VeteranLevelUps {1,2}`, `GoalsPerMatch {2.3,3.0}`, `PaWinRateGainPoints {10,15}`, `StrongestTeamTitleRate {0.40,0.50}`, `MaxTraitPickRateWhenOffered 0.25`.
- `names.json`: ≥ 40 nomes, ≥ 40 sobrenomes e 8 nomes de time, todos inventados.

- [ ] **Step 1: Testes que falham**

```csharp
public class ModelTests {
    [Test] public void AddAttr_LimitaEntre1e20() {
        var p = TestFactory.Player(); p.Attributes[Attr.Passe] = 19;
        p.AddAttr(Attr.Passe, 5);  Assert.AreEqual(20, p.GetAttr(Attr.Passe));
        p.AddAttr(Attr.Passe, -50); Assert.AreEqual(1, p.GetAttr(Attr.Passe));
    }
    [Test] public void AddMorale_E_AddFatigue_LimitamEntre0e100() {
        var p = TestFactory.Player(); p.AddMorale(500); p.AddFatigue(-5);
        Assert.AreEqual(100, p.Morale); Assert.AreEqual(0, p.Fatigue);
    }
}
public class GameDataLoaderTests {
    [Test] public void CarregaTudo() {
        var d = TestData.Load();
        Assert.AreEqual(3, d.Formations.Count);
        Assert.IsTrue(d.Formations.Values.All(f => f.Slots.Length == 11 && f.Slots.Count(s => s == Position.GOL) == 1));
        Assert.AreEqual(0.25f, d.Targets.MaxTraitPickRateWhenOffered, 1e-6);
        Assert.AreEqual(24, d.Tuning.LancesPerMatch);
        Assert.AreEqual(8, d.Names.TeamNames.Length);
    }
    [Test] public void ArquivoFaltando_ErroComNomeDoArquivo() {
        var dir = CopyDataToTemp(); File.Delete(Path.Combine(dir, "tuning.json"));
        var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
        StringAssert.Contains("tuning.json", ex.Message);
    }
}
```
(`TestFactory.Player()` vive em `TestData.cs`: jogador MEI com todos os atributos em 10. `CopyDataToTemp()` copia a pasta Data para uma pasta temporária.)

- [ ] **Step 2: Rodar e ver falhar** — `run-tests.ps1 -Filter "ModelTests|GameDataLoaderTests"` → erro de compilação.
- [ ] **Step 3: Implementar modelo, definições e loader; criar os 9 arquivos JSON**
- [ ] **Step 4: Rodar e ver passar** → `PASSED 4 / FAILED 0`
- [ ] **Step 5: Commit** — `"Modelo de jogo e dados em JSON"`

---

### Task 3: Liga — geração, calendário e tabela

**Files:**
- Create: `Core/League/{LeagueGenerator,Schedule,LeagueTable}.cs`
- Test: `LeagueTests.cs`

**Interfaces:**
- Consumes: `GameData`, `IRandom`, `Team`, `Player`
- Produces: `static class LeagueGenerator { List<Team> Generate(GameData data, IRandom rng); }` — 8 times, `SquadSize` jogadores cada (2 GOL, 4 ZAG, 3 LAT, 3 VOL, 3 MEI, 3 ATA). `StrengthTier` 1 a 4, dois times por nível. Atributos base escalam com o nível. O time de índice 0 tem `IsUserControlled = true`, `StrengthTier` 2 e `YouthCount` jovens (`IsYouth`, idade 17, `Level = YouthStartLevel`, `PotentialLevel = YouthPotentialLevel`). Os demais têm potencial entre `VeteranPotentialMin` e `VeteranPotentialMax`. Ids únicos e estáveis (`t{n}` / `t{n}p{m}`).
- Produces: `class Fixture { string HomeId; string AwayId; }`, `static class Schedule { List<List<Fixture>> DoubleRoundRobin(IReadOnlyList<string> teamIds); }` (método do círculo; o returno inverte o mando)
- Produces: `class TableRow { string TeamId; int Played, Won, Drawn, Lost, GoalsFor, GoalsAgainst; int Points; int GoalDiff; }`, `class LeagueTable { LeagueTable(IEnumerable<string> teamIds); void Record(string homeId, string awayId, int homeGoals, int awayGoals); List<TableRow> Standings(); }` — ordem: pontos, saldo, gols pró, id.

- [ ] **Step 1: Testes que falham**

```csharp
[Test] public void Gera8TimesCompletos() {
    var teams = LeagueGenerator.Generate(TestData.Load(), new XorShiftRandom(1));
    Assert.AreEqual(8, teams.Count);
    Assert.IsTrue(teams.All(t => t.Squad.Count == 18 && t.Squad.Count(p => p.Position == Position.GOL) == 2));
    Assert.AreEqual(1, teams.Count(t => t.IsUserControlled));
    Assert.AreEqual(3, teams[0].Squad.Count(p => p.IsYouth && p.Age == 17 && p.PotentialLevel == 12));
    Assert.AreEqual(teams.SelectMany(t => t.Squad).Count(), teams.SelectMany(t => t.Squad).Select(p => p.Id).Distinct().Count());
}
[Test] public void MesmaSemente_MesmaLiga() { /* duas gerações com semente 5 → mesmos nomes e atributos */ }
[Test] public void Calendario_14Rodadas_CadaParUmaVezEmCadaMando() {
    var ids = Enumerable.Range(0, 8).Select(i => "t" + i).ToList();
    var rounds = Schedule.DoubleRoundRobin(ids);
    Assert.AreEqual(14, rounds.Count);
    Assert.IsTrue(rounds.All(r => r.Count == 4 && r.SelectMany(f => new[]{f.HomeId, f.AwayId}).Distinct().Count() == 8));
    var pairs = rounds.SelectMany(r => r).Select(f => f.HomeId + ">" + f.AwayId).ToList();
    Assert.AreEqual(56, pairs.Distinct().Count());
}
[Test] public void Tabela_PontosEDesempate() {
    var t = new LeagueTable(new[]{"a","b","c"});
    t.Record("a","b",2,0); t.Record("c","b",1,0); t.Record("a","c",1,1);
    var s = t.Standings();
    Assert.AreEqual("a", s[0].TeamId); Assert.AreEqual(4, s[0].Points);
    Assert.AreEqual("c", s[1].TeamId); Assert.AreEqual(0, s[2].Points);
}
```

- [ ] **Step 2: Rodar e ver falhar** — `-Filter LeagueTests`
- [ ] **Step 3: Implementar os três arquivos**
- [ ] **Step 4: Rodar e ver passar** → `PASSED 4 / FAILED 0`
- [ ] **Step 5: Commit** — `"Geração da liga, calendário e tabela"`

---

### Task 4: Motor da partida, ordens e primeiro relatório visível

**Files:**
- Create: `Core/Match/{MatchTypes,MatchSimulation,LanceResolver,Controllers,MatchRunner}.cs`
- Create: `Assets/Game/Editor/Game.EditorTools.asmdef` (Editor, referencia `Game.Core`), `MatchReportCli.cs`
- Test: `MatchTests.cs`, `OrderTests.cs`

**Interfaces:**
- Consumes: `GameData`, `IRandom`, `Team`, `Coach`, `FormationDef`, `OrderDef`
- Produces (MatchTypes):
  - `class MatchSetup { Team Home; Team Away; Coach HomeCoach; Coach AwayCoach; }` (técnico pode ser `null` → 0 PA)
  - `enum DecisionKind { Inicio, AposSofrerGol, Intervalo, RetaFinal }`
  - `class DecisionPoint { DecisionKind Kind; int Minute; List<Side> Sides; }`
  - `enum OrderResult { Ok, NotEnoughPoints, NoDecisionOpen, SideNotDeciding, InvalidArgs }`
  - `class OrderArgs { string PlayerOutId; string PlayerInId; }`
  - `enum LogKind { Lance, Gol, Defesa, Cartao, Expulsao, Traco, Sinergia, Ordem, Substituicao, Intervalo, Fim }`
  - `class MatchLogEntry { int Minute; LogKind Kind; Side Side; string PlayerId; string TraitId; string SynergyId; string Text; }`
  - `class PlayerMatchStats { int Minutes; int Goals; int Tackles; int Saves; bool SentOff; float Rating; }`
  - `class MatchResult { string HomeId; string AwayId; int HomeGoals; int AwayGoals; Dictionary<string,PlayerMatchStats> Stats; List<MatchLogEntry> Log; }`
- Produces (simulação):
  - `class MatchSimulation { MatchSimulation(MatchSetup setup, GameData data, IRandom rng); bool IsFinished; DecisionPoint PendingDecision; int HomeGoals; int AwayGoals; IReadOnlyList<MatchLogEntry> Log; int ActionPoints(Side s); IReadOnlyList<string> OnField(Side s); void Advance(); OrderResult ApplyOrder(Side s, string orderId, OrderArgs args = null); void ContinueAfterDecision(); MatchResult ToResult(); }`
  - `Advance()` roda lances até o próximo momento de decisão ou até o fim. Enquanto `PendingDecision != null`, `Advance()` não faz nada.
  - `interface IMatchController { void Decide(MatchSimulation sim, Side side); }`; `class PassiveController` (não faz nada); `class SmartController(GameData data, IRandom rng)` (gasta PA conforme placar, fadiga e momento).
  - `static class MatchRunner { MatchResult RunToEnd(MatchSimulation sim, IMatchController home, IMatchController away); }`
  - `MatchSimulation` expõe ganchos internos usados pela Task 5: `internal LanceContext` com o atacante, o defensor e os modificadores, e `internal void LogTrait(Side, string playerId, string traitId, string text)`.

**Regras fixadas aqui:**
- Lances = `LancesPerMatch`, espalhados entre os minutos 1 e 90. Cada lance: escolher o lado atacante (meio-campo + mando + moral + ordens), confronto de construção (Passe/Drible vs Defesa), e se passar, finalização (Finalizacao vs Reflexo/Posicionamento do goleiro) com `BaseGoalChance`. A forma exata das fórmulas fica com o implementador, desde que cada número venha de `Tuning`.
- Momentos de decisão: `Inicio` (minuto 0, ambos), `Intervalo` (45, ambos), `RetaFinal` (75, ambos) e `AposSofrerGol` (primeira vez que cada lado sofre gol, só esse lado). No máximo 4 por lado.
- PA por partida = `BaseActionPoints + (Tatica + LeituraDeJogo - 20) / CoachAttrPerExtraPoint` (mínimo 1). Ajustado por habilidades na Task 8.
- Substituição: no máximo 5, só de jogador em campo por reserva que não entrou, nunca de expulso. `Discurso` aumenta a moral de quem está em campo. Ordens táticas duram até o próximo momento de decisão.
- Fadiga sobe `FatiguePerLance` por lance para quem está em campo e reduz o rendimento acima de `FatigueLateThreshold`.
- Cartão: chance `CardChancePerLance` por lance. Uma parte (`RedCardShareOfCards`) vira expulsão: o jogador sai de `OnField` e o time segue com menos.
- Texto do relato em português, ex.: `"23' ⚽ Gol! Rafael Monteiro finaliza no canto."`

- [ ] **Step 1: Testes que falham (MatchTests)**

```csharp
[Test] public void PartidaTermina_ComPlacarConsistente() {
    var (sim, _) = TestFactory.Match(seed: 11);
    var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
    Assert.IsTrue(sim.IsFinished);
    Assert.AreEqual(r.HomeGoals, r.Log.Count(l => l.Kind == LogKind.Gol && l.Side == Side.Home));
    Assert.AreEqual(LogKind.Fim, r.Log.Last().Kind);
}
[Test] public void MesmaSemente_MesmoJogo() { /* dois jogos semente 11 → mesmo placar e mesmo Log.Count */ }
[Test] public void PausaNosMomentosDeDecisao() {
    var (sim, _) = TestFactory.Match(seed: 3); var kinds = new List<DecisionKind>();
    while (!sim.IsFinished) { sim.Advance(); if (sim.PendingDecision != null) { kinds.Add(sim.PendingDecision.Kind); sim.ContinueAfterDecision(); } }
    CollectionAssert.IsSubsetOf(new[]{DecisionKind.Inicio, DecisionKind.Intervalo, DecisionKind.RetaFinal}, kinds);
    Assert.That(kinds.Count, Is.LessThanOrEqualTo(5)); // 3 fixos + no máximo 1 AposSofrerGol por lado em momentos distintos
}
[Test] public void TimeMuitoMaisForte_VenceMaisEm200Jogos() {
    // forte: atributos 16; fraco: atributos 6 → forte vence > 70% e perde < 15%
}
[Test] public void Expulsao_TimeSegueComDez() {
    var (sim, data) = TestFactory.Match(seed: 5, tuningOverride: t => { t.CardChancePerLance = 1f; t.RedCardShareOfCards = 1f; });
    var r = MatchRunner.RunToEnd(sim, new PassiveController(), new PassiveController());
    Assert.IsTrue(sim.IsFinished);
    Assert.IsTrue(r.Stats.Values.Any(s => s.SentOff));
    Assert.That(sim.OnField(Side.Home).Count, Is.LessThan(11));
}
```

- [ ] **Step 2: Testes que falham (OrderTests)**

```csharp
[Test] public void OrdemForaDeDecisao_Recusada_SemMudarPA() { /* Advance até não haver PendingDecision; ApplyOrder → NoDecisionOpen; PA igual */ }
[Test] public void SemPontosSuficientes_Recusada() { /* técnico com PA 1, "pressionar" (2) → NotEnoughPoints, PA continua 1 */ }
[Test] public void LadoQueNaoDecide_Recusado() { /* em AposSofrerGol do Home, ApplyOrder(Away, ...) → SideNotDeciding */ }
[Test] public void SubstituicaoInvalida_Recusada() {
    // reserva já usada, jogador fora de campo, expulso como PlayerOutId, ou 6ª substituição → InvalidArgs, OnField inalterado
}
[Test] public void Substituicao_Valida_TrocaEmCampo() { /* Ok; PlayerIn em OnField, PlayerOut fora; Log tem Substituicao */ }
```

- [ ] **Step 3: Rodar e ver falhar** — `-Filter "MatchTests|OrderTests"`
- [ ] **Step 4: Implementar os arquivos de `Core/Match/`** (`TestFactory.Match(seed, tuningOverride)` em `TestData.cs`: gera a liga com a semente e monta `MatchSimulation` entre os times 0 e 1, com técnicos padrão e escalação automática pela formação 4-4-2)
- [ ] **Step 5: Rodar e ver passar** → `PASSED 10 / FAILED 0`
- [ ] **Step 6: `MatchReportCli.Run()`** — método estático para `-executeMethod FutebolRPG.EditorTools.MatchReportCli.Run`. Lê `-seed N` dos argumentos (padrão 1), joga time 0 × time 1 com `SmartController` dos dois lados e escreve `Reports/partida.txt` (na raiz do repositório): escalações, relato completo e estatísticas. Run: `Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG -executeMethod FutebolRPG.EditorTools.MatchReportCli.Run -seed 1 -logFile -` → Expected: `Reports/partida.txt` existe, com a linha `Fim` e o placar.
- [ ] **Step 7: Commit** — `"Motor de partida com momentos de decisão, ordens e relatório"`

> **Marco para o usuário:** ler `Reports/partida.txt`, o primeiro jogo simulado.

---

### Task 5: Traços e sinergias em campo

**Files:**
- Create: `Core/Traits/{TraitRules,SynergyRules}.cs`
- Modify: `Core/Match/LanceResolver.cs`, `Core/Match/MatchSimulation.cs` (chamar os ganchos), `StreamingAssets/Data/traits.json`, `synergies.json`
- Test: `TraitTests.cs`

**Interfaces:**
- Consumes: ganchos `LanceContext` e `LogTrait` da Task 4
- Produces: `static class TraitRules { void Apply(LanceContext ctx, GameData data); }`. Cada `TraitEffectType` é implementado uma vez e é parametrizado por `TraitDef.Value`. Todo disparo chama `LogTrait`, gerando um `MatchLogEntry` com `Kind = Traco`, `TraitId` e texto com o nome do traço (ex.: `"⚡ Lucas (Frio nos pênaltis) bate no canto, sem chance."`).
- Produces: `static class SynergyRules { List<SynergyDef> Active(Team team, IReadOnlyList<string> onField, GameData data); }`. Sinergias ativas são aplicadas no lance e registradas uma vez por partida com `Kind = Sinergia`. `Partnership` exige `PartnershipGames >= MinGamesTogether` entre dois jogadores do mesmo `PositionGroup` em campo.
- Produces: `MatchResult` agora inclui, ao fim, o incremento de `PartnershipGames` para cada par que jogou junto (aplicado pela Task 9, não aqui; esta task só expõe `List<(string,string)> PartnershipsPlayed` em `MatchResult`).

**Regra (do anti-objetivo do spec):** nenhum traço é apenas "+N em atributo". Cada efeito muda *quando* ou *como* algo acontece: só em pênalti, só depois do minuto 70, só perdendo, só em bola aérea, etc.

**Conteúdo:** `traits.json` com **15 traços**, pelo menos 2 por posição (GOL incluso) e cobrindo os 12 `TraitEffectType`. Inclui obrigatoriamente: `frio-nos-penaltis` (PenaltyAccuracy), `pavio-curto` (AggressionWithCardRisk), `lider` (TeamMoraleShield), `folego-de-gato` (NoLateFatigue), com os nomes "Frio nos pênaltis", "Pavio curto", "Líder" e "Fôlego de gato". `synergies.json` com pelo menos 3: `entrosamento` (Partnership, ZAG, 5 jogos), mais uma Partnership de outra linha e uma TraitPair.

Pênaltis: o motor da Task 4 passa a gerar pênalti em uma pequena fração das finalizações (`PenaltyShareOfShots` em `tuning.json`, inicial `0.06`), para o traço ter onde agir.

- [ ] **Step 1: Testes que falham**

```csharp
[Test] public void TodoTraco_DisparaELogaEmAlgumaPartida() {
    // para cada traço: dar o traço a um titular compatível, rodar até 200 partidas com sementes diferentes
    // → existe ao menos um MatchLogEntry Kind=Traco com aquele TraitId
}
[Test] public void FrioNosPenaltis_ConverteMaisPenaltis() { /* mesmo cobrador com e sem o traço, 2000 pênaltis forçados → taxa com traço maior em ≥ 10 p.p. */ }
[Test] public void FolegoDeGato_SoAgeDepoisDoLimiteDeFadiga() { /* nenhum log do traço antes de Fatigue >= FatigueLateThreshold */ }
[Test] public void Entrosamento_SoComJogosSuficientes() {
    // dois ZAG titulares com PartnershipGames 4 → sinergia não aparece; com 5 → aparece uma vez no log
}
[Test] public void DadosDeTraco_Validos() {
    var d = TestData.Load();
    Assert.AreEqual(15, d.Traits.Count);
    Assert.IsTrue(Enum.GetValues(typeof(TraitEffectType)).Cast<TraitEffectType>().All(e => d.Traits.Values.Any(t => t.Effect == e)));
    Assert.IsTrue(Enum.GetValues(typeof(Position)).Cast<Position>().All(p => d.Traits.Values.Count(t => t.Positions.Contains(p)) >= 2));
}
```

- [ ] **Step 2: Rodar e ver falhar** — `-Filter TraitTests`
- [ ] **Step 3: Implementar regras e escrever os JSON**
- [ ] **Step 4: Rodar e ver passar** → `PASSED 5 / FAILED 0`, e `MatchTests` continua passando.
- [ ] **Step 5: Commit** — `"Traços e sinergias com efeito visível no relato"`

---

### Task 6: Progressão — experiência, níveis, ofertas de traço e treino

**Files:**
- Create: `Core/Progression/{ProgressionService,TraitOffers,Training}.cs`
- Test: `ProgressionTests.cs`, `TrainingTests.cs`

**Interfaces:**
- Consumes: `Player`, `Team`, `PlayerMatchStats`, `GameData`, `IRandom`
- Produces:
  - `class LevelUp { string PlayerId; int NewLevel; Attr AttributeRaised; int PointsGained; List<string> TraitOffer; }`
  - `class ProgressionService { ProgressionService(GameData data); int XpForLevel(int level); int MatchXp(PlayerMatchStats s, bool isYouth); List<LevelUp> AwardXp(Player p, int xp, IRandom rng); }`
    - `XpForLevel(n)` = XP acumulado para chegar ao nível `n` = `round(XpBase * (n-1)^XpExponent)`.
    - Ao subir de nível: `AttributePointsPerLevel` pontos em `TrainingFocus` (ou no atributo principal da posição, se não houver foco), e uma oferta de traço (via `TraitOffers`) adicionada a `Player.PendingTraitOffers`.
    - No `PotentialLevel`, o XP continua acumulando, mas o nível não sobe.
  - `static class TraitOffers { List<string> Create(Player p, GameData data, IRandom rng, int count = 3); void Choose(Player p, int offerIndex, string traitId); }` — elegível = posição compatível, não possui, não está em `ExcludesTraitIds` de um traço que possui. `Choose` lança `ArgumentException` se o traço não estiver na oferta.
  - `class TrainingPlan { Dictionary<string, Attr> Assignments; }`
  - `static class Training { List<LevelUp> Apply(Team team, TrainingPlan plan, int slots, GameData data, ProgressionService prog, IRandom rng); }` — lança `ArgumentException` se `Assignments.Count > slots` ou se algum id não é do elenco. Treinados: `TrainingFocus` = atributo escolhido, ganham `XpTrainingSession` (× `YouthXpMultiplier` se jovem) e recuperam `FatigueRecoveryTrained`. Não treinados recuperam `FatigueRecoveryRest`.

- [ ] **Step 1: Testes que falham**

```csharp
[Test] public void CurvaDeXp() { var p = Prog(); Assert.AreEqual(0, p.XpForLevel(1)); Assert.AreEqual(100, p.XpForLevel(2)); Assert.AreEqual(283, p.XpForLevel(3)); }
[Test] public void SubirNivel_DaPontosNoFoco_EOfereceTraco() {
    var pl = TestFactory.Player(); pl.TrainingFocus = Attr.Drible; pl.PotentialLevel = 10;
    var ups = Prog().AwardXp(pl, 100, new XorShiftRandom(1));
    Assert.AreEqual(1, ups.Count); Assert.AreEqual(2, pl.Level); Assert.AreEqual(12, pl.GetAttr(Attr.Drible));
    Assert.AreEqual(1, pl.PendingTraitOffers.Count); Assert.AreEqual(3, pl.PendingTraitOffers[0].Count);
}
[Test] public void VariosNiveisDeUmaVez() { /* 300 XP no nível 1 → 2 LevelUps, 2 ofertas */ }
[Test] public void NoPotencial_NaoSobe() { /* PotentialLevel 2, Level 2, +1000 XP → 0 LevelUps, Xp acumulado */ }
[Test] public void Atributo20_NaoPassaDe20() { /* foco já em 20 → continua 20 */ }
[Test] public void PoucosTracosElegiveis_OfertaMenor_SemRepetir() {
    // jogador que já tem todos os traços da posição menos 2 → oferta com 2 distintos; menos 0 → nenhuma oferta, nível sobe
}
[Test] public void Choose_TracoForaDaOferta_Lanca() { }
[Test] public void Choose_AdicionaTraco_ERemoveOferta() { }
// TrainingTests
[Test] public void MaisJogadoresQueVagas_Lanca() { }
[Test] public void Treino_DaXpEFoco_DescansoRecuperaMais() {
    // 1 treinado + 1 não, ambos com Fatigue 50 → treinado: Xp 35, Fatigue 35; descansado: Xp 0, Fatigue 15
}
[Test] public void JovemGanhaMaisXpNoTreino() { /* 35 * 1.6 = 56 */ }
```

- [ ] **Step 2: Rodar e ver falhar** — `-Filter "ProgressionTests|TrainingTests"`
- [ ] **Step 3: Implementar**
- [ ] **Step 4: Rodar e ver passar** → `PASSED 11 / FAILED 0`
- [ ] **Step 5: Commit** — `"Experiência, níveis, ofertas de traço e treino"`

---

### Task 7: Eventos da semana

**Files:**
- Create: `Core/Events/{EventDeck,EventResolver}.cs`
- Modify: `StreamingAssets/Data/events.json`
- Test: `EventTests.cs`

**Interfaces:**
- Consumes: `SeasonState` (definido na Task 9; esta task cria a classe com os campos que usa, e a Task 9 completa: `List<Team> Teams`, `string UserTeamId`, `Coach Coach`, `int CurrentRound`, `int LosingStreak`, `int WinningStreak`, `Dictionary<string,int> MinutesThisSeason`, `Dictionary<string,int> EventLastRound`), `GameData`, `IRandom`, `ProgressionService`
- Produces: `class ActiveEvent { string EventId; string SubjectPlayerId; }`
- Produces: `static class EventDeck { List<ActiveEvent> Draw(SeasonState s, GameData data, IRandom rng); }` — sorteia entre `EventsPerWeekMin` e `EventsPerWeekMax` eventos distintos cuja condição vale e que não saíram nas últimas `EventCooldownRounds` rodadas. Escolhe o jogador-alvo quando a condição tem um (jovem sem minutos, jogador com moral baixa). Se nenhum for elegível, devolve lista vazia.
- Produces: `static class EventResolver { void Apply(SeasonState s, ActiveEvent e, int choiceIndex, GameData data, ProgressionService prog, IRandom rng); }` — aplica os efeitos limitados às faixas. Efeito de `Xp` passa por `prog.AwardXp`. Lança `ArgumentOutOfRangeException` se a escolha não existir.

**Conteúdo:** `events.json` com **12 eventos**, cada um com 2 ou 3 escolhas, cobrindo todos os `ConditionType`. Inclui obrigatoriamente: proposta de outro clube ao técnico, crise com a torcida (`LosingStreakAtLeast 3`) e jovem da base pedindo chance (`YouthWithoutMinutes 2`).

- [ ] **Step 1: Testes que falham**

```csharp
[Test] public void SoSorteiaEventosComCondicaoValida() { /* LosingStreak 0 → nenhum evento LosingStreakAtLeast nas 500 sorteadas */ }
[Test] public void Sorteia1ou2_Distintos() { }
[Test] public void RespeitaCooldown() { /* evento sorteado na rodada 3 não volta nas rodadas 4–6 */ }
[Test] public void JovemSemMinutos_TemJovemComoAlvo() { }
[Test] public void Efeito_LimitadoAFaixa() { /* jogador com Moral 98, escolha +10 → 100; atributo 20, +3 → 20 */ }
[Test] public void EscolhaInexistente_Lanca() { }
[Test] public void Dados_12EventosCobrindoCondicoes() { }
```

- [ ] **Step 2: Rodar e ver falhar** — `-Filter EventTests`
- [ ] **Step 3: Implementar e escrever `events.json`**
- [ ] **Step 4: Rodar e ver passar** → `PASSED 7 / FAILED 0`
- [ ] **Step 5: Commit** — `"Eventos da semana com escolhas e consequências"`

---

### Task 8: Técnico — árvore de habilidades e pontos de ação

**Files:**
- Create: `Core/Coaching/CoachService.cs`
- Modify: `StreamingAssets/Data/skills.json`, `Core/Match/MatchSimulation.cs` (PA e efeitos de habilidade)
- Test: `CoachTests.cs`

**Interfaces:**
- Consumes: `Coach`, `SkillDef`, `GameData`
- Produces: `enum UnlockResult { Ok, AlreadyUnlocked, MissingRequirement, NotEnoughPoints, UnknownSkill }`
- Produces: `static class CoachService { UnlockResult Unlock(Coach c, string skillId, GameData data); int ActionPointsFor(Coach c, GameData data); int TrainingSlotsFor(Coach c, GameData data); float OrderEffectMultiplier(Coach c, GameData data); int SpeechMoraleBonus(Coach c, GameData data); }`
- `MatchSimulation` passa a usar `CoachService.ActionPointsFor`, `OrderEffectMultiplier` e `SpeechMoraleBonus`. `HalftimeFatigueRecovery` age no `Intervalo`. `RevealOpponentLineup` não tem efeito no Core (é exibido pela interface no Plano 2), mas `CoachService` expõe `bool CanSeeOpponentLineup(Coach c, GameData data)`.

**Conteúdo:** `skills.json` com **6 habilidades por ramo** (Motivador e Estrategista), em cadeia ou árvore com `RequiresId`, custos 1 a 3.

- [ ] **Step 1: Testes que falham**

```csharp
[Test] public void Desbloqueia_GastaPontos() { /* 2 pontos, custo 1 → Ok, SkillPoints 1 */ }
[Test] public void SemRequisito_Recusa_SemGastar() { }
[Test] public void SemPontos_Recusa() { }
[Test] public void JaDesbloqueada_Recusa() { }
[Test] public void ExtraActionPoints_AumentaPA() { /* PA base 3 → com habilidade +1 → 4 */ }
[Test] public void TrainingSlotBonus_AumentaVagas() { }
[Test] public void Dados_6PorRamo_RequisitosExistem() { }
```

- [ ] **Step 2: Rodar e ver falhar** — `-Filter CoachTests`
- [ ] **Step 3: Implementar, ligar ao motor e escrever `skills.json`**
- [ ] **Step 4: Rodar e ver passar** → `PASSED 7 / FAILED 0`, e `MatchTests|OrderTests` continuam passando.
- [ ] **Step 5: Commit** — `"Árvore de habilidades do técnico e pontos de ação"`

---

### Task 9: Temporada — sessão de jogo, times do computador e save

**Files:**
- Create: `Core/Season/{GameSession,AiManager,SeasonSerializer}.cs`
- Modify: `Core/Season/SeasonState.cs` (completar)
- Create: `Assets/Game/Editor/SeasonReportCli.cs`
- Test: `SeasonTests.cs`, `SaveTests.cs`, `AiTests.cs`

**Interfaces:**
- Consumes: tudo das Tasks 1 a 8
- Produces: `enum WeekPhase { Semana, Partida, FimDeTemporada }`
- Produces: `class SeasonState` completo: `ulong Seed; RandomState Rng; List<Team> Teams; string UserTeamId; Coach Coach; List<List<Fixture>> Schedule; int CurrentRound; LeagueTable Table; List<ActiveEvent> PendingEvents; int ObjectiveTopN; WeekPhase Phase; Dictionary<string,int> MinutesThisSeason; Dictionary<string,int> EventLastRound; int LosingStreak; int WinningStreak; TrainingPlan PendingTraining;` (`LeagueTable` precisa ser serializável: expor `List<TableRow> Rows`).
- Produces: `class PostMatchReport { MatchResult UserMatch; List<MatchResult> OtherResults; List<LevelUp> LevelUps; }`
- Produces: `class SeasonSummary { List<TableRow> FinalTable; bool ObjectiveMet; string ChampionId; List<(string playerId, int levelsGained, List<string> traitsGained)> UserPlayers; }`
- Produces: `class GameSession {`
  - `static GameSession NewSeason(GameData data, ulong seed);` — gera a liga, o calendário, `ObjectiveTopN = 4`, sorteia os eventos da semana 1.
  - `static GameSession Load(GameData data, string json); string Save();`
  - `SeasonState State; bool IsSeasonOver; Team UserTeam;`
  - `void ResolveEvent(int pendingIndex, int choiceIndex);`
  - `void SetTraining(TrainingPlan plan);` (valida vagas via `CoachService.TrainingSlotsFor`)
  - `void SetLineup(string formationId, List<string> playerIds);` — lança `ArgumentException` se não tiver 11 ids distintos do elenco com exatamente 1 GOL.
  - `MatchSimulation StartUserMatch();` — lança `InvalidOperationException` se houver eventos pendentes ou se a fase não for `Semana`. Aplica o treino e põe a fase em `Partida`.
  - `PostMatchReport FinishRound(MatchSimulation userMatch);` — exige `userMatch.IsFinished`. Simula os outros 3 jogos com `SmartController` e técnicos do computador. Registra a tabela, distribui XP de partida, atualiza moral, sequências, `MinutesThisSeason` e `PartnershipGames`. Dá `SkillPointsPerWin` ao técnico se venceu. Roda o `AiManager` nos outros times, avança a rodada, sorteia os eventos da próxima semana ou vai para `FimDeTemporada` (com `SkillPointsPerObjective` se cumpriu o objetivo).
  - `void ChooseTrait(string playerId, int offerIndex, string traitId);`
  - `UnlockResult UnlockSkill(string skillId);`
  - `SeasonSummary Summary(); }`
- Produces: `static class AiManager { void PrepareWeek(Team t, GameData data, ProgressionService prog, IRandom rng); }` — escalação automática (melhores 11 para a formação, evitando fadiga > 80), treino automático (vagas para os de menor nível com maior potencial) e escolha de traço automática: o traço com melhor encaixe na posição, com ruído `AutoPickNoise`.
- Produces: `static class SeasonSerializer { string ToJson(SeasonState s); SeasonState FromJson(string json); }` (Newtonsoft, enums como texto, inclui `RandomState`).
- `GameSession` guarda um único `XorShiftRandom` e grava o estado dele em `State.Rng` antes de cada `Save()`.

- [ ] **Step 1: Testes que falham (SeasonTests)**

```csharp
[Test] public void TemporadaCompleta_14Rodadas_TabelaFecha() {
    var g = GameSession.NewSeason(TestData.Load(), 9);
    while (!g.IsSeasonOver) TestFactory.PlayWeekAuto(g); // resolve eventos (escolha 0), treino automático, escalação automática, partida com SmartController, traços: primeira opção
    Assert.AreEqual(WeekPhase.FimDeTemporada, g.State.Phase);
    Assert.IsTrue(g.State.Table.Standings().All(r => r.Played == 14));
    Assert.AreEqual(8 * 14 / 2 * 3 - g.State.Table.Standings().Sum(r => r.Drawn) / 2 * 1, g.State.Table.Standings().Sum(r => r.Points)); // 3 por vitória, 2 no total por empate
    Assert.IsNotNull(g.Summary().ChampionId);
}
[Test] public void NaoComecaPartidaComEventoPendente() { }
[Test] public void EscalacaoInvalida_Lanca() { /* 10 ids; 2 GOL; id repetido; id de outro time */ }
[Test] public void FinishRound_ExigePartidaTerminada() { }
[Test] public void JovensDoUsuarioSobemDeNivel() { /* temporada auto: soma de níveis ganhos pelos 3 jovens > 0 */ }
```

- [ ] **Step 2: Testes que falham (SaveTests)**

```csharp
[Test] public void SalvarNoMeioDaSemana_RestauraTudo() {
    var g = GameSession.NewSeason(TestData.Load(), 21);
    for (int i = 0; i < 3; i++) TestFactory.PlayWeekAuto(g, keepTraitOffersPending: true);
    // agora: eventos pendentes da semana 4 e ofertas de traço não escolhidas
    var json = g.Save(); var h = GameSession.Load(TestData.Load(), json);
    Assert.AreEqual(json, h.Save());
    Assert.AreEqual(g.State.PendingEvents.Count, h.State.PendingEvents.Count);
    Assert.AreEqual(g.UserTeam.Squad.Sum(p => p.PendingTraitOffers.Count), h.UserTeam.Squad.Sum(p => p.PendingTraitOffers.Count));
}
[Test] public void AposCarregar_RestoDaTemporadaIdentico() {
    // g e h (carregado de g.Save() na rodada 5) jogam até o fim do mesmo jeito → tabelas finais idênticas
}
```

- [ ] **Step 3: Testes que falham (AiTests)**

```csharp
[Test] public void Escalacao_11Valida_ComUmGoleiro() { }
[Test] public void TimesDoComputadorEvoluem() { /* temporada auto: algum jogador de time não-usuário ganhou nível e traço */ }
[Test] public void TimeDoComputador_NaoRecebeEventos() { /* PendingEvents sempre se refere ao elenco do usuário */ }
```

- [ ] **Step 4: Rodar e ver falhar** — `-Filter "SeasonTests|SaveTests|AiTests"`
- [ ] **Step 5: Implementar** (`TestFactory.PlayWeekAuto` em `TestData.cs`)
- [ ] **Step 6: Rodar e ver passar** → `PASSED 10 / FAILED 0`, e a suíte inteira (`run-tests.ps1` sem filtro) passa.
- [ ] **Step 7: `SeasonReportCli.Run()`** — `-executeMethod FutebolRPG.EditorTools.SeasonReportCli.Run -seed N`. Joga uma temporada inteira no automático e escreve `Reports/temporada.txt`: tabela final, campeão, objetivo cumprido ou não, artilheiros, a trajetória de cada jovem da base (nível por rodada e traços escolhidos), habilidades do técnico e o relato completo da última partida do usuário. Run com `-seed 1` → Expected: o arquivo existe e contém "Tabela final".
- [ ] **Step 8: Commit** — `"Temporada completa, times do computador e save"`

> **Marco para o usuário:** ler `Reports/temporada.txt`, a história de uma temporada inteira.

---

### Task 10: Balanceamento automático contra as metas

**Files:**
- Create: `Core/Balance/{BalanceSimulator,TraitImpactEstimator}.cs`, `Assets/Game/Editor/BalanceReportCli.cs`
- Modify: `StreamingAssets/Data/tuning.json` e, se preciso, `traits.json` (somente valores)
- Test: `BalanceTests.cs`

**Interfaces:**
- Consumes: `GameSession`, `MatchSimulation`, `SmartController`, `PassiveController`, `BalanceTargets`
- Produces: `class BalanceReport { float YouthLevelUps; float VeteranLevelUps; float GoalsPerMatch; float PaWinRateGainPoints; float StrongestTeamTitleRate; Dictionary<string,float> TraitPickRateWhenOffered; List<string> Failures(BalanceTargets t); }` — `Failures` devolve uma linha legível por meta fora da faixa (ex.: `"GoalsPerMatch 3.41 fora de [2.3, 3.0]"`).
- Produces: `class BalanceSimulator { BalanceSimulator(GameData data); BalanceReport Run(int seasons, ulong seed); }`
  - **Jovem/veterano:** média de níveis ganhos por temporada pelos jovens da base do usuário / pelos jogadores com 24 anos ou mais que jogaram ≥ 7 partidas.
  - **Gols:** média de todas as partidas.
  - **PA:** em `seasons × 20` partidas entre dois times espelhados (mesmo elenco gerado), lado A com `SmartController` e lado B com `PassiveController`, alternando o mando. Ganho = (vitórias de A − vitórias de B) / partidas × 100 / 2, em pontos percentuais.
  - **Mais forte:** fração das temporadas em que o time com maior média de atributos no início foi campeão.
  - **Escolha de traço:** em todas as ofertas (de todos os times), as escolhas são feitas por `ImpactChooser`, que escolhe o traço de maior impacto estimado. Taxa = vezes escolhido / vezes oferecido.
- Produces: `static class TraitImpactEstimator { Dictionary<string,float> Estimate(GameData data, int matchesPerTrait, ulong seed); }` — ganho de taxa de vitória quando um titular de nível médio recebe o traço, em times espelhados.

- [ ] **Step 1: Teste que falha**

```csharp
[Test, Timeout(600000)] public void MetasDeBalanceamento() {
    var data = TestData.Load();
    var report = new BalanceSimulator(data).Run(seasons: 40, seed: 2026);
    var falhas = report.Failures(data.Targets);
    Assert.IsEmpty(falhas, string.Join("\n", falhas));
}
[Test] public void Failures_UsaAsMetasDoArquivo() {
    // metas alteradas em memória (GoalsPerMatch {0,0.1}) → Failures contém "GoalsPerMatch"
}
```

- [ ] **Step 2: Rodar** — `-Filter BalanceTests`. Expected: `Failures_UsaAsMetasDoArquivo` passa depois de implementado. `MetasDeBalanceamento` provavelmente falha no início, listando as metas fora da faixa.
- [ ] **Step 3: Implementar `BalanceSimulator`, `TraitImpactEstimator` e `BalanceReportCli`** (`-executeMethod FutebolRPG.EditorTools.BalanceReportCli.Run -seasons 40 -seed 2026` → `Reports/balanceamento.txt` com cada métrica, a faixa-alvo, OK/FORA e a taxa de cada traço)
- [ ] **Step 4: Ajustar só arquivos de dados até `MetasDeBalanceamento` passar.** Ciclo: rodar `BalanceReportCli`, mudar valores em `tuning.json` ou `traits.json`, repetir. É proibido mudar código para "fazer passar" (exceto bugs reais, que precisam de teste próprio). Se uma meta não fechar depois de ajustes razoáveis, parar e relatar ao usuário quais metas conflitam, com os números, em vez de forçar.
- [ ] **Step 5: Rodar a suíte inteira** → tudo passa, `FAILED 0`.
- [ ] **Step 6: Commit** — `"Simulação de balanceamento e ajuste dos dados às metas"`, com a mensagem listando os valores de `tuning.json` que mudaram.

> **Marco para o usuário:** ler `Reports/balanceamento.txt`. Para mudar uma meta, basta editar `balance-targets.json` e rodar os testes de novo.
