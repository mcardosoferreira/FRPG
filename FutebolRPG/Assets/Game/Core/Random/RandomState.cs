namespace Game.Core
{
    /// <summary>Estado salvável do gerador (campos públicos para serializar em JSON).</summary>
    [System.Serializable]
    public class RandomState
    {
        public ulong S0;
        public ulong S1;
    }
}
