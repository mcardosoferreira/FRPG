namespace Game.Core
{
    // Quanto um jogador perde por atuar fora da posição de origem.
    // Vale para todos os times; os valores ficam no tuning (OutOfPosition...).
    public static class PositionRules
    {
        // Fração perdida em todos os atributos (0 = joga na posição dele).
        public static float Penalty(Position own, Position role, Tuning t)
        {
            if (own == role) return 0;
            if (own == Position.GOL || role == Position.GOL) return t.OutOfPositionKeeper;
            return AreNeighbours(own, role) ? t.OutOfPositionNear : t.OutOfPositionFar;
        }

        // Posições parecidas: ZAG–LAT, ZAG–VOL, VOL–MEI e MEI–ATA (nos dois sentidos).
        static bool AreNeighbours(Position a, Position b)
        {
            bool Pair(Position x, Position y) => (a == x && b == y) || (a == y && b == x);
            return Pair(Position.ZAG, Position.LAT) || Pair(Position.ZAG, Position.VOL)
                || Pair(Position.VOL, Position.MEI) || Pair(Position.MEI, Position.ATA);
        }
    }
}
