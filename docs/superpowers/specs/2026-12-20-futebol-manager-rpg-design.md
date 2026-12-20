# Futebol Manager com RPG — Documento de Design

Data: 2026-12-20 · Status: aprovado pelo usuário

Legenda: **[usuário]** = decidido pelo usuário · **[proposta]** = decisão do Claude, aceita pelo usuário com "está bom, siga" · **[builder]** = deixado para quem construir.

## 1. Intenção e porquê

Um jogo de gerenciamento de futebol com mecânicas de RPG **[usuário]**. Projeto pessoal, para aprender e se divertir criando. Não é um lançamento comercial agora **[proposta, não contestada]**.

O gancho central **[proposta]**: o apego é aos **jogadores como personagens que crescem**, não ao clube. O jogador quer "só mais uma partida" para ver o garoto da base subir de nível, escolher o próximo traço dele e vê-lo decidir um jogo por causa dessa escolha. A história do elenco é a recompensa.

**Quem constrói [usuário]:** o Claude escreve o código, e o usuário joga, opina e intervém quando quiser. Por isso o código precisa ser legível para quem está aprendendo, com nomes claros e comentários onde a regra não é óbvia. O plano também deve entregar algo jogável ou visível em marcos frequentes, para o usuário conferir.

## 2. Objetivos (versão 1 — fatia jogável)

1. Uma liga fictícia de **8 times**, **uma temporada**, em turno e returno (14 rodadas) **[proposta]**.
2. O ciclo semanal completo funcionando de ponta a ponta: **Semana → Partida → Pós-jogo**, repetido até o fim da temporada, com tabela de classificação e campeão.
3. Os jogadores evoluem por experiência e níveis e escolhem traços. Isso precisa ser **perceptível em campo**.
4. O técnico é um personagem com atributos e árvore de habilidades.
5. O balanceamento pode ser testado automaticamente, simulando temporadas inteiras sem interface.

## 3. Fora do escopo (v1)

- Clubes, jogadores, ligas ou marcas reais.
- Partida em 3D ou animada em tempo real.
- Mercado de transferências, contratos, finanças, patrocínios.
- Várias temporadas e carreira longa (o modelo de dados não deve impedir isso depois).
- Multiplayer e online.
- Plataformas além de PC Windows.

## 4. Anti-objetivos (fracasso mesmo que "funcione")

- **Virar planilha:** se a evolução dos jogadores só aparece como números subindo numa tabela, falhou. Todo traço precisa produzir um efeito visível no relato da partida.
- **Partida no dado:** se as decisões do técnico não mudam resultados de forma perceptível, falhou.
- **Traços que são só "+5 em Finalização":** cada traço deve mudar *quando* ou *como* algo acontece, não apenas somar atributo.
- **Microgerenciamento cansativo:** uma semana de jogo deve levar poucos minutos reais.

## 5. Design do jogo

### 5.1 Jogadores (o "grupo" do RPG) [proposta]
- **Atributos** (escala 1–20): Finalização, Passe, Drible, Defesa, Físico, Mentalidade. Goleiros usam Reflexo e Posicionamento no lugar de Finalização e Drible.
- **Posição:** GOL, ZAG, LAT, VOL, MEI, ATA.
- **Nível e XP:** ganham experiência por minutos jogados, ações relevantes na partida (gol, desarme, defesa) e treino. Ao subir de nível: +pontos de atributo conforme o foco de treino e **escolha de 1 traço entre 3 sorteados**, filtrados pela posição e pelos traços que já tem.
- **Traços:** efeitos condicionais. Exemplos: "Frio nos pênaltis" (pênaltis quase não erram), "Pavio curto" (+agressividade, chance de cartão), "Líder" (moral do time cai menos após sofrer gol), "Fôlego de gato" (não perde rendimento no fim do jogo).
- **Sinergias:** pares de traços ou situações que, juntos, desbloqueiam um efeito extra. Exemplo: dois zagueiros com 5+ jogos juntos ganham "Entrosamento".
- **Moral** (por jogador): afetada por minutos jogados, resultados e eventos. Influencia o rendimento.
- **Base:** o elenco inicial tem 2 ou 3 jovens de nível baixo e teto alto. São o "personagem principal" emocional.

### 5.2 Técnico (o avatar do jogador) [proposta]
- **Atributos:** Tática, Carisma, Leitura de Jogo.
- **Árvore de habilidades** com 2 ramos na v1: **Motivador** (discursos, moral) e **Estrategista** (informação sobre o adversário, ordens táticas mais eficazes). O técnico ganha pontos por vitórias e objetivos da temporada.
- **Pontos de ação (PA)** por partida, gastos nos momentos decisivos. A quantidade depende dos atributos e das habilidades.

### 5.3 Semana [proposta]
- **Treino:** o técnico tem um número limitado de "vagas de treino" por semana, menor que o tamanho do elenco. Cada vaga dá XP e direciona o ganho de atributo de um jogador. Quem não treina fica parado ou recupera fadiga. A tensão está em não dar para treinar todo mundo.
- **Eventos:** 1 ou 2 por semana, sorteados de um baralho com condições (moral baixa, sequência de derrotas, jovem sem minutos, etc.). Cada evento tem 2 ou 3 escolhas com consequências em moral, relação ou atributos.
- **Escalação:** 11 titulares e reservas, formação escolhida entre algumas pré-definidas (ex.: 4-4-2, 4-3-3, 3-5-2).

### 5.4 Partida (o "combate") [proposta]
- A simulação é dividida em **lances** (ex.: ~20–30 por jogo), cada um um confronto de atributos com aleatoriedade controlada. O resultado de cada lance aparece em um **relato em texto** e num **campo esquemático 2D** com a posição da bola.
- A partida **pausa em 3 ou 4 momentos decisivos** (ex.: início, após sofrer gol, intervalo, reta final). Nessas pausas o técnico gasta PA em: ordens táticas (pressionar, recuar, atacar pelos lados), substituições, discursos e habilidades da árvore.
- **Traços disparam visivelmente:** o relato diz "⚡ Lucas (Frio nos pênaltis) bate no canto, sem chance".
- Fadiga acumula durante o jogo.

### 5.5 Pós-jogo [proposta]
- Resumo: nota de cada jogador, XP ganho, quem subiu de nível.
- Telas de **subida de nível** com escolha de traço.
- Atualização de moral e da tabela.

### 5.6 Temporada
- 14 rodadas. Os outros jogos da rodada são simulados pelo mesmo motor, sem pausas, com escolhas automáticas.
- **Times controlados pelo computador também evoluem, de forma simplificada [proposta]:** os jogadores ganham XP por partida e por um treino automático, sobem de nível e escolhem traços por uma regra simples (o traço mais compatível com a posição). Não recebem eventos e o técnico deles não tem árvore. Assim a liga não fica estática e o modelo de dados já serve para várias temporadas.
- Objetivo da diretoria no início (ex.: "terminar no top 4"). Ao fim: classificação final e resumo da temporada.

## 6. Abordagens consideradas

| Abordagem | Vantagem | Custo | Decisão |
|---|---|---|---|
| **A. Núcleo C# puro + UI Toolkit, dados em arquivos** | Regras testáveis automaticamente no modo batch. Simulação de balanceamento em massa. UI Toolkit é bom para telas de tabelas e listas. | Mais estrutura no início. | **Escolhida [usuário]** |
| B. Lógica em MonoBehaviours + uGUI (Canvas) | Primeira tela sai rápido, muitos tutoriais. | Regras misturadas com a interface, difícil de testar e balancear. | Descartada |
| C. Protótipo em console fora da Unity, depois portar | Iteração rápida nas regras. | Atrasa a parte visual e duplica trabalho. | Descartada |

## 7. Decisões técnicas

- **Motor:** Unity 6000.4.10f1, já instalada e testada no PC do usuário **[proposta]**.
- **Plataforma:** PC Windows, mouse e teclado **[proposta]**.
- **Idioma da interface:** português do Brasil **[proposta]**.
- **Arquitetura [usuário, via abordagem A]:**
  - `Game.Core` — assembly C# **sem referência ao UnityEngine** (`noEngineReferences: true`). Contém o modelo (jogador, time, técnico, liga), a simulação da partida, a progressão, os eventos e o calendário.
  - `Game.Unity` — adaptadores: carregar dados, salvar e carregar, ligar o Core à interface.
  - `Game.UI` — telas em UI Toolkit (UXML + USS).
  - `Game.Core.Tests` — testes EditMode (Unity Test Framework), rodando em modo batch.
- **Aleatoriedade com semente:** toda aleatoriedade do Core passa por um gerador com semente injetado, para que uma temporada seja reproduzível em testes **[proposta]**.
- **Dados do jogo:** times, jogadores, traços, eventos e árvore de habilidades em **arquivos JSON** lidos pelo Core. Eles ficam fora de ScriptableObjects para o Core continuar independente da Unity **[proposta]**.
- **Save:** um único arquivo JSON com o estado da temporada em `Application.persistentDataPath`. Salva automaticamente ao fim de cada semana **[proposta]**.
- **Simulação de balanceamento:** um teste ou ferramenta de editor que simula N temporadas sem interface e gera estatísticas (frequência de cada traço, média de gols, taxa de vitória por formação) **[proposta]**.
- **Metas de balanceamento [usuário: aprovadas, e devem ser fáceis de mudar]:** ficam num arquivo de dados próprio (`balance-targets.json`), não no código. Os testes de simulação em massa leem as metas desse arquivo e falham se o resultado sair da faixa. Todos os números de ajuste do jogo (curvas de XP, pesos da simulação, custo de PA, etc.) também ficam em arquivos de dados, nunca fixos no código. Metas iniciais:

  | Meta | Faixa |
  |---|---|
  | Subidas de nível de um jovem da base por temporada | 3–4 |
  | Subidas de nível de um veterano por temporada | 1–2 |
  | Média de gols por partida | 2,3–3,0 |
  | Ganho de taxa de vitória ao usar bem os PA (times iguais) | +10 a +15 pontos percentuais |
  | Títulos do time mais forte nas temporadas simuladas | 40%–50% |
  | Taxa máxima de escolha de qualquer traço quando oferecido | ≤ 25% |

- **Visual:** simples e funcional, com campo esquemático 2D e ícones. Nada de arte final na v1 **[proposta]**.

## 8. Telas (v1) [proposta]

1. Início (nova temporada / continuar)
2. Hub da semana (próximo adversário, eventos pendentes, atalhos)
3. Elenco (lista com atributos, nível, moral)
4. Ficha do jogador (atributos, traços, histórico de XP)
5. Treino (distribuir vagas)
6. Evento (texto + escolhas)
7. Escalação e formação
8. Partida (relato + campo esquemático + painel de PA nas pausas)
9. Pós-jogo e subida de nível (escolha de traço)
10. Tabela da liga
11. Técnico (atributos + árvore)
12. Fim de temporada

## 9. Deixado para quem construir [builder]

- Fórmulas exatas da simulação, das curvas de XP e dos números de balanceamento (desde que validados pela simulação em massa).
- Lista completa de traços, eventos e nós da árvore (a v1 precisa de pelo menos ~15 traços, ~12 eventos e ~6 nós por ramo).
- Nomes fictícios de times e jogadores.
- Layout visual detalhado das telas.
- Ordem de construção, desde que o ciclo completo jogável chegue cedo.
