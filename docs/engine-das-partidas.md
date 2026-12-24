# Engine das partidas

Como o Futebol RPG simula um jogo, do apito inicial ao pós-jogo. Este documento descreve o código de dezembro de 2026. Os números citados são os valores atuais dos arquivos de dados e podem ser ajustados sem mexer no código.

## Em resumo

- Uma partida é uma sequência de **24 lances**, em minutos sorteados entre 1 e 90.
- Em cada lance, a engine responde a três perguntas: **quem tem a bola, a jogada passa pela defesa, e o chute entra?**
- Cada resposta é um sorteio. A chance parte de uma base e muda com atributos, fadiga, posição, moral, ordens e traços.
- O jogo **pausa em momentos de decisão**, quando o técnico gasta pontos de ação (PA) em ordens e substituições.
- Os dois times seguem as mesmas regras. O computador não recebe bônus escondido.
- Em 200 temporadas simuladas (11.200 partidas), a média foi de **2,72 gols por jogo**.

## A partida, passo a passo

```mermaid
flowchart TD
    A[Início: os dois técnicos decidem] --> B[Próximo lance]
    B --> C{Quem fica com a bola?}
    C --> D{A jogada passa pela defesa?}
    D -- não --> E[Desarme]
    D -- sim --> F{O chute entra?}
    F -- sim --> G[Gol]
    F -- não --> H[Defesa do goleiro]
    E --> I[Possível cartão e mais fadiga]
    G --> I
    H --> I
    I --> J{Hora de uma pausa?}
    J -- sim --> K[Decisão do técnico]
    K --> B
    J -- não --> B
    B -- acabaram os lances --> L[Fim de jogo]
```

### 1. Posse

Os dois times disputam a bola. Contam:

- a vantagem do mandante (+5 pontos percentuais);
- a média de Passe e Mentalidade dos meio-campistas (VOL e MEI);
- a moral média de quem está em campo;
- as ordens Pressionar e Recuar;
- jogadores a menos, por expulsão (−3 pontos por jogador).

### 2. Construção

Um jogador conduz a jogada (MEI, VOL, LAT ou ATA) e outro marca (ZAG, LAT ou VOL). Os dois são sorteados, e os melhores aparecem mais.

A chance base é de 34%. Conta a média de **Passe e Drible** de quem conduz contra a **Defesa** de quem marca. Se a jogada não passa, o marcador ganha um desarme e o lance termina.

### 3. Finalização

O chute é de um ATA ou MEI, e quem tem mais Finalização aparece mais. A chance base é de 31%. Conta a **Finalização** contra a média de **Reflexo e Posicionamento** do goleiro.

- 6% das finalizações são **pênaltis**, com +35 pontos de chance de gol.
- Das outras, 25% são **bolas aéreas**, que só fazem diferença para alguns traços.

Todo chute vira gol ou defesa: não existe chute para fora.

### 4. Depois do lance

- **Cartão:** o marcador tem 2% de chance de levar um. Desses, 12% são vermelhos diretos, e o segundo amarelo também expulsa. Um time com 7 jogadores não recebe mais cartões.
- **Fadiga:** todos em campo cansam 3 pontos, ou 4 se o time está pressionando.

## O que muda as chances

As chances são somadas em pontos percentuais e ficam sempre entre **3% e 97%**. Nenhum lance é garantido nem impossível.

| Fator | Peso |
|---|---|
| Diferença de atributo | 1,8 ponto para cada ponto de atributo |
| Diferença de moral | 0,4 ponto para cada ponto de moral |
| Ordem tática | 6 pontos, mais o bônus das habilidades do técnico |
| Traços e entrosamento | De 1,3 a 15 pontos, conforme o traço ou a dupla |

### Atributos

Vão de 1 a 20.

| Atributo | Onde pesa na partida |
|---|---|
| Passe | Posse e construção |
| Mentalidade | Posse e alguns traços |
| Drible | Construção |
| Defesa | Marcação |
| Finalização | Chute |
| Reflexo, Posicionamento | Goleiro |
| Físico | **Nenhum efeito na partida hoje** |

### Fadiga

Vai de 0 a 100. Até 60, não muda nada. Acima disso, cada ponto tira 0,6% dos atributos, até 24% com 100 de fadiga. Um jogo inteiro soma 72 pontos: quem começa descansado passa do limite só no fim, e quem começa cansado passa cedo.

### Posição

Vale a vaga em que o jogador está na formação. Quem entra herda a vaga de quem saiu.

| Situação | Perda nos atributos |
|---|---|
| Na própria posição | 0% |
| Posição parecida (ZAG–LAT, ZAG–VOL, VOL–MEI, MEI–ATA) | 5% |
| Posição distante | 20% |
| Goleiro na linha ou jogador de linha no gol | 50% |

A formação não tem bônus próprio. Ela decide quantos jogadores há em cada posição e, com isso, quem participa dos lances.

### Moral

Vai de 0 a 100. Um gol dá +3 a quem marcou e tira 3 de quem sofreu, em todos os jogadores em campo. Um time que toma gols em sequência rende menos, e o Discurso serve para reagir.

## Decisões do técnico

O jogo pausa em quatro momentos:

| Momento | Quem decide |
|---|---|
| Início | Os dois |
| Primeiro gol sofrido | Só quem sofreu, uma vez por jogo |
| Intervalo (45') | Os dois |
| Reta final (75') | Os dois |

Cada técnico tem **3 PA por partida**, que não se renovam nas pausas. Tática e Leitura de Jogo do técnico, e algumas habilidades, aumentam esse total. Carisma ainda não tem efeito.

| Ordem | PA | Efeito |
|---|---|---|
| Pressionar | 2 | Mais posse, mais fadiga |
| Recuar | 1 | Defesa mais difícil de passar, menos posse |
| Atacar pelos lados | 2 | Mais chance de a jogada passar |
| Discurso | 1 | +5 de moral para quem está em campo |
| Substituição | 1 | Até 5 por jogo; quem saiu não volta |

As três primeiras são táticas: só uma vale por vez, e ela dura até a próxima pausa em que aquele time decide.

As habilidades do técnico podem reforçar as ordens e o discurso, dar mais PA e recuperar fadiga no intervalo.

### O técnico do computador

Usa as mesmas ordens e os mesmos PA básicos, sem habilidades:

- no início, discursa se a moral média está abaixo de 75;
- depois do primeiro gol sofrido, discursa;
- perdendo no intervalo ou na reta final, pressiona ou ataca pelos lados;
- ganhando na reta final, recua;
- no intervalo e na reta final, usa os PA que sobram para trocar quem tem 55 ou mais de fadiga, menos o goleiro.

## Traços e entrosamento

Os traços não aumentam atributos. Cada um age **em uma situação específica**, quando o jogador participa do lance, e aparece no relato. A exceção é o Líder, que só precisa estar em campo.

| Quando age | Traços |
|---|---|
| Na marcação | Pavio curto (com mais risco de cartão), Leitor de jogo, Xerife |
| Criando, sem estar na frente | Maestro, Garçom |
| Criando, com o time na frente | Contra-ataque letal |
| Finalizando | Frio nos pênaltis, Garra na virada (perdendo), Canhão de longe, Dono do ar (também na defesa) |
| No gol | Reflexo felino, Muralha (cansado) |
| Com fadiga de 60 ou mais | Fôlego de gato |
| Ao sofrer gol | Líder (o time perde menos moral) |
| Fora da partida | Aprendiz rápido (mais XP) |

Leitor de jogo e Xerife só agem se a Mentalidade do marcador for maior que o Passe de quem conduz.

O **entrosamento** dá um bônus a duplas em campo. Três vêm de jogos juntos: zagueiros (5 jogos, na defesa), meio-campistas (5, na construção) e atacantes (6, na finalização). A quarta, Cruzamento e cabeça, junta um Garçom e um Dono do ar. Um jogo conta para a dupla quando os dois dividem o campo por pelo menos 45 minutos.

## Depois do apito

1. **Nota:** começa em 6. Soma 1 por gol, 0,3 por defesa e 0,2 por desarme, e perde 2 por expulsão. Fica entre 1 e 10.
2. **XP:** vem dos minutos, gols, desarmes e defesas. Jovens ganham 35% a mais.
3. **Moral:** volta até 8 pontos em direção a 70. Depois, vitória dá +3, derrota tira 3, e quem não jogou perde mais 2.
4. **Descanso:** quem ficou fora da lista zera a fadiga. Quem estava no banco recupera 70% da fadiga que trazia.
5. **Outros jogos da rodada:** usam a mesma engine, com o computador nos dois lados.

## Exemplo de um lance

Um meia com Passe 14 e Drible 12 encara um zagueiro com Defesa 11. Os dois estão descansados, na posição certa e com a mesma moral.

1. **Construção:** a média do meia é 13, dois pontos acima do zagueiro. São 34% + 2 × 1,8 = **37,6%** de chance de passar.
2. **Finalização:** a jogada passa e sobra para um atacante com Finalização 15, contra um goleiro de média 12. São 31% + 3 × 1,8 = **36,4%** de chance de gol.

Se o time estivesse atacando pelos lados, a construção subiria para 43,6%.

## Características da simulação

- **Repetível:** com a mesma semente, os mesmos times e as mesmas decisões, o jogo termina igual.
- **Independente da tela:** a engine não usa a Unity. O campo 2D só mostra o que o relato registrou.
- **Sem jogador em movimento:** a bola tem só cinco zonas, que ilustram o lance e não mudam o resultado.

## Limites atuais

- Físico e Carisma não influenciam a partida.
- Não há lesões, faltas, escanteios, impedimentos nem acréscimos.
- A partida não pode ser salva no meio.
- Entrosamento e o traço Reflexo felino olham a posição de origem do jogador, não a vaga em que ele está.

## Onde fica no projeto

Código em `FutebolRPG/Assets/Game/Core`:

| Assunto | Arquivo |
|---|---|
| Andamento, pausas e ordens | `Match/MatchSimulation.cs` |
| Cálculo de cada lance | `Match/LanceResolver.cs` |
| Técnico do computador | `Match/Controllers.cs` |
| Perda fora de posição | `Match/PositionRules.cs` |
| Traços e entrosamento | `Traits/TraitRules.cs`, `Traits/SynergyRules.cs` |
| PA e habilidades | `Coaching/CoachService.cs` |
| Pós-jogo | `Season/GameSession.cs` |

Números em `FutebolRPG/Assets/StreamingAssets/Data`: `tuning.json` (chances, pesos e fadiga), `orders.json`, `traits.json`, `synergies.json`, `formations.json` e `skills.json`.

Depois de mudar um número, confira se o equilíbrio continua dentro das metas:

```powershell
powershell -ExecutionPolicy Bypass -File tools/engine.ps1 temporadas 200
```
