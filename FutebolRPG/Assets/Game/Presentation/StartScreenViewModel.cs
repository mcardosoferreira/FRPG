namespace Game.Presentation
{
    // O que a tela inicial mostra. Recebe só o resultado de abrir o save (a leitura do arquivo
    // fica na camada Unity) e decide os botões e as mensagens.
    public class StartScreenViewModel
    {
        public bool CanContinue;
        // Por que "Continuar" está desligado ("" quando dá para continuar).
        public string ContinueBlockedReason = "";
        // Mensagem do save ruim ("" quando não há erro).
        public string ErrorText = "";
        // Começar uma nova temporada por cima de um save válido pede confirmação antes.
        public bool NewSeasonNeedsConfirmation;
        public string ConfirmationText = "";

        // hasValidSave: existe uma temporada salva que abriu sem erro.
        // loadError: mensagem em pt-BR do save que não abriu (null se não houve erro ou não há save).
        public static StartScreenViewModel From(bool hasValidSave, string loadError)
        {
            var vm = new StartScreenViewModel
            {
                CanContinue = hasValidSave,
                ErrorText = loadError ?? "",
                NewSeasonNeedsConfirmation = hasValidSave,
            };
            if (!hasValidSave)
                vm.ContinueBlockedReason = loadError != null ? "O save não pôde ser aberto." : "Nenhuma temporada salva.";
            if (hasValidSave)
                vm.ConfirmationText = "Já existe uma temporada salva. Começar uma nova substitui o save atual.";
            return vm;
        }
    }
}
