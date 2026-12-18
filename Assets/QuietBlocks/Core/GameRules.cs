using System;
using System.Collections.Generic;

namespace QuietBlocks.Core
{
    public sealed class GameState
    {
        public int[] Board;
        public Piece[] Tray;
        public int Score;
        public int Combo;
        public bool Over;
    }

    public sealed class MoveResult
    {
        public GameState State;
        public int Gained;
        public int Lines;
        public List<int> Rows;
        public List<int> Cols;
        public List<ClearedCell> Cleared;
        public bool Perfect;
        public bool Refilled;
        public int Combo;
    }

    public static class GameRules
    {
        public static GameState CreateState(IRng rng)
        {
            var board = BoardOps.CreateBoard();
            return new GameState
            {
                Board = board,
                Tray = Dealer.DealTray(board, rng),
                Score = 0,
                Combo = 0,
                Over = false,
            };
        }

        // Ход целиком: установка, очистка, очки, добор лотка. Null если ход невозможен
        public static MoveResult ApplyMove(GameState state, int slot, int ox, int oy, IRng rng)
        {
            if (slot < 0 || slot >= state.Tray.Length) return null;

            var piece = state.Tray[slot];
            if (piece == null || !BoardOps.CanPlace(state.Board, piece, ox, oy)) return null;

            var board = BoardOps.Place(state.Board, piece, ox, oy);
            var full = BoardOps.FindFullLines(board);
            int lines = full.Count;

            int gained = piece.Size;
            int combo = state.Combo;
            var cleared = new List<ClearedCell>();

            if (lines > 0)
            {
                combo = Math.Min(combo + 1, Tuning.ComboMax);
                var res = BoardOps.ClearLines(board, full.Rows, full.Cols);
                board = res.Board;
                cleared = res.Cells;
                // Множитель комбо применяется только к очкам за очистку
                gained += lines * lines * Tuning.ClearUnit * combo;
            }
            else
            {
                combo = 0;
            }

            bool perfect = lines > 0 && BoardOps.IsBoardEmpty(board);
            if (perfect) gained += Tuning.FullClearBonus;

            var tray = (Piece[])state.Tray.Clone();
            tray[slot] = null;

            bool refilled = IsTrayEmpty(tray);
            if (refilled) tray = Dealer.DealTray(board, rng);

            var next = new GameState
            {
                Board = board,
                Tray = tray,
                Score = state.Score + gained,
                Combo = combo,
                Over = BoardOps.IsGameOver(board, tray),
            };

            return new MoveResult
            {
                State = next,
                Gained = gained,
                Lines = lines,
                Rows = full.Rows,
                Cols = full.Cols,
                Cleared = cleared,
                Perfect = perfect,
                Refilled = refilled,
                Combo = combo,
            };
        }

        static bool IsTrayEmpty(Piece[] tray)
        {
            foreach (var p in tray)
            {
                if (p != null) return false;
            }
            return true;
        }
    }
}
