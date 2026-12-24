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
        public double LarguraDoGol = 3.6;  // metros

        // Com a bola.
        public double Dominio = 0.5;          // tempo entre receber e poder decidir
        public double DominioTorto = 1.0, DominioMaximo = 1.5; // segundos a mais por metro de desvio do passe, e o teto
        public double EntreDecisoes = 0.5;    // conduzindo, reavalia neste intervalo
        public double Pressao = 2.5;          // com adversário a menos disso, reavalia a cada passo
        public double Conducao = 4;           // metros que cada opção de condução olha para a frente
        public double RitmoComBola = 0.65;    // fração da velocidade máxima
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
        public double Cobertura = 4;          // metros entre a bola e o defensor que faz a cobertura
        public double AreaDaCobertura = 22;   // distância do gol em que a cobertura começa

        // Disputa: chance de o marcador tomar a bola, com Defesa e Drible iguais.
        public double Desarme = 0.55, PesoDaDisputa = 0.02;
        public double AlcanceDoDesarme = 1.2;
        public double PerdeuADisputa = 1.0;   // segundos parado
        public double BolaProtegida = 0.5;    // depois de ganhar a bola, ninguém disputa por este tempo

        // Chute.
        public double ForcaDoChute = 20;                       // m/s
        public double ChuteNo1 = 0.20, ChuteNo20 = 0.035;      // Finalização: desvio por metro
        public double MiraDoCanto = 0.6;                       // metros para dentro da trave
        public double ReacaoGoleiroNo1 = 0.45, ReacaoGoleiroNo20 = 0.05; // Reflexo: segundos até saltar
        public double AlcanceParado = 0.9, Salto = 6, AlcanceMaximo = 2.4;
        public double GoleiroMalNo1 = 1.2, GoleiroMalNo20 = 0.1; // Posicionamento: metros fora do lugar ideal
        public double AreaDoGoleiro = 5;         // metros do gol até onde ele sai atrás da bola
        public double SaiNosPes = 6;             // com o adversário conduzindo a menos disso do gol, o goleiro sai para disputar
        public double GoleiroAdiantado = 3;      // metros à frente do gol, para fechar o ângulo
        public double ChanceMinimaDeChute = 0.03; // abaixo disso, é só para afastar a bola
        public double AlcanceDoBloqueio = 0.7;

        // Mentalidade: erro (desvio padrão) na nota que o jogador dá a cada opção.
        public double EnganoNo1 = 0.04, EnganoNo20 = 0.001;

        public double ChuteDaCerto = 0.75; // de cada chute que a geometria diz que entra, quantos entram: goleiro e marcadores se mexem

        // Gosto pela posse: quanto o time desconta da nota por perder a bola, além do que as crenças medem.
        // É estilo de jogo, não medida: mais alto = troca passes seguros; zero = arrisca bolas longas.
        public double GostoPelaPosse = 0.04;

        // Só para testes: todos escolhem como se tivessem este Passe, e a diferença fica só no toque. 0 = o próprio.
        public int EscolheComPasse = 0;

        // Crenças: o que cada situação rende, em gols feitos menos sofridos nos 12 segundos seguintes.
        // Vêm da própria simulação: o comando calibrar5 joga, mede e realimenta. Nunca ajustar à mão.
        // As listas vão pela distância até o gol, de 6 em 6 metros (o meio de cada faixa: 3, 9, 15...).
        public Crencas Crencas = new Crencas();
        public double Marcado = 1.5, Livre = 4.5; // metros até o adversário mais próximo; entre os dois, mistura as crenças

        public double Chute(int finalizacao) => Entre(finalizacao, ChuteNo1, ChuteNo20);
        public double ReacaoGoleiro(int reflexo) => Entre(reflexo, ReacaoGoleiroNo1, ReacaoGoleiroNo20);
        public double GoleiroMal(int posicionamento) => Entre(posicionamento, GoleiroMalNo1, GoleiroMalNo20);
        public double Engano(int mentalidade) => Entre(mentalidade, EnganoNo1, EnganoNo20);
    }

    public class Crencas
    {
        // Receber um passe naquele ponto, com espaço e com adversário perto.
        public double[] Recebe = { 0.299, 0.136, 0.037, 0.016, -0.001, -0.015, -0.026, -0.044, -0.061 };
        public double[] RecebeMarcado = { 0.246, 0.102, 0.037, 0.013, -0.008, -0.016, -0.022, -0.043, -0.041 };
        // Chegar conduzindo.
        public double[] Conduz = { 0.459, 0.200, 0.098, 0.047, 0.011, -0.012, -0.024, -0.040, -0.052 };
        public double[] ConduzMarcado = { 0.456, 0.138, 0.089, 0.046, 0.011, -0.003, -0.002, -0.019, -0.005 };
        // Tomar a bola do adversário.
        public double[] Rouba = { 0.466, 0.189, 0.088, 0.046, 0.016, -0.001, -0.009, -0.022, -0.020 };
        public double GoleiroRecebe = -0.035, ChuteErrado = 0.054, Chutao = 0.011;
    }

    public class Ficha
    {
        public int Passe = 10, Drible = 10, Defesa = 10, Finalizacao = 10, Fisico = 10, Mentalidade = 10, Reflexo = 10, Posicionamento = 10;
        public Ficha Copia() => (Ficha)MemberwiseClone();
    }
}
