using System.Collections.Generic;
using QuietBlocks.Core;
using UnityEngine;

namespace QuietBlocks.Game
{
    // Фигура целиком, блоки берутся из своего пула и переиспользуются
    public sealed class PieceView
    {
        readonly Transform parent;
        readonly List<BlockView> blocks = new List<BlockView>();

        public PieceView(Transform parent)
        {
            this.parent = parent;
        }

        public void Hide()
        {
            foreach (var b in blocks) b.SetActive(false);
        }

        public void Show(Piece piece, float x, float y, float cell, float alpha = 1f)
        {
            if (piece == null)
            {
                Hide();
                return;
            }

            var color = Palette.Block(piece.ColorIndex);
            for (int i = 0; i < piece.Cells.Length; i++)
            {
                var c = piece.Cells[i];
                var block = Get(i);
                block.SetActive(true);
                block.SetScale(1f);
                block.Set(x + c.X * cell, y + c.Y * cell, cell, color, alpha);
            }

            for (int i = piece.Cells.Length; i < blocks.Count; i++) blocks[i].SetActive(false);
        }

        BlockView Get(int index)
        {
            while (blocks.Count <= index) blocks.Add(BlockView.Create(parent));
            return blocks[index];
        }
    }
}
