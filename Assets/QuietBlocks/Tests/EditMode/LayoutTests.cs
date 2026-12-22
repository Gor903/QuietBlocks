using QuietBlocks.Core;
using QuietBlocks.Game;
using NUnit.Framework;
using UnityEngine;

namespace QuietBlocks.Tests
{
    // Раскладка прогоняется по тем же размерам экрана, что и веб-версия
    public class LayoutTests
    {
        static readonly Vector2Int[] Screens =
        {
            new Vector2Int(280, 760),
            new Vector2Int(320, 568),
            new Vector2Int(360, 800),
            new Vector2Int(375, 667),
            new Vector2Int(393, 852),
            new Vector2Int(400, 1100),
            new Vector2Int(412, 915),
            new Vector2Int(430, 932),
            new Vector2Int(768, 1024),
            new Vector2Int(1024, 768),
            new Vector2Int(1920, 600),
        };

        [Test]
        public void FrameFitsInsideEveryScreen([ValueSource(nameof(Screens))] Vector2Int screen)
        {
            var fit = Layout.FitFrame(screen.x, screen.y);

            Assert.Greater(fit.Scale, 0f, "масштаб не посчитан");
            Assert.LessOrEqual(Layout.ViewWidth * fit.Scale, screen.x + 0.5f, "кадр шире экрана");
            Assert.LessOrEqual(fit.ViewH * fit.Scale, screen.y + 0.5f, "кадр выше экрана");

            // Кадр вписан вплотную хотя бы по одной стороне, иначе он зря мельчит
            bool tightX = Mathf.Abs(Layout.ViewWidth * fit.Scale - screen.x) < 1.5f;
            bool tightY = Mathf.Abs(fit.ViewH * fit.Scale - screen.y) < 1.5f;
            Assert.IsTrue(tightX || tightY, "кадр не прижат ни к одной стороне");
        }

        [Test]
        public void AspectStaysInsideWorkingRange([ValueSource(nameof(Screens))] Vector2Int screen)
        {
            var fit = Layout.FitFrame(screen.x, screen.y);
            float aspect = Layout.ViewWidth / fit.ViewH;

            Assert.GreaterOrEqual(aspect, Layout.AspectMin - 0.01f);
            Assert.LessOrEqual(aspect, Layout.AspectMax + 0.01f);
        }

        [Test]
        public void EverythingFitsInsideFrame([ValueSource(nameof(Screens))] Vector2Int screen)
        {
            var fit = Layout.FitFrame(screen.x, screen.y);
            var l = Layout.Compute(Layout.ViewWidth, fit.ViewH);

            Assert.GreaterOrEqual(l.Hud.Y, 0f, "счёт уехал за верхнюю кромку");
            Assert.GreaterOrEqual(l.Hud.Y, Layout.MinTop - 0.5f, "верхний отступ меньше минимального");

            Assert.Greater(l.Board.Y, l.Hud.Y + l.Hud.H - 0.5f, "поле налезает на счёт");
            Assert.LessOrEqual(l.Board.X + l.Board.W, l.ViewW + 0.5f, "поле шире кадра");

            var lastSlot = l.Slots[BoardOps.Slots - 1];
            Assert.Greater(l.Tray.Y, l.Board.Y + l.Board.H - 0.5f, "лоток налезает на поле");
            Assert.LessOrEqual(l.Tray.Y + l.Tray.H, l.ViewH + 0.5f, "лоток не помещается по высоте");
            Assert.LessOrEqual(lastSlot.X + lastSlot.W, l.Board.X + l.Board.W + 0.5f, "лоток шире поля");

            foreach (var icon in new[] { l.Sound, l.Restart, l.Back })
            {
                Assert.GreaterOrEqual(icon.X, 0f);
                Assert.LessOrEqual(icon.X + icon.W, l.ViewW + 0.5f);
                Assert.LessOrEqual(icon.Y + icon.H, l.Board.Y, "значок налезает на поле");
            }

            // Зазор между значками шире двух зон касания, иначе они перекрываются
            Assert.GreaterOrEqual(l.Sound.X - (l.Restart.X + l.Restart.W), Layout.IconPad * 2f);

            // Стрелка назад стоит слева сверху, зона касания не выходит за кадр.
            // Уже 320 бывают только сложенные раскладушки на Android, iPhone таких нет
            Assert.GreaterOrEqual(l.Back.X - Layout.BackPad, 0f, "зона касания стрелки вылезла за кадр");
            Assert.GreaterOrEqual(l.Back.Y - Layout.BackPad, 0f, "зона касания стрелки вылезла за кадр");
            if (screen.x >= 320)
            {
                float tap = (Layout.Icon + Layout.BackPad * 2f) * fit.Scale;
                Assert.GreaterOrEqual(tap, 44f, "зона касания стрелки меньше 44 pt");
            }

            foreach (var button in new[] { l.StartBtn, l.OverBtn, l.AskYes, l.AskNo })
            {
                Assert.GreaterOrEqual(button.X, 0f);
                Assert.LessOrEqual(button.X + button.W, l.ViewW + 0.5f);
                Assert.GreaterOrEqual(button.Y, 0f);
                Assert.LessOrEqual(button.Y + button.H, l.ViewH + 0.5f);
            }

            foreach (var panel in new[] { l.OverPanel, l.AskPanel })
            {
                Assert.GreaterOrEqual(panel.Y, 0f);
                Assert.LessOrEqual(panel.Y + panel.H, l.ViewH + 0.5f);
            }

            // Кнопки экранов лежат внутри своих панелей
            Assert.GreaterOrEqual(l.OverBtn.Y, l.OverPanel.Y);
            Assert.LessOrEqual(l.OverBtn.Y + l.OverBtn.H, l.OverPanel.Y + l.OverPanel.H + 0.5f);
            Assert.LessOrEqual(l.AskNo.Y + l.AskNo.H, l.AskPanel.Y + l.AskPanel.H + 0.5f);
        }

        [Test]
        public void TrayPiecesAreCenteredInsideSlots()
        {
            var fit = Layout.FitFrame(393, 852);
            var l = Layout.Compute(Layout.ViewWidth, fit.ViewH);

            foreach (var piece in PieceSet.All)
            {
                for (int slot = 0; slot < BoardOps.Slots; slot++)
                {
                    var pos = l.TrayPiecePos(slot, piece);
                    var box = l.Slots[slot];

                    Assert.GreaterOrEqual(pos.x, box.X - 0.5f, $"{piece.Id} вылезает из слота слева");
                    Assert.LessOrEqual(pos.x + piece.W * Layout.TrayCell, box.X + box.W + 0.5f,
                        $"{piece.Id} вылезает из слота справа");
                    Assert.GreaterOrEqual(pos.y, box.Y - 0.5f, $"{piece.Id} вылезает из слота сверху");
                    Assert.LessOrEqual(pos.y + piece.H * Layout.TrayCell, box.Y + box.H + 0.5f,
                        $"{piece.Id} вылезает из слота снизу");
                }
            }
        }

        [Test]
        public void DegenerateScreenSizesDoNotBreakLayout()
        {
            foreach (var size in new[] { new Vector2(0, 0), new Vector2(1, 10000), new Vector2(10000, 1) })
            {
                var fit = Layout.FitFrame(size.x, size.y);
                Assert.Greater(fit.ViewH, 0f);
                Assert.Greater(fit.Scale, 0f);
                Assert.IsFalse(float.IsNaN(fit.Scale) || float.IsInfinity(fit.Scale));
            }
        }
    }
}
