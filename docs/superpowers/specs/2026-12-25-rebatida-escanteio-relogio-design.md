# Rebatida, escanteio e relógio parado (protótipo 5×5)

**Situação:** aprovado e aplicado em `tools/prototipo`, no projeto. Todas as regras passaram em 25/12/2026.
**Onde:** só o protótipo em `tools/prototipo`. O jogo principal não muda.

## Por quê

Deixar o que acontece depois do chute parecido com o futsal profissional. Hoje o goleiro segura 76% das bolas que alcança, a rebatida sempre volta para a frente e, por isso, quase não existe escanteio. Quando existiria, a bola vai para o goleiro.

## O que você decidiu

- As defesas devem rebater a bola na grande maioria dos casos, com base no futsal real.
- A rebatida segue a física, com uma pequena variação da mão (caminho B).
- O escanteio passa a existir, com lugar fixo para cada jogador do time que cobra.
- O time que defende marca individualmente.
- O relógio para em toda bola fora.
- Quando a bola sai em um chute, o goleiro vai buscá-la enquanto os times voltam para a formação original.
- A Finalização passa a dar força ao chute, com a pontaria em curva para o atributo não ficar desproporcional (balanceamento B).
- O goleiro pode falhar e desviar a bola para dentro do gol: 0,5% das vezes com Reflexo 1 e 0,1% com Reflexo 20.

## Objetivos

| Por 5 minutos de relógio, times iguais | Hoje | Meta | Futsal real |
|---|---|---|---|
| Defesas rebatidas | 24% | 75%, com folga de 5 pontos | 71 a 76% |
| Escanteios | 0 | entre 1,5 e 3,5 | cerca de 2,3 |

De onde vêm os números reais:

- **Rebatidas:** [estudo com 23 goleiros em 31 jogos](https://pdfs.semanticscholar.org/c85c/0a85eaa3e6ed9fd6c95b6d7dea3716cdcb66.pdf) de Mundial, Europeu e Copa da UEFA, de 2012 a 2015. Para evitar gols, foram 191 bolas encaixadas, 314 empurradas, 2 socadas e 153 defesas com os pés: 71% rebatidas. Contando como rebatidas as outras 148 defesas, de tipo incerto, são 76%.
- **Escanteios:** [947 em 52 jogos na Copa do Mundo de 2021](https://www.fifatrainingcentre.com/en/game/tournaments/fifa-futsal-world-cup/corners.php), convertidos para 5 minutos. Desses, 3,1% viraram gol. Esse número serve de comparação, não de meta.

## O que fica de fora

- Bola aérea, cabeceio e chute de primeira.
- Jogadas ensaiadas e variações de escanteio. As posições abaixo são "por enquanto".
- Mudança no lateral, além do relógio parado.
- Atributo novo para cobrar escanteio ou para segurar a bola.

**O que seria um fracasso, mesmo funcionando:** rebotes sempre iguais, falhas do goleiro bem mais comuns do que o combinado, o jogo travar esperando uma cobrança, ou um atributo passar de 3 vezes a média dos outros.

## Caminhos considerados

| | Como funciona | Prós e contras |
|---|---|---|
| A. Física pura | O ângulo sai só do ponto em que a bola bate | Fácil de explicar, mas a mesma batida gera sempre o mesmo rebote |
| **B. Física + variação da mão (escolhido)** | A mesma conta, com um pequeno sorteio no ângulo | Rebotes variados, ainda ligados ao chute |
| C. Sorteio por faixas | Porcentagens fixas para frente, lado e trás | Fácil de regular, mas ignora o chute |

Para a defesa do escanteio, a alternativa era marcar por zona, protegendo a área e deixando o recuado livre. Você escolheu a marcação individual.

No teste em cópia, com 600 jogos e sem a cobrança existir ainda, o caminho B deu 74% de defesas rebatidas, 2,5 escanteios e 1,43 gol, contra 1,45 sem a mudança.

## 1. A rebatida

**Segurar ou rebater.** O goleiro só pode segurar uma bola que passe a menos de 1,2 m do centro do corpo. A chance é de 55% no meio e cai em linha reta até zero em 1,2 m. Qualquer bola mais longe é rebatida. Cada m/s acima de 18,5 na chegada tira 8% dessa chance, e bola mais fraca aumenta, até 1,6 vez.

**Para onde ela vai.** Depende do ponto em que bate, comparado com o alcance do goleiro naquele instante:

| Onde bate | O que acontece |
|---|---|
| No meio | Volta para a frente, com 35% da velocidade |
| Entre o meio e a ponta | Sai para o lado |
| Na ponta dos dedos | Quase não desvia: segue para a linha de fundo, com até 70% da velocidade |

- **Variação da mão:** um sorteio pequeno desloca o ponto da batida. O desvio típico é de 20% do alcance.
- **Bola desviada para o gol:** pela física pura, 6,4% das rebatidas ainda entrariam, quase sempre de raspão. Só entram as que forem **falha do goleiro**, explicada abaixo. As outras são empurradas para fora, rente à trave do lado em que a bola bateu.
- **Jogador de linha que bloqueia:** usa a mesma conta, com o próprio alcance, e nunca segura a bola. A falha é só do goleiro: o bloqueio nunca vira gol contra.

### Falha do goleiro

A cada rebatida do goleiro há um sorteio, com esta chance:

`chance = 0,5% − 0,4% × (Reflexo − 1) ÷ 19`

| Reflexo | 1 | 5 | 10 | 15 | 20 |
|---|---|---|---|---|---|
| Chance por rebatida | 0,50% | 0,42% | 0,31% | 0,21% | 0,10% |
| Uma falha a cada, somando os dois goleiros | 48 jogos | | 66 jogos | | 159 jogos |

- **Quando sorteia:** depois de decidido que a bola será rebatida. Bola encaixada nunca vira falha. Vale também para chute que iria para fora e para chutão.
- **O que acontece:** a bola continua para dentro do gol, do lado em que bateu, com a velocidade da rebatida, e ninguém mais toca nela.
- **De quem é o gol:** de quem chutou. O lance aparece como "falha do goleiro" e é contado à parte nas estatísticas.

### Quanto cada atributo do goleiro pesa

- **Reflexo:** o tempo até saltar e, por isso, o alcance. Agora também a chance de falha.
- **Posicionamento:** a distância entre onde o goleiro está e o lugar ideal, na linha entre a bola e o meio do gol. O erro típico vai de 1,2 m no nível 1 a 0,1 m no 20, sorteado a cada segundo. Também decide a disputa quando ele sai nos pés do atacante. Só influencia a rebatida de forma indireta, porque muda em que ponto do alcance a bola bate.

## 1b. A força do chute

A Finalização decide a pontaria e, agora, também a força:

| Finalização | 1 | 10 | 15 | 20 |
|---|---|---|---|---|
| Velocidade do chute | 16 m/s | 19,8 m/s | 21,9 m/s | 24 m/s |
| Erro típico em 10 m | 3,2 m | 2,0 m | 1,25 m | 0,85 m |
| Defesas rebatidas | 66% | 73% | | 81% |

- **Por que a curva:** antes, o erro do nível 20 era de 0,3 m, quase zero, e por isso o 20 disparava em relação ao 15.
- **Peso em relação à média dos outros atributos:** 1,2 com 15 e 1,2 com 20. Antes eram 1,2 e 2,2.
- **Alternativas descartadas:** só a força, sem mexer na pontaria (peso 2,7 com 20), e uma pontaria mais contida (peso 0,8 com 15, fraco demais).
- **O que ficou aparente:** com 20, o Drible pesa cerca de 3,1 vezes a média dos outros. Não foi alterado.

## 1c. Chute à queima-roupa

O goleiro cobria 1 m para cada lado no instante do chute. Colado no atacante, isso tampava o gol inteiro e a chance dava 0%.

- **Agora** ele parte de 0,6 m para cada lado e leva pelo menos 0,25 s para esticar o corpo, ou mais se o Reflexo for baixo. Chute que demora mais que isso para chegar nele não muda.
- **Exemplo:** a 3,7 m do gol e 1,2 m do goleiro, a chance vai de 0% para 48%, 47% e 44% com Reflexo 1, 10 e 20.
- **Efeito nos gols:** de 1,46 para 1,74 por jogo, com o valor das situações recalibrado.

## 2. Quando é escanteio

A bola saiu pela linha de fundo, fora do gol, e o **último toque foi de quem defende aquele gol**. Vale para rebatida, bloqueio, passe errado e chutão. Se o último toque foi do ataque, continua sendo tiro de meta.

O escanteio é cobrado no canto do lado em que a bola saiu.

## 3. A cobrança

Todos correm até o lugar, com o relógio parado. Esquerda e direita são do ponto de vista de quem ataca. O número é o da camisa na página.

```text
 canto            linha de fundo
  3●────────────────[  gol  ]─────────────────┐
        D            D  G  D                  │   3  ala esquerdo: cobra
     a 5 m          5       4                 │   4  ala direito: 2ª trave
     da bola    1ª trave  2ª trave            │   5  pivô: 1ª trave
                                              │   2  fixo: logo depois do meio
                                              │   G  goleiro que defende
                        D                     │   D  defensores, entre o
                        2                     │      seu homem e o gol
  ─────────────────── meio ───────────────────┘
```

No escanteio da direita, o 3 e o 4 trocam de papel.

Quem cobra vai antes buscar a bola, que para 2 m atrás da linha de fundo, e a leva até o canto.

| Quem ataca | Lugar |
|---|---|
| Ala do lado do escanteio | No canto, com a bola |
| Pivô | 2 m à frente da 1ª trave |
| Ala do outro lado | 2 m à frente da 2ª trave |
| Fixo | 3 m depois do meio, no campo de ataque, no centro |
| Goleiro | No próprio gol |

| Quem defende | Lugar |
|---|---|
| Ala mais perto do canto | A 5,5 m da bola, no meio do caminho entre fechar o gol e fechar o passe para trás |
| Fixo | Marca o pivô, a 1 m, do lado do gol e um pouco para o lado da bola |
| Outro ala | Marca do mesmo jeito quem está na 2ª trave |
| Pivô | Marca o recuado e fica pronto para o contra-ataque |
| Goleiro | Em cima da linha, mais perto da 1ª trave |

**A cobrança sai** quando todos chegaram ao lugar, ou 8 segundos depois de a bola sair, o que vier antes. Ela nunca sai sem o cobrador no canto. Até lá, ninguém disputa a bola e nenhum defensor chega a menos de 5 m dela.

**O cobrador escolhe como sempre:** dá nota a cada passe possível e fica com o que parece melhor, com o erro da Inteligência e o desvio do Passe. Ele não pode conduzir nem chutar, e só toca de novo na bola depois de outro jogador. Depois da cobrança, o jogo segue com as regras normais.

**O que a medição mostrou:**

- **Defensor na linha do gol:** na primeira versão, o defensor a 5 m ficava exatamente entre a bola e o gol. O passe chegava em 3% das cobranças. Por isso ele abriu para o lado.
- **Conta do passe perto da linha:** o jogador achava que todo passe dado a menos de 1 m de uma linha sairia do campo. Valia para o escanteio e também para o jogo normal. Foi corrigido.
- **Valor próprio:** receber um escanteio perto do gol é medido à parte. Misturado com o resto, ensinava os jogadores a evitar o passe para a área no jogo aberto.
- **Para onde vai:** quase três em cada quatro cobranças buscam a 1ª trave, e o recuado quase nunca recebe. Você decidiu não variar por enquanto; é assunto para as jogadas ensaiadas.

## 3b. Tiro de meta: o goleiro busca a bola

Vale quando a bola sai pela linha de fundo e o último toque foi do ataque, em um chute ou em um passe.

1. A bola passa a linha e para 2 m atrás dela, ao lado da rede.
2. O goleiro contorna a trave, pega a bola e volta para 2 m à frente do gol.
3. Enquanto isso, os dois times correm para os lugares da saída de bola, cada um no próprio campo.
4. O jogo recomeça quando todos chegaram, ou 8 segundos depois de a bola sair, e nunca sem o goleiro no lugar com a bola.

## 4. O relógio

- **Para** no instante em que a bola sai: lateral, tiro de meta, escanteio ou gol.
- **Volta** no escanteio, quando a bola é cobrada; no lateral, quando alguém pega a bola; no tiro de meta, quando o goleiro está de volta com ela; depois do gol, na saída do meio.
- **A partida acaba** com 5 minutos de relógio. O tempo assistido fica uns 45 segundos maior.
- **As medições** por 5 minutos e os 12 segundos seguintes a cada lance passam a contar tempo de relógio.

## 5. Na página

- O relógio mostra o tempo de jogo e o aviso "parado" quando a bola está fora. A barra continua percorrendo tudo o que aconteceu.
- **Código do momento:** com o relógio parado, ganha os segundos de espera. Por exemplo, `T1-J1-2:39.00+3.25-xxxx` é 3,25 s depois de o relógio parar em 2:39.
- Os lances mostram "falha do goleiro", "escanteio para o azul" e "3 azul cobra o escanteio". As estatísticas mostram os escanteios de cada time.
- Ao clicar em um jogador, a página diz que lugar ele ocupa no escanteio.

## 6. Como saber que deu certo

As 37 regras atuais continuam valendo, com o limite de 3 para o atributo mais forte. Entram estas:

1. De 70% a 80% das defesas são rebatidas.
2. Bola no meio do corpo volta para a frente, e bola na ponta dos dedos segue para trás.
3. Chute forte é mais difícil de encaixar: a parte rebatida cresce com a Finalização 1, 10 e 20.
4. À queima-roupa, a chance passa de 25% com qualquer Reflexo.
5. Rebatida só entra direto no gol por falha do goleiro. A frequência do sorteio bate com 0,5%, 0,31% e 0,1% para Reflexo 1, 10 e 20, conferida com muitos sorteios, porque o lance é raro demais para contar só nos jogos.
6. Saem de 1,5 a 3,5 escanteios por jogo.
7. Todo escanteio veio de um último toque da defesa, e quem cobra é o ala do lado certo.
8. Na hora da cobrança, os outros estão no lugar, salvo se os 8 segundos acabaram.
9. O relógio não anda com a bola fora, e todo jogo termina com 5 minutos.
10. Alguém sempre busca a bola atrás da linha de fundo, e no tiro de meta os times estão na formação original.

A assinatura precisa continuar igual no .NET e no Mono. O valor de cada situação é medido de novo com o `calibrar5`, nunca ajustado à mão.

### Resultado

| Por jogo de 5 minutos, times iguais | Resultado | Futsal real |
|---|---|---|
| Defesas rebatidas | 75% | 71 a 76% |
| Escanteios | 3,1 | cerca de 2,3 |
| Escanteios que viram gol | 2,8% | 3,1% |
| Relógio parado | 45 s, no máximo 9 s seguidos | |
| Gols | 1,82 | |

- **Regras:** as seis da rebatida, as seis da bola fora e as 37 anteriores passaram na conferência completa.
- **Atributo mais forte:** Drible, com 2 vezes a média dos outros. O limite é 3.

## 7. Ordem do trabalho

1. Fazer tudo em uma cópia, recalibrar e medir gols, chutes, escanteios, gols de escanteio e peso dos atributos.
2. Gerar partidas de teste para você assistir.
3. Com a sua aprovação, levar para o projeto, rodar os testes completos e atualizar o `match-engine-docs.md`.

**Risco principal:** os gols podiam subir com o escanteio. Foram de 1,74 para 1,82 por jogo.

## Escolhas minhas

Você não falou destes pontos; mude o que quiser:

- 75% de rebatidas, e não os 90% a 95% que você imaginou.
- "O outro pivô" recuado é o fixo, porque cada time só tem um pivô.
- Quem defende marca quem, e o pivô deles fica com o recuado.
- As distâncias de 2 m e 3 m, e a espera máxima de 8 segundos. Os 5 m são da regra do futsal.
- O goleiro também busca a bola quando ela sai em um passe errado do ataque, e não só em um chute.
- Quem cobra o escanteio busca a bola, e a defesa fica nas posições da tabela.
- Todos se arrumam a 80% da velocidade máxima.
- Os jogadores correm até o lugar, em vez de aparecer lá.
- Na rebatida: os 55% de chance de segurar, os 1,2 m, as velocidades e os 20% de variação.
- O bloqueio de um jogador de linha usa a mesma física, mas nunca entra no próprio gol.
- A chance de falha vale por rebatida, e o gol conta para quem chutou.
