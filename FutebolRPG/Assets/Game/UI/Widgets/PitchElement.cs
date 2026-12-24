using System;
using System.Collections.Generic;
using Game.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    // O campo visto de cima. Desenha as linhas (contorno, meio-campo, círculo central e as duas
    // grandes áreas), a bola (na partida) e põe um botão por slot (na escalação).
    // As áreas ficam nas duas pontas do campo:
    // - campo em pé (escalação, Upright): gol adversário no topo, o nosso no fundo;
    // - campo deitado (partida): gol do mandante à esquerda, o do visitante à direita.
    public class PitchElement : VisualElement
    {
        // Cores --cal e --giz do tema ("Prancheta Viva"). O Painter2D não lê variáveis USS, então ficam aqui.
        static readonly Color LineColor = new Color32(0x2C, 0x4A, 0x3F, 255);
        static readonly Color BallColor = new Color32(0xEC, 0xE6, 0xD6, 255);
        const float LineWidth = 4f;
        // Margem do contorno em relação à borda do elemento (fração do lado menor).
        const float Margin = 0.03f;
        // Tamanho das linhas, em fração do comprimento (ao longo) e da largura (de lado a lado).
        const float CircleRadius = 0.14f;   // do lado menor
        const float AreaLength = 0.16f;
        const float AreaWidth = 0.56f;
        const float BallRadius = 0.025f;    // do lado menor

        readonly List<Button> slotButtons = new List<Button>();
        // Posição da bola de 0 a 1 (ao longo, de lado a lado); null = sem bola (escalação).
        (float along, float across)? ball;

        // Campo em pé: áreas em cima e embaixo, seja qual for a proporção do elemento.
        public bool Upright { get; set; }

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

        // Põe a bola na zona do lance. O ponto exato vem do PitchLayout (sem sorteio).
        public void SetBall(Game.Core.BallZone zone, int minute)
        {
            var (x, y) = PitchLayout.Ball(zone, minute);
            ball = (x, y);
            MarkDirtyRepaint();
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

            float shortSide = Mathf.Min(area.width, area.height);
            float m = Margin * shortSide;
            var field = new Rect(area.xMin + m, area.yMin + m, area.width - 2 * m, area.height - 2 * m);
            bool lying = !Upright;

            // Converte (ao longo, de lado a lado), de 0 a 1, para um ponto na tela.
            // Deitado: ao longo = x da esquerda para a direita. Em pé: ao longo = y de baixo para cima.
            Vector2 P(float along, float across) => lying
                ? new Vector2(field.xMin + along * field.width, field.yMin + across * field.height)
                : new Vector2(field.xMin + across * field.width, field.yMax - along * field.height);

            // Contorno
            Polygon(painter, P(0, 0), P(1, 0), P(1, 1), P(0, 1));

            // Linha do meio-campo e círculo central
            painter.BeginPath();
            painter.MoveTo(P(0.5f, 0));
            painter.LineTo(P(0.5f, 1));
            painter.Stroke();
            painter.BeginPath();
            painter.Arc(P(0.5f, 0.5f), CircleRadius * Mathf.Min(field.width, field.height), 0f, 360f);
            painter.Stroke();

            // Grandes áreas (uma em cada ponta)
            float a0 = (1 - AreaWidth) / 2f, a1 = a0 + AreaWidth;
            Polygon(painter, P(0, a0), P(AreaLength, a0), P(AreaLength, a1), P(0, a1));
            Polygon(painter, P(1, a0), P(1 - AreaLength, a0), P(1 - AreaLength, a1), P(1, a1));

            // A bola, em giz
            if (ball.HasValue)
            {
                painter.fillColor = BallColor;
                painter.BeginPath();
                painter.Arc(P(ball.Value.along, ball.Value.across), BallRadius * shortSide, 0f, 360f);
                painter.Fill();
            }
        }

        static void Polygon(Painter2D painter, params Vector2[] points)
        {
            painter.BeginPath();
            painter.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++) painter.LineTo(points[i]);
            painter.ClosePath();
            painter.Stroke();
        }
    }
}
