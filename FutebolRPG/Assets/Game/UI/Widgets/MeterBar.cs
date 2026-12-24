using UnityEngine.UIElements;

namespace Game.UI
{
    // Barra horizontal (moral, fadiga, XP, atributo): um trilho com um preenchimento de 0% a 100%.
    // Só desenha; quem decide o valor é o view model.
    public class MeterBar : VisualElement
    {
        readonly VisualElement fill;
        // Trecho em destaque logo depois do preenchimento: quanto a barra vai crescer (vazio por padrão).
        readonly VisualElement forecast;

        public MeterBar()
        {
            AddToClassList("medidor");
            fill = new VisualElement();
            fill.AddToClassList("medidor__preenchimento");
            Add(fill);
            forecast = new VisualElement();
            forecast.AddToClassList("medidor__previsao");
            Add(forecast);
        }

        // Preenche value/max da barra (fora de 0..max fica vazia ou cheia).
        public void Set(float value, float max)
        {
            float fraction = max <= 0 ? 0 : value / max;
            SetFraction(fraction);
        }

        public void SetFraction(float fraction) => SetFractions(fraction, fraction);

        // Valor atual e valor previsto (0 a 1). O previsto só aparece se for maior que o atual.
        public void SetFractions(float current, float predicted)
        {
            current = Clamp01(current);
            predicted = Clamp01(predicted);
            fill.style.width = Length.Percent(current * 100f);
            forecast.style.width = Length.Percent(predicted > current ? (predicted - current) * 100f : 0f);
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
