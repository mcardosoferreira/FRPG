namespace Game.Core
{
    public enum Position { GOL, ZAG, LAT, VOL, MEI, ATA }

    // Goleiros usam Reflexo e Posicionamento no lugar de Finalizacao e Drible.
    public enum Attr { Finalizacao, Passe, Drible, Defesa, Fisico, Mentalidade, Reflexo, Posicionamento }

    public enum Side { Home, Away }
}
