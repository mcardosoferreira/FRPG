using Game.Core;
using PositionEnum = Game.Core.Position;
using AttrEnum = Game.Core.Attr;

namespace Game.Presentation
{
    // Todos os textos fixos em pt-BR que as telas mostram para os enums do Core.
    // Fica aqui (e não nas telas) para ter teste e para a interface não repetir texto.
    public static class Texts
    {
        public static string Position(PositionEnum p)
        {
            switch (p)
            {
                case PositionEnum.GOL: return "Goleiro";
                case PositionEnum.ZAG: return "Zagueiro";
                case PositionEnum.LAT: return "Lateral";
                case PositionEnum.VOL: return "Volante";
                case PositionEnum.MEI: return "Meia";
                case PositionEnum.ATA: return "Atacante";
                default: return p.ToString();
            }
        }

        // Sigla de 3 letras: é o próprio nome do enum.
        public static string PositionShort(PositionEnum p) => p.ToString();

        public static string Attr(AttrEnum a)
        {
            switch (a)
            {
                case AttrEnum.Finalizacao: return "Finalização";
                case AttrEnum.Passe: return "Passe";
                case AttrEnum.Drible: return "Drible";
                case AttrEnum.Defesa: return "Defesa";
                case AttrEnum.Fisico: return "Físico";
                case AttrEnum.Mentalidade: return "Mentalidade";
                case AttrEnum.Reflexo: return "Reflexo";
                case AttrEnum.Posicionamento: return "Posicionamento";
                default: return a.ToString();
            }
        }

        // Mensagem para uma ordem recusada. Ok = texto vazio (nada a avisar).
        public static string Order(OrderResult r)
        {
            switch (r)
            {
                case OrderResult.Ok: return "";
                case OrderResult.NotEnoughPoints: return "Pontos de ação insuficientes.";
                case OrderResult.NoDecisionOpen: return "Só dá para dar ordens nas pausas.";
                case OrderResult.SideNotDeciding: return "Agora é a vez do adversário decidir.";
                case OrderResult.InvalidArgs: return "Essa ordem não vale agora.";
                default: return "Ordem recusada.";
            }
        }

        // Mensagem para uma habilidade que não pôde ser comprada. Ok = texto vazio.
        public static string Unlock(UnlockResult r)
        {
            switch (r)
            {
                case UnlockResult.Ok: return "";
                case UnlockResult.AlreadyUnlocked: return "Você já tem essa habilidade.";
                case UnlockResult.MissingRequirement: return "Desbloqueie antes a habilidade anterior do ramo.";
                case UnlockResult.NotEnoughPoints: return "Pontos de habilidade insuficientes.";
                case UnlockResult.UnknownSkill: return "Habilidade desconhecida.";
                default: return "Não foi possível comprar a habilidade.";
            }
        }

        // Abreviação do atributo para a lista do elenco: 3 primeiras letras ("Fin", "Fís").
        public static string AttrShort(AttrEnum a) => Attr(a).Substring(0, 3);
    }
}
