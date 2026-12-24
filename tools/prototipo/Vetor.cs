using System;

namespace FutebolRPG.Prototipo
{
    // Ponto ou velocidade no campo, em metros. Só usa + - * / e raiz: essas contas dão o mesmo
    // resultado em qualquer ambiente, ao contrário de seno e potência.
    public struct Vetor
    {
        public readonly double X, Y;
        public Vetor(double x, double y) { X = x; Y = y; }

        public double Tamanho => Math.Sqrt(X * X + Y * Y);
        public Vetor Direcao { get { double t = Tamanho; return t < 1e-9 ? new Vetor(0, 0) : new Vetor(X / t, Y / t); } }
        public Vetor Lado => new Vetor(-Y, X); // perpendicular
        public double Escalar(Vetor o) => X * o.X + Y * o.Y;

        public static Vetor operator +(Vetor a, Vetor b) => new Vetor(a.X + b.X, a.Y + b.Y);
        public static Vetor operator -(Vetor a, Vetor b) => new Vetor(a.X - b.X, a.Y - b.Y);
        public static Vetor operator *(Vetor a, double k) => new Vetor(a.X * k, a.Y * k);
    }
}
