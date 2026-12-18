using QuietBlocks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    public sealed class TrayView
    {
        readonly Image[] slots = new Image[BoardOps.Slots];
        readonly PieceView[] pieces = new PieceView[BoardOps.Slots];

        Layout layout;

        public TrayView(Transform parent)
        {
            for (int i = 0; i < slots.Length; i++) slots[i] = UiFactory.NewRounded("Slot", parent, Palette.Slot, 22f);
            for (int i = 0; i < pieces.Length; i++) pieces[i] = new PieceView(parent);
        }

        public void ApplyLayout(in Layout l)
        {
            layout = l;
            for (int i = 0; i < slots.Length; i++) UiFactory.SetBox(slots[i].rectTransform, l.Slots[i]);
        }

        // Слот, из которого сейчас тащат фигуру, остаётся пустым
        public void Render(Piece[] tray, int hiddenSlot)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = i < tray.Length ? tray[i] : null;
                if (piece == null || i == hiddenSlot)
                {
                    pieces[i].Hide();
                    continue;
                }

                var pos = layout.TrayPiecePos(i, piece);
                pieces[i].Show(piece, pos.x, pos.y, Layout.TrayCell);
            }
        }
    }
}
