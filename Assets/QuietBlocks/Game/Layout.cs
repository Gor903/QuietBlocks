using QuietBlocks.Core;
using UnityEngine;

namespace QuietBlocks.Game
{
    // Прямоугольник в координатах кадра: начало слева сверху, ось Y вниз
    public struct Box
    {
        public float X;
        public float Y;
        public float W;
        public float H;

        public Box(float x, float y, float w, float h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public float CenterX => X + W * 0.5f;
        public float CenterY => Y + H * 0.5f;
    }

    // Высота кадра и масштаб под доступное место
    public struct FrameFit
    {
        public float ViewH;
        public float Scale;
    }

    public struct Layout
    {
        // Ширина логического кадра фиксирована, высота следует пропорциям экрана
        public const float ViewWidth = 720f;
        public const float AspectMin = 0.44f;
        public const float AspectMax = 0.62f;

        public const float Cell = 80f;
        public const float BoardPx = Cell * BoardOps.Size;
        public const float HudH = 160f;
        public const float TrayH = 260f;
        public const float TrayCell = 38f;
        public const float TrayGap = 20f;
        public const float BtnH = 112f;
        public const float MinTop = 28f;
        public const float Icon = 76f;

        // Между кнопками заставки, «Играть» и «Выйти»: шире двух зон касания по 18
        public const float StartGap = 40f;

        // Зазор между значками больше двух зон касания, иначе они перекрываются
        public const float IconGap = 20f;

        // Зона касания значка шире его самого, но уже половины зазора между значками
        public const float IconPad = 8f;

        public float ViewW;
        public float ViewH;

        public Box Hud;
        public Box Sound;
        public Box Restart;
        public Box Exit;
        public Box Board;
        public Box Tray;
        public Box[] Slots;
        public Box OverPanel;
        public Box StartBtn;
        public Box StartExitBtn;
        public Box OverBtn;
        public Box AskPanel;
        public Box AskYes;
        public Box AskNo;

        // Пропорции зажаты в рабочий диапазон: внутри него кадр занимает экран
        // целиком, за его пределами центрируется с полями
        public static FrameFit FitFrame(float availW, float availH)
        {
            availW = Mathf.Max(1f, availW);
            availH = Mathf.Max(1f, availH);

            float aspect = Mathf.Clamp(availW / availH, AspectMin, AspectMax);
            float viewH = Mathf.Round(ViewWidth / aspect);
            float scale = Mathf.Max(0.01f, Mathf.Min(availW / ViewWidth, availH / viewH));

            return new FrameFit { ViewH = viewH, Scale = scale };
        }

        // Свободное место по вертикали распределяется между четырьмя отступами
        public static Layout Compute(float viewW, float viewH)
        {
            // Верхний отступ не опускается ниже MinTop, иначе на коротких экранах
            // счёт прижимается к самой кромке
            float slack = Mathf.Max(0f, viewH - (HudH + BoardPx + TrayH));
            float top = Mathf.Min(slack, MinTop + Mathf.Max(0f, slack - MinTop) * 0.16f);
            float rest = slack - top;
            float gapHud = rest * 0.26f;
            float gapBoard = rest * 0.46f;

            float hudY = top;
            float boardY = hudY + HudH + gapHud;
            float trayY = boardY + BoardPx + gapBoard;
            float x = (viewW - BoardPx) * 0.5f;

            float slotW = (BoardPx - TrayGap * 2f) / 3f;
            var slots = new Box[BoardOps.Slots];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new Box(x + i * (slotW + TrayGap), trayY, slotW, TrayH);
            }

            float btnW = Mathf.Min(BoardPx - 160f, 460f);
            float btnX = x + (BoardPx - btnW) * 0.5f;
            float overH = 520f;
            float overY = Mathf.Max(40f, (viewH - overH) * 0.5f);
            float askH = 440f;
            float askY = Mathf.Max(40f, (viewH - askH) * 0.5f);

            return new Layout
            {
                ViewW = viewW,
                ViewH = viewH,
                Hud = new Box(x, hudY, BoardPx, HudH),
                Sound = new Box(x + BoardPx - Icon, hudY, Icon, Icon),
                Restart = new Box(x + BoardPx - Icon * 2f - IconGap, hudY, Icon, Icon),
                Exit = new Box(x + BoardPx - Icon * 3f - IconGap * 2f, hudY, Icon, Icon),
                Board = new Box(x, boardY, BoardPx, BoardPx),
                Tray = new Box(x, trayY, BoardPx, TrayH),
                Slots = slots,
                OverPanel = new Box(x, overY, BoardPx, overH),
                StartBtn = new Box(btnX, Mathf.Round(viewH * 0.56f), btnW, BtnH),
                StartExitBtn = new Box(btnX, Mathf.Round(viewH * 0.56f) + BtnH + StartGap, btnW, BtnH),
                OverBtn = new Box(btnX, overY + overH - 152f, btnW, BtnH),
                AskPanel = new Box(x, askY, BoardPx, askH),
                AskYes = new Box(btnX, askY + 180f, btnW, BtnH),
                AskNo = new Box(btnX, askY + 308f, btnW, BtnH),
            };
        }

        public static bool Hit(Box r, float x, float y, float pad = 18f)
        {
            return x >= r.X - pad && x <= r.X + r.W + pad && y >= r.Y - pad && y <= r.Y + r.H + pad;
        }

        // Положение фигуры в слоте лотка, фигура центрируется
        public Vector2 TrayPiecePos(int slot, Piece piece)
        {
            var s = Slots[slot];
            return new Vector2(
                s.X + (s.W - piece.W * TrayCell) * 0.5f,
                s.Y + (s.H - piece.H * TrayCell) * 0.5f);
        }

        public Vector2 CellPos(int cx, int cy)
        {
            return new Vector2(Board.X + cx * Cell, Board.Y + cy * Cell);
        }
    }
}
