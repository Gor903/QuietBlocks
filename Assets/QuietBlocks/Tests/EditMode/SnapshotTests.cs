using QuietBlocks.Core;
using NUnit.Framework;

namespace QuietBlocks.Tests
{
    // Незаконченная партия переживает закрытие игры, а битая запись не ломает запуск
    public class SnapshotTests
    {
        static GameState Sample()
        {
            var board = BoardOps.CreateBoard();
            board[0] = PieceColor.Square;
            board[9] = PieceColor.Skew;
            board[63] = PieceColor.Single;
            return new GameState
            {
                Board = board,
                Tray = new[] { PieceSet.ById("tee-up"), null, PieceSet.ById("h5") },
                Score = 1234,
                Combo = 3,
                Over = false,
            };
        }

        [Test]
        public void RoundTripKeepsEverything()
        {
            var original = Sample();
            var restored = GameSnapshot.Decode(GameSnapshot.Encode(original));

            Assert.IsNotNull(restored, "своя же запись не прочиталась");
            CollectionAssert.AreEqual(original.Board, restored.Board);
            Assert.AreEqual(original.Score, restored.Score);
            Assert.AreEqual(original.Combo, restored.Combo);
            Assert.IsFalse(restored.Over);
            for (int i = 0; i < BoardOps.Slots; i++) Assert.AreSame(original.Tray[i], restored.Tray[i], $"слот {i}");
        }

        [Test]
        public void FinishedGameIsNotSaved()
        {
            var state = Sample();
            state.Over = true;
            Assert.IsNull(GameSnapshot.Encode(state));
        }

        [Test]
        public void DeadEndBoardIsNotResumed()
        {
            // Поле забито целиком: ни одна фигура не встанет, продолжать нечего
            var board = BoardOps.CreateBoard();
            for (int i = 0; i < board.Length; i++) board[i] = PieceColor.Line;
            string text = GameSnapshot.Encode(new GameState
            {
                Board = board,
                Tray = new[] { PieceSet.ById("single"), null, null },
                Score = 10,
                Combo = 0,
                Over = false,
            });
            Assert.IsNull(GameSnapshot.Decode(text));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("v0;0;0;-1;single|-|-")]
        [TestCase("v1;abc;0;-1;single|-|-")]
        [TestCase("v1;-5;0;-1;single|-|-")]
        [TestCase("v1;0;99;-1;single|-|-")]
        public void BrokenTextIsIgnored(string text)
        {
            Assert.IsNull(GameSnapshot.Decode(text));
        }

        [Test]
        public void BrokenBoardOrTrayIsIgnored()
        {
            string good = GameSnapshot.Encode(Sample());
            var parts = good.Split(';');

            Assert.IsNull(GameSnapshot.Decode(string.Join(";", parts[0], parts[1], parts[2], "-1,-1", parts[4])),
                "короткое поле прочиталось");

            var cells = parts[3].Split(',');
            cells[5] = "42";
            Assert.IsNull(GameSnapshot.Decode(string.Join(";", parts[0], parts[1], parts[2], string.Join(",", cells), parts[4])),
                "несуществующий цвет прочитался");

            Assert.IsNull(GameSnapshot.Decode(string.Join(";", parts[0], parts[1], parts[2], parts[3], "nope|-|-")),
                "несуществующая фигура прочиталась");
            Assert.IsNull(GameSnapshot.Decode(string.Join(";", parts[0], parts[1], parts[2], parts[3], "-|-|-")),
                "пустой лоток прочитался");
            Assert.IsNull(GameSnapshot.Decode(string.Join(";", parts[0], parts[1], parts[2], parts[3], "single|-")),
                "два слота вместо трёх прочитались");
        }

        [Test]
        public void EveryPieceSurvivesRoundTrip()
        {
            foreach (var piece in PieceSet.All)
            {
                var state = new GameState
                {
                    Board = BoardOps.CreateBoard(),
                    Tray = new[] { piece, piece, piece },
                    Score = 0,
                    Combo = 0,
                    Over = false,
                };
                var restored = GameSnapshot.Decode(GameSnapshot.Encode(state));
                Assert.IsNotNull(restored, piece.Id);
                Assert.AreSame(piece, restored.Tray[0], piece.Id);
            }
        }
    }
}
