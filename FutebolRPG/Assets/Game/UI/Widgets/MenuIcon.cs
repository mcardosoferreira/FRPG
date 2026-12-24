using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Ícones de linha do menu do topo, desenhados num quadro de 24×24 na cor do texto do botão.
    public class MenuIcon : VisualElement
    {
        public enum Kind { Semana, Eventos, Treino, Escalacao, Elenco, Tecnico, Tabela }

        const float Frame = 24f;
        const float Stroke = 2f;

        readonly Kind kind;

        public MenuIcon(Kind kind)
        {
            this.kind = kind;
            AddToClassList("icone");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            var area = contentRect;
            if (area.width <= 0 || area.height <= 0) return;
            float scale = Mathf.Min(area.width, area.height) / Frame;
            var p = context.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = Stroke * scale;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            Vector2 At(float x, float y) => area.position + new Vector2(x, y) * scale;
            // Pontos em pares x, y.
            void Line(bool closed, params float[] xy)
            {
                p.BeginPath();
                p.MoveTo(At(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(At(xy[i], xy[i + 1]));
                if (closed) p.ClosePath();
                p.Stroke();
            }
            void Box(float x0, float y0, float x1, float y1) => Line(true, x0, y0, x1, y0, x1, y1, x0, y1);

            switch (kind)
            {
                case Kind.Semana:
                    Line(true, 3, 11, 12, 4, 21, 11, 21, 20, 3, 20);
                    Line(false, 9, 20, 9, 14, 15, 14, 15, 20);
                    break;
                case Kind.Eventos:
                    Box(5, 5, 19, 20);
                    Line(false, 5, 10, 19, 10);
                    Line(false, 9, 3, 9, 7);
                    Line(false, 15, 3, 15, 7);
                    break;
                case Kind.Treino:
                    Line(false, 4, 9, 4, 15);
                    Line(false, 7, 6, 7, 18);
                    Line(false, 17, 6, 17, 18);
                    Line(false, 20, 9, 20, 15);
                    Line(false, 7, 12, 17, 12);
                    break;
                case Kind.Escalacao:
                    Box(4, 4, 20, 20);
                    Line(false, 4, 12, 20, 12);
                    break;
                case Kind.Elenco:
                    p.BeginPath();
                    p.Arc(At(9, 7.5f), 3.5f * scale, 0f, 360f);
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(At(2, 20));
                    p.BezierCurveTo(At(2, 16), At(5, 14), At(9, 14));
                    p.BezierCurveTo(At(13, 14), At(16, 16), At(16, 20));
                    p.Stroke();
                    p.BeginPath();
                    p.Arc(At(15.2f, 7.5f), 3.5f * scale, -59f, 59f);
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(At(19, 14.5f));
                    p.BezierCurveTo(At(21, 15.5f), At(22, 17.5f), At(22, 20));
                    p.Stroke();
                    break;
                case Kind.Tecnico:
                    Box(5, 4, 19, 21);
                    Box(9, 2, 15, 6);
                    Line(false, 9, 11, 15, 11);
                    Line(false, 9, 15, 15, 15);
                    break;
                case Kind.Tabela:
                    Line(false, 5, 20, 5, 13, 9, 13, 9, 20);
                    Line(false, 10, 20, 10, 5, 14, 5, 14, 20);
                    Line(false, 15, 20, 15, 10, 19, 10, 19, 20);
                    Line(false, 3, 20, 21, 20);
                    break;
            }
        }
    }

    // O escudo ao lado do nome do time: metade verde, metade amarela.
    public class ShieldIcon : VisualElement
    {
        // Cores do tema (o Painter2D não lê variáveis USS).
        static readonly Color Left = new Color32(0x22, 0xA8, 0x61, 255);
        static readonly Color Right = new Color32(0xFF, 0xC2, 0x47, 255);

        public ShieldIcon()
        {
            AddToClassList("escudo");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            var area = contentRect;
            if (area.width <= 0 || area.height <= 0) return;
            float scale = Mathf.Min(area.width / 40f, area.height / 46f);
            Vector2 At(float x, float y) => area.position + new Vector2(x, y) * scale;
            var p = context.painter2D;

            p.fillColor = Left;
            p.BeginPath();
            p.MoveTo(At(2, 3));
            p.LineTo(At(38, 3));
            p.LineTo(At(38, 25));
            p.BezierCurveTo(At(38, 35), At(30, 41), At(20, 45));
            p.BezierCurveTo(At(10, 41), At(2, 35), At(2, 25));
            p.ClosePath();
            p.Fill();

            p.fillColor = Right;
            p.BeginPath();
            p.MoveTo(At(20, 3));
            p.LineTo(At(20, 45));
            p.BezierCurveTo(At(30, 41), At(38, 35), At(38, 25));
            p.LineTo(At(38, 3));
            p.ClosePath();
            p.Fill();
        }
    }
}
