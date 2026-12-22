using UnityEngine.UIElements;

namespace Game.UI
{
    // Barra horizontal (moral, fadiga, XP, atributo): um trilho com um preenchimento de 0% a 100%.
    // Só desenha; quem decide o valor é o view model.
    public class MeterBar : VisualElement
    {
        readonly VisualElement fill;

        public MeterBar()
        {
            AddToClassList("medidor");
            fill = new VisualElement();
            fill.AddToClassList("medidor__preenchimento");
            Add(fill);
        }

        // Preenche value/max da barra (fora de 0..max fica vazia ou cheia).
        public void Set(float value, float max)
        {
            float fraction = max <= 0 ? 0 : value / max;
            SetFraction(fraction);
        }

        public void SetFraction(float fraction)
        {
            if (fraction < 0) fraction = 0;
            if (fraction > 1) fraction = 1;
            fill.style.width = Length.Percent(fraction * 100f);
        }
    }
}
