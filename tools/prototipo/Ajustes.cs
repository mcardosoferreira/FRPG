namespace FutebolRPG.Prototipo
{
    // Todos os números do protótipo. São pontos de partida, não valores medidos.
    // Atributos vão de 1 a 20; cada par (No1, No20) dá o valor nas pontas, em linha reta entre elas.
    public class Ajustes
    {
        public double Passo = 0.25;             // segundos
        public double CampoX = 105, CampoY = 68; // metros

        // Corrida, definida pelo Físico.
        public double VelocidadeNo1 = 6.0, VelocidadeNo20 = 9.0;  // m/s
        public double AceleracaoNo1 = 3.0, AceleracaoNo20 = 5.5;  // m/s²
        // Força para frear e virar, em m/s², igual para todos. Abaixo da arrancada do jogador, vale a arrancada.
        public double Freio = 0;
        public double Reacao = 0.25;    // segundos parado depois do toque
        public double Alcance = 1.0;    // a que distância o jogador domina a bola, em metros

        // Passe rasteiro: a força é a que faz a bola chegar ao alvo nesta velocidade.
        public double VelocidadeNaChegada = 8.0; // m/s
        public double FreioDaBola = 3.0;         // m/s²

        // Erro do toque, definido pelo Passe (desvio padrão).
        public double DesvioNo1 = 0.16, DesvioNo20 = 0.02; // metros para o lado a cada metro de passe
        public double ForcaNo1 = 0.15, ForcaNo20 = 0.03;   // fração da força

        public double TempoMaximo = 20; // segundos

        public double Velocidade(int fisico) => Entre(fisico, VelocidadeNo1, VelocidadeNo20);
        public double Aceleracao(int fisico) => Entre(fisico, AceleracaoNo1, AceleracaoNo20);
        public double Desvio(int passe) => Entre(passe, DesvioNo1, DesvioNo20);
        public double ErroDeForca(int passe) => Entre(passe, ForcaNo1, ForcaNo20);

        protected static double Entre(int atributo, double no1, double no20) => no1 + (no20 - no1) * (atributo - 1) / 19.0;
    }

    // A situação antes do toque: onde cada um está e os atributos que contam.
    public class Cena
    {
        public Vetor Passador = new Vetor(32, 34);
        public Vetor Recebedor = new Vetor(54, 34);
        public Vetor Marcador = new Vetor(46, 39);
        public int Passe = 10, FisicoRecebedor = 10, FisicoMarcador = 10;
    }
}
