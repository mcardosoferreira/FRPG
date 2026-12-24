using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // As telas do jogo (seção 8 do spec).
    public enum ScreenId { Inicio, Semana, Elenco, Jogador, Treino, Evento, Escalacao, Partida, PosJogo, Tabela, Tecnico, FimDeTemporada,
                          // No fim para não mudar o número das telas que já estão ligadas na cena.
                          EscolhaTraco,
                          EscolhaTime, Carreiras }

    // Pedido de partida nova: o hub manda um objeto novo a cada clique em "Jogar partida".
    // A tela da partida só começa uma partida quando recebe um pedido que ainda não atendeu.
    // Mostrar a tela de novo com o mesmo pedido (ex.: voltando do pós-jogo) não começa outra.
    public sealed class NewMatchRequest { }

    // O que o Esc faz: fecha a janela de confirmação, depois o subpainel da tela (ex.: a troca na partida),
    // e só então volta uma tela (quando a tela permite).
    public enum EscapeAction { None, CloseConfirmation, CloseSubPanel, Back }

    // Para qual tela ir nos três momentos em que o destino depende do estado da temporada.
    public static class AppFlow
    {
        // Ao abrir o jogo ou voltar à tela inicial. Sem sessão: tela inicial.
        public static ScreenId OnOpen(GameSession g)
        {
            if (g == null) return ScreenId.Inicio;
            return g.IsSeasonOver ? ScreenId.FimDeTemporada : ScreenId.Semana;
        }

        // Depois do pós-jogo: se foi a última rodada, o fim da temporada; senão, a próxima semana.
        public static ScreenId AfterPostMatch(GameSession g)
            => g.IsSeasonOver ? ScreenId.FimDeTemporada : ScreenId.Semana;

        // Telas "raiz": abrir uma delas zera o caminho de volta, e o Esc nelas não faz nada.
        public static bool IsRoot(ScreenId id)
            => id == ScreenId.Inicio || id == ScreenId.Semana || id == ScreenId.FimDeTemporada;

        // Se Esc/Voltar pode sair desta tela. Na partida não: ela só termina pelo "Ver pós-jogo".
        // No pós-jogo também não: voltar cairia na partida, que já acabou. Ele sai pelo "Continuar".
        public static bool CanGoBack(ScreenId id) => id != ScreenId.Partida && id != ScreenId.PosJogo;

        // O menu do topo acompanha a semana inteira, a partir do caminho de volta (a última é a tela atual).
        // Fica fora da partida, do pós-jogo (e da escolha de traço aberta nele), do início e do fim da temporada.
        public static bool ShowsMenu(IReadOnlyList<ScreenId> path)
            => path.Count > 0 && path[0] == ScreenId.Semana
               && !path.Contains(ScreenId.Partida) && !path.Contains(ScreenId.PosJogo);

        // Qual bloco do menu fica marcado: a ficha e a escolha de traço fazem parte do elenco.
        public static ScreenId MenuBlock(ScreenId current)
            => current == ScreenId.Jogador || current == ScreenId.EscolhaTraco ? ScreenId.Elenco : current;

        public static EscapeAction OnEscape(ScreenId current, bool confirmationOpen, bool subPanelOpen)
        {
            if (confirmationOpen) return EscapeAction.CloseConfirmation;
            if (subPanelOpen) return EscapeAction.CloseSubPanel;
            return CanGoBack(current) ? EscapeAction.Back : EscapeAction.None;
        }
    }
}
