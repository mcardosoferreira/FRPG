using System.Collections.Generic;
using System.Linq;

namespace Game.Presentation
{
    // O que a tela inicial mostra, a partir dos slots (a leitura dos arquivos fica na camada Unity).
    public class StartScreenViewModel
    {
        public bool CanContinue;
        // O time e o momento da carreira que "Continuar" abre ("" sem nenhuma).
        public string CareerTeam = "";
        public string CareerDetails = "";
        // Por que "Continuar" está desligado ("" quando dá para continuar).
        public string ContinueBlockedReason = "";

        // mostRecent: o slot da carreira usada por último; -1 se nenhuma abre.
        public static StartScreenViewModel From(IReadOnlyList<SlotViewModel> slots, int mostRecent)
        {
            var career = slots.FirstOrDefault(s => s.Slot == mostRecent && s.CanLoad);
            if (career != null)
                return new StartScreenViewModel { CanContinue = true, CareerTeam = career.Title, CareerDetails = career.Details };
            return new StartScreenViewModel
            {
                ContinueBlockedReason = slots.All(s => s.IsEmpty) ? ScreenTexts.NoCareer : ScreenTexts.NoCareerOpens,
            };
        }
    }
}
