using System.Collections.Generic;
using System.Linq;
using QuietBlocks.Core;
using NUnit.Framework;

namespace QuietBlocks.Tests
{
    public class LogicTests
    {
        const int Size = BoardOps.Size;
        const int Cells = BoardOps.CellCount;

        // Любой непустой цвет, чтобы отличать занятую клетку от свободной
        const int Fill = 0;

        static Piece P(string id) => PieceSet.ById(id);

        static IRng Rng(uint seed) => new Mulberry32(seed);

        // Поле из восьми строк, '#' занято, '.' свободно
        static int[] BoardFrom(params string[] rows)
        {
            Assert.AreEqual(Size, rows.Length);
            var board = BoardOps.CreateBoard();
            for (int y = 0; y < rows.Length; y++)
            {
                Assert.AreEqual(Size, rows[y].Length);
                for (int x = 0; x < Size; x++)
                {
                    if (rows[y][x] == '#') board[y * Size + x] = Fill;
                }
            }
            return board;
        }

        static int FilledCount(int[] board) => board.Count(c => c != BoardOps.Empty);

        static GameState StateWith(int[] board, Piece[] tray, int combo = 0)
        {
            return new GameState { Board = board, Tray = tray, Score = 0, Combo = combo, Over = false };
        }

        static int[] FilledBoard()
        {
            var board = BoardOps.CreateBoard();
            for (int i = 0; i < Cells; i++) board[i] = Fill;
            return board;
        }

        [Test]
        public void PieceSetIsSaneAndUnique()
        {
            Assert.AreEqual(29, PieceSet.All.Length);
            foreach (var p in PieceSet.All)
            {
                Assert.Greater(p.Size, 0, $"{p.Id} пустая");
                Assert.LessOrEqual(p.W, Size, $"{p.Id} шире поля");
                Assert.LessOrEqual(p.H, Size, $"{p.Id} выше поля");
                Assert.AreEqual(p.Size, p.Cells.Length);
                Assert.Greater(p.Weight, 0, $"{p.Id} без веса");
            }
            Assert.AreEqual(PieceSet.All.Length, PieceSet.All.Select(p => p.Id).Distinct().Count());
        }

        [Test]
        public void CanPlaceRespectsEdgesAndOccupiedCells()
        {
            var board = BoardOps.CreateBoard();
            Assert.IsTrue(BoardOps.CanPlace(board, P("h5"), 0, 0));
            Assert.IsTrue(BoardOps.CanPlace(board, P("h5"), 3, 7));
            Assert.IsFalse(BoardOps.CanPlace(board, P("h5"), 4, 0), "выход за правый край");
            Assert.IsFalse(BoardOps.CanPlace(board, P("v5"), 0, 4), "выход за нижний край");
            Assert.IsFalse(BoardOps.CanPlace(board, P("single"), -1, 0));
            Assert.IsFalse(BoardOps.CanPlace(board, P("single"), 0, Size));

            var busy = BoardOps.Place(board, P("sq2"), 0, 0);
            Assert.IsFalse(BoardOps.CanPlace(busy, P("single"), 1, 1), "клетка занята");
            Assert.IsTrue(BoardOps.CanPlace(busy, P("single"), 2, 0));
        }

        [Test]
        public void PlaceDoesNotMutateSource()
        {
            var board = BoardOps.CreateBoard();
            var next = BoardOps.Place(board, P("sq2"), 2, 2);
            Assert.AreEqual(0, FilledCount(board));
            Assert.AreEqual(4, FilledCount(next));
        }

        [Test]
        public void ClearsSingleRow()
        {
            var board = BoardFrom(
                "#.......",
                "........",
                "........",
                "#######.",
                "........",
                "........",
                "........",
                "........");

            var r = GameRules.ApplyMove(StateWith(board, new[] { P("single"), null, null }), 0, 7, 3, Rng(1));

            CollectionAssert.AreEqual(new[] { 3 }, r.Rows);
            CollectionAssert.IsEmpty(r.Cols);
            Assert.AreEqual(1, r.Lines);
            Assert.AreEqual(Size, r.Cleared.Count);
            Assert.IsFalse(r.Perfect);
            // Остаётся только клетка (0,0)
            Assert.AreEqual(1, FilledCount(r.State.Board));
            // 1 очко за клетку фигуры + 1*1*10 за линию при множителе x1
            Assert.AreEqual(1 + Tuning.ClearUnit, r.Gained);
        }

        [Test]
        public void ClearsSingleColumn()
        {
            var board = BoardFrom(
                "#.#.....",
                "..#.....",
                "..#.....",
                "..#.....",
                "..#.....",
                "..#.....",
                "..#.....",
                "........");

            var r = GameRules.ApplyMove(StateWith(board, new[] { P("single"), null, null }), 0, 2, 7, Rng(2));

            CollectionAssert.IsEmpty(r.Rows);
            CollectionAssert.AreEqual(new[] { 2 }, r.Cols);
            Assert.AreEqual(Size, r.Cleared.Count);
            Assert.AreEqual(1, FilledCount(r.State.Board));
            Assert.AreEqual(1 + Tuning.ClearUnit, r.Gained);
        }

        [Test]
        public void CrossingCellIsClearedOnce()
        {
            var board = BoardFrom(
                "#.#.....",
                "..#.....",
                "..#.....",
                "##.#####",
                "..#.....",
                "..#.....",
                "..#.....",
                "..#.....");

            var r = GameRules.ApplyMove(StateWith(board, new[] { P("single"), null, null }), 0, 2, 3, Rng(3));

            CollectionAssert.AreEqual(new[] { 3 }, r.Rows);
            CollectionAssert.AreEqual(new[] { 2 }, r.Cols);
            Assert.AreEqual(2, r.Lines);
            // 8 + 8 - 1 общая клетка
            Assert.AreEqual(Size * 2 - 1, r.Cleared.Count);
            Assert.AreEqual(1 + 2 * 2 * Tuning.ClearUnit, r.Gained);
            Assert.AreEqual(1, FilledCount(r.State.Board));
        }

        [Test]
        public void FullClearGivesBonus()
        {
            var board = BoardFrom(
                "..#.....",
                "..#.....",
                "..#.....",
                "##.#####",
                "..#.....",
                "..#.....",
                "..#.....",
                "..#.....");

            var r = GameRules.ApplyMove(StateWith(board, new[] { P("single"), null, null }), 0, 2, 3, Rng(4));

            Assert.IsTrue(r.Perfect);
            Assert.AreEqual(0, FilledCount(r.State.Board));
            Assert.AreEqual(1 + 2 * 2 * Tuning.ClearUnit + Tuning.FullClearBonus, r.Gained);
        }

        [Test]
        public void FindAndClearLinesStandAlone()
        {
            var board = BoardFrom(
                "########",
                "#.......",
                "#.......",
                "#.......",
                "#.......",
                "#.......",
                "#.......",
                "#.......");

            var lines = BoardOps.FindFullLines(board);
            CollectionAssert.AreEqual(new[] { 0 }, lines.Rows);
            CollectionAssert.AreEqual(new[] { 0 }, lines.Cols);

            var res = BoardOps.ClearLines(board, lines.Rows, lines.Cols);
            Assert.AreEqual(Size * 2 - 1, res.Cells.Count);
            Assert.AreEqual(0, FilledCount(res.Board));
            Assert.AreEqual(Size * 2 - 1, FilledCount(board), "исходное поле не меняется");
        }

        [Test]
        public void EveryPieceFitsOnEmptyBoard()
        {
            var board = BoardOps.CreateBoard();
            foreach (var p in PieceSet.All) Assert.IsTrue(BoardOps.Fits(board, p), $"{p.Id} не помещается на пустое поле");
        }

        [Test]
        public void OnlySingleFitsOnAlmostFullBoard()
        {
            var board = FilledBoard();
            board[0] = BoardOps.Empty;

            foreach (var p in PieceSet.All)
            {
                Assert.AreEqual(p.Id == "single", BoardOps.Fits(board, p), $"{p.Id} посчитан неверно");
            }
        }

        [Test]
        public void GameOverWhenNothingFits()
        {
            var board = FilledBoard();
            board[0] = BoardOps.Empty;
            board[Cells - 1] = BoardOps.Empty;

            Assert.IsTrue(BoardOps.IsGameOver(board, new[] { P("h2"), P("v2"), P("sq2") }));
            Assert.IsFalse(BoardOps.IsGameOver(board, new[] { P("h2"), P("single"), P("sq2") }),
                "одиночный блок ещё помещается");
            Assert.IsFalse(BoardOps.IsGameOver(board, new[] { null, null, P("single") }), "пустые слоты игнорируются");
            Assert.IsTrue(BoardOps.IsGameOver(board, new Piece[] { null, null, null }), "пустой лоток это конец игры");
        }

        [Test]
        public void DealAlwaysContainsAFittingPiece()
        {
            for (uint seed = 1; seed <= 200; seed++)
            {
                var rng = Rng(seed);
                // Поля разной заполненности, включая почти полное
                var board = BoardOps.CreateBoard();
                int fill = (int)(seed % (Cells - 1));
                for (int i = 0; i < fill; i++) board[i] = Fill;

                var tray = Dealer.DealTray(board, rng);
                Assert.AreEqual(3, tray.Length);
                foreach (var p in tray)
                {
                    Assert.IsNotNull(p);
                    Assert.Greater(p.Size, 0);
                }
                Assert.IsTrue(tray.Any(p => BoardOps.Fits(board, p)),
                    $"seed {seed}, заполнено {fill}: ни одна фигура не помещается");
            }
        }

        [Test]
        public void BigPiecesAreRarerOnCrowdedBoard()
        {
            var empty = BoardOps.CreateBoard();
            var crowded = BoardOps.CreateBoard();
            for (int i = 0; i < 48; i++) crowded[i] = Fill;

            int bigOnEmpty = 0;
            int bigOnCrowded = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                bigOnEmpty += Dealer.DealTray(empty, Rng(seed)).Count(p => p.Size >= 5);
                bigOnCrowded += Dealer.DealTray(crowded, Rng(seed)).Count(p => p.Size >= 5);
            }

            Assert.Less(bigOnCrowded, bigOnEmpty,
                $"на полном поле крупных не меньше: {bigOnCrowded} против {bigOnEmpty}");
        }

        [Test]
        public void PlacementScoresOnePerCellAndResetsCombo()
        {
            var state = StateWith(BoardOps.CreateBoard(), new[] { P("sq2"), null, null }, 4);
            var r = GameRules.ApplyMove(state, 0, 0, 0, Rng(5));

            Assert.AreEqual(0, r.Lines);
            Assert.AreEqual(P("sq2").Size, r.Gained);
            Assert.AreEqual(0, r.State.Combo);
            Assert.AreEqual(4, r.State.Score);
        }

        [Test]
        public void ComboMultiplierGrowsOnStreak()
        {
            var state = StateWith(
                BoardFrom(
                    "#######.",
                    "#######.",
                    "#######.",
                    "........",
                    "........",
                    "#.......",
                    "........",
                    "........"),
                new[] { P("single"), P("single"), P("single") });

            var rng = Rng(6);
            var gains = new List<int>();
            var combos = new List<int>();

            for (int y = 0; y < 3; y++)
            {
                var r = GameRules.ApplyMove(state, y, 7, y, rng);
                Assert.AreEqual(1, r.Lines, $"ход {y} должен очистить строку");
                gains.Add(r.Gained);
                combos.Add(r.State.Combo);
                state = r.State;
            }

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, combos);
            CollectionAssert.AreEqual(
                new[] { 1 + 1 * Tuning.ClearUnit, 1 + 2 * Tuning.ClearUnit, 1 + 3 * Tuning.ClearUnit },
                gains);
            Assert.AreEqual(63, state.Score);
        }

        [Test]
        public void MoveWithoutClearResetsStreak()
        {
            var state = StateWith(
                BoardFrom(
                    "#######.",
                    "........",
                    "........",
                    "........",
                    "........",
                    "#.......",
                    "........",
                    "........"),
                new[] { P("single"), P("single"), null });

            var rng = Rng(7);

            state = GameRules.ApplyMove(state, 0, 7, 0, rng).State;
            Assert.AreEqual(1, state.Combo);

            var r = GameRules.ApplyMove(state, 1, 3, 3, rng);
            Assert.AreEqual(0, r.Lines);
            Assert.AreEqual(0, r.State.Combo);
            Assert.AreEqual(1 + Tuning.ClearUnit + 1, r.State.Score);
        }

        [Test]
        public void TrayRefillsOnlyWhenEmpty()
        {
            var state = StateWith(BoardOps.CreateBoard(), new[] { P("single"), P("single"), P("single") });
            var rng = Rng(8);

            var r = GameRules.ApplyMove(state, 0, 0, 0, rng);
            Assert.IsFalse(r.Refilled);
            CollectionAssert.AreEqual(new[] { null, "single", "single" }, r.State.Tray.Select(p => p?.Id));

            r = GameRules.ApplyMove(r.State, 1, 2, 0, rng);
            Assert.IsFalse(r.Refilled);

            r = GameRules.ApplyMove(r.State, 2, 4, 0, rng);
            Assert.IsTrue(r.Refilled);
            Assert.AreEqual(3, r.State.Tray.Count(p => p != null));
        }

        [Test]
        public void ImpossibleMoveReturnsNullAndKeepsState()
        {
            var board = BoardOps.Place(BoardOps.CreateBoard(), P("sq2"), 0, 0);
            var state = StateWith(board, new[] { P("single"), null, null });

            Assert.IsNull(GameRules.ApplyMove(state, 0, 0, 0, Rng(9)), "клетка занята");
            Assert.IsNull(GameRules.ApplyMove(state, 0, Size, 0, Rng(9)), "за границей");
            Assert.IsNull(GameRules.ApplyMove(state, 1, 4, 4, Rng(9)), "пустой слот");
            Assert.AreEqual(4, FilledCount(state.Board));
            Assert.AreEqual(0, state.Score);
        }

        [Test]
        public void MoveDoesNotMutateSourceState()
        {
            var state = StateWith(BoardOps.CreateBoard(), new[] { P("sq3"), P("single"), P("single") });
            var r = GameRules.ApplyMove(state, 0, 1, 1, Rng(10));

            Assert.AreEqual(0, FilledCount(state.Board), "исходное поле изменилось");
            Assert.AreEqual("sq3", state.Tray[0].Id, "исходный лоток изменился");
            Assert.AreEqual(0, state.Score);
            Assert.AreEqual(9, FilledCount(r.State.Board));
        }

        [Test]
        public void NewGameStartsClean()
        {
            var state = GameRules.CreateState(Rng(11));
            Assert.AreEqual(0, FilledCount(state.Board));
            Assert.AreEqual(3, state.Tray.Length);
            Assert.AreEqual(0, state.Score);
            Assert.AreEqual(0, state.Combo);
            Assert.IsFalse(state.Over);
        }

        [Test]
        public void WholeGamePlaysOutWithoutErrors()
        {
            var rng = Rng(12);
            var state = GameRules.CreateState(rng);
            int moves = 0;

            while (!state.Over && moves < 5000)
            {
                if (!TryAnyMove(ref state, rng)) break;
                moves++;
            }

            Assert.Greater(moves, 0, "не сделано ни одного хода");
            Assert.IsTrue(state.Over, "партия не дошла до конца игры");
            Assert.Greater(state.Score, 0);
            Assert.AreEqual(Cells, state.Board.Length);
        }

        static bool TryAnyMove(ref GameState state, IRng rng)
        {
            for (int slot = 0; slot < state.Tray.Length; slot++)
            {
                var piece = state.Tray[slot];
                if (piece == null) continue;

                for (int y = 0; y <= Size - piece.H; y++)
                {
                    for (int x = 0; x <= Size - piece.W; x++)
                    {
                        if (!BoardOps.CanPlace(state.Board, piece, x, y)) continue;
                        state = GameRules.ApplyMove(state, slot, x, y, rng).State;
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
