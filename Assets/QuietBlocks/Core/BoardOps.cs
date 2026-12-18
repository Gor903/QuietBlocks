using System.Collections.Generic;

namespace QuietBlocks.Core
{
    public readonly struct ClearedCell
    {
        public readonly int X;
        public readonly int Y;
        public readonly int ColorIndex;

        public ClearedCell(int x, int y, int colorIndex)
        {
            X = x;
            Y = y;
            ColorIndex = colorIndex;
        }
    }

    public struct FullLines
    {
        public List<int> Rows;
        public List<int> Cols;

        public int Count => Rows.Count + Cols.Count;
    }

    public sealed class ClearResult
    {
        public int[] Board;
        public List<ClearedCell> Cells;
    }

    // Чистая логика поля, без отрисовки и без Unity
    public static class BoardOps
    {
        public const int Size = 8;
        public const int CellCount = Size * Size;
        public const int Slots = 3;
        public const int Empty = -1;

        public static int[] CreateBoard()
        {
            var board = new int[CellCount];
            for (int i = 0; i < CellCount; i++) board[i] = Empty;
            return board;
        }

        public static bool CanPlace(int[] board, Piece piece, int ox, int oy)
        {
            if (piece == null) return false;
            if (ox < 0 || oy < 0 || ox + piece.W > Size || oy + piece.H > Size) return false;
            foreach (var c in piece.Cells)
            {
                if (board[(oy + c.Y) * Size + ox + c.X] != Empty) return false;
            }
            return true;
        }

        // Возвращает новое поле, исходное не меняется
        public static int[] Place(int[] board, Piece piece, int ox, int oy)
        {
            var next = (int[])board.Clone();
            foreach (var c in piece.Cells) next[(oy + c.Y) * Size + ox + c.X] = piece.ColorIndex;
            return next;
        }

        public static bool Fits(int[] board, Piece piece)
        {
            if (piece == null) return false;
            for (int y = 0; y <= Size - piece.H; y++)
            {
                for (int x = 0; x <= Size - piece.W; x++)
                {
                    if (CanPlace(board, piece, x, y)) return true;
                }
            }
            return false;
        }

        public static FullLines FindFullLines(int[] board)
        {
            var rows = new List<int>();
            var cols = new List<int>();

            for (int y = 0; y < Size; y++)
            {
                bool full = true;
                for (int x = 0; x < Size; x++)
                {
                    if (board[y * Size + x] == Empty) { full = false; break; }
                }
                if (full) rows.Add(y);
            }

            for (int x = 0; x < Size; x++)
            {
                bool full = true;
                for (int y = 0; y < Size; y++)
                {
                    if (board[y * Size + x] == Empty) { full = false; break; }
                }
                if (full) cols.Add(x);
            }

            return new FullLines { Rows = rows, Cols = cols };
        }

        // Пересечение строки и столбца очищается один раз
        public static ClearResult ClearLines(int[] board, List<int> rows, List<int> cols)
        {
            var next = (int[])board.Clone();
            var marked = new bool[CellCount];
            var cells = new List<ClearedCell>();

            foreach (int y in rows)
            {
                for (int x = 0; x < Size; x++) Mark(next, marked, cells, y * Size + x);
            }
            foreach (int x in cols)
            {
                for (int y = 0; y < Size; y++) Mark(next, marked, cells, y * Size + x);
            }

            return new ClearResult { Board = next, Cells = cells };
        }

        static void Mark(int[] next, bool[] marked, List<ClearedCell> cells, int i)
        {
            if (marked[i]) return;
            marked[i] = true;
            cells.Add(new ClearedCell(i % Size, i / Size, next[i]));
            next[i] = Empty;
        }

        public static bool IsGameOver(int[] board, Piece[] tray)
        {
            foreach (var p in tray)
            {
                if (p != null && Fits(board, p)) return false;
            }
            return true;
        }

        public static double Occupancy(int[] board)
        {
            int n = 0;
            foreach (int c in board)
            {
                if (c != Empty) n++;
            }
            return (double)n / CellCount;
        }

        public static bool IsBoardEmpty(int[] board)
        {
            foreach (int c in board)
            {
                if (c != Empty) return false;
            }
            return true;
        }
    }
}
