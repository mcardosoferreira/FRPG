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
            VelocidadeNo1 = 6.7; VelocidadeNo20 = 8.2; AceleracaoNo1 = 3.65; AceleracaoNo20 = 4.8;
            DesvioNo1 = 0.18; DesvioNo20 = 0.01; ForcaNo1 = 0.16; ForcaNo20 = 0.02;
        }

        public double Duracao = 300;      // segundos
        // De quanto em quanto tempo os jogadores olham o jogo e escolhem para onde ir. É regra do jogo, separada
        // do Passo, que é só a precisão da conta de movimento e contato. Deve ser múltiplo do Passo.
        public double Pensar = 0.25;
        // Quem procura espaço só troca de lugar quando outro vale isto a mais que o atual. Zero = troca a cada
        // mudança mínima, e o jogador fica indo e voltando.
        public double Firmeza = 0.45;
        public double LarguraDoGol = 3.6;  // metros

        // Com a bola.
        public double Dominio = 0.5;          // tempo entre receber e poder decidir
        public double DominioTorto = 1.0, DominioMaximo = 0.5; // segundos a mais por metro de desvio do passe, e o teto
        public bool DominaAndando = true;     // enquanto domina, já leva a bola para o espaço livre
        public double EntreDecisoes = 0.5;    // conduzindo, reavalia neste intervalo
        public double Pressao = 2.5;          // com adversário a menos disso, reavalia a cada passo
        public double Conducao = 4;           // metros que cada opção de condução olha para a frente
        public double RitmoNo1 = 0.50, RitmoNo20 = 0.60; // Drible: fração da própria velocidade máxima, conduzindo; sem a bola, corre a 100%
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
        public double MarcaA = 1.5, ColaAte = 14, Afrouxa = 0.2;
        // Com a bola a menos de Recompoe metros do gol, quem defende volta para trás da linha dela:
        // fica pelo menos FicaAtras metros mais perto do gol do que a bola, mesmo largando o seu homem.
        public double Recompoe = 25, FicaAtras = 1;
        public double Cobertura = 4;          // metros entre a bola e o defensor que faz a cobertura
        public double AreaDaCobertura = 22;   // distância do gol em que a cobertura começa

        // Disputa: chance de o marcador tomar a bola, com Defesa e Drible iguais.
        public double Desarme = 0.55, PesoDaDisputa = 0.03;
        public double AlcanceDoDesarme = 1.2;
        public double PerdeuADisputa = 1.0;   // segundos parado
        public double BolaProtegida = 0.5;    // depois de ganhar a bola, ninguém disputa por este tempo

        // Chute.
        public double ForcaDoChute = 20;                       // m/s
        public double ChuteNo1 = 0.40, ChuteNo20 = 0.07;      // Finalização: desvio por metro
        public double MiraDoCanto = 0.6;                       // metros para dentro da trave
        public double ReacaoGoleiroNo1 = 0.55, ReacaoGoleiroNo20 = 0; // Reflexo: segundos até saltar
        public double AlcanceParado = 1.0, Salto = 9, AlcanceMaximo = 2.8;
        public double GoleiroMalNo1 = 1.2, GoleiroMalNo20 = 0.1; // Posicionamento: metros fora do lugar ideal
        public double AreaDoGoleiro = 5;         // metros do gol até onde ele sai atrás da bola
        public double SaiNosPes = 6;             // com o adversário conduzindo a menos disso do gol, o goleiro sai para disputar
        public double GoleiroAdiantado = 3;      // metros à frente do gol, para fechar o ângulo
        public double ChanceMinimaDeChute = 0.005; // abaixo disso, é só para afastar a bola
        // A menos disto do gol, chutar é sempre uma opção, mesmo que o jogador veja chance quase zero.
        // Sem isto, o chute de longe nem entrava na lista e o gosto pelo chute não tinha efeito.
        public double ArriscaDe = 13;
        public double AlcanceDoBloqueio = 0.7;

        // Mentalidade: erro (desvio padrão) na nota que o jogador dá a cada opção.
        public double EnganoNo1 = 0.04, EnganoNo20 = 0.001;

        public double ChuteDaCerto = 0.75; // de cada chute que a geometria diz que entra, quantos entram: goleiro e marcadores se mexem

        // Gosto pela posse: quanto o time desconta da nota por perder a bola, além do que as crenças medem.
        // É estilo de jogo, não medida: mais alto = troca passes seguros; zero = arrisca bolas longas.
        public double GostoPelaPosse = 0.04;

        // Gosto pelo chute: quanto a nota de chutar sobe além das contas. Também é estilo, não medida:
        // zero = só chuta na cara do gol; mais alto = arrisca de longe.
        public double GostoPeloChute = 0.1;

        // Só para testes: todos escolhem como se tivessem este Passe, e a diferença fica só no toque. 0 = o próprio.
        public int EscolheComPasse = 0;

        // Crenças: o que cada situação rende, em gols feitos menos sofridos nos 12 segundos seguintes.
        // Vêm da própria simulação: o comando calibrar5 joga, mede e realimenta. Nunca ajustar à mão.
        // As listas vão pela distância até o gol, de 6 em 6 metros (o meio de cada faixa: 3, 9, 15...).
        public Crencas Crencas = new Crencas();
        public double Marcado = 1.5, Livre = 4.5; // metros até o adversário mais próximo; entre os dois, mistura as crenças

        public double RitmoComBola(int drible) => Entre(drible, RitmoNo1, RitmoNo20);
        public double Chute(int finalizacao) => Entre(finalizacao, ChuteNo1, ChuteNo20);
        public double ReacaoGoleiro(int reflexo) => Entre(reflexo, ReacaoGoleiroNo1, ReacaoGoleiroNo20);
        public double GoleiroMal(int posicionamento) => Entre(posicionamento, GoleiroMalNo1, GoleiroMalNo20);
        public double Engano(int mentalidade) => Entre(mentalidade, EnganoNo1, EnganoNo20);
    }

    public class Crencas
    {
        // Receber um passe naquele ponto, com espaço e com adversário perto.
        public double[] Recebe = { 0.330, 0.097, 0.019, 0.008, -0.002, -0.010, -0.015, -0.020, -0.027 };
        public double[] RecebeMarcado = { 0.324, 0.069, 0.013, 0.003, -0.002, -0.007, -0.012, -0.024, -0.014 };
        // Chegar conduzindo.
        public double[] Conduz = { 0.345, 0.067, 0.027, 0.013, -0.002, -0.011, -0.014, -0.027, -0.033 };
        public double[] ConduzMarcado = { 0.341, 0.066, 0.022, 0.012, -0.001, -0.005, -0.013, -0.014, -0.013 };
        // Tomar a bola do adversário.
        public double[] Rouba = { 0.363, 0.136, 0.026, 0.016, 0.001, -0.008, -0.011, -0.025, -0.027 };
        public double GoleiroRecebe = -0.021, ChuteErrado = 0.025, Chutao = 0.007;
    }

    public class Ficha
    {
        public int Passe = 10, Drible = 10, Defesa = 10, Finalizacao = 10, Fisico = 10, Mentalidade = 10, Reflexo = 10, Posicionamento = 10;
        public Ficha Copia() => (Ficha)MemberwiseClone();
    }
}
