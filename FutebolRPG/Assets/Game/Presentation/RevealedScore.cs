using Game.Core;

namespace Game.Presentation
{
    // Placar e minuto do que a tela já mostrou do relato.
    // O MatchPlayer já calculou o trecho inteiro até a próxima pausa; a tela revela um lance por vez
    // e só conta os gols que já apareceram, para o placar não adiantar a surpresa.
    public class RevealedScore
    {
        public int Home;
        public int Away;
        public int Minute;

        // Chamado para cada linha do relato, na ordem em que aparece na tela.
        public void Reveal(MatchLogEntry entry)
        {
            Minute = entry.Minute;
            if (entry.Kind != LogKind.Gol) return;
            if (entry.Side == Side.Home) Home++;
            else Away++;
        }
    }
}
