using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace QuietBlocks.Core
{
    // Незаконченная партия в одну строку: её пишут при сворачивании и читают при запуске.
    // Формат: v1;счёт;серия;64 клетки через запятую;три фигуры через | (- значит пустой слот)
    public static class GameSnapshot
    {
        const string Version = "v1";
        const string EmptySlot = "-";

        public static string Encode(GameState state)
        {
            if (state == null || state.Over) return null;

            var sb = new StringBuilder(256);
            sb.Append(Version).Append(';');
            sb.Append(state.Score.ToString(CultureInfo.InvariantCulture)).Append(';');
            sb.Append(state.Combo.ToString(CultureInfo.InvariantCulture)).Append(';');

            for (int i = 0; i < state.Board.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(state.Board[i].ToString(CultureInfo.InvariantCulture));
            }

            sb.Append(';');
            for (int i = 0; i < state.Tray.Length; i++)
            {
                if (i > 0) sb.Append('|');
                sb.Append(state.Tray[i] != null ? state.Tray[i].Id : EmptySlot);
            }

            return sb.ToString();
        }

        // Null для пустой, битой, чужой версии или уже проигранной партии: тогда начинается новая
        public static GameState Decode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            var parts = text.Split(';');
            if (parts.Length != 5 || parts[0] != Version) return null;

            if (!TryInt(parts[1], out int score) || score < 0) return null;
            if (!TryInt(parts[2], out int combo) || combo < 0 || combo > Tuning.ComboMax) return null;

            var cells = parts[3].Split(',');
            if (cells.Length != BoardOps.CellCount) return null;

            var board = new int[BoardOps.CellCount];
            for (int i = 0; i < cells.Length; i++)
            {
                if (!TryInt(cells[i], out int c)) return null;
                if (c != BoardOps.Empty && (c < 0 || c >= PieceColor.Count)) return null;
                board[i] = c;
            }

            var ids = parts[4].Split('|');
            if (ids.Length != BoardOps.Slots) return null;

            var tray = new Piece[BoardOps.Slots];
            bool any = false;
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == EmptySlot) continue;
                if (!PieceSet.TryById(ids[i], out var piece)) return null;
                tray[i] = piece;
                any = true;
            }

            // Пустой лоток в живой партии не бывает: его добирают сразу после третьего хода
            if (!any) return null;

            var state = new GameState
            {
                Board = board,
                Tray = tray,
                Score = score,
                Combo = combo,
                Over = BoardOps.IsGameOver(board, tray),
            };

            return state.Over ? null : state;
        }

        static bool TryInt(string s, out int value) =>
            int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }
}
