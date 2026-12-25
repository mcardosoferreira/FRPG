# Match engine nova (protótipo 5×5)

O que está definido até 25/12/2026 na engine em que os jogadores se movem de verdade pelo campo. Ela é um protótipo separado, em `tools/prototipo`, na branch `base-match-engine`. **O jogo ainda usa a engine antiga**, descrita em [engine-das-partidas.md](engine-das-partidas.md).

Os números valem para a versão de regras `1e7db7c383fb4e8e`. Qualquer mudança de regra muda os resultados. As tabelas marcadas com **(etapa 19)** foram medidas antes da rebatida e do escanteio e ainda não foram refeitas.

## Em resumo

- Dois times de cinco (goleiro, fixo, dois alas e pivô) jogam **5 minutos**, com o relógio parado quando a bola está fora.
- Quem tem a bola compara todas as opções (passar, enfiar, conduzir, chutar, afastar), dá uma **nota em gols** a cada uma e escolhe a que parece melhor.
- O que acontece depois vem do movimento: a bola rola, os jogadores correm, e fica com ela quem a alcança. Só há sorteio no erro do toque, no erro de avaliação, na disputa de bola, na posição do goleiro, em segurar ou rebater, na variação da rebatida e em qual time dá a saída.
- São oito atributos, de 1 a 20. Com times iguais, saem em média **1,8 gol, 16 chutes, 82 passes e 3 escanteios** por jogo de 5 minutos.
- **Pontos para sua análise:** a diferença entre 10 e 15 aparece pouco em cada lance, vários atributos só valem em um momento do jogo, e muitos chutes saem de longe. Veja a [última seção](#o-que-vale-analisar).

## Estado atual

- **Testes:** as 49 regras do 5×5 e as 9 do protótipo de passe passaram na última conferência completa, em 25/12/2026.
- **Equilíbrio:** todos os atributos ajudam a vencer. O Drible é o mais forte, com 2 vezes a média dos outros. Em 25/12/2026 você subiu o limite de 2,5 para 3.
- **Realismo:** os gols estão em quase o triplo da LNF, e os chutes, uns 75% acima. Muitos chutes saem de longe.
- **Freada:** quem perde o lance para em cerca de metade da distância de antes ou menos. Veja [Freada: corrigida](#freada-corrigida).
- **Condução:** com campo livre até o gol, o jogador quase sempre conduz, e conduz mais rápido. Veja [Condução e desarme pela direção](#condução-e-desarme-pela-direção).
- **Bola fora e goleiro:** o goleiro rebate três em cada quatro defesas, há escanteio e tiro de meta, e o relógio para. Veja [Rebatida, escanteio e relógio parado](#rebatida-escanteio-e-relógio-parado).
- **Página:** 4 partidas, duas com times iguais e duas com o azul com Finalização 18.
- **À espera da sua decisão:** mais variedade entre as partidas ([alternativas A a E](#variedade-das-partidas)) e diferença maior entre os níveis ([proposta](#proposta-em-espera)). Nada disso foi aplicado.

O caminho até aqui está em [Resultado após cada modificação](#resultado-após-cada-modificação).

## Decisões que você tomou

| Tema | Decisão |
|---|---|
| Começo | Protótipo separado da engine atual, primeiro com um único passe, visto em uma página no navegador |
| Velocidade | O Físico define quão rápido o jogador corre |
| Formato | Jogo curto contínuo, com goleiro e quatro na linha |
| Disputa de bola | Sorteio influenciado pelos atributos |
| Inteligência | Faz o jogador avaliar melhor as opções. Chamava-se Mentalidade |
| Chutão | Último recurso da defesa: o jogador escolhe a direção, mas a bola vai para uma área enorme, para os lados e em força. Depende do Passe, não da Finalização |
| Goleiro | Segue a regra do futsal: depois de soltar a bola, só a recebe de volta se um adversário tocar nela |
| Condução | Quem está com a bola corre menos do que quem está sem, e o Drible define quanto. Com a frente vazia, prefere conduzir a tocar |
| Campo livre | Quem vê campo livre até o gol deve conduzir quase sempre. Velocidade com a bola, nesse caso: 75% da máxima com Drible 1, 85% com 10, 90% com 15 e 99% com 20 |
| Gosto por conduzir | Depende do espaço livre e do Drible, em vez de um valor fixo |
| Desarme | Mais difícil por trás do que de lado, e de lado mais do que de frente. Um bote por segundo para cada marcador |
| Domínio | Um passe torto atrasa menos a decisão: no máximo 0,25 s a mais |
| Equilíbrio | O atributo mais forte pode valer até 3 vezes a média dos outros |
| Chute | Preferência por chutar maior, para se aproximar da Liga Nacional de Futsal (LNF); chute sempre permitido a até 13 m do gol |
| Gols | Podem ficar acima da média da LNF, porque o jogo fica mais interessante |
| Passe enfiado | O passador lança quando acredita que o companheiro chega antes do defensor. Os companheiros correm para áreas abertas mesmo sem garantia de receber |
| Força do Passe | Entre os atributos mais fortes |
| Conta do passe | Medir melhor os defensores, melhorar quem recebe e contar o risco de a bola sair |
| Direção do domínio | O jogador pode dominar para qualquer direção, sem recuar à toa |
| Freada | Freio mais forte, o tempo todo e igual para todos, sem depender de atributo |
| Defesa e pontaria | A defesa recua menos para trás da bola, e o chute fica um pouco mais preciso para todos. Compensa o freio, que tinha derrubado os gols |
| Evolução | Cada ponto de atributo, de 1 a 20, muda os valores. Não há degraus de 5 em 5 |
| Partidas de teste | Poucas na página, e elas precisam ser diferentes entre si. Hoje são quatro |
| Rebatida | O goleiro rebate a grande maioria das bolas, com base no futsal real. O ângulo segue a física, com uma pequena variação da mão. |
| Falha do goleiro | Uma rebatida pode entrar no próprio gol: 0,5% das vezes com Reflexo 1 e 0,1% com 20. |
| Força do chute | A Finalização também dá força ao chute, com a pontaria em curva para o atributo não disparar. |
| Escanteio | O ala do lado cobra, o pivô fica na primeira trave, o outro ala na segunda e um jogador fica recuado, depois do meio. A defesa marca individualmente. |
| Escanteio variado | Fica para depois: por enquanto, o cobrador escolhe sozinho, sem variação forçada |
| Bola fora | O relógio para em toda bola fora. Quando ela sai em um chute, o goleiro vai buscá-la enquanto os times voltam para a formação original. |
| Diferença entre níveis | Um 15 deve ser bem superior a um 10, principalmente no drible e na bola enfiada. **Ainda não aplicado:** você pediu para esperar |

Os valores numéricos (metros, segundos, pesos) foram escolhas minhas, feitas para cumprir essas decisões e manter o equilíbrio. Todos podem mudar.

## Como o jogo anda

```mermaid
flowchart TD
    A[Jogador recebe a bola] --> B[Domina: até 1 s, já andando]
    B --> C[Dá uma nota a cada opção]
    C --> D{Maior nota vista}
    D -- conduzir --> E[Anda com a bola]
    E --> F{Um marcador encostou?}
    F -- não --> C
    F -- sim --> G[Disputa]
    G -- ganhou --> C
    G -- perdeu --> A
    D -- passar ou enfiar --> H[A bola rola, todos correm]
    H --> A
    D -- chutar --> I[Gol, defesa, rebatida, bloqueio ou fora]
```

- O campo tem 50 × 32 m, e o gol, 3,6 m.
- Os tempos de reação dos jogadores são estes:

| Situação | De quanto em quanto tempo |
|---|---|
| Sem a bola, escolher para onde ir | 0,25 s |
| Conduzindo sem ninguém por perto, reavaliar | 0,5 s |
| Conduzindo com um adversário a menos de 2,5 m, reavaliar | 0,25 s |
| Reagir a um passe ou chute dos outros | 0,25 s |
| Depois de receber, poder decidir | 0,5 s, e até 0,75 s se o passe veio torto. Como o jogo pensa a cada 0,25 s, dá até 1 s |

- **Arrancar depende do Físico; frear e virar, não.** O freio é igual para todos: 8 m/s², quase o dobro da arrancada. Da velocidade máxima, um jogador com Físico 10 para em cerca de 3,4 m; antes eram 6,6 m. Dominando a bola ou indo buscá-la, o freio é um pouco mais forte (8,4 e 10,5 m/s²).
- A mesma semente gera sempre a mesma partida, com resultado igual no .NET e no Mono do Unity.

## Como o jogador escolhe

Toda opção de passe ou condução usa a mesma conta:

> **nota = chance × o que rende se der certo − chance de errar × o que custa se der errado**

A unidade é o gol. Na página, a nota aparece em centésimos: nota 10 vale um décimo de gol.

| Parte da conta | De onde vem |
|---|---|
| Chance | Distâncias, velocidades e atributos naquele instante |
| O que rende | Medido em milhares de jogos: gols feitos menos sofridos nos 12 s seguintes |
| O que custa | O que o adversário ganha com a bola ali, **mais 4 pontos fixos** por perder a posse |
| Chute | Chance de gol, mais o que rendem os rebotes, **mais 10 pontos fixos** de preferência por chutar |
| Condução | Para a frente, ganha **até 4,5 pontos** de preferência por conduzir, conforme o espaço livre e o Drible |
| Nota vista | A nota com um erro sorteado, que depende da Inteligência |

Os 4 pontos, os 10 e a preferência por conduzir são escolhas de estilo, não medições. Servem para regular se o time toca, chuta ou conduz mais.

### Quanto rende cada situação

Em centésimos de gol, pela distância até o gol adversário:

| Situação | 3 m | 9 m | 15 m | 21 m | 27 m | 33 m | 39 m | 45 m | 51 m |
|---|---|---|---|---|---|---|---|---|---|
| Receber livre | 45,2 | 20,2 | 9,4 | 6,0 | 4,1 | 0,9 | −0,1 | −1,3 | −2,4 |
| Receber marcado | 40,0 | 10,2 | 4,6 | 4,6 | 2,9 | −0,4 | −2,4 | −4,1 | −5,2 |
| Conduzir livre | 21,7 | 16,0 | 12,9 | 9,0 | 3,9 | 1,7 | 0,3 | −1,2 | −1,9 |
| Conduzir marcado | 27,4 | 12,7 | 8,7 | 7,9 | 5,1 | 2,0 | −0,5 | −1,7 | −3,1 |
| Roubar a bola | 26,0 | 11,2 | 11,0 | 10,8 | 5,2 | 1,8 | −0,7 | −2,9 | −3,9 |

"Marcado" é ter um adversário a até 1,5 m; "livre", a mais de 4,5 m. Entre os dois, a conta mistura as linhas. Esses valores nunca são ajustados à mão: são medidos de novo a cada mudança de regra.

## Quando cada atributo é usado

| Atributo | Momento em que entra | Não influencia |
|---|---|---|
| **Passe** | Desvio e força de todo passe, inclusive a reposição do goleiro, e do **chutão**. Também a chance que o próprio jogador calcula antes de tocar | A qualidade de quem recebe |
| **Drible** | Disputa, quando tem a bola. Velocidade ao conduzir e preferência por conduzir | O domínio da bola |
| **Defesa** | Disputa, quando tenta tomar a bola | Interceptar passes, marcar e se posicionar |
| **Finalização** | Desvio e força do chute, e a chance que o jogador calcula. Chute mais forte é mais difícil de segurar | O chutão |
| **Físico** | Velocidade máxima e arrancada, com e sem a bola. Decide quem chega primeiro, inclusive nas interceptações | Cansaço, que não existe ainda |
| **Inteligência** | Tamanho do erro ao avaliar as opções, só com a bola | Correr, marcar e procurar espaço |
| **Reflexo** | Tempo que o **goleiro** demora para saltar no chute, e a chance de falha na rebatida | Jogadores de linha |
| **Posicionamento** | Quanto o **goleiro** erra o lugar ideal. Também a disputa, quando ele sai nos pés do atacante | Jogadores de linha |

### O que cada nível vale

Os valores mudam em linha reta, ponto a ponto, menos a velocidade com campo livre, que sobe mais depressa a partir do 15, e o desvio do chute, que melhora mais depressa entre 10 e 15. "Desvio" e "erro" são típicos (desvio padrão): cerca de dois em cada três lances erram menos do que isso. Os desvios valem para uma bola de 10 m e dobram em 20 m.

**Com a bola.** A disputa é contra Defesa 10, com o marcador chegando de lado:

| Nível | Passe: desvio | Passe: força | Chutão: desvio | Chutão: força | Drible: velocidade com a bola | Drible: com campo livre | Drible: ganha a disputa | Finalização: desvio |
|---|---|---|---|---|---|---|---|---|
| **1** | 2,10 m | 16,0% | 5,5 m | 35% | 50,0% | 75,0% | 27% | 3,20 m |
| **2** | 1,99 m | 15,3% | 5,4 m | 34% | 50,5% | 76,1% | 29% | 3,07 m |
| **3** | 1,89 m | 14,5% | 5,2 m | 33% | 51,1% | 77,2% | 31% | 2,94 m |
| **4** | 1,78 m | 13,8% | 5,1 m | 33% | 51,6% | 78,3% | 33% | 2,81 m |
| **5** | 1,68 m | 13,1% | 5,0 m | 32% | 52,1% | 79,4% | 35% | 2,68 m |
| **6** | 1,57 m | 12,3% | 4,8 m | 31% | 52,6% | 80,6% | 37% | 2,56 m |
| **7** | 1,47 m | 11,6% | 4,7 m | 30% | 53,2% | 81,7% | 39% | 2,43 m |
| **8** | 1,36 m | 10,8% | 4,6 m | 29% | 53,7% | 82,8% | 41% | 2,30 m |
| **9** | 1,26 m | 10,1% | 4,4 m | 29% | 54,2% | 83,9% | 43% | 2,17 m |
| **10** | 1,15 m | 9,4% | 4,3 m | 28% | 54,7% | 85,0% | 45% | 2,04 m |
| **11** | 1,05 m | 8,6% | 4,2 m | 27% | 55,3% | 86,0% | 47% | 1,88 m |
| **12** | 0,94 m | 7,9% | 4,1 m | 26% | 55,8% | 87,0% | 49% | 1,72 m |
| **13** | 0,84 m | 7,2% | 3,9 m | 26% | 56,3% | 88,0% | 51% | 1,57 m |
| **14** | 0,73 m | 6,4% | 3,8 m | 25% | 56,8% | 89,0% | 53% | 1,41 m |
| **15** | 0,63 m | 5,7% | 3,7 m | 24% | 57,4% | 90,0% | 55% | 1,25 m |
| **16** | 0,52 m | 4,9% | 3,5 m | 23% | 57,9% | 91,8% | 57% | 1,17 m |
| **17** | 0,42 m | 4,2% | 3,4 m | 22% | 58,4% | 93,6% | 59% | 1,09 m |
| **18** | 0,31 m | 3,5% | 3,3 m | 22% | 58,9% | 95,4% | 61% | 1,01 m |
| **19** | 0,21 m | 2,7% | 3,1 m | 21% | 59,5% | 97,2% | 63% | 0,93 m |
| **20** | 0,10 m | 2,0% | 3,0 m | 20% | 60,0% | 99,0% | 65% | 0,85 m |

**Sem a bola, Inteligência e goleiro.** A disputa é contra Drible 10, chegando de lado, e o erro na nota está em centésimos de gol:

| Nível | Defesa: toma a bola | Físico: velocidade | Físico: arrancada | Inteligência: erro na nota | Reflexo: tempo até saltar | Posicionamento: erro de lugar |
|---|---|---|---|---|---|---|
| **1** | 37% | 6,85 m/s | 3,80 m/s² | 4,00 | 0,55 s | 1,20 m |
| **2** | 39% | 6,91 m/s | 3,84 m/s² | 3,79 | 0,52 s | 1,14 m |
| **3** | 41% | 6,98 m/s | 3,89 m/s² | 3,59 | 0,49 s | 1,08 m |
| **4** | 43% | 7,04 m/s | 3,93 m/s² | 3,38 | 0,46 s | 1,03 m |
| **5** | 45% | 7,10 m/s | 3,98 m/s² | 3,18 | 0,43 s | 0,97 m |
| **6** | 47% | 7,17 m/s | 4,02 m/s² | 2,97 | 0,41 s | 0,91 m |
| **7** | 49% | 7,23 m/s | 4,07 m/s² | 2,77 | 0,38 s | 0,85 m |
| **8** | 51% | 7,29 m/s | 4,11 m/s² | 2,56 | 0,35 s | 0,79 m |
| **9** | 53% | 7,36 m/s | 4,16 m/s² | 2,36 | 0,32 s | 0,74 m |
| **10** | 55% | 7,42 m/s | 4,20 m/s² | 2,15 | 0,29 s | 0,68 m |
| **11** | 57% | 7,48 m/s | 4,25 m/s² | 1,95 | 0,26 s | 0,62 m |
| **12** | 59% | 7,54 m/s | 4,29 m/s² | 1,74 | 0,23 s | 0,56 m |
| **13** | 61% | 7,61 m/s | 4,34 m/s² | 1,54 | 0,20 s | 0,51 m |
| **14** | 63% | 7,67 m/s | 4,38 m/s² | 1,33 | 0,17 s | 0,45 m |
| **15** | 65% | 7,73 m/s | 4,43 m/s² | 1,13 | 0,14 s | 0,39 m |
| **16** | 67% | 7,80 m/s | 4,47 m/s² | 0,92 | 0,12 s | 0,33 m |
| **17** | 69% | 7,86 m/s | 4,52 m/s² | 0,72 | 0,09 s | 0,27 m |
| **18** | 71% | 7,92 m/s | 4,56 m/s² | 0,51 | 0,06 s | 0,22 m |
| **19** | 73% | 7,99 m/s | 4,61 m/s² | 0,31 | 0,03 s | 0,16 m |
| **20** | 75% | 8,05 m/s | 4,65 m/s² | 0,10 | 0,00 s | 0,10 m |

## Probabilidades

### Disputa de bola

> **chance de o marcador tomar a bola = (55% + 2 pontos × (Defesa − Drible)) × direção**, sempre entre 5% e 95%

A direção vale 1,2 de frente, 1 de lado e 0,5 por trás, em relação ao rumo de quem conduz. Entre um lado e outro, muda aos poucos. Só a diferença entre os atributos importa: 12 contra 10 é igual a 17 contra 15.

Chance de quem tem a bola **ficar com ela**:

| Drible − Defesa | −19 | −18 | −17 | −16 | −15 | −14 | −13 | −12 |
|---|---|---|---|---|---|---|---|---|
| De frente | 5% | 5% | 5% | 5% | 5% | 5% | 5% | 5% |
| De lado | 7% | 9% | 11% | 13% | 15% | 17% | 19% | 21% |
| Por trás | 54% | 55% | 56% | 57% | 58% | 59% | 60% | 61% |

| Drible − Defesa | −11 | −10 | −9 | −8 | −7 | −6 | −5 | −4 |
|---|---|---|---|---|---|---|---|---|
| De frente | 8% | 10% | 12% | 15% | 17% | 20% | 22% | 24% |
| De lado | 23% | 25% | 27% | 29% | 31% | 33% | 35% | 37% |
| Por trás | 62% | 63% | 64% | 65% | 66% | 67% | 68% | 69% |

| Drible − Defesa | −3 | −2 | −1 | 0 | +1 | +2 | +3 | +4 |
|---|---|---|---|---|---|---|---|---|
| De frente | 27% | 29% | 32% | 34% | 36% | 39% | 41% | 44% |
| De lado | 39% | 41% | 43% | 45% | 47% | 49% | 51% | 53% |
| Por trás | 70% | 71% | 72% | 73% | 74% | 75% | 76% | 77% |

| Drible − Defesa | +5 | +6 | +7 | +8 | +9 | +10 | +11 | +12 |
|---|---|---|---|---|---|---|---|---|
| De frente | 46% | 48% | 51% | 53% | 56% | 58% | 60% | 63% |
| De lado | 55% | 57% | 59% | 61% | 63% | 65% | 67% | 69% |
| Por trás | 78% | 79% | 80% | 81% | 82% | 83% | 84% | 85% |

| Drible − Defesa | +13 | +14 | +15 | +16 | +17 | +18 | +19 |
|---|---|---|---|---|---|---|---|
| De frente | 65% | 68% | 70% | 72% | 75% | 77% | 80% |
| De lado | 71% | 73% | 75% | 77% | 79% | 81% | 83% |
| Por trás | 86% | 87% | 88% | 89% | 90% | 91% | 92% |

O que aconteceu em 1.000 jogos, com todos em 10 **(etapa 19)**:

| O marcador vem | Disputas por jogo | Parte do total | Toma a bola |
|---|---|---|---|
| De frente | 4,5 | 11% | 63% |
| De lado | 10,4 | 26% | 50% |
| Por trás | 25,5 | 63% | 32% |

- A disputa acontece quando um marcador chega a 1,2 m de quem tem a bola.
- Quem perde fica 1 segundo parado, então cada marcador dá no máximo um bote por segundo. Outro marcador pode disputar meio segundo depois. Quem ganha fica 0,5 segundo sem poder ser disputado.
- Contra o goleiro, o Posicionamento dele entra no lugar da Defesa.

### Passe

O jogador calcula, para cada adversário, quantos metros faltam para ele alcançar a bola ao longo do caminho. Compara isso com o quanto o próprio toque pode desviar, multiplica as chances e desconta o risco de a bola sair. O adversário que já vem correndo continua correndo enquanto reage ao toque, e a conta vê isso.

Exemplo calculado: um marcador parado a 2,5 m da linha do passe, bem no meio do caminho.

| Passe | 6 m | 10 m | 15 m | 20 m |
|---|---|---|---|---|
| **1** | 93% | 82% | 69% | 60% |
| **2** | 93% | 83% | 70% | 61% |
| **3** | 94% | 84% | 71% | 61% |
| **4** | 95% | 85% | 72% | 62% |
| **5** | 95% | 86% | 73% | 62% |
| **6** | 96% | 88% | 74% | 63% |
| **7** | 96% | 89% | 75% | 64% |
| **8** | 97% | 90% | 76% | 64% |
| **9** | 97% | 91% | 78% | 65% |
| **10** | 98% | 92% | 79% | 66% |
| **11** | 98% | 94% | 81% | 68% |
| **12** | 98% | 95% | 83% | 69% |
| **13** | 99% | 96% | 85% | 70% |
| **14** | 99% | 97% | 87% | 72% |
| **15** | 99% | 97% | 90% | 75% |
| **16** | 99% | 98% | 92% | 77% |
| **17** | 99% | 99% | 94% | 80% |
| **18** | 100% | 99% | 96% | 84% |
| **19** | 100% | 99% | 98% | 88% |
| **20** | 100% | 100% | 99% | 93% |

O que aconteceu em 2.000 jogos, com todos em 10. A quantidade soma os dois times **(etapa 19)**:

| Distância | No pé: por jogo | No pé: certos | Enfiado: por jogo | Enfiado: certos |
|---|---|---|---|---|
| 0 a 5 m | 5,5 | 98% | 1,1 | 96% |
| 5 a 10 m | 16,3 | 94% | 11,3 | 94% |
| 10 a 15 m | 11,5 | 89% | 12,8 | 89% |
| 15 a 20 m | 5,6 | 86% | 7,9 | 84% |
| 20 m ou mais | 2,0 | 81% | 5,4 | 78% |

**O enfiado não é mais difícil que o passe no pé.** Na mesma distância, os dois têm quase o mesmo acerto.

### Condução

O jogador examina oito direções e vê onde estará dali a 0,75 segundo. Só o adversário mais perigoso entra na conta, porque em tão pouco tempo há no máximo uma disputa. A chance de desarme já conta de onde ele vem.

**Campo livre** é não ter nenhum adversário de linha a menos de 3 m, para cada lado, do caminho até o gol. Nesse caso, ele conduz mais rápido. Em toda condução para a frente, a nota olha a corrida toda, até alguém o alcançar, em vez de só 4 m.

> **preferência por conduzir para a frente = 3 pontos × espaço × (0,5 + Drible ÷ 20)**

"Espaço" vai de 0 a 1: são os metros livres naquela direção, até 12. Com espaço total, dá 1,7 ponto com Drible 1, 3 com 10, 3,8 com 15 e 4,5 com 20.

O que os jogadores escolhem com a frente vazia:

| | Antes da preferência por conduzir | Com a preferência fixa | Agora |
|---|---|---|---|
| Conduzir para a frente | 36% | 71% | 88% |
| Tocar | 45% | 19% | 9% |
| Outra opção | 19% | 10% | 3% |

"Frente vazia" é não ter nenhum adversário nos 10 m à frente, em uma faixa de 4 m para cada lado, com o gol a mais de 13 m. Com campo livre até o gol, a uma distância de 13 a 30 m, eles conduzem em 94% das vezes.

### Chute

A chance junta três partes: cair dentro do gol, passar pelo goleiro e passar pelos marcadores. O total é multiplicado por 75%, porque todos se mexem durante o chute.

**(etapa 19)**

| Distância | Chutes por jogo | Chance prevista | Viraram gol |
|---|---|---|---|
| 0 a 3 m | 0,2 | 63% | 70% |
| 3 a 6 m | 1,8 | 29% | 33% |
| 6 a 9 m | 4,9 | 11% | 12% |
| 9 a 12 m | 4,1 | 4% | 2% |
| 12 a 15 m | 2,7 | 0% | 0,1% |

Metade dos chutes sai de mais de 9 m e quase nunca vira gol. É efeito da preferência por chutar e da regra dos 13 m.

### Chutão

- Só entra na lista com um adversário a menos de 2,5 m e longe do gol adversário. A nota é baixa (−9,0), então ele só sai quando tudo o mais parece pior.
- O jogador compara cinco direções: em frente, duas diagonais e duas quase de lado. Em cada uma, imagina nove bolas, mais tortas ou mais fortes, e fica com a direção que rende mais.
- A força parte de 17 m/s, com erro típico de 20% a 35%, conforme o Passe.

| Em 10 m, com tudo 10 | Desvio típico |
|---|---|
| Passe | 1,2 m |
| Chutão | 4,8 m |

Quase não acontece: menos de uma vez a cada 30 jogos. O time fica com a bola em cerca de 31% das vezes.

### Goleiro

Alcance ao saltar para o lado, sem contar a corrida antes do salto, em um chute com Finalização 10. O máximo é 2,8 m:

| Reflexo | Chute de 1,5 m | Chute de 6 m | Chute de 10 m |
|---|---|---|---|
| **1** | 0,6 m | 0,7 m | 0,9 m |
| **2** | 0,6 m | 0,7 m | 1,0 m |
| **3** | 0,6 m | 0,8 m | 1,1 m |
| **4** | 0,6 m | 0,8 m | 1,4 m |
| **5** | 0,6 m | 0,8 m | 1,6 m |
| **6** | 0,6 m | 0,8 m | 1,9 m |
| **7** | 0,6 m | 0,9 m | 2,2 m |
| **8** | 0,6 m | 0,9 m | 2,4 m |
| **9** | 0,6 m | 1,0 m | 2,7 m |
| **10** | 0,6 m | 1,1 m | 2,8 m |
| **11** | 0,6 m | 1,4 m | 2,8 m |
| **12** | 0,7 m | 1,6 m | 2,8 m |
| **13** | 0,7 m | 1,9 m | 2,8 m |
| **14** | 0,7 m | 2,2 m | 2,8 m |
| **15** | 0,7 m | 2,4 m | 2,8 m |
| **16** | 0,7 m | 2,7 m | 2,8 m |
| **17** | 0,8 m | 2,8 m | 2,8 m |
| **18** | 0,8 m | 2,8 m | 2,8 m |
| **19** | 0,8 m | 2,8 m | 2,8 m |
| **20** | 0,8 m | 2,8 m | 2,8 m |

**Aqui há pontos sem efeito.** Em chutes de 10 m, o alcance para de subir no nível 10. Em chutes de 6 m, quase não sobe até o 9 e para no 17. Em chutes de 1,5 m, o Reflexo quase não muda o alcance.

## O que os jogadores fazem sem a bola

**No ataque**
- Procuram o melhor de nove lugares em volta da posição tática. Só trocam de lugar se outro valer bem mais.
- Até dois por time disparam para uma área aberta que alcançam antes dos adversários. A corrida dura até 2 segundos, com 5 de descanso. O fixo não corre.
- Quem vai receber controla o passo para chegar junto com a bola.

**Na defesa**
- O defensor que chega primeiro vai na bola: dá o bote a menos de 28 m do próprio gol e, mais longe, só cerca a 5 m.
- Os outros marcam um adversário cada e acompanham quem corre.
- Com a bola a menos de 25 m do gol, voltam até a linha dela. A menos de 22 m, o mais recuado larga o seu homem e faz a cobertura.

**O goleiro**
- Fecha o ângulo, até 3 m à frente do gol, e sai nos pés de quem conduz a menos de 6 m.
- Na reposição, espera um passe com 90% de chance por até 4 segundos.

## Resultados dos últimos testes

### Como os testes funcionam

A cada mudança de regra, o simulador joga milhares de partidas e confere três coisas:

- **Funcionamento:** o mesmo sorteio gera o mesmo jogo, nenhum lado é favorecido e a bola não fica esquecida.
- **Atributos:** um time com 15 enfrenta outro com 10. Cada atributo precisa ajudar a vencer, e nenhum pode passar de 3 vezes a média dos outros.
- **Defeitos encontrados assistindo:** a maioria virou regra fixa, para avisar se voltar.

Uma conferência curta serve só para achar defeitos. Com 200 jogos, o Drible deu 2,6 vezes a média dos outros; com 1.000, na mesma versão, deu 2,3.

### Jogo médio, times iguais

Por jogo de 5 minutos, somando os dois times:

| | Protótipo | LNF 2024 |
|---|---|---|
| Gols | 1,82 | 0,62 |
| Chutes | 16,5 | 9,4 |
| No alvo | 6,4 (39%) | 3,6 (38%) |
| Chutes que viram gol | 11% | 7% |
| Passes | 82 (86% certos) | não medido |
| Passes enfiados | 39 (83% certos) | não medido |
| Corridas para área aberta | 143 | não medido |
| Disputas de bola | 43 | não medido |
| Escanteios | 3,1 | não medido |

A LNF vem das tabelas oficiais dos times em 304 jogos, convertidas para 5 minutos. Os números do protótipo vêm de 3.000 jogos.

### Resultado após cada modificação

Médias por jogo de 5 minutos, com times iguais. "Mais forte" compara o atributo que mais pesa com a média dos outros:

| # | Modificação | Gols | Chutes | Passes certos | Mais forte | Regras |
|---|---|---|---|---|---|---|
| 1 | Primeira versão | 6,45 | 14,4 | 69% | Físico, sem limite ainda | Passaram |
| 2 | Defesa e peso dos atributos | 1,76 | 6,1 | 71% | Drible 1,7 | Passaram |
| 3 | Resultado não depende do passo de cálculo | 1,47 | 5,1 | 77% | Drible 2,2 | Passaram |
| 4 | Goleiro não recebe devolução | 1,46 | 6,1 | 71% | Drible 2,2 | Passaram |
| 5 | Jogador não troca de destino toda hora | 1,41 | 5,8 | 72% | Drible 2,4 | Passaram na repetição |
| 6 | Conduzir e dominar andando | 3,30 | 10,4 | 70% | Físico 3,1 | **Falhou** |
| 7 | Drible define a velocidade com a bola | 2,32 | 9,2 | 69% | Físico 2,0 | Passaram |
| 8 | Pontaria pior e goleiro melhor | 0,87 | 6,6 | 73% | Físico 2,1 | Passaram |
| 9 | Defesa volta para trás da bola | 0,83 | 5,6 | 74% | Drible 2,1 | Passaram |
| 10 | Chute sempre permitido até 13 m | 0,62 | 8,6 | 74% | Drible 2,0 | **Falhou** |
| 11 | Passe enfiado e corridas | 0,77 | 8,7 | 81% | Físico 1,6 | Passaram |
| 12 | Dominar para qualquer direção | 1,16 | 10,1 | 82% | Drible 2,2 | Passaram na repetição |
| 13 | Quem vai na bola não passa do ponto | 1,39 | 11,0 | 85% | Drible 2,5 | Passaram, no limite |
| 14 | Chutão pelo Passe e níveis de 1 a 20 | 1,28 | 11,4 | 84% | Drible 2,5 | Passaram, no limite |
| 15 | Conduzir com a frente vazia (alternativa D) | 1,15 | 12,3 | 88% | Drible 2,3 | Passaram |
| 16 | Sorteio próprio para cada partida da página | 1,15 | 12,3 | 88% | Drible 2,3 | Passaram |
| 17 | Freio mais forte, igual para todos | 0,42 | 6,8 | 88% | Drible 2,7 | **Falhou** |
| 18 | Defesa recua menos e pontaria um pouco melhor | 0,65 | 9,1 | 87% | Drible 2,2 | Passaram |
| 19 | Campo livre, desarme pela direção e domínio mais rápido | 1,43 | 13,7 | 89% | Drible 2,1 | Passaram, com o limite em 3 |

| 20 | Rebatida, falha do goleiro e força do chute | 1,41 | 13,3 | – | – | Só as novas |
| 21 | Chute à queima-roupa | 1,74 | 14,5 | 89% | Drible 2,1 | Só as novas |
| 22 | Escanteio, relógio parado e tiro de meta | 1,82 | 16,5 | 86% | Drible 2,0 | Passaram |

Esses gols vêm da conferência de cada etapa e oscilam um pouco. A última coluna usa o limite de cada época: 2,5 até a etapa 18 e 3 a partir da 19.

O que falhou, e como foi resolvido:

- **Etapa 6:** conduzir ficou fácil demais, e o Físico dominou o jogo. A etapa 7 resolveu.
- **Etapa 10:** o Passe deixou de ajudar a vencer (saldo 0,00). A etapa 11 resolveu, e hoje ele vale +0,13.
- **Etapas 5 e 12:** Passe e Mentalidade ficaram fracos demais na primeira medição. Com mais jogos, os dois passaram por pouco (+0,06).
- **Etapa 17:** todos passaram a virar mais rápido, a marcação colou e o Drible ficou forte demais. A etapa 18 resolveu.

O limite era 2,5 até a etapa 18. Na 19, a medição rápida deu 2,5, bem no limite, e você decidiu subi-lo para 3 e manter o jogo como estava.

### Vantagem de cada atributo

Um **time inteiro** com 15 contra um com 10 naquele atributo, e tudo o mais igual a 10:

| Atributo | Saldo de gols em 5 min | Vitória / empate / derrota em 40 min (etapa 19) | Placar médio em 40 min (etapa 19) |
|---|---|---|---|
| Drible | +0,45 ± 0,03 | 80 / 5 / 15% | 8,5 a 5,4 |
| Finalização | +0,40 ± 0,03 | 68 / 8 / 25% | 7,9 a 6,1 |
| Físico | +0,27 ± 0,03 | 64 / 13 / 23% | 6,8 a 5,1 |
| Reflexo | +0,25 ± 0,02 | 55 / 14 / 31% | 5,8 a 4,8 |
| Defesa | +0,21 ± 0,02 | 55 / 12 / 33% | 6,1 a 5,1 |
| Inteligência | +0,17 ± 0,02 | 58 / 11 / 31% | 6,6 a 5,4 |
| Passe | +0,13 ± 0,01 | 51 / 17 / 32% | 6,5 a 5,8 |
| Posicionamento | +0,13 ± 0,03 | 59 / 14 / 27% | 5,8 a 4,5 |

A mesma comparação com **15 contra 1**, em 40 minutos **(etapa 19)**:

| Atributo | Vitória / empate / derrota | Placar médio |
|---|---|---|
| Drible | 99 / 1 / 0% | 9,9 a 2,5 |
| Físico | 88 / 6 / 7% | 8,3 a 3,8 |
| Defesa | 86 / 3 / 11% | 8,0 a 4,4 |
| Posicionamento | 85 / 6 / 8% | 8,5 a 4,4 |
| Finalização | 83 / 8 / 9% | 7,6 a 4,1 |
| Inteligência | 82 / 10 / 8% | 7,7 a 3,9 |
| Passe | 79 / 8 / 13% | 7,3 a 4,1 |
| Reflexo | 52 / 11 / 37% | 5,5 a 4,9 |

Os testes de 40 minutos usam 240 jogos: diferenças de até uns 6 pontos nas porcentagens podem ser acaso.

### Drible e Passe em detalhe

Em 5 minutos **(etapa 19)**:

| Caso | Vitória / empate / derrota | O que muda no jogo |
|---|---|---|
| Time com Drible 15 × 10 | 44 / 33 / 23% | Ganha 67% das disputas, contra 59% |
| Time com Drible 15 × 1 | 62 / 29 / 9% | Ganha 67% das disputas, contra 45% |
| Time com Drible 20 × 10 | 64 / 24 / 13% | Ganha 73% das disputas, contra 59% |
| Só um ala com Drible 15 | 34 / 38 / 28% | Saldo de +0,10 gol |
| Time com Passe 15 × 10 | 34 / 37 / 29% | Enfiados: 90% certos, contra 88% |
| Time com Passe 15 × 1 | 42 / 39 / 19% | Enfiados: 90% certos, contra 82% |
| Time com Passe 20 × 10 | 39 / 34 / 27% | Enfiados: 90% certos, contra 88% |
| Só um ala com Passe 15 | 32 / 37 / 31% | Saldo de +0,03 gol |

### Regras conferidas

As 49 passaram na última conferência completa, em 25/12/2026. As principais, fora as [12 da rebatida e da bola fora](#regras-da-rebatida-e-da-bola-fora):

| Regra | Resultado |
|---|---|
| Times iguais não têm lado favorecido | Saldo 0,04 ± 0,02 em 1.000 jogos; 0,01 ± 0,01 em outros 20.000 |
| Todo atributo ajuda a vencer | Os que menos ajudam são Passe e Posicionamento |
| Cada ponto, de 1 a 20, muda todas as medidas | Conferido nos 19 aumentos |
| Chutão é muito menos preciso que o passe | 4,6 m contra 1,2 m, em 10 m |
| Nenhum atributo vale mais que 3 vezes a média dos outros | Drible: 2,0 |
| Com campo livre até o gol, quase sempre conduzem | 93% das decisões; sem a regra, 75% |
| Desarme por trás é mais difícil que de lado, e de lado mais que de frente | Toma a bola em 32%, 51% e 66% |
| Quem perde o bote espera para dar outro | Menor intervalo: 1,00 s |
| Quem recebe um passe decide em até 1 segundo | Nenhum passa disso; antes, 64% passavam |
| Com a frente livre, dominam mais para a frente | 69% frente, 18% lado, 12% trás |
| Com a frente vazia, conduzem para a frente mais do que tocam | 86% contra 10% |
| Quem está na linha da bola não foge dela | 0,7 vez por jogo; sem a regra, 2,0 |
| Quem perde o lance não vai parar longe | Passe perdido: 3,4 m; bote errado: 1,0 m. Com o freio antigo, 6,4 e 2,9 m |
| O tempo previsto para chegar à bola bate com a corrida | Maior diferença: 0,004 s |
| A chance prevista combina com o que acontece | Passe: 96% previsto, 91% real. Chute: 28% e 27% |
| As partidas da página começam diferentes | 4 inícios diferentes em 4 partidas |
| Passo de cálculo menor não muda o resultado | 1% de diferença nos gols |

## Rebatida, escanteio e relógio parado

As etapas 20 a 22 do histórico. O desenho completo está em [Rebatida, escanteio e relógio parado](superpowers/specs/2026-12-25-rebatida-escanteio-relogio-design.md).

### O que mudou

| | Antes | Agora |
|---|---|---|
| Defesas em que o goleiro rebate | 24% | 75% |
| Bola pela linha de fundo | Volta sempre com o goleiro | Tiro de meta ou escanteio |
| Relógio | 5 minutos corridos | Para em toda bola fora |
| Força do chute | Igual para todos | Depende da Finalização |
| Alcance do goleiro no instante do chute | 1 m para cada lado | 0,6 m, e leva pelo menos 0,25 s para esticar |

### Rebatida

- **Segurar:** só bola que passa a menos de 1,2 m do corpo. A chance é de 55% no meio do corpo e cai até zero em 1,2 m. Chute mais forte é mais difícil de segurar.
- **Rebater:** no meio do corpo, a bola volta para a frente com 35% da velocidade. Entre o meio e a ponta, sai para o lado. Na ponta dos dedos, segue para a linha de fundo com até 70%. Um pequeno sorteio, a variação da mão, evita rebotes sempre iguais.
- **Jogador de linha que bloqueia:** usa a mesma conta, mas nunca segura a bola.
- **Falha do goleiro:** é o único jeito de uma rebatida entrar direto no gol. O gol conta para quem chutou.

### Força do chute, pontaria e falha, nível a nível

O desvio é o típico em 10 m. A falha é a chance por rebatida:

| Nível | Finalização: força | Finalização: desvio | Reflexo: falha |
|---|---|---|---|
| **1** | 16,0 m/s | 3,20 m | 0,50% |
| **2** | 16,4 m/s | 3,07 m | 0,48% |
| **3** | 16,8 m/s | 2,94 m | 0,46% |
| **4** | 17,3 m/s | 2,81 m | 0,44% |
| **5** | 17,7 m/s | 2,68 m | 0,42% |
| **6** | 18,1 m/s | 2,56 m | 0,39% |
| **7** | 18,5 m/s | 2,43 m | 0,37% |
| **8** | 18,9 m/s | 2,30 m | 0,35% |
| **9** | 19,4 m/s | 2,17 m | 0,33% |
| **10** | 19,8 m/s | 2,04 m | 0,31% |
| **11** | 20,2 m/s | 1,88 m | 0,29% |
| **12** | 20,6 m/s | 1,72 m | 0,27% |
| **13** | 21,1 m/s | 1,57 m | 0,25% |
| **14** | 21,5 m/s | 1,41 m | 0,23% |
| **15** | 21,9 m/s | 1,25 m | 0,21% |
| **16** | 22,3 m/s | 1,17 m | 0,18% |
| **17** | 22,7 m/s | 1,09 m | 0,16% |
| **18** | 23,2 m/s | 1,01 m | 0,14% |
| **19** | 23,6 m/s | 0,93 m | 0,12% |
| **20** | 24,0 m/s | 0,85 m | 0,10% |

A pontaria melhora mais depressa entre 10 e 15. Em linha reta, o nível 20 quase não errava e valia muito mais do que o 15.

### Chute à queima-roupa: corrigido

Você apontou o momento `T1-J1-0:52.79-1089`: o 5 laranja, a 1,2 m do goleiro, tinha 0% de chance. **A causa:** o goleiro cobria 1 m para cada lado na hora, e tão perto isso tampava o gol inteiro. Agora ele parte de 0,6 m e precisa de tempo para esticar o corpo. A chance desse chute passou para cerca de 45%.

### Bola fora

O relógio para no instante em que a bola sai e volta assim:

| Situação | Quem repõe | Quando o relógio volta |
|---|---|---|
| Lateral | O jogador mais perto, do outro time | Quando ele pega a bola |
| Tiro de meta: último toque do ataque | O goleiro, que busca a bola 2 m atrás da linha e volta para a frente do gol | Quando ele está de volta e todos estão na formação original |
| Escanteio: último toque da defesa | O ala daquele lado, que busca a bola e a leva ao canto | Na cobrança |

- No tiro de meta e no escanteio, a espera máxima é de 8 segundos. A bola nunca volta sem quem foi buscá-la.
- O relógio fica parado por 45 segundos em média, somando o jogo todo.

### Escanteio

| Quem ataca | Lugar | Quem o marca |
|---|---|---|
| Ala do lado do escanteio | No canto, com a bola | O ala mais perto, a 5,5 m |
| Pivô | 2 m à frente da 1ª trave | O fixo |
| Outro ala | 2 m à frente da 2ª trave | O outro ala |
| Fixo | 3 m depois do meio | O pivô, pronto para o contra-ataque |

- Os marcadores ficam do lado do gol e um pouco para o lado da bola. O goleiro fica na linha, mais perto da 1ª trave.
- Quem cobra só pode passar, e só toca de novo na bola depois de outro jogador.
- O valor de receber um escanteio é medido à parte (9,7 centésimos de gol). Misturado com o resto, ensinava os jogadores a evitar o passe para a área no jogo aberto.

### Conta do passe perto da linha: corrigida

O jogador achava que quase todo passe dado a menos de 1 m de uma linha sairia do campo, e dava a ele 5% de chance. Atrapalhava o escanteio e também o jogo normal, perto das laterais.

### Resultados

Por jogo de 5 minutos, times iguais:

| | Protótipo | Futsal real |
|---|---|---|
| Gols | 1,82 | 0,62 (LNF) |
| Chutes | 16,5 | 9,4 (LNF) |
| Defesas rebatidas | 73 a 75% | [71 a 76%](https://pdfs.semanticscholar.org/c85c/0a85eaa3e6ed9fd6c95b6d7dea3716cdcb66.pdf) |
| Escanteios | 3,1 | [cerca de 2,3](https://www.fifatrainingcentre.com/en/game/tournaments/fifa-futsal-world-cup/corners.php) |
| Escanteios que viram gol | 2,8% | 3,1% |

O peso de cada atributo está em [Vantagem de cada atributo](#vantagem-de-cada-atributo). O Reflexo quase dobrou, de +0,13 para +0,25, e o Posicionamento caiu de +0,20 para +0,13.

### Regras da rebatida e da bola fora

Na conferência completa, em 25/12/2026, passaram as 9 regras do passe e as 49 do 5×5: as 37 que já existiam e 12 novas. As novas:

| Regra | Resultado |
|---|---|
| O goleiro rebate a maioria das bolas | 75% de 7,9 por jogo; em outros 3.000 jogos, 73% |
| Bola em cheio volta, e na ponta dos dedos segue | Volta com 35% da velocidade; segue com 70% |
| À queima-roupa, o goleiro não tampa o gol inteiro | Chance de 48, 47 e 44% com Reflexo 1, 10 e 20; sem a regra, 0% |
| Chute forte é mais difícil de segurar | Rebate 67, 75 e 82% com Finalização 1, 10 e 20 |
| O goleiro falha na medida do Reflexo | 0,50, 0,31 e 0,10% com Reflexo 1, 10 e 20 |
| Rebatida só entra direto por falha do goleiro | Nenhuma das outras 7.105 entrou |
| Saem tantos escanteios quanto no futsal | 3,1 por jogo |
| Escanteio só com último toque da defesa, cobrado pelo ala do lado | Nenhum erro em 3.144 escanteios e 4.816 tiros de meta |
| Alguém busca a bola atrás da linha de fundo | Sempre |
| A bola só volta com todos nos lugares, ou depois da espera | Nenhuma exceção em 7.959 |
| Na cobrança, a defesa fica longe, e quem cobra só passa, uma vez | Nenhuma exceção em 3.143 |
| O relógio para com a bola fora, e todo jogo tem 5 minutos | Nenhuma exceção em 1.000 jogos |

### O que ainda pode melhorar

- **Escanteio pouco variado:** cerca de 75% das cobranças vão para a 1ª trave, e o recuado quase nunca recebe. Você decidiu deixar assim por enquanto.
- **Gols em alta:** 1,82 por jogo, quase o triplo da LNF. Você aprovou ficar acima da média.
- **Drible com nível 20:** medido antes do escanteio, valia cerca de 3,1 vezes a média dos outros. A regra só confere o nível 15.

## O que vale analisar

1. **A diferença entre 10 e 15 é pequena em cada lance.** Com 15 contra 10, o time ganha 66% das disputas em vez de 58% e acerta 86% dos passes enfiados em vez de 83%. O efeito só aparece somando um jogo inteiro.
2. **O Passe rende acima de 15.** Contra um time com 10, o saldo é de +0,13 gol com Passe 15 e chegava a +0,21 com Passe 20 na etapa 19.
3. **O Drible é o atributo mais forte.** Vale 2 vezes a média dos outros, e o limite é 3. Ele agora pesa na disputa, na velocidade e na vontade de conduzir. Aumentar só ele quebra a regra de equilíbrio; os outros precisam subir junto.
4. **Reflexo e Posicionamento só valem para o goleiro.** Para os outros quatro, são pontos sem efeito. **E o Reflexo quase não contava abaixo de 10, na etapa 19:** um goleiro 15 rendia quase o mesmo contra um 10 e contra um 1, porque a maioria dos gols sai de perto, onde só um Reflexo alto dá tempo de saltar.
5. **A Defesa só vale no bote.** Quem intercepta um passe é quem chega primeiro, não o melhor defensor.
6. **A Inteligência só vale com a bola.** Ela não melhora a marcação nem as corridas.
7. **Quase metade dos passes é enfiada.** São 39 de 82, e cerca de um terço deles tem menos de 10 m.
8. **O campo é maior que o do futsal.** Tem 50 × 32 m, contra os 40 × 20 m usuais. Isso dá mais espaço para correr e enfiar.
9. **Os gols estão em quase o triplo da LNF:** 1,82 contra 0,62 em 5 minutos. Você aprovou ficar acima da média. Se achar demais, dá para baixar pela pontaria ou pelo goleiro, sem mexer na condução.
10. **Muitos chutes saem de longe:** a distância média é de 8,8 m. O time chega conduzindo à zona dos 13 m e chuta dali, com chance quase zero.

### Condução e desarme pela direção

Você apontou o momento `T1-J1-1:59.99-2d39`: sem ninguém à frente nem à esquerda, o 5 azul não via vantagem em conduzir. Havia três causas:

1. **O desarme não tinha direção.** Um marcador 2,6 m atrás dele contava com os mesmos 55% de chance de um que viesse de frente.
2. **O campo livre não era reconhecido** quando havia um adversário longe, mas perto da linha até o gol.
3. **A preferência por conduzir era fixa,** sem olhar o espaço nem o Drible.

Depois, em `T1-J1-2:33.44-f41e`, o 2 laranja demorou 1,07 s para dominar um passe torto e perdeu a hora de enfiar a bola para o 5 laranja. Isso acontecia com 62% de quem recebia um passe.

O que está aplicado:

- **Desarme pela direção:** por trás, a chance cai pela metade; de frente, sobe um quinto.
- **Preferência por conduzir** conforme o espaço livre e o Drible, no lugar dos 2 pontos fixos.
- **Campo livre até o gol:** conduz mais rápido, de 75% a 99% da velocidade máxima.
- **Nota da condução:** conta a corrida toda, e não só os primeiros 4 m.
- **Domínio:** o passe torto atrasa no máximo 0,25 s, em vez de 0,5 s.
- **Disputa:** cada ponto de diferença entre Defesa e Drible vale 2 pontos percentuais, em vez de 3, para o Drible não dominar.

O preço foram mais gols (de 0,68 para 1,43 por jogo), mais chutes e menos passes.

### Freada: corrigida

Você notou que, ao não alcançar um passe ou errar um desarme, o jogador ia parar longe demais da bola. **A causa:** ele freava com a mesma força com que arrancava, e da velocidade máxima levava 6,6 m para parar.

Você pediu um freio mais forte e igual para todos. Testei três caminhos em cópia, antes de medir de novo quanto vale cada jogada:

| | Como era | **A. O tempo todo** | B. Só por 1 s, ao perder o lance | C. B + desistir antes da bola perdida |
|---|---|---|---|---|
| Passe perdido: ainda anda | 7,0 m | 4,3 m | 4,4 m | 4,3 m |
| Bote errado: ainda anda | 3,9 m | 1,9 m | 2,0 m | 1,9 m |
| Gols | 1,13 | 0,49 | 0,80 | 0,72 |
| Chutes | 12,3 | 7,1 | 10,0 | 9,6 |
| Disputas de bola | 23 | 40 | 29 | 19 |

Aqui a distância inclui o tempo até o jogador perceber que perdeu a bola. Na regra da conferência ela é menor, porque conta só depois disso.

Você escolheu o A, com marcação mais colada. Sozinho, ele deixou o Drible acima do limite (2,7) e baixou os gols para 0,42. Dois ajustes resolveram, e já estão aplicados:

- **Defesa recua menos:** antes, com a bola a menos de 40 m do gol, todos voltavam até 3 m atrás dela. Agora voltam só a menos de 25 m, e até a linha da bola.
- **Pontaria um pouco melhor:** o desvio típico do chute, em 10 m e com Finalização 10, caiu de 2,44 m para 2,04 m.

### Tocar com a frente vazia: corrigido

Você apontou o momento `T5-J1-3:02.50-e377`: o 4 laranja, com a frente vazia, tentou um passe enfiado para trás e perdeu a bola. Repeti o lance 20 mil vezes com cada escolha:

| Opção | Chance prevista | Ainda com o time 0,75 s depois |
|---|---|---|
| Tocar para trás, a escolhida | 75% | 15% |
| Conduzir para a frente | 44% | 44% |

Havia três causas:

1. **A conta do passe tratava o marcador como parado enquanto ele reagia.** O 3 azul vinha a 7 m/s e andou quase 2 m nesse tempo.
2. **Conduzir parecia mais arriscado do que era.** Com a frente vazia e ninguém a 4 m, o jogo previa 83% de chance de manter a bola; o real era 98%.
3. **Conduzir só é valorizado até 4 m à frente, e um passe avança uns 10 m.** Por isso o toque quase sempre prometia mais.

Você escolheu a alternativa D, que já está aplicada: corrige as duas primeiras causas e deu 2 pontos fixos de preferência por conduzir para a frente. Hoje essa preferência depende do espaço e do Drible. Os testes de comparação, com 2.000 jogos cada:

| Alternativa | Toca com a frente vazia | Conduz para a frente | Gols | Chutes | Passes |
|---|---|---|---|---|---|
| Como era | 49% | 34% | 1,37 | 11,6 | 128 |
| A. Corrigir as duas contas | 43% | 34% | 1,26 | 10,9 | 120 |
| B. A + correr mais com a bola em caminho livre | 38% | 39% | 1,43 | 11,4 | 116 |
| C. A + desarme por trás mais difícil | 33% | 45% | 1,16 | 10,4 | 112 |
| **D. A + preferência por conduzir** | 22% | 71% | 1,09 | 12,6 | 97 |

Tocar e conduzir com a frente vazia rendem quase o mesmo em gols. Conduzir mais é, em boa parte, uma escolha de estilo.

### Variedade das partidas

Você notou que as 5 partidas da página começavam iguais: passe do 5 laranja para o 3 laranja e roubo do 5 azul. **Era defeito, e está corrigido:** todas usavam o mesmo sorteio. Agora cada uma tem o seu, e uma regra confere isso.

Mesmo com sorteios diferentes, as aberturas se parecem. Em 2.000 partidas, também antes da mudança na freada:

| Primeiros lances | A abertura mais comum aparece em |
|---|---|
| 1 | 43% das partidas |
| 2 | 13% |
| 3 | 4% |
| 5 | menos de 1% |

O primeiro passe vai do pivô para um dos alas em 86% das vezes, por três motivos: todos saem sempre do mesmo lugar, todos os jogadores são iguais e só existe uma formação, o losango (1-2-1).

Alternativas testadas em cópia, com 2.000 partidas cada, antes da mudança na freada. **Nenhuma foi aplicada:**

| Alternativa | Duas partidas com os mesmos 2 primeiros lances | Variação de passes entre partidas | Gols |
|---|---|---|---|
| Como está | 7,3% | ± 5,5 | 1,11 |
| A. Lugar de cada um na saída varia uns 2 m | 6,1% | ± 5,6 | 1,12 |
| B. Três formações: 1-2-1, 2-2 e 3-1 | 5,6% | ± 5,7 | 1,05 |
| C. Jogadores com atributos variados (10 ± 3) | 6,7% | ± 6,5 | 1,19 |
| D. Estilo próprio: um chuta mais, outro conduz mais | 6,5% | ± 7,2 | 1,26 |
| **E. Todas juntas (recomendada)** | 4,0% | ± 8,0 | 1,26 |

A e B mudam mais o começo da partida; C e D mudam mais o jeito de jogar. Os testes de equilíbrio continuariam com times iguais, para medir cada atributo sem misturar efeitos.

### Proposta em espera

Você pediu para não aplicar por enquanto. Os números de passe são metas, ainda não testadas:

| | Hoje: 10 / 15 / 20 | Proposta: 10 / 15 / 20 |
|---|---|---|
| Ganhar a disputa contra Defesa 10, de lado | 45 / 55 / 65% | 45 / 68 / 90% |
| Acerto do passe enfiado | 88 / 90 / 90% | 65 / 80 / 90% |
| Alcance do passe enfiado | igual para todos | curto / médio / longo |

Os outros seis atributos também teriam o efeito aumentado, para o Drible não dominar.

### O que ainda não existe

Faltas, cartões, cansaço, substituições, bola aérea, jogadas ensaiadas de escanteio, táticas diferentes, posição improvisada e ligação com o jogo principal.

## Onde mexer

| O quê | Onde |
|---|---|
| Todos os números | `tools/prototipo/AjustesJogo.cs` |
| Notas e chances | `tools/prototipo/Decisao.cs` |
| Movimento, marcação e disputa | `tools/prototipo/Jogo.cs` |
| Testes e medições | `tools/prototipo/Medidas.cs` |

Para rodar todas as regras do 5×5:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/prototipo.ps1 conferir5 1000
```

Para refazer a página com as partidas:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/prototipo.ps1 pagina5
```
