namespace Game.Core
{
    /// <summary>Fonte de aleatoriedade injetada. Todo o Core sorteia por aqui.</summary>
    public interface IRandom
    {
        /// <summary>Inteiro em [minInclusive, maxExclusive).</summary>
        int Next(int minInclusive, int maxExclusive);
        /// <summary>Número em [0, 1).</summary>
        double NextDouble();
    }
}
