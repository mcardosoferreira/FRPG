# Match engine nova (protótipo 5×5)

O que está definido até 25/12/2026 na engine em que os jogadores se movem de verdade pelo campo. Ela é um protótipo separado, em `tools/prototipo`, na branch `base-match-engine`. **O jogo ainda usa a engine antiga**, descrita em [engine-das-partidas.md](engine-das-partidas.md).

Os números valem para a versão de regras `4f3434c19fec4efb`. Qualquer mudança de regra muda os resultados.

## Em resumo

- Dois times de cinco (goleiro, fixo, dois alas e pivô) jogam **5 minutos corridos**.
- Quem tem a bola compara todas as opções (passar, enfiar, conduzir, chutar, afastar), dá uma **nota em gols** a cada uma e escolhe a que parece melhor.
- O que acontece depois vem do movimento: a bola rola, os jogadores correm, e fica com ela quem a alcança. Só há sorteio no erro do toque, no erro de avaliação, na disputa de bola, na posição do goleiro, nos rebotes e em qual time dá a saída.
- São oito atributos, de 1 a 20. Com times iguais, saem em média **0,68 gol, 9 chutes e 92 passes** por jogo de 5 minutos.
- **Pontos para sua análise:** a diferença entre 10 e 15 aparece pouco em cada lance, vários atributos só valem em um momento do jogo, e mais da metade dos chutes sai de longe. Veja a [última seção](#o-que-vale-analisar).

## Estado atual

- **Testes:** as 32 regras do 5×5 e as 9 do protótipo de passe passaram na última conferência completa, em 25/12/2026.
- **Equilíbrio:** todos os atributos ajudam a vencer. O Drible é o mais forte, com 2,2 vezes a média dos outros (o limite é 2,5).
- **Realismo:** gols, chutes e pontaria estão perto da LNF. Mais da metade dos chutes ainda sai de longe.
- **Freada:** quem perde o lance para em cerca de metade da distância de antes ou menos. Veja [Freada: corrigida](#freada-corrigida).
- **Página:** 5 partidas, uma de cada tipo: times iguais e azul com Físico, Drible, Passe ou Inteligência 18.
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
| Chute | Preferência por chutar maior, para se aproximar da Liga Nacional de Futsal (LNF); chute sempre permitido a até 13 m do gol |
| Gols | Podem ficar acima da média da LNF, porque o jogo fica mais interessante |
| Passe enfiado | O passador lança quando acredita que o companheiro chega antes do defensor. Os companheiros correm para áreas abertas mesmo sem garantia de receber |
| Força do Passe | Entre os atributos mais fortes |
| Conta do passe | Medir melhor os defensores, melhorar quem recebe e contar o risco de a bola sair |
| Domínio | O jogador pode dominar para qualquer direção, sem recuar à toa |
| Freada | Freio mais forte, o tempo todo e igual para todos, sem depender de atributo |
| Defesa e pontaria | A defesa recua menos para trás da bola, e o chute fica um pouco mais preciso para todos. Compensa o freio, que tinha derrubado os gols |
| Evolução | Cada ponto de atributo, de 1 a 20, muda os valores. Não há degraus de 5 em 5 |
| Partidas de teste | Cinco na página, e elas precisam ser diferentes entre si |
| Diferença entre níveis | Um 15 deve ser bem superior a um 10, principalmente no drible e na bola enfiada. **Ainda não aplicado:** você pediu para esperar |

Os valores numéricos (metros, segundos, pesos) foram escolhas minhas, feitas para cumprir essas decisões e manter o equilíbrio. Todos podem mudar.

## Como o jogo anda

```mermaid
flowchart TD
    A[Jogador recebe a bola] --> B[Domina: 0,5 a 1 s, já andando]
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
    D -- chutar --> I[Gol, defesa, bloqueio ou fora]
```

- O campo tem 50 × 32 m, e o gol, 3,6 m.
- Os tempos de reação dos jogadores são estes:

| Situação | De quanto em quanto tempo |
|---|---|
| Sem a bola, escolher para onde ir | 0,25 s |
| Conduzindo sem ninguém por perto, reavaliar | 0,5 s |
| Conduzindo com um adversário a menos de 2,5 m, reavaliar | 0,25 s |
| Reagir a um passe ou chute dos outros | 0,25 s |
| Depois de receber, poder decidir | 0,5 s, e até 1 s se o passe veio torto |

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
| Condução | Para a frente, ganha **mais 2 pontos fixos** de preferência por conduzir |
| Nota vista | A nota com um erro sorteado, que depende da Inteligência |

Os 4, os 10 e os 2 pontos são escolhas de estilo, não medições. Servem para regular se o time toca, chuta ou conduz mais.

### Quanto rende cada situação

Em centésimos de gol, pela distância até o gol adversário:

| Situação | 3 m | 9 m | 15 m | 21 m | 27 m | 33 m | 39 m | 45 m | 51 m |
|---|---|---|---|---|---|---|---|---|---|
| Receber livre | 27,6 | 13,0 | 3,0 | 2,2 | 1,4 | −0,1 | −0,7 | −1,5 | −1,4 |
| Receber marcado | 30,1 | 6,2 | 2,3 | 1,6 | 0,7 | −1,0 | −1,8 | −2,3 | −1,5 |
| Conduzir livre | 22,6 | 10,2 | 4,8 | 3,1 | 0,8 | 0,0 | −0,6 | −1,2 | −1,3 |
| Conduzir marcado | 18,7 | 8,3 | 3,2 | 2,9 | 1,0 | −0,2 | −0,9 | −1,7 | −2,3 |
| Roubar a bola | 29,2 | 8,7 | 4,5 | 2,9 | 1,2 | −0,2 | −1,3 | −2,0 | −2,6 |

"Marcado" é ter um adversário a até 1,5 m; "livre", a mais de 4,5 m. Entre os dois, a conta mistura as linhas. Esses valores nunca são ajustados à mão: são medidos de novo a cada mudança de regra.

## Quando cada atributo é usado

| Atributo | Momento em que entra | Não influencia |
|---|---|---|
| **Passe** | Desvio e força de todo passe, inclusive a reposição do goleiro, e do **chutão**. Também a chance que o próprio jogador calcula antes de tocar | A qualidade de quem recebe |
| **Drible** | Disputa, quando tem a bola. Velocidade ao conduzir | O domínio da bola |
| **Defesa** | Disputa, quando tenta tomar a bola | Interceptar passes, marcar e se posicionar |
| **Finalização** | Desvio do chute e a chance que o jogador calcula | O chutão e a força do chute, igual para todos |
| **Físico** | Velocidade máxima e arrancada, com e sem a bola. Decide quem chega primeiro, inclusive nas interceptações | Cansaço, que não existe ainda |
| **Inteligência** | Tamanho do erro ao avaliar as opções, só com a bola | Correr, marcar e procurar espaço |
| **Reflexo** | Tempo que o **goleiro** demora para saltar no chute | Jogadores de linha |
| **Posicionamento** | Quanto o **goleiro** erra o lugar ideal. Também a disputa, quando ele sai nos pés do atacante | Jogadores de linha |

### O que cada nível vale

Todos os valores mudam em linha reta, ponto a ponto. "Desvio" e "erro" são típicos (desvio padrão): cerca de dois em cada três lances erram menos do que isso. Os desvios valem para uma bola de 10 m e dobram em 20 m.

**Com a bola.** A disputa é contra Defesa 10:

| Nível | Passe: desvio | Passe: força | Chutão: desvio | Chutão: força | Drible: velocidade com a bola | Drible: ganha a disputa | Finalização: desvio |
|---|---|---|---|---|---|---|---|
| **1** | 2,10 m | 16,0% | 5,5 m | 35% | 50,0% | 18% | 3,60 m |
| **2** | 1,99 m | 15,3% | 5,4 m | 34% | 50,5% | 21% | 3,43 m |
| **3** | 1,89 m | 14,5% | 5,2 m | 33% | 51,1% | 24% | 3,25 m |
| **4** | 1,78 m | 13,8% | 5,1 m | 33% | 51,6% | 27% | 3,08 m |
| **5** | 1,68 m | 13,1% | 5,0 m | 32% | 52,1% | 30% | 2,91 m |
| **6** | 1,57 m | 12,3% | 4,8 m | 31% | 52,6% | 33% | 2,73 m |
| **7** | 1,47 m | 11,6% | 4,7 m | 30% | 53,2% | 36% | 2,56 m |
| **8** | 1,36 m | 10,8% | 4,6 m | 29% | 53,7% | 39% | 2,38 m |
| **9** | 1,26 m | 10,1% | 4,4 m | 29% | 54,2% | 42% | 2,21 m |
| **10** | 1,15 m | 9,4% | 4,3 m | 28% | 54,7% | 45% | 2,04 m |
| **11** | 1,05 m | 8,6% | 4,2 m | 27% | 55,3% | 48% | 1,86 m |
| **12** | 0,94 m | 7,9% | 4,1 m | 26% | 55,8% | 51% | 1,69 m |
| **13** | 0,84 m | 7,2% | 3,9 m | 26% | 56,3% | 54% | 1,52 m |
| **14** | 0,73 m | 6,4% | 3,8 m | 25% | 56,8% | 57% | 1,34 m |
| **15** | 0,63 m | 5,7% | 3,7 m | 24% | 57,4% | 60% | 1,17 m |
| **16** | 0,52 m | 4,9% | 3,5 m | 23% | 57,9% | 63% | 0,99 m |
| **17** | 0,42 m | 4,2% | 3,4 m | 22% | 58,4% | 66% | 0,82 m |
| **18** | 0,31 m | 3,5% | 3,3 m | 22% | 58,9% | 69% | 0,65 m |
| **19** | 0,21 m | 2,7% | 3,1 m | 21% | 59,5% | 72% | 0,47 m |
| **20** | 0,10 m | 2,0% | 3,0 m | 20% | 60,0% | 75% | 0,30 m |

**Sem a bola, Inteligência e goleiro.** A disputa é contra Drible 10, e o erro na nota está em centésimos de gol:

| Nível | Defesa: toma a bola | Físico: velocidade | Físico: arrancada | Inteligência: erro na nota | Reflexo: tempo até saltar | Posicionamento: erro de lugar |
|---|---|---|---|---|---|---|
| **1** | 28% | 6,85 m/s | 3,80 m/s² | 4,00 | 0,55 s | 1,20 m |
| **2** | 31% | 6,91 m/s | 3,84 m/s² | 3,79 | 0,52 s | 1,14 m |
| **3** | 34% | 6,98 m/s | 3,89 m/s² | 3,59 | 0,49 s | 1,08 m |
| **4** | 37% | 7,04 m/s | 3,93 m/s² | 3,38 | 0,46 s | 1,03 m |
| **5** | 40% | 7,10 m/s | 3,98 m/s² | 3,18 | 0,43 s | 0,97 m |
| **6** | 43% | 7,17 m/s | 4,02 m/s² | 2,97 | 0,41 s | 0,91 m |
| **7** | 46% | 7,23 m/s | 4,07 m/s² | 2,77 | 0,38 s | 0,85 m |
| **8** | 49% | 7,29 m/s | 4,11 m/s² | 2,56 | 0,35 s | 0,79 m |
| **9** | 52% | 7,36 m/s | 4,16 m/s² | 2,36 | 0,32 s | 0,74 m |
| **10** | 55% | 7,42 m/s | 4,20 m/s² | 2,15 | 0,29 s | 0,68 m |
| **11** | 58% | 7,48 m/s | 4,25 m/s² | 1,95 | 0,26 s | 0,62 m |
| **12** | 61% | 7,54 m/s | 4,29 m/s² | 1,74 | 0,23 s | 0,56 m |
| **13** | 64% | 7,61 m/s | 4,34 m/s² | 1,54 | 0,20 s | 0,51 m |
| **14** | 67% | 7,67 m/s | 4,38 m/s² | 1,33 | 0,17 s | 0,45 m |
| **15** | 70% | 7,73 m/s | 4,43 m/s² | 1,13 | 0,14 s | 0,39 m |
| **16** | 73% | 7,80 m/s | 4,47 m/s² | 0,92 | 0,12 s | 0,33 m |
| **17** | 76% | 7,86 m/s | 4,52 m/s² | 0,72 | 0,09 s | 0,27 m |
| **18** | 79% | 7,92 m/s | 4,56 m/s² | 0,51 | 0,06 s | 0,22 m |
| **19** | 82% | 7,99 m/s | 4,61 m/s² | 0,31 | 0,03 s | 0,16 m |
| **20** | 85% | 8,05 m/s | 4,65 m/s² | 0,10 | 0,00 s | 0,10 m |

## Probabilidades

### Disputa de bola

> **chance de quem tem a bola = 45% + 3 pontos × (Drible − Defesa)**, sempre entre 5% e 95%

Cada ponto de diferença vale 3 pontos percentuais. Só a diferença importa: 12 contra 10 é igual a 17 contra 15.

| Drible − Defesa | −14 | −13 | −12 | −11 | −10 | −9 | −8 | −7 |
|---|---|---|---|---|---|---|---|---|
| Ganha a disputa | 5% | 6% | 9% | 12% | 15% | 18% | 21% | 24% |

| Drible − Defesa | −6 | −5 | −4 | −3 | −2 | −1 | 0 | +1 |
|---|---|---|---|---|---|---|---|---|
| Ganha a disputa | 27% | 30% | 33% | 36% | 39% | 42% | 45% | 48% |

| Drible − Defesa | +2 | +3 | +4 | +5 | +6 | +7 | +8 | +9 |
|---|---|---|---|---|---|---|---|---|
| Ganha a disputa | 51% | 54% | 57% | 60% | 63% | 66% | 69% | 72% |

| Drible − Defesa | +10 | +11 | +12 | +13 | +14 | +15 | +16 | +17 |
|---|---|---|---|---|---|---|---|---|
| Ganha a disputa | 75% | 78% | 81% | 84% | 87% | 90% | 93% | 95% |

Abaixo de −14 ou acima de +17, a chance não muda mais.

- A disputa acontece quando um marcador chega a 1,2 m de quem tem a bola.
- Quem perde fica 1 segundo parado. Quem ganha fica 0,5 segundo sem poder ser disputado.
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

O que aconteceu em 2.000 jogos, com todos em 10. A quantidade soma os dois times:

| Distância | No pé: por jogo | No pé: certos | Enfiado: por jogo | Enfiado: certos |
|---|---|---|---|---|
| 0 a 5 m | 5,6 | 97% | 1,4 | 95% |
| 5 a 10 m | 17,7 | 93% | 12,6 | 92% |
| 10 a 15 m | 14,5 | 87% | 14,0 | 86% |
| 15 a 20 m | 7,7 | 83% | 9,0 | 82% |
| 20 m ou mais | 3,4 | 76% | 5,7 | 73% |

**O enfiado não é mais difícil que o passe no pé.** Na mesma distância, os dois têm quase o mesmo acerto.

### Condução

O jogador examina oito direções e vê onde estará dali a 0,75 segundo. Só o adversário mais perigoso entra na conta, porque em tão pouco tempo há no máximo uma disputa.

Com a frente vazia, o que os jogadores escolhem:

| | Antes da preferência por conduzir | Agora |
|---|---|---|
| Conduzir para a frente | 36% | 71% |
| Tocar | 45% | 19% |
| Outra opção | 19% | 10% |

"Frente vazia" é não ter nenhum adversário nos 10 m à frente, em uma faixa de 4 m para cada lado, com o gol a mais de 13 m.

### Chute

A chance junta três partes: cair dentro do gol, passar pelo goleiro e passar pelos marcadores. O total é multiplicado por 75%, porque todos se mexem durante o chute.

| Distância | Chutes por jogo | Chance prevista | Viraram gol |
|---|---|---|---|
| 0 a 3 m | 0,05 | 62% | 69% |
| 3 a 6 m | 0,8 | 28% | 32% |
| 6 a 9 m | 2,6 | 12% | 11% |
| 9 a 12 m | 2,7 | 3% | 2% |
| 12 a 15 m | 3,0 | 0% | 0,2% |

Mais da metade dos chutes sai de mais de 9 m e quase nunca vira gol. É efeito da preferência por chutar e da regra dos 13 m.

### Chutão

- Só entra na lista com um adversário a menos de 2,5 m e longe do gol adversário. A nota é baixa (−8,2), então ele só sai quando tudo o mais parece pior.
- O jogador compara cinco direções: em frente, duas diagonais e duas quase de lado. Em cada uma, imagina nove bolas, mais tortas ou mais fortes, e fica com a direção que rende mais.
- A força parte de 17 m/s, com erro típico de 20% a 35%, conforme o Passe.

| Em 10 m, com tudo 10 | Desvio típico |
|---|---|
| Passe | 1,2 m |
| Chutão | 4,6 m |

Quase não acontece: menos de uma vez a cada 20 jogos. O time fica com a bola em 37% das vezes.

### Goleiro

Alcance ao saltar para o lado, sem contar a corrida antes do salto. O máximo é 2,8 m:

| Reflexo | Chute de 6 m | Chute de 10 m |
|---|---|---|
| **1** | 1,0 m | 1,0 m |
| **2** | 1,0 m | 1,0 m |
| **3** | 1,0 m | 1,3 m |
| **4** | 1,0 m | 1,5 m |
| **5** | 1,0 m | 1,8 m |
| **6** | 1,0 m | 2,0 m |
| **7** | 1,0 m | 2,3 m |
| **8** | 1,0 m | 2,6 m |
| **9** | 1,0 m | 2,8 m |
| **10** | 1,2 m | 2,8 m |
| **11** | 1,4 m | 2,8 m |
| **12** | 1,7 m | 2,8 m |
| **13** | 1,9 m | 2,8 m |
| **14** | 2,2 m | 2,8 m |
| **15** | 2,5 m | 2,8 m |
| **16** | 2,7 m | 2,8 m |
| **17** | 2,8 m | 2,8 m |
| **18** | 2,8 m | 2,8 m |
| **19** | 2,8 m | 2,8 m |
| **20** | 2,8 m | 2,8 m |

**Aqui há pontos sem efeito.** Em chutes de 10 m, o alcance para de subir no nível 9. Em chutes de 6 m, só começa a subir no 10.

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
- **Atributos:** um time com 15 enfrenta outro com 10. Cada atributo precisa ajudar a vencer, e nenhum pode passar de 2,5 vezes a média dos outros.
- **Defeitos encontrados assistindo:** a maioria virou regra fixa, para avisar se voltar.

Uma conferência curta serve só para achar defeitos. Com 200 jogos, o Drible deu 2,6 vezes a média dos outros; com 1.000, na mesma versão, deu 2,3.

### Jogo médio, times iguais

Por jogo de 5 minutos, somando os dois times:

| | Protótipo | LNF 2024 |
|---|---|---|
| Gols | 0,68 | 0,62 |
| Chutes | 9,1 | 9,4 |
| No alvo | 3,6 (40%) | 3,6 (38%) |
| Chutes que viram gol | 7% | 7% |
| Passes | 92 (87% certos) | não medido |
| Passes enfiados | 43 (85% certos) | não medido |
| Corridas para área aberta | 151 | não medido |
| Disputas de bola | 42,5 | não medido |

A LNF vem das tabelas oficiais dos times em 304 jogos, convertidas para 5 minutos. O número de gols vem de 4.000 jogos.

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

Esses gols vêm da conferência de cada etapa e oscilam um pouco. Por isso a versão atual aparece com 0,65 aqui e com 0,68 na medição de 4.000 jogos.

O que falhou, e como foi resolvido:

- **Etapa 6:** conduzir ficou fácil demais, e o Físico dominou o jogo. A etapa 7 resolveu.
- **Etapa 10:** o Passe deixou de ajudar a vencer (saldo 0,00). A etapa 11 resolveu, e hoje ele vale +0,09.
- **Etapas 5 e 12:** Passe e Mentalidade ficaram fracos demais na primeira medição. Com mais jogos, os dois passaram por pouco (+0,06).
- **Etapa 17:** todos passaram a virar mais rápido, a marcação colou e o Drible ficou forte demais. A etapa 18 resolveu.

O limite de 2,5 nunca foi afrouxado para uma mudança passar.

### Vantagem de cada atributo

Um **time inteiro** com 15 contra um com 10 naquele atributo, e tudo o mais igual a 10:

| Atributo | Saldo de gols em 5 min | Vitória / empate / derrota em 40 min | Placar médio em 40 min |
|---|---|---|---|
| Drible | +0,24 ± 0,02 | 69 / 13 / 18% | 4,0 a 2,2 |
| Finalização | +0,13 ± 0,02 | 58 / 15 / 27% | 3,8 a 2,7 |
| Posicionamento | +0,13 ± 0,02 | 57 / 19 / 24% | 2,6 a 1,8 |
| Defesa | +0,12 ± 0,01 | 60 / 15 / 25% | 3,1 a 2,1 |
| Inteligência | +0,11 ± 0,01 | 56 / 19 / 25% | 3,0 a 2,1 |
| Reflexo | +0,10 ± 0,01 | 59 / 17 / 24% | 2,6 a 1,7 |
| Passe | +0,09 ± 0,01 | 51 / 18 / 31% | 3,0 a 2,4 |
| Físico | +0,08 ± 0,02 | 48 / 19 / 33% | 3,1 a 2,5 |

A mesma comparação com **15 contra 1**, em 40 minutos:

| Atributo | Vitória / empate / derrota | Placar médio |
|---|---|---|
| Drible | 96 / 2 / 1% | 5,5 a 1,1 |
| Defesa | 92 / 5 / 2% | 5,5 a 1,4 |
| Posicionamento | 83 / 10 / 7% | 4,7 a 1,7 |
| Passe | 81 / 8 / 10% | 4,0 a 1,6 |
| Inteligência | 80 / 10 / 10% | 4,1 a 1,7 |
| Finalização | 76 / 14 / 10% | 3,8 a 1,6 |
| Reflexo | 76 / 11 / 13% | 3,6 a 1,6 |
| Físico | 74 / 12 / 14% | 3,7 a 1,9 |

Os testes de 40 minutos usam 240 jogos: diferenças de até uns 6 pontos nas porcentagens podem ser acaso.

### Drible e Passe em detalhe

Em 5 minutos:

| Caso | Vitória / empate / derrota | O que muda no jogo |
|---|---|---|
| Time com Drible 15 × 10 | 33 / 50 / 17% | Ganha 60% das disputas, contra 45% |
| Time com Drible 15 × 1 | 43 / 51 / 6% | Ganha 60% das disputas, contra 18% |
| Time com Drible 20 × 10 | 59 / 34 / 7% | Ganha 75% das disputas, contra 45% |
| Só um ala com Drible 15 | 25 / 55 / 20% | Saldo de +0,06 gol |
| Time com Passe 15 × 10 | 24 / 57 / 19% | Enfiados: 88% certos, contra 85% |
| Time com Passe 15 × 1 | 33 / 54 / 13% | Enfiados: 87% certos, contra 79% |
| Time com Passe 20 × 10 | 30 / 54 / 16% | Enfiados: 89% certos, contra 85% |
| Só um ala com Passe 15 | 22 / 57 / 21% | Saldo de +0,02 gol |

### Regras conferidas

As 32 passaram na última conferência completa. As principais:

| Regra | Resultado |
|---|---|
| Times iguais não têm lado favorecido | Saldo 0,00 ± 0,01 |
| Todo atributo ajuda a vencer | O que menos ajuda é o Físico |
| Cada ponto, de 1 a 20, muda todas as medidas | Conferido nos 19 aumentos |
| Chutão é muito menos preciso que o passe | 4,6 m contra 1,2 m, em 10 m |
| Nenhum atributo vale mais que 2,5 vezes a média dos outros | Drible: 2,2 |
| Com a frente livre, dominam mais para a frente | 67% frente, 19% lado, 14% trás |
| Com a frente vazia, conduzem para a frente mais do que tocam | 71% contra 19% |
| Quem está na linha da bola não foge dela | 0,8 vez por jogo; sem a regra, 2,1 |
| Quem perde o lance não vai parar longe | Passe perdido: 3,3 m; bote errado: 1,0 m. Com o freio antigo, 6,2 e 2,8 m |
| O tempo previsto para chegar à bola bate com a corrida | Maior diferença: 0,004 s |
| A chance prevista combina com o que acontece | Passe: 96% previsto, 92% real. Chute: 28% e 25% |
| As partidas da página começam diferentes | 5 inícios diferentes em 5 partidas |
| Passo de cálculo menor não muda o resultado | 7% de diferença nos gols, dentro do aceito |

## O que vale analisar

1. **A diferença entre 10 e 15 é pequena em cada lance.** São 15 pontos na disputa e 3 no passe enfiado. O efeito só aparece somando um jogo inteiro.
2. **O Passe rende acima de 15.** Contra um time com 10, o saldo é de +0,09 gol com Passe 15 e chega a +0,20 com Passe 20.
3. **O Drible é o atributo mais forte.** Vale 2,2 vezes a média dos outros, e o limite é 2,5. Aumentar só ele quebra a regra de equilíbrio; os outros precisam subir junto.
4. **Reflexo e Posicionamento só valem para o goleiro.** Para os outros quatro, são pontos sem efeito.
5. **A Defesa só vale no bote.** Quem intercepta um passe é quem chega primeiro, não o melhor defensor.
6. **A Inteligência só vale com a bola.** Ela não melhora a marcação nem as corridas.
7. **Quase metade dos passes é enfiada.** São 43 de 92, e cerca de um terço deles tem menos de 10 m.
8. **O campo é maior que o do futsal.** Tem 50 × 32 m, contra os 40 × 20 m usuais. Isso dá mais espaço para correr e enfiar.
9. **Os gols estão perto dos da LNF.** Você aprovou ficar acima da média, para o jogo ficar mais interessante. Se achar pouco, dá para subir.
10. **Mais da metade dos chutes sai de mais de 9 m.** O time chega conduzindo à zona dos 13 m e chuta dali, com chance quase zero.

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

Você escolheu a alternativa D, que já está aplicada: corrige as duas primeiras causas e dá 2 pontos de preferência por conduzir para a frente. Os testes de comparação, com 2.000 jogos cada:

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
| Ganhar a disputa contra Defesa 10 | 45 / 60 / 75% | 45 / 68 / 90% |
| Acerto do passe enfiado | 85 / 88 / 89% | 65 / 80 / 90% |
| Alcance do passe enfiado | igual para todos | curto / médio / longo |

Os outros seis atributos também teriam o efeito aumentado, para o Drible não dominar.

### O que ainda não existe

Faltas, cartões, cansaço, substituições, bola aérea, escanteio (a bola pela linha de fundo volta sempre com o goleiro), táticas diferentes, posição improvisada e ligação com o jogo principal.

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
