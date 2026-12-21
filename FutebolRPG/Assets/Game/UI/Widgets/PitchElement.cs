using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    // O campo visto de cima, na vertical: gol adversário no topo, o nosso no fundo.
    // Desenha só as linhas (contorno, meio-campo, círculo central e as duas grandes áreas)
    // e põe um botão por slot, nas coordenadas de 0 a 1 que o view model calculou.
    public class PitchElement : VisualElement
    {
        // Cor --cal do tema ("Prancheta Viva"). O Painter2D não lê variáveis USS, então a cor fica aqui.
        static readonly Color LineColor = new Color32(0x2C, 0x4A, 0x3F, 255);
        const float LineWidth = 4f;
        // Margem do contorno em relação à borda do elemento (fração do lado menor).
        const float Margin = 0.03f;

        readonly List<Button> slotButtons = new List<Button>();

        // Avisa qual slot (índice na lista dada ao SetSlots) foi clicado.
        public event Action<int> SlotClicked;

        public IReadOnlyList<Button> SlotButtons => slotButtons;

        public PitchElement()
        {
            AddToClassList("campo");
            generateVisualContent += Draw;
            // O tamanho final só sai depois do layout: desenha de novo quando mudar.
            RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
        }

        // Recria os slots. x e y vão de 0 a 1 (y = 0 no topo); label é o texto do botão.
        public void SetSlots(IReadOnlyList<(float x, float y, string label)> slots)
        {
            foreach (var b in slotButtons) b.RemoveFromHierarchy();
            slotButtons.Clear();

            for (int i = 0; i < slots.Count; i++)
            {
                int index = i;
                var button = new Button { name = "slot-" + i, text = slots[i].label };
                button.AddToClassList("slot-campo");
                button.style.position = Position.Absolute;
                button.style.left = Length.Percent(slots[i].x * 100f);
                button.style.top = Length.Percent(slots[i].y * 100f);
                // O ponto do slot é o centro do botão, não o canto.
                button.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
                UiKit.OnClick(button, () => SlotClicked?.Invoke(index));
                Add(button);
                slotButtons.Add(button);
            }
        }

        void Draw(MeshGenerationContext context)
        {
            var area = contentRect;
            if (area.width <= 0 || area.height <= 0) return;

            var painter = context.painter2D;
            painter.lineWidth = LineWidth;
            painter.strokeColor = LineColor;

            float m = Margin * Mathf.Min(area.width, area.height);
            float left = area.xMin + m, right = area.xMax - m, top = area.yMin + m, bottom = area.yMax - m;
            float width = right - left, height = bottom - top;
            float midY = top + height / 2f;

            // Contorno
            Rectangle(painter, left, top, width, height);

            // Linha do meio-campo e círculo central
            painter.BeginPath();
            painter.MoveTo(new Vector2(left, midY));
            painter.LineTo(new Vector2(right, midY));
            painter.Stroke();
            painter.BeginPath();
            painter.Arc(new Vector2(left + width / 2f, midY), width * 0.14f, 0f, 360f);
            painter.Stroke();

            // Grandes áreas (uma em cada ponta)
            float areaW = width * 0.56f, areaH = height * 0.16f;
            float areaX = left + (width - areaW) / 2f;
            Rectangle(painter, areaX, top, areaW, areaH);
            Rectangle(painter, areaX, bottom - areaH, areaW, areaH);
        }

        static void Rectangle(Painter2D painter, float x, float y, float w, float h)
        {
            painter.BeginPath();
            painter.MoveTo(new Vector2(x, y));
            painter.LineTo(new Vector2(x + w, y));
            painter.LineTo(new Vector2(x + w, y + h));
            painter.LineTo(new Vector2(x, y + h));
            painter.ClosePath();
            painter.Stroke();
        }
    }
}
