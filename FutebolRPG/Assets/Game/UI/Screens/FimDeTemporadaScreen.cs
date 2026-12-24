using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Fim da temporada: campeão, posição final, objetivo e "A história do seu elenco" (a recompensa
    // do jogo). "Iniciar novo jogo" leva à escolha de time, e antes pergunta se há progresso não salvo.
    // É uma tela raiz: o Esc não faz nada aqui. Não lê a partida da rodada (ela não existe mais).
    public class FimDeTemporadaScreen : IScreen
    {
        GameApp app;
        Label campeao, posicao, objetivo, pendentes;
        Button escolherTraco;
        VisualElement tabela;
        ScrollView historia;

        public ScreenId Id => ScreenId.FimDeTemporada;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            var root = uxml.Instantiate();
            campeao = root.Q<Label>("campeao");
            posicao = root.Q<Label>("posicao");
            objetivo = root.Q<Label>("objetivo");
            pendentes = root.Q<Label>("pendentes");
            escolherTraco = root.Q<Button>("escolher-traco");
            UiKit.OnClick(escolherTraco, () =>
            {
                var alvo = TraitChoiceViewModel.FirstPending(app.Session);
                if (alvo != null) app.Show(ScreenId.EscolhaTraco, alvo);
            });
            tabela = root.Q("tabela");
            historia = root.Q<ScrollView>("historia");
            UiKit.OnClick(root.Q<Button>("novo-jogo"), () => app.LeaveCareer(() =>
            {
                app.Show(ScreenId.Inicio);
                app.Show(ScreenId.EscolhaTime);
            }));
            UiKit.OnClick(root.Q<Button>("configuracoes"), () => app.OpenSettings());
            return root;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            var vm = SeasonEndViewModel.From(app.Session);

            campeao.text = ScreenTexts.Champion(vm.ChampionName);
            posicao.text = ScreenTexts.FinalPosition(vm.UserFinalPosition);
            objetivo.text = vm.BoardText;
            // Conquista (campeão ou objetivo cumprido) em âmbar; o resto fica na cor normal.
            campeao.EnableInClassList("acento-traco", vm.UserIsChampion);
            objetivo.EnableInClassList("acento-traco", vm.ObjectiveMet);

            pendentes.text = ScreenTexts.SeasonPendingOffers(vm.PendingTraitOffers);
            UiKit.SetShown(pendentes, vm.HasPendingOffers);
            escolherTraco.text = ScreenTexts.ChooseTraitButton;
            UiKit.SetShown(escolherTraco, vm.HasPendingOffers);

            UiKit.FillShortTable(tabela, vm.Table);

            historia.Clear();
            foreach (var p in vm.Players)
            {
                var linha = UiKit.NewLabel(ScreenTexts.SeasonPlayer(p.Name, p.LevelsGained, p.TraitNames), "historia-linha");
                if (p.LevelsGained > 0 || p.TraitNames.Count > 0) linha.AddToClassList("acento-traco");
                historia.Add(linha);
            }
        }
    }
}
