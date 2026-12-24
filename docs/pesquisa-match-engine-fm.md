# Pesquisa: a match engine do Football Manager

Como o Football Manager (FM) simula uma partida, o que falta descobrir e o que estudar para construir um protótipo parecido. Pesquisa feita em 24/12/2026, partindo do vídeo [How Football Manager's Match Engine Works](https://www.youtube.com/watch?v=KJ_69__2UGQ), do canal FMProjects.

## Em resumo

- A engine do FM **simula a partida passo a passo**. A cada 0,25 segundo, os jogadores se movem, avaliam a situação e decidem. O placar é consequência disso.
- O jogo roda a partida inteira antes de mostrá-la, para saber quais lances são melhores momentos. Depois, repete a simulação **com a mesma semente**.
- **O vídeo erra em dois pontos importantes:** a partida não é uma lista de números sorteada antes, e há boa evidência de um segundo motor, simplificado, para ligas em segundo plano.
- O coração da simulação é a pergunta **"quem chega primeiro na bola?"**. Por isso velocidade e aceleração pesam tanto.
- A nossa engine já tem semente, separação da tela e simulação em massa. Falta o principal: **espaço, tempo contínuo e jogadores que decidem**.
- Recomendação: um protótipo espacial em 2D, separado da engine atual, começando por um único passe. Ver [Próximos passos](#8-próximos-passos).

## 1. Quanto confiar em cada fonte

A Sports Interactive (SI) nunca publicou a documentação da engine. Cada afirmação abaixo leva um destes selos:

| Selo | Significado |
|---|---|
| 🟢 **Oficial** | Dito pela SI ou por funcionário dela |
| 🟡 **Medido** | Comunidade: engenharia reversa ou testes em massa, com método publicado |
| 🟠 **Relato** | Moderador, ex-funcionário ou jogador, sem demonstração |

A fonte 🟡 mais rica é a investigação do usuário caiograco sobre o FM27, no [FM-Arena](https://fm-arena.com/threads/inside-the-fm27-match-engine-how-it-actually-works.140/), com [estudos no GitHub](https://github.com/caiograco289/Fm-Match-Lab). Ela foi feita com ajuda de um agente de IA, é recente e **não foi confirmada pela SI**. O próprio autor corrigiu algumas conclusões ao longo do tópico. Trate os números como aproximações.

## 2. O que o vídeo acerta e erra

| Afirmação do vídeo | Avaliação | Por quê |
|---|---|---|
| O 2D e o 3D só mostram o que a engine decidiu | ✅ Confirmado | É coerente com todas as fontes |
| Mudanças táticas recalculam o jogo dali em diante | ✅ Confirmado | 🟢 [Ov Collyer, 2009](https://community.sports-interactive.com/forums/topic/75224-fms-match-engine-live-sim-or-not/) |
| O jogo não é roteirizado | ✅ Confirmado | 🟢 Collyer: até o gol sair, nada na engine sabe que ele vai sair |
| Números sorteados antes já definem a partida, e a engine só os "toca" | ❌ Leitura errada | Ver abaixo |
| Existe um motor só; o "motor rápido" é falso | ⚠️ Provavelmente errado | Ver abaixo |
| Resultado instantâneo usa o mesmo motor na sua partida | ✅ Provável | Moderadores e testes concordam para partidas em detalhe completo |
| O save guarda a lista de números sorteados | ⚠️ Impreciso | Basta a semente. 🟡 No FM27, uma partida salva se repete gol a gol a partir dela |
| Atributos pesam mais que tática, e velocidade lidera | ✅ Em boa parte | 🟡 Velocidade e aceleração lideram no FM27. Mas a tática também muda bastante os resultados |
| Mods de "física" não mudam o código, mas têm efeito | Não verifiquei | Só tenho o relato do vídeo |

### A partida não é sorteada antes

O vídeo cita o post de Ov Collyer, cofundador da SI, mas o post diz outra coisa. Em resumo:

1. A engine **joga a partida inteira**: eventos, posições e interações, usando números aleatórios com peso.
2. Computadores geram sequências pseudoaleatórias. Voltando ao mesmo ponto da sequência, saem os mesmos números.
3. O FM volta o gerador ao início e **joga de novo**, agora mostrando os melhores momentos.
4. Uma mudança tática invalida o que vinha depois, e o jogo simula de novo daquele ponto.

A diferença muda o projeto. "Sortear uma lista" seria um gerador de placares. O que o FM faz é uma **simulação determinística**: mesma semente e mesmas decisões, mesma partida.

Uma explicação atribuída à SI, [reproduzida no fórum oficial](https://community.sports-interactive.com/forums/topic/535949-full-detail-vs-quick-match-sim/) reforça: a engine não cria um placar para depois inventar lances que caibam nele. 🟡 No FM27, [nada ajusta o resultado depois](https://fm-arena.com/threads/inside-the-fm27-match-engine-how-it-actually-works.140/page-2).

### O "motor rápido"

- 🟠 Seb Wassell, hoje identificado no fórum como ex-SI, [escreveu em 2015](https://community.sports-interactive.com/forums/topic/364861-playing-matches-in-full-detail-or-the-quick-match-engine-settings-in-preferences/) que ligas com detalhe "None" usam o *Quick Match Engine*, com resultados igualmente plausíveis.
- 🟠 Moderadores disseram o mesmo em [2020](https://community.sports-interactive.com/forums/topic/535949-full-detail-vs-quick-match-sim/) e [2022](https://community.sports-interactive.com/forums/topic/567798-about-match-engine-developers-pls/). Segundo eles, o motor rápido olha principalmente a habilidade do elenco e a reputação do clube.
- 🟡 No código do FM2007, John North [encontrou um modo separado e mais abstrato](https://johnnorthknowstoomuch.wordpress.com/2026/12/15/fm-deep-dive-how-does-the-football-manager-match-engine-work/) de processar partidas. Ele não descobriu quando o jogo o usa.

Falta um teste controlado no FM27. Para nós, a lição é de custo: simular tudo em detalhe é caro, e a solução comum é ter dois níveis.

## 3. Como a engine funciona

### O ciclo de cada passo

🟢 A SI chama o passo de [*slice*](https://www.footballmanager.com/news/match-engine-ai-fm21): jogadores e árbitros decidem a cada 0,25 segundo. 🟡 No FM27 são [cerca de 24 mil passos por partida](https://fm-arena.com/threads/inside-the-fm27-match-engine-how-it-actually-works.140/):

```mermaid
flowchart TD
    A[Mover jogadores e atualizar cansaço] --> B[Escolher quem reavalia agora]
    B --> C[Ler a situação dos times e da bola]
    C --> D[Resolver bola alta]
    D --> E[Jogadores decidem]
    E --> F[Mover a bola]
    F --> G[Resolver choques, desarmes e bolas soltas]
    G --> A
```

- Cerca de 70% do processamento vai para **decisões**. A física fica com uns 10%.
- Em média, 10 a 11 dos 22 jogadores reavaliam por passo. Os outros seguem o plano anterior.
- O cálculo mais frequente é a estimativa de **quanto tempo cada um leva para chegar** a um ponto.

> Ponto em aberto: em 2009, Collyer falou em 8 quadros de IA por segundo. Em 2020, a SI falou em 4 decisões por segundo. Pode ter mudado, ou podem ser medidas diferentes.

### Como o jogador com a bola decide

🟡 [Segundo a investigação do FM27](https://fm-arena.com/threads/inside-the-fm27-match-engine-how-it-actually-works.140/page-2):

1. **Percebe** quem está em volta, limitado por Visão e Antecipação.
2. **Lista opções:** um passe para cada companheiro, drible, chute, chutão.
3. **Dá nota a cada uma:** avanço, espaço do recebedor, adversários no caminho, instruções e traços.
4. **Filtra** por risco e pressão.
5. **Escolhe a maior nota.** Foi assim nas 300 decisões conferidas. O acaso entra antes, nas notas, e não na escolha final.
6. **Executa.** Só aqui Passe ou Finalização definem o erro do movimento.

Dois detalhes úteis para nós:

- **Decidir e executar são etapas separadas.** Um mau passador tenta os mesmos passes que um bom e erra mais.
- **Traços mudam o que o jogador tenta**, e não a qualidade com que ele faz.

Depois do toque, a física resolve: fica com a bola quem chegar primeiro. Não há um sorteio de interceptação separado.

### Do atributo ao campo

🟡 A engine quase nunca usa direto o número da ficha:

| Camada | O que é |
|---|---|
| Atributo real | O valor guardado. Velocidade, aceleração e fôlego agem principalmente por aqui |
| Valor efetivo | O atributo ajustado por condição, ritmo de jogo, moral e torcida |
| Dado | Sorteio de 0 até o valor efetivo, refeito de tempos em tempos |

O FM2007 [já tinha valores efetivos e sorteios guardados](https://johnnorthknowstoomuch.wordpress.com/2026/12/15/fm-deep-dive-how-does-the-football-manager-match-engine-work/). Ali, jogar fora de posição tirava muito de atributos de leitura, como Decisões e Posicionamento, e só um quinto disso de Passe ou Finalização.

### Quanto vale cada atributo

🟡 Efeito de +1 no atributo do elenco inteiro, em pontos esperados por jogo ([FM27](https://fm-arena.com/threads/fm27-match-engine-what-we-know-so-far.122/)):

| Atributo | Efeito |
|---|---|
| Aceleração | +0,068 |
| Velocidade | +0,062 |
| Impulsão | +0,035 |
| Fôlego | +0,034 |
| Antecipação | +0,024 |
| Drible | +0,017 |
| Decisões | +0,005 |
| Passe | +0,003 |

Finalização dá zero nessa medida porque não cria chances, só converte. Em gols, ela conta.

**Alerta de design:** Decisões é lida centenas de milhares de vezes por jogo e quase não muda o resultado. A maioria das checagens só pergunta se o dado deu zero, e isso é raro em qualquer nível. **Ler muito um atributo não o torna importante.** É preciso medir.

### Chute, goleiro e mando

🟡 Tudo do FM27, na [mesma investigação](https://fm-arena.com/threads/inside-the-fm27-match-engine-how-it-actually-works.140/):

- Até 18 jardas conta Finalização. Entre 18 e 22, uma mistura com Chutes de longe. Acima disso, só Chutes de longe.
- O jogador consulta um modelo interno de gol esperado (xG): distância, ângulo e defensores no caminho.
- A maior parte da vantagem do mandante vem da **torcida**. Sem ela, a vantagem caiu de +0,27 para +0,06 xG por jogo.

## 4. Como a série chegou até aqui

A evolução mostra uma ordem possível de construção:

| Jogo | Modelo da partida |
|---|---|
| CM 97/98 | 🟡 Passos de 10 segundos numa grade de territórios. [Nem simula a bola](https://johnnorthknowstoomuch.wordpress.com/2026/12/15/fm-deep-dive-how-does-the-football-manager-match-engine-work/) |
| CM 01/02 | 🟡 [Separa escolher de executar](https://johnnorthknowstoomuch.wordpress.com/2026/08/20/what-about-cm-01-02-deep-diving-how-the-cm-01-02-engine-works-from-reverse-engineering-the-code/). O estado da bola limita as técnicas de chute |
| FM2007 | 🟡 Posição, direção do corpo e movimento sem a bola |
| FM21 | 🟢 Jogadores [mudam de decisão no meio do passo](https://www.footballmanager.com/news/match-engine-ai-fm21) |
| FM27 | 🟢 Corrida [recalibrada com dados reais da Hawk-Eye](https://www.footballmanager.com/fm27/features/fm27-tactical-tweaks-and-match-engine-upgrades) |

O CM 97/98 já era viciante sem bola simulada. **Mais física não significa automaticamente um jogo melhor.**

## 5. Que tipos de engine existem

| Modelo | Exemplo | Vantagem | Limite |
|---|---|---|---|
| Resultado direto | Times com médias de gols | Quase sem custo | Sem história para contar |
| Chances discretas | Hattrick, **a nossa engine** | Rápida e fácil de equilibrar | Tática e espaço são abstratos |
| Zonas do campo | CM 97/98 | Tática com lugar no campo, custo baixo | Movimento simplificado |
| Espacial com agentes | FM atual | Movimento real, lances que surgem sozinhos | Cara, difícil de equilibrar |

O brasileiro FootSim [discute a mesma escolha em vídeo](https://www.youtube.com/watch?v=Y45zCrI083g). Os três caminhos dele servem para nós: melhorar o modelo estatístico, simular em 2D ou combinar os dois. Ele cita uma estimativa, feita por IA, de que o 2D poderia ser 100 vezes mais lento.

### Projetos abertos para estudar

| Projeto | Por que olhar | Licença |
|---|---|---|
| [football-simulator](https://github.com/tbleckert/football-simulator) | O mais próximo da ideia: passos de 0,25 s, em TypeScript | MIT |
| [FootballEngine](https://github.com/DeltaBitsSystem/FootballEngine) | Simulação determinística em .NET (F#), com [ótimo guia de calibração](https://github.com/DeltaBitsSystem/FootballEngine/blob/HEAD/docs/CALIBRATION.md) | GPL-3.0 |
| [open-football](https://github.com/ZOXEXIVO/open-football) | Mundo inteiro simulado, em Rust | Apache-2.0 |
| [RoboCup 2D](https://github.com/rcsoccersim/rcssserver) | Futebol 11×11 com passos de 0,1 s, cansaço e ruído. [Bem documentado](https://rcsoccersim.readthedocs.io/en/latest/) | LGPL-3.0 |
| [HELIOS base](https://github.com/helios-base/helios-base) | Time da RoboCup que gera e avalia sequências de ações | MIT |
| [Google Research Football](https://github.com/google-research/football) | Simulador com física, feito para treinar IA | Apache-2.0 |

**Cuidado com licenças:** copiar código GPL obriga a distribuir o nosso jogo sob a GPL. Ler para aprender é outra coisa.

**Cuidado com a engenharia reversa:** usar as ideias gerais do FM é diferente de copiar código, dados ou tabelas da SI. O protótipo deve ter fórmulas próprias, calibradas com dados públicos. Isto não é orientação jurídica.

## 6. Onde a nossa engine está

Comparação com o que está em [engine-das-partidas.md](engine-das-partidas.md):

| Tema | FM | Nosso jogo hoje |
|---|---|---|
| Unidade de tempo | 0,25 s | 24 lances por partida |
| Espaço | Coordenadas contínuas | Cinco zonas, só ilustrativas |
| Decisão do jogador | Compara opções | Não existe: os papéis são sorteados |
| Execução | Erro do toque e física | Sorteio de porcentagem |
| Atributos físicos | Os mais importantes | Físico não tem efeito |
| Semente e repetição | Sim | ✅ Sim, com estado do gerador salvável |
| Separada da tela | Sim | ✅ Sim, sem depender da Unity |
| Mudança do técnico | Recalcula o restante | ✅ Pausa, recebe ordens e segue |
| Testes em massa | Sim | ✅ Sim, 200 temporadas |

A base difícil de acrescentar depois, que é o determinismo, a separação da tela e a simulação em massa, já existe.

**Conflito a resolver:** o [documento de design](superpowers/specs/2026-12-20-futebol-manager-rpg-design.md) deixa a partida animada em tempo real fora da versão 1. Também pede que cada traço seja visível e que as decisões do técnico pesem. Uma engine espacial pode **diluir** isso em milhares de microdecisões. O protótipo precisa provar o contrário antes de substituir a atual.

## 7. Requisitos do protótipo

São uma proposta para discussão. Os limites numéricos são pontos de partida meus, não valores do FM.

### Precisa ter

1. **Campo de 105 × 68 m** com 22 jogadores e bola em coordenadas contínuas, em 2D. A altura da bola pode ser só um número.
2. **Passo fixo de 0,25 s**, configurável.
3. **Movimento** com velocidade máxima, aceleração e fôlego.
4. **Tempo de chegada** de qualquer jogador a qualquer ponto.
5. **Decisão em três etapas:** perceber, dar nota às opções e executar com erro.
6. **Posição tática** por formação, posse e lugar da bola.
7. **Ações mínimas:** passe, condução, chute, desarme, interceptação e defesa.
8. **Mesma semente e mesmas ordens, mesma partida.**
9. **Registro do motivo:** as opções e as notas de cada decisão, para depurar e para o relato mostrar os traços.
10. **Saída compatível** com o `MatchResult` atual, para reusar pós-jogo, tabela e testes.

### Fica para depois

Impedimento, faltas, escanteios, lesões, efeito na bola, clima, árbitro, 3D e animação.

### Como saber se funcionou

**Realismo.** Médias da Premier League por jogo, somando os dois times, que calculei com os arquivos do [football-data.co.uk](https://www.football-data.co.uk/englandm.php) (380 jogos por temporada):

| Medida | 2023/24 | 2024/25 | 2025/26 | Nosso jogo |
|---|---|---|---|---|
| Gols | 3,28 | 2,93 | 2,75 | 2,72 |
| Finalizações | 27,6 | 25,9 | 25,0 | não comparável |
| No alvo | 9,9 | 9,1 | 8,4 | não comparável |
| Escanteios | 10,8 | 10,3 | 10,0 | não existe |
| Faltas | 22,1 | 22,1 | 21,6 | não existe |
| Vitória do mandante | 46% | 41% | 43% | a medir |
| Empate | 22% | 24% | 27% | a medir |

**Desempenho.** A ferramenta do FM-Arena leva [cerca de 3 segundos por partida](https://fm-arena.com/threads/inside-the-fm27-match-engine-how-it-actually-works.140/). Nesse ritmo, as nossas 11.200 partidas de equilíbrio levariam mais de 9 horas em um núcleo. Com **100 ms por partida**, levariam uns 19 minutos. Proponho esse limite.

**Jogo.** As metas atuais continuam valendo, como o ganho de 10 a 15 pontos na taxa de vitória ao usar bem os PA.

## 8. Próximos passos

Cada etapa responde a uma pergunta e pode encerrar a ideia com pouco custo.

| # | Etapa | Pronto quando |
|---|---|---|
| 1 | **Decidir o objetivo:** o que o jogador ganha vendo a partida em 2D? | Há 3 situações concretas que a engine atual não consegue mostrar |
| 2 | **Estudar uma engine pronta:** rodar o football-simulator e ler o ciclo principal | Sabemos o que reaproveitar como ideia |
| 3 | **Movimento e chegada:** um jogador e uma bola | O tempo previsto bate com o simulado |
| 4 | **Um passe:** passador, recebedor e marcador | Mais Passe reduz erro, mais velocidade intercepta mais |
| 5 | **Decisão em 5×5**, com registro das notas | Dá para explicar qualquer jogada pelo registro |
| 6 | **Partida 11×11** com formações | 90 minutos sem travar, com placares plausíveis |
| 7 | **Calibrar** em massa | Gols e finalizações perto da tabela acima, dentro do limite de tempo |
| 8 | **Ligar ordens, PA e traços** | As metas de equilíbrio passam e cada traço aparece no relato |
| 9 | **Decidir:** substituir, combinar ou descartar | Comparação lado a lado com a engine atual |

As etapas 3 a 5 são o teste de verdade. Se a decisão em 5×5 não ficar crível e explicável, 11×11 não vai resolver.

Para o fim, a opção mais promissora é a **combinada**: engine espacial na partida do jogador e engine de lances nas outras. O risco é os dois modelos premiarem coisas diferentes e distorcerem a tabela. A etapa 9 precisa medir isso.

### Perguntas que a pesquisa ainda não respondeu

- Como a nota de cada opção é montada em detalhe no FM. O próprio investigador deixou isso em aberto.
- Como os jogadores sem a bola escolhem o destino. É a parte menos documentada e a mais difícil do protótipo.
- Se o FM27 ainda tem um motor rápido, e quanto os resultados diferem.
- Quanto custa um passo de 22 jogadores em C#, com o nosso código.

## 9. O que estudar

Em ordem de necessidade. A coluna **Etapa** usa a numeração da seção 8.

| Etapa | Assunto | Para quê | Por onde começar |
|---|---|---|---|
| 3 | Passo fixo de simulação | Separar o tempo do jogo do tempo da tela | [Fix Your Timestep](https://gafferongames.com/post/fix_your_timestep/) |
| 3 | Vetores e cinemática | Posição, velocidade, aceleração, atrito | [Manual da RoboCup 2D](https://rcsoccersim.readthedocs.io/en/latest/soccerserver.html) |
| 3 | *Steering behaviors* | Perseguir, chegar, desviar | [Craig Reynolds](https://www.red3d.com/cwr/steer/gdc99/) |
| 4 | Tempo de interceptação e *pitch control* | Quem domina cada ponto do campo | [Código comentado de Laurie Shaw](https://github.com/Friends-of-Tracking-Data-FoTD/LaurieOnTracking) |
| 4 | Distribuições e erro de execução | Transformar atributo em desvio do chute ou passe | Distribuição normal, função logística |
| 5 | *Utility AI* | Dar nota às opções e escolher | [Visão geral](https://en.wikipedia.org/wiki/Utility_system) e [palestra da GDC](https://www.gdcvault.com/play/1021848/Building-a-Better-Centaur-AI) |
| 5 | Valor da posse (xT, VAEP, EPV) | Saber se um passe melhora a jogada | [xT](https://karun.in/blog/expected-threat.html), [VAEP](https://arxiv.org/abs/1802.07127), [EPV](https://arxiv.org/abs/2011.09426) |
| 5 | Gol esperado (xG) | Decidir quando chutar | [Dados abertos da StatsBomb](https://github.com/statsbomb/open-data) |
| 6 | Posicionamento tático | Bloco, linha, largura, cobertura | Código do football-simulator e do HELIOS |
| 6 | Estruturas espaciais e desempenho em C# | Cumprir os 100 ms por partida | Medir antes de otimizar; evitar alocação por passo |
| 7 | Calibração e estatística | Ajustar sem adivinhar | [Guia do FootballEngine](https://github.com/DeltaBitsSystem/FootballEngine/blob/HEAD/docs/CALIBRATION.md) |
| 7 | Dados de rastreamento | Comparar o movimento com jogos reais | [Metrica](https://github.com/metrica-sports/sample-data) e [SkillCorner](https://github.com/SkillCorner/opendata) |

Antes de usar esses dados num jogo, confira os termos de cada um. Os da StatsBomb têm condições próprias.

### Três técnicas que valem desde o começo

**1. Comparar em pares.** Rode a mesma partida com a mesma semente, com e sem a mudança. A diferença vem da mudança, não da sorte. É o método do [Fm-Match-Lab](https://github.com/caiograco289/Fm-Match-Lab), e as nossas partidas espelhadas já seguem a ideia.

**2. Não ajustar o placar direto.** O FootballEngine separa três camadas:

- **física e habilidade**, as únicas ajustadas à mão;
- **crenças**, que são o que o jogador espera de cada ação, calculadas a partir da própria simulação;
- **estatísticas**, como gols e posse, que são só consequência.

Se há gols demais, corrige-se o chute ou o goleiro, nunca um "botão de gols".

**3. Cuidar do determinismo em números quebrados.** Hoje a engine roda na Unity e também no .NET 10, pelas ferramentas de linha de comando. Contas com seno, raiz ou potência [podem dar resultados um pouco diferentes](https://gafferongames.com/post/floating_point_determinism/) entre ambientes. Em 24 mil passos, uma diferença mínima vira outra partida. Convém ter um teste que compare os dois ambientes desde a etapa 3. O nosso gerador de números é próprio, o que já evita outro problema: o `System.Random` [não garante a mesma sequência entre versões do .NET](https://learn.microsoft.com/en-us/dotnet/api/system.random).

## 10. Limites desta pesquisa

- Li a transcrição de dois vídeos: FMProjects e FootSim. Do vídeo de [John North sobre o FM2007](https://www.youtube.com/watch?v=ztS793dKUes), li o artigo que o acompanha.
- As análises de código de caiograco e John North usaram IA, e os dois autores avisam que pode haver erros. Não reproduzi nenhuma.
- As explicações da SI de 2020 vieram de citações em tópicos do fórum oficial.
- Não rodei os projetos abertos. A descrição vem da documentação e do código de cada um.
- As regras oficiais do Hattrick não abriram para leitura direta. A classificação dele vem do FootSim e de resumos de busca.

Outros vídeos que encontrei e **não analisei**, para uma próxima rodada:

- [Which attributes win matches in FM 27?](https://www.youtube.com/watch?v=VqLsPg1H7Y4), do Genie Scout: 2,3 milhões de relatórios de partida.
- [How much each attribute is worth in FM27](https://www.youtube.com/watch?v=BipeHsvOw2M), de squirrel_plays.
- [Making of The Football Engine](https://www.youtube.com/watch?v=AWJSa_Pbq7Y), da Nordeus, sobre a engine do Top Eleven.
- [Dev Log 1 - Creating A 3D Football Match Engine](https://www.youtube.com/watch?v=tML1OyR6jjA), do Football Rewritten.
