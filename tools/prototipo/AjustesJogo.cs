using System;

namespace FutebolRPG.Prototipo
{
    // Números do 5×5. Como em Ajustes, são pontos de partida, não valores medidos.
    public class AjustesJogo : Ajustes
    {
        public AjustesJogo()
        {
            Passo = 0.03125; // 1/32 s: a partir daqui, diminuir quase não muda os gols (comando passos5)
            CampoX = 50; CampoY = 32; VelocidadeNaChegada = 7;
            // Campo curto: pouca corrida chega à velocidade máxima, então a distância entre os jogadores é menor.
            VelocidadeNo1 = 6.85; VelocidadeNo20 = 8.05; AceleracaoNo1 = 3.8; AceleracaoNo20 = 4.65;
            // Frear e virar é mais forte do que arrancar, e igual para todos: quem perde o lance volta logo.
            Freio = 8;
            DesvioNo1 = 0.21; DesvioNo20 = 0.01; ForcaNo1 = 0.16; ForcaNo20 = 0.02;
        }

        public double Duracao = 300;      // segundos
        // De quanto em quanto tempo os jogadores olham o jogo e escolhem para onde ir. É regra do jogo, separada
        // do Passo, que é só a precisão da conta de movimento e contato. Deve ser múltiplo do Passo.
        public double Pensar = 0.25;
        // Quem procura espaço só troca de lugar quando outro vale isto a mais que o atual. Zero = troca a cada
        // mudança mínima, e o jogador fica indo e voltando.
        public double Firmeza = 0.45;
        public double LarguraDoGol = 3.6;  // metros

        // Passe enfiado: bola no espaço livre, para o companheiro alcançar antes do marcador.
        public bool PasseEnfiado = true;
        public double ChegadaNoEspaco = 4;     // m/s com que a bola chega ao ponto: mais lenta que no pé, para dar tempo
        // Enquanto reage ao toque, o adversário continua correndo para onde já ia, e a conta do passe vê isso.
        public bool PasseVeCorrida = true;
        public double Largada = 0.4;           // metros de incerteza sobre o passe, mesmo de perto
        // Sem a bola, até tantos companheiros ao mesmo tempo correm para uma área aberta, com ou sem passe.
        // O fixo não corre: fica na segurança.
        public int Corridas = 2;
        public double CorridaDura = 2, CorridaPausa = 5; // segundos correndo, e até poder correr de novo
        public double CorridaFolga = 0.1;      // segundos antes de qualquer adversário para a área contar como aberta

        // Com a bola.
        public double Dominio = 0.5;          // tempo entre receber e poder decidir
        public double DominioTorto = 1.0, DominioMaximo = 0.25; // segundos a mais por metro de desvio do passe, e o teto
        public bool DominaAndando = true;     // enquanto domina, já leva a bola para o espaço livre
        // Domínio orientado: o risco de cada direção vale para onde ele estará ao terminar de dominar, e não 4 m adiante.
        public bool DominioOrientado = true;
        // Conduzindo, o risco também vale só até ele poder mudar de ideia, em segundos. Zero = até chegar aos 4 m.
        public double RiscoDaConducao = 0.75;
        // Conduzindo, só o adversário mais perigoso conta: em tão pouco tempo há no máximo uma disputa.
        // A borda é quantos segundos de atraso dele ainda pesam na conta. Desligar serve só para comparar.
        public bool SoOMaisPerigoso = true;
        public double BordaDaConducao = 0.2;
        public double FreioNoDominio = 8.4;   // m/s² para frear e virar, dominando
        // Quem recebe pode deixar a bola correr até tantos segundos, se for pegá-la mais à frente sem risco. Zero = pega assim que alcança.
        public double DeixaCorrer = 0.5;
        // Quem vai na bola chega junto com ela, em vez de correr no máximo, passar do ponto e continuar fugindo dela.
        public bool ChegaComABola = true;
        public double PressaNaBola = 1.1;     // quanto mais rápido que o necessário para chegar junto com ela
        public double FreioNaBola = 10.5;     // m/s² para frear e virar, indo na bola
        public double Folgado = 0.1;          // segundos que o adversário mais perto precisa chegar depois da bola
        public bool FreiaAoReceber = true;    // quem volta para buscar a bola, sem ninguém apertando, chega devagar e pronto para virar
        public double EntreDecisoes = 0.5;    // conduzindo, reavalia neste intervalo
        public double Pressao = 2.5;          // com adversário a menos disso, reavalia a cada passo
        public double Conducao = 4;           // metros que cada opção de condução olha para a frente
        public double RitmoNo1 = 0.50, RitmoNo20 = 0.60; // Drible: fração da própria velocidade máxima, conduzindo; sem a bola, corre a 100%
        // Campo livre até o gol: nenhum adversário de linha a menos de FaixaLivre metros para cada lado do caminho.
        // Aí conduz mais rápido (RitmoLivre) e, ao dar a nota, olha a corrida toda, até alguém o alcançar.
        public bool CorreNoCampoLivre = true;
        public double FaixaLivre = 3;
        public double FimDaCorrida = 6, TempoDaCorrida = 5; // a corrida acaba a esta distância do gol, em metros, ou depois de tantos segundos
        // Regra do futsal: depois de soltar a bola, o goleiro só recebe passe de um companheiro
        // quando um adversário tiver tocado nela. Desligar serve só para comparar.
        public bool GoleiroSemDevolucao = true;
        public double GoleiroSegura = 1;      // segundos com a bola antes de pensar em repor
        public double GoleiroEspera = 4;      // sem um passe bom, segura até este tempo; é o limite do futsal
        public double PasseBomDoGoleiro = 0.9; // chance que ele quer ver para repor antes do limite
        // Quanto o time anda junto com a bola, em fração. Saindo da defesa com a bola, quase não recua: abre opções de passe.
        public double AndaComABola = 0.55, SaindoDaDefesa = 0.2;
        public double RecuoNaReposicao = 12;  // metros que o adversário recua com a bola na mão do goleiro
        // Mais longe do próprio gol do que isto, o marcador não dá o bote: cerca a esta distância e espera.
        public double LinhaDePressao = 28, DistanciaDoCerco = 5;
        // Marcação individual: colada perto do gol; mais longe do que ColaAte, afrouxa um pouco a cada metro.
        public double MarcaA = 2.5, ColaAte = 14, Afrouxa = 0.2;
        // O marcador olha para onde o seu homem estará daqui a tantos segundos: acompanha quem corre, em vez de ir atrás.
        public double Antecipa = 0.5;
        // Com a bola a menos de Recompoe metros do gol, quem defende volta para trás da linha dela:
        // fica pelo menos FicaAtras metros mais perto do gol do que a bola, mesmo largando o seu homem.
        public double Recompoe = 25, FicaAtras = 0;
        public double Cobertura = 4;          // metros entre a bola e o defensor que faz a cobertura
        public double AreaDaCobertura = 22;   // distância do gol em que a cobertura começa

        // Disputa: chance de o marcador tomar a bola, com Defesa e Drible iguais.
        public double Desarme = 0.55, PesoDaDisputa = 0.02;
        // A chance muda com o lado de onde o marcador vem, em relação ao rumo de quem conduz. Entre um lado e outro, aos poucos.
        public double DesarmeDeFrente = 1.2, DesarmeDeLado = 1, DesarmePorTras = 0.5;
        public double AlcanceDoDesarme = 1.2;
        public double PerdeuADisputa = 1.0;   // segundos parado
        public double BolaProtegida = 0.5;    // depois de ganhar a bola, ninguém disputa por este tempo

        // Chute.
        public double ChuteForcaNo1 = 16, ChuteForcaNo20 = 24; // Finalização: m/s
        // Finalização: desvio por metro. Em curva: em linha reta, o 20 quase não errava e valia muito mais que o 15.
        public double ChuteNo1 = 0.32, ChuteNo10 = 0.204, ChuteNo15 = 0.125, ChuteNo20 = 0.085;
        public double MiraDoCanto = 0.6;                       // metros para dentro da trave
        public double ReacaoGoleiroNo1 = 0.55, ReacaoGoleiroNo20 = 0; // Reflexo: segundos até saltar
        // O goleiro não cobre 1 m para cada lado na hora: parte do meio corpo e leva um tempo para esticar.
        // Sem isto, colado no atacante, ele tampava o gol inteiro e o chute à queima-roupa tinha chance zero.
        public double MeioCorpo = 0.6, EsticaEm = 0.25; // metros; segundos, no mínimo (mais, se o Reflexo for baixo)
        public double AlcanceParado = 1.0, Salto = 9, AlcanceMaximo = 2.8;
        public double GoleiroMalNo1 = 1.2, GoleiroMalNo20 = 0.1; // Posicionamento: metros fora do lugar ideal
        public double AreaDoGoleiro = 5;         // metros do gol até onde ele sai atrás da bola
        public double SaiNosPes = 6;             // com o adversário conduzindo a menos disso do gol, o goleiro sai para disputar
        public double GoleiroAdiantado = 3;      // metros à frente do gol, para fechar o ângulo
        public double ChanceMinimaDeChute = 0.005; // abaixo disso, longe do gol, chutar nem entra na lista
        // A menos disto do gol, chutar é sempre uma opção, mesmo que o jogador veja chance quase zero.
        // Sem isto, o chute de longe nem entrava na lista e o gosto pelo chute não tinha efeito.
        public double ArriscaDe = 13;
        public double AlcanceDoBloqueio = 0.7;

        // Rebatida: o goleiro só encaixa bola perto do corpo, e chute forte é mais difícil de encaixar.
        public double EncaixaNoCorpo = 0.55, EncaixaAte = 1.2;             // chance no meio do corpo; metros em que ela chega a zero
        public double EncaixaMenos = 0.08, ForcaComum = 18.5, EncaixaTeto = 1.6; // perda por m/s acima do comum; limite para bola fraca
        public double VoltaDeCheio = 0.35, SegueDeRaspao = 0.7;           // parte da velocidade que sobra
        public double VariacaoDaMao = 0.2;                                // desvio típico do ponto da batida, em parte do alcance
        public double FalhaNo1 = 0.005, FalhaNo20 = 0.001;                // Reflexo: chance de a rebatida entrar no próprio gol

        // Bola fora: o relógio para até ela voltar ao jogo. Desligar um dos dois serve só para comparar.
        public bool RelogioPara = true, TemEscanteio = true;
        public double AtrasDaLinha = 2;           // metros que a bola anda depois da linha de fundo, até alguém ir buscá-la
        public double RitmoArrumando = 0.8;       // parte da velocidade máxima, enquanto todos vão para os lugares
        public double NoLugar = 1;                // a menos disto, em metros, o jogador já está no lugar
        public double EsperaNaBolaFora = 8;       // segundos: depois disto, a bola volta ao jogo mesmo com alguém fora do lugar
        public double LongeDoEscanteio = 5;       // metros que quem defende guarda da bola até a cobrança
        public double NaFrenteDaTrave = 2, DepoisDoMeio = 3, ColaNoEscanteio = 1; // metros: atacantes, o recuado e a marcação individual
        // Quem fica a 5 m da bola não para na linha dela com o gol: fecha metade desse caminho e metade do passe para trás.
        public double AbreABarreira = 0.5, PuxaParaABola = 0.7; // 0 = na linha do gol, 1 = de frente para o campo; metros que os marcadores se deslocam para o lado da bola

        // Chutão: último recurso, só apertado. O jogador escolhe a direção, mas a bola vai para uma área enorme,
        // para os lados e em força. Quem erra menos é quem tem mais Passe; a Finalização não conta.
        public double ForcaDoChutao = 17;                          // m/s
        public double ChutaoNo1 = 0.55, ChutaoNo20 = 0.30;         // desvio por metro
        public double ChutaoForcaNo1 = 0.35, ChutaoForcaNo20 = 0.20; // fração da força

        // Inteligência: erro (desvio padrão) na nota que o jogador dá a cada opção.
        public double EnganoNo1 = 0.04, EnganoNo20 = 0.001;

        public double ChuteDaCerto = 0.75; // de cada chute que a geometria diz que entra, quantos entram: goleiro e marcadores se mexem

        // Gosto pela posse: quanto o time desconta da nota por perder a bola, além do que as crenças medem.
        // É estilo de jogo, não medida: mais alto = troca passes seguros; zero = arrisca bolas longas.
        public double GostoPelaPosse = 0.04;

        // Gosto pelo chute: quanto a nota de chutar sobe além das contas. Também é estilo, não medida:
        // zero = só chuta na cara do gol; mais alto = arrisca de longe.
        public double GostoPeloChute = 0.1;

        // Gosto por conduzir: quanto sobe a nota de levar a bola para a frente. Também é estilo, não medida:
        // zero = toca quase sempre que alguém está livre mais à frente; mais alto = avança com a bola.
        // Cresce com os metros livres naquela direção, até EspacoCheio, e com o Drible: de 0,55 vez (1) a 1,5 vez (20).
        public double GostoPelaConducao = 0.03, EspacoCheio = 12;
        public double Gosto(int drible) => GostoPelaConducao * (0.5 + drible / 20.0);

        // Só para testes: todos escolhem como se tivessem este Passe, e a diferença fica só no toque. 0 = o próprio.
        public int EscolheComPasse = 0;

        // Crenças: o que cada situação rende, em gols feitos menos sofridos nos 12 segundos seguintes.
        // Vêm da própria simulação: o comando calibrar5 joga, mede e realimenta. Nunca ajustar à mão.
        // As listas vão pela distância até o gol, de 6 em 6 metros (o meio de cada faixa: 3, 9, 15...).
        public Crencas Crencas = new Crencas();
        public double PertoNoEscanteio = 12; // metros do gol em que vale a crença do escanteio
        public double Marcado = 1.5, Livre = 4.5; // metros até o adversário mais próximo; entre os dois, mistura as crenças

        public double RitmoComBola(int drible) => Entre(drible, RitmoNo1, RitmoNo20);
        // Com campo livre: 75% da velocidade máxima com Drible 1, 85% com 10, 90% com 15 e 99% com 20.
        public double RitmoLivre(int d) => d <= 10 ? 0.75 + 0.10 * (d - 1) / 9 : d <= 15 ? 0.85 + 0.01 * (d - 10) : 0.90 + 0.018 * (d - 15);
        // cos: 1 = o marcador está bem à frente de quem conduz; 0 = de lado; -1 = bem atrás.
        public double Direcao(double cos) => cos >= 0 ? DesarmeDeLado + (DesarmeDeFrente - DesarmeDeLado) * cos : DesarmeDeLado + (DesarmeDeLado - DesarmePorTras) * cos;
        public double DesvioDoChutao(int passe) => Entre(passe, ChutaoNo1, ChutaoNo20);
        public double ErroDoChutao(int passe) => Entre(passe, ChutaoForcaNo1, ChutaoForcaNo20);
        public double Chute(int f) => f <= 10 ? ChuteNo1 + (ChuteNo10 - ChuteNo1) * (f - 1) / 9 : f <= 15 ? ChuteNo10 + (ChuteNo15 - ChuteNo10) * (f - 10) / 5 : ChuteNo15 + (ChuteNo20 - ChuteNo15) * (f - 15) / 5;
        public double ForcaDoChute(int finalizacao) => Entre(finalizacao, ChuteForcaNo1, ChuteForcaNo20);
        public double Falha(int reflexo) => Entre(reflexo, FalhaNo1, FalhaNo20);
        // longe: metros entre o corpo e a bola; forca: velocidade dela ao chegar.
        public double Encaixa(double longe, double forca)
            => EncaixaNoCorpo * Math.Max(0, Math.Min(EncaixaTeto, 1 - EncaixaMenos * (forca - ForcaComum))) * Math.Max(0, 1 - longe / EncaixaAte);
        public double ReacaoGoleiro(int reflexo) => Entre(reflexo, ReacaoGoleiroNo1, ReacaoGoleiroNo20);
        public double GoleiroMal(int posicionamento) => Entre(posicionamento, GoleiroMalNo1, GoleiroMalNo20);
        public double Engano(int inteligencia) => Entre(inteligencia, EnganoNo1, EnganoNo20);
    }

    public class Crencas
    {
        // Receber um passe naquele ponto, com espaço e com adversário perto.
        public double[] Recebe = { 0.452, 0.202, 0.094, 0.060, 0.041, 0.009, -0.001, -0.013, -0.024 };
        public double[] RecebeMarcado = { 0.400, 0.102, 0.046, 0.046, 0.029, -0.004, -0.024, -0.041, -0.052 };
        // Chegar conduzindo.
        public double[] Conduz = { 0.217, 0.160, 0.129, 0.090, 0.039, 0.017, 0.003, -0.012, -0.019 };
        public double[] ConduzMarcado = { 0.274, 0.127, 0.087, 0.079, 0.051, 0.020, -0.005, -0.017, -0.031 };
        // Tomar a bola do adversário.
        public double[] Rouba = { 0.260, 0.112, 0.110, 0.108, 0.052, 0.018, -0.007, -0.029, -0.039 };
        public double GoleiroRecebe = -0.012, ChuteErrado = 0.055, Chutao = -0.048;
        // Receber a cobrança de um escanteio perto do gol. À parte, porque a área está cheia:
        // junto com as outras, ensinaria os jogadores a evitar o passe para a área no jogo aberto.
        public double Escanteio = 0.097;
    }

    public class Ficha
    {
        public int Passe = 10, Drible = 10, Defesa = 10, Finalizacao = 10, Fisico = 10, Inteligencia = 10, Reflexo = 10, Posicionamento = 10;
        public Ficha Copia() => (Ficha)MemberwiseClone();
    }
}
