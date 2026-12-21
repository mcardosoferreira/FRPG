using Game.Core;

namespace Game.Presentation
{
    // A cor de cada linha do relato, pelo sentido dela ("Prancheta Viva": cada acento só com o seu sentido).
    // Devolve o nome da classe USS; a tela só aplica a classe, sem decidir nada.
    public static class MatchLogStyle
    {
        public const string Traco = "relato--traco";           // traço e sinergia: âmbar
        public const string GolNosso = "relato--gol";          // gol do usuário: giz em negrito
        public const string Tensao = "relato--tensao";         // gol sofrido, cartão e expulsão
        public const string Estrategia = "relato--estrategia"; // ordens dos técnicos

        // "" = sem acento (giz normal). userSide: o lado do usuário, para saber de quem foi o gol.
        public static string ClassFor(MatchLogEntry entry, Side userSide)
        {
            switch (entry.Kind)
            {
                case LogKind.Traco:
                case LogKind.Sinergia:
                    return Traco;
                case LogKind.Gol:
                    return entry.Side == userSide ? GolNosso : Tensao;
                case LogKind.Cartao:
                case LogKind.Expulsao:
                    return Tensao;
                case LogKind.Ordem:
                case LogKind.Substituicao:
                    return Estrategia;
                default:
                    return "";
            }
        }
    }
}
