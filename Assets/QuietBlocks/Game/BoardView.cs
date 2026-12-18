using System.Collections.Generic;
using QuietBlocks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    public struct BoardPreview
    {
        public Piece Piece;
        public int Cx;
        public int Cy;
        public List<int> Rows;
        public List<int> Cols;
    }

    public sealed class BoardView
    {
        const int Size = BoardOps.Size;
        const int MaxPieceCells = 9;

        readonly Image panel;
        readonly Image[] empties = new Image[BoardOps.CellCount];
        readonly BlockView[] blocks = new BlockView[BoardOps.CellCount];
        readonly Image[] rowHighlights = new Image[Size];
        readonly Image[] colHighlights = new Image[Size];
        readonly Image[] shadow = new Image[MaxPieceCells];

        Layout layout;

        public BoardView(Transform parent)
        {
            panel = UiFactory.NewRounded("Panel", parent, Palette.Panel, 28f);

            for (int i = 0; i < BoardOps.CellCount; i++)
            {
                empties[i] = UiFactory.NewRounded("Empty", parent, Palette.EmptyCell, 1f);
                blocks[i] = BlockView.Create(parent);
            }

            for (int i = 0; i < Size; i++)
            {
                rowHighlights[i] = UiFactory.NewRounded("RowHighlight", parent, Color.clear, 1f);
                colHighlights[i] = UiFactory.NewRounded("ColHighlight", parent, Color.clear, 1f);
            }

            for (int i = 0; i < MaxPieceCells; i++)
            {
                shadow[i] = UiFactory.NewRounded("Shadow", parent, Color.clear, 1f);
            }
        }

        public void ApplyLayout(in Layout l)
        {
            layout = l;
            float c = Layout.Cell;
            var b = l.Board;

            UiFactory.SetBox(panel.rectTransform, b.X - 12f, b.Y - 12f, b.W + 24f, b.H + 24f);

            for (int gy = 0; gy < Size; gy++)
            {
                for (int gx = 0; gx < Size; gx++)
                {
                    var img = empties[gy * Size + gx];
                    UiFactory.SetBox(img.rectTransform, b.X + gx * c + c * 0.09f, b.Y + gy * c + c * 0.09f,
                        c * 0.82f, c * 0.82f);
                    Shapes.ApplyRounded(img, c * 0.2f);
                }
            }

            for (int i = 0; i < Size; i++)
            {
                UiFactory.SetBox(rowHighlights[i].rectTransform, b.X, b.Y + i * c, b.W, c);
                Shapes.ApplyRounded(rowHighlights[i], c * 0.2f);

                UiFactory.SetBox(colHighlights[i].rectTransform, b.X + i * c, b.Y, c, b.H);
                Shapes.ApplyRounded(colHighlights[i], c * 0.2f);
            }

            foreach (var s in shadow) Shapes.ApplyRounded(s, c * 0.26f);
        }

        public void Render(int[] board, Dictionary<int, float> bounce, BoardPreview? preview, float time)
        {
            float c = Layout.Cell;
            var b = layout.Board;

            for (int gy = 0; gy < Size; gy++)
            {
                for (int gx = 0; gx < Size; gx++)
                {
                    int i = gy * Size + gx;
                    int value = board[i];

                    if (value == BoardOps.Empty)
                    {
                        UiFactory.SetActive(empties[i], true);
                        blocks[i].SetActive(false);
                        continue;
                    }

                    UiFactory.SetActive(empties[i], false);
                    blocks[i].SetActive(true);
                    blocks[i].Set(b.X + gx * c, b.Y + gy * c, c, Palette.Block(value));
                    blocks[i].SetScale(bounce.TryGetValue(i, out float t) ? BounceScale(t) : 1f);
                }
            }

            RenderPreview(preview, time);
        }

        void RenderPreview(BoardPreview? preview, float time)
        {
            if (preview == null)
            {
                foreach (var img in rowHighlights) UiFactory.SetActive(img, false);
                foreach (var img in colHighlights) UiFactory.SetActive(img, false);
                foreach (var img in shadow) UiFactory.SetActive(img, false);
                return;
            }

            var p = preview.Value;
            float c = Layout.Cell;
            var b = layout.Board;

            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 6f);
            var lineColor = new Color(1f, 1f, 1f, 0.08f + 0.07f * pulse);

            for (int i = 0; i < Size; i++)
            {
                bool row = p.Rows != null && p.Rows.Contains(i);
                UiFactory.SetActive(rowHighlights[i], row);
                if (row) rowHighlights[i].color = lineColor;

                bool col = p.Cols != null && p.Cols.Contains(i);
                UiFactory.SetActive(colHighlights[i], col);
                if (col) colHighlights[i].color = lineColor;
            }

            // След установки чуть шире самой фигуры, поэтому читается как тень под ней
            var shadowColor = new Color(1f, 1f, 1f, 0.10f);
            int used = Mathf.Min(p.Piece.Cells.Length, shadow.Length);
            for (int i = 0; i < shadow.Length; i++)
            {
                bool on = i < used;
                UiFactory.SetActive(shadow[i], on);
                if (!on) continue;

                var cell = p.Piece.Cells[i];
                UiFactory.SetBox(shadow[i].rectTransform,
                    b.X + (p.Cx + cell.X) * c, b.Y + (p.Cy + cell.Y) * c, c, c);
                shadow[i].color = shadowColor;
            }
        }

        // Лёгкий перелёт, чтобы установка ощущалась упругой
        static float BounceScale(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float e = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            return 0.55f + 0.45f * e;
        }
    }
}
