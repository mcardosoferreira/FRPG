using Game.Presentation;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Técnico: atributos, pontos de habilidade e as duas árvores (Motivador e Estrategista).
    // Habilidade comprada em cor de estratégia; bloqueada em cor de cal, com o motivo embaixo.
    public class TecnicoScreen : IScreen
    {
        GameApp app;
        Label atributos, extras, pontos;
        VisualElement raiz;

        public ScreenId Id => ScreenId.Tecnico;

        public VisualElement Build(VisualTreeAsset uxml)
        {
            raiz = uxml.Instantiate();
            atributos = raiz.Q<Label>("atributos");
            extras = raiz.Q<Label>("extras");
            pontos = raiz.Q<Label>("pontos");
            UiKit.OnClick(raiz.Q<Button>("voltar"), () => app.Back());
            return raiz;
        }

        public void Refresh(GameApp app, object arg)
        {
            this.app = app;
            var vm = CoachViewModel.From(app.Session);
            atributos.text = ScreenTexts.CoachAttributes(vm);
            extras.text = ScreenTexts.CoachPerks(vm);
            pontos.text = ScreenTexts.SkillPoints(vm);

            foreach (var ramo in vm.Branches)
            {
                var coluna = raiz.Q("ramo-" + ramo.Name);
                coluna.Clear();
                bool anteriorComprada = false;
                for (int i = 0; i < ramo.Nodes.Count; i++)
                {
                    var no = ramo.Nodes[i];
                    if (i > 0)
                    {
                        var ligacao = new VisualElement();
                        ligacao.AddToClassList("ligacao");
                        if (anteriorComprada) ligacao.AddToClassList("ligacao--ativa");
                        coluna.Add(ligacao);
                    }
                    coluna.Add(CriarNo(no));
                    anteriorComprada = no.Unlocked;
                }
            }
        }

        VisualElement CriarNo(CoachViewModel.Node no)
        {
            var caixa = new VisualElement { name = "no-" + no.Id };
            caixa.AddToClassList("habilidade");
            if (no.Unlocked) caixa.AddToClassList("habilidade--comprada");

            caixa.Add(UiKit.NewLabel(no.Name, "habilidade__nome", "fonte-texto-forte"));
            caixa.Add(UiKit.NewLabel(no.Description, "texto"));
            string meta = ScreenTexts.SkillCost(no);
            string requer = ScreenTexts.SkillRequires(no);
            if (requer != "") meta += " · " + requer;
            caixa.Add(UiKit.NewLabel(meta, "rotulo"));

            if (no.Unlocked)
            {
                caixa.Add(UiKit.NewLabel(no.BlockedReason, "motivo", "acento-estrategia"));
                return caixa;
            }
            var comprar = new Button { name = "habilidade-" + no.Id, text = ScreenTexts.Buy };
            comprar.AddToClassList("botao");
            comprar.AddToClassList("botao--pequeno");
            comprar.SetEnabled(no.CanUnlock);
            UiKit.OnClick(comprar, () => Comprar(no));
            caixa.Add(comprar);
            if (!no.CanUnlock) caixa.Add(UiKit.NewLabel(no.BlockedReason, "motivo"));
            return caixa;
        }

        void Comprar(CoachViewModel.Node no)
        {
            app.Act(() =>
            {
                var resultado = app.Session.UnlockSkill(no.Id);
                // Ok vira texto vazio em Texts.Unlock: aí o aviso é o de compra feita.
                string recusa = Texts.Unlock(resultado);
                if (recusa != "") app.Toast(recusa, true);
                else app.Toast(ScreenTexts.SkillBought(no.Name));
            });
        }
    }
}
