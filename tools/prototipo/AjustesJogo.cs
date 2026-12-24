namespace FutebolRPG.Prototipo
{
    // Números do 5×5. Como em Ajustes, são pontos de partida, não valores medidos.
    public class AjustesJogo : Ajustes
    {
        public AjustesJogo() { CampoX = 50; CampoY = 32; VelocidadeNaChegada = 7; DesvioNo1 = 0.24; }

        public double Duracao = 300;      // segundos
        public double LarguraDoGol = 3.6;  // metros

        // Com a bola.
        public double Dominio = 0.5;          // tempo entre receber e poder decidir
        public double EntreDecisoes = 0.5;    // conduzindo, reavalia neste intervalo
        public double Pressao = 2.5;          // com adversário a menos disso, reavalia a cada passo
        public double Conducao = 4;           // metros que cada opção de condução olha para a frente
        public double RitmoComBola = 0.85;    // fração da velocidade máxima
        public double GoleiroSegura = 1;      // segundos com a bola antes de repor

        // Disputa: chance de o marcador tomar a bola, com Defesa e Drible iguais.
        public double Desarme = 0.45, PesoDaDisputa = 0.02;
        public double AlcanceDoDesarme = 1.2;
        public double PerdeuADisputa = 1.0;   // segundos parado
        public double BolaProtegida = 0.5;    // depois de ganhar a bola, ninguém disputa por este tempo

        // Chute.
        public double ForcaDoChute = 20;                       // m/s
        public double ChuteNo1 = 0.18, ChuteNo20 = 0.06;       // Finalização: desvio por metro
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

        // Crenças: quanto vale ter a bola a cada distância do gol, de 6 em 6 metros (o meio da faixa: 3, 9, 15...).
        // É a chance de marcar menos a de sofrer nos 12 segundos seguintes, medida na própria simulação
        // (comando diagnostico5). Se as regras do jogo mudarem muito, é preciso medir de novo.
        public double[] Crencas = { 0.42, 0.26, 0.22, 0.18, 0.11, 0.05, 0.03, 0.02, 0.01 };
        public double ChuteDaCerto = 0.75; // de cada chute que a geometria diz que entra, quantos entram: goleiro e marcadores se mexem
        public double PesoDoEspaco = 0.1; // quanto o mesmo lugar perde com marcador em cima

        public double Chute(int finalizacao) => Entre(finalizacao, ChuteNo1, ChuteNo20);
        public double ReacaoGoleiro(int reflexo) => Entre(reflexo, ReacaoGoleiroNo1, ReacaoGoleiroNo20);
        public double GoleiroMal(int posicionamento) => Entre(posicionamento, GoleiroMalNo1, GoleiroMalNo20);
        public double Engano(int mentalidade) => Entre(mentalidade, EnganoNo1, EnganoNo20);
    }

    public class Ficha
    {
        public int Passe = 10, Drible = 10, Defesa = 10, Finalizacao = 10, Fisico = 10, Mentalidade = 10, Reflexo = 10, Posicionamento = 10;
        public Ficha Copia() => (Ficha)MemberwiseClone();
    }
}
