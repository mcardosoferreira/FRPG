using Game.Core;

namespace Game.Presentation
{
    // Um slot de carreira como a tela mostra: vazio, com uma carreira, ou com um arquivo que não abre.
    public class SlotViewModel
    {
        public int Slot;
        public bool IsEmpty;
        public bool CanLoad;
        // Título do cartão: o time, "Vazio" ou o aviso de arquivo com problema.
        public string Title = "";
        // Ano e rodada, ou o motivo de não abrir.
        public string Details = "";

        public static SlotViewModel From(int slot, GameSession career, string error)
        {
            var vm = new SlotViewModel { Slot = slot };
            if (career != null)
            {
                vm.CanLoad = true;
                vm.Title = career.UserTeam.Name;
                vm.Details = ScreenTexts.CareerMoment(career);
            }
            else if (error != null)
            {
                vm.Title = ScreenTexts.SlotBroken;
                vm.Details = error;
            }
            else
            {
                vm.IsEmpty = true;
                vm.Title = ScreenTexts.SlotEmpty;
            }
            return vm;
        }
    }
}
