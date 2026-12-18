using QuietBlocks.Core;
using UnityEngine;

namespace QuietBlocks.Game
{
    // Спокойная палитра, та же, что в веб-версии
    public static class Palette
    {
        public static readonly Color Bg = Hex("#141821");
        public static readonly Color Panel = Hex("#1c222e");
        public static readonly Color Slot = Hex("#1a202b");
        public static readonly Color EmptyCell = Hex("#232b3a");
        public static readonly Color Text = Hex("#e8eef7");
        public static readonly Color Muted = Hex("#78879b");
        public static readonly Color Accent = Hex("#4ec9b0");
        public static readonly Color Warn = Hex("#e8a857");

        // Затемнение под экранами старта, конца игры и подтверждения
        public static readonly Color Veil = new Color(14f / 255f, 17f / 255f, 23f / 255f, 0.90f);
        public static readonly Color ButtonLabel = Hex("#10161f");
        public static readonly Color PopOutline = new Color(10f / 255f, 13f / 255f, 18f / 255f, 0.75f);
        public static readonly Color IconPlate = new Color(1f, 1f, 1f, 0.05f);

        public static readonly Color[] Blocks = BuildBlocks();

        public static Color Block(int colorIndex)
        {
            if (colorIndex < 0 || colorIndex >= Blocks.Length) return Muted;
            return Blocks[colorIndex];
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a *= a;
            return c;
        }

        static Color[] BuildBlocks()
        {
            var hex = PieceColor.Hex;
            var colors = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++) colors[i] = Hex(hex[i]);
            return colors;
        }

        public static Color Hex(string value)
        {
            if (ColorUtility.TryParseHtmlString(value, out var c)) return c;
            return Color.magenta;
        }
    }
}
