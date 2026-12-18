using System.Collections.Generic;
using QuietBlocks.Core;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_INCLUDE_TESTS
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("QuietBlocks.Tests.PlayMode")]
#endif
#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif

namespace QuietBlocks.Game
{
    // Сцена строится кодом: один этот компонент на пустом объекте и есть вся игра
    [DisallowMultipleComponent]
    public sealed class GameRoot : MonoBehaviour
    {
        // Фигура поднимается выше пальца, чтобы он её не закрывал
        const float Lift = 110f;
        const float ReturnTime = 0.18f;
        const float Edge = 8f;

        sealed class DragState
        {
            public int Slot;
            public Piece Piece;
            public float Ox;
            public float Oy;
            public int Cx;
            public int Cy;
            public bool Valid;
            public readonly List<int> Rows = new List<int>();
            public readonly List<int> Cols = new List<int>();
        }

        sealed class ReturnAnim
        {
            public Piece Piece;
            public float FromX;
            public float FromY;
            public float ToX;
            public float ToY;
            public float T;
        }

        Canvas canvas;
        CanvasScaler scaler;
        RectTransform frame;
        RectTransform returnLayer;

        BoardView boardView;
        TrayView trayView;
        HudView hudView;
        OverlayView overlayView;
        EffectsView effects;
        PieceView dragView;

        readonly List<PieceView> returnViews = new List<PieceView>();
        readonly List<ReturnAnim> returns = new List<ReturnAnim>();

        GameAudio sfx;
        IRng rng;
        GameState state;
        DragState drag;
        Layout layout;

        ScreenId screen = ScreenId.Start;
        int best;
        // Рекорд до начала партии: «новый рекорд» считается от него, а не от best,
        // который мог обновиться раньше, при сворачивании посреди партии
        int bestBefore;
        bool record;
        // Под заставкой лежит партия, восстановленная после закрытия игры
        bool resumed;
        bool pointerWasHeld;

        int lastScreenW;
        int lastScreenH;
        Rect lastSafeArea;

#if UNITY_INCLUDE_TESTS || UNITY_EDITOR
        // Швы для тестов и съёмки витрины, в сборку не попадают
        internal GameState TestState
        {
            get => state;
            set => state = value;
        }

        internal ScreenId TestScreen
        {
            get => screen;
            set => screen = value;
        }

        internal Layout TestLayout => layout;

        internal RectTransform TestFrame => frame;

        internal int TestBest => best;

        internal static float TestLift => Lift;

        internal bool TestResumed => resumed;

        // Выход в тестах перехватывается, иначе Application.Quit в плеере закроет прогон
        internal static System.Action TestQuitHook;
#endif

        void Awake()
        {
            Application.targetFrameRate = 60;
            // Головоломка пошаговая: экран гаснет по системному таймауту, касания его продлевают
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            rng = new SystemRng();
            best = SaveStore.LoadBest();
            bestBefore = best;

            var saved = GameSnapshot.Decode(SaveStore.LoadGame());
            resumed = saved != null;
            state = resumed ? saved : GameRules.CreateState(rng);

            Build();
            Resize();
        }

        void OnDestroy()
        {
            sfx?.Dispose();
            Shapes.Dispose();
        }

        // Android может выгрузить свёрнутую игру без предупреждения, поэтому партия
        // и рекорд пишутся на диск при каждом уходе в фон
        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            Cancel();
            SaveProgress();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveProgress();
        }

        void OnApplicationQuit()
        {
            SaveProgress();
        }

        bool InGame => screen == ScreenId.Play || screen == ScreenId.Ask || screen == ScreenId.Exit;

        static bool CanQuit => Application.platform != RuntimePlatform.IPhonePlayer;

        void SaveProgress()
        {
            if (state == null) return;
            CommitBest();

            if (state.Over) SaveStore.ClearGame();
            // Свежий набор под заставкой ещё не партия, продолжать там нечего
            else if (InGame || resumed) SaveStore.SaveGame(GameSnapshot.Encode(state));
        }

        void Quit()
        {
            Cancel();
            SaveProgress();
#if UNITY_INCLUDE_TESTS || UNITY_EDITOR
            if (TestQuitHook != null)
            {
                TestQuitHook();
                return;
            }
#endif
            Application.Quit();
        }

        // Системная «Назад»: из партии спрашивает про выход, из диалога отменяет,
        // с заставки и с экрана конца игры закрывает игру
        void Back()
        {
            switch (screen)
            {
                case ScreenId.Play:
                    if (!CanQuit) return;
                    Cancel();
                    screen = ScreenId.Exit;
                    sfx.Pick();
                    break;
                case ScreenId.Ask:
                case ScreenId.Exit:
                    screen = ScreenId.Play;
                    sfx.Pick();
                    break;
                default:
                    if (CanQuit) Quit();
                    break;
            }
        }

        void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);

            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.referencePixelsPerUnit = 100f;

            scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referencePixelsPerUnit = 100f;

            // Поля за кадром на широких и очень узких экранах красятся тем же фоном
            UiFactory.NewStretched("Backdrop", canvasGo.transform, Palette.Bg);

            frame = UiFactory.NewRect("Frame", canvasGo.transform);
            frame.anchorMin = new Vector2(0.5f, 0.5f);
            frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.pivot = new Vector2(0.5f, 0.5f);
            UiFactory.NewStretched("Background", frame, Palette.Bg);

            // Порядок слоёв — это порядок отрисовки
            var boardLayer = UiFactory.NewLayer("Board", frame);
            var flashLayer = UiFactory.NewLayer("Flash", frame);
            var particleLayer = UiFactory.NewLayer("Particle", frame);
            var trayLayer = UiFactory.NewLayer("Tray", frame);
            returnLayer = UiFactory.NewLayer("Return", frame);
            var hudLayer = UiFactory.NewLayer("Hud", frame);
            var popLayer = UiFactory.NewLayer("Pop", frame);
            var dragLayer = UiFactory.NewLayer("Drag", frame);
            var overlayLayer = UiFactory.NewLayer("Overlay", frame);

            boardView = new BoardView(boardLayer);
            effects = new EffectsView(flashLayer, particleLayer, popLayer);
            trayView = new TrayView(trayLayer);
            hudView = new HudView(hudLayer);
            overlayView = new OverlayView(overlayLayer);
            dragView = new PieceView(dragLayer);

            sfx = new GameAudio(gameObject);
        }

        // Кадр вписывается в безопасную зону, пропорции зажаты в рабочий диапазон
        void Resize()
        {
            var safe = Screen.safeArea;
            var fit = Layout.FitFrame(safe.width, safe.height);

            scaler.scaleFactor = fit.Scale;
            canvas.scaleFactor = fit.Scale;

            frame.sizeDelta = new Vector2(Layout.ViewWidth, fit.ViewH);
            var screenCenter = new Vector2(Screen.width, Screen.height) * 0.5f;
            frame.anchoredPosition = (safe.center - screenCenter) / fit.Scale;

            layout = Layout.Compute(Layout.ViewWidth, fit.ViewH);
            boardView.ApplyLayout(layout);
            trayView.ApplyLayout(layout);
            hudView.ApplyLayout(layout);
            overlayView.ApplyLayout(layout);

            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            lastSafeArea = safe;
        }

        void Update()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH || Screen.safeArea != lastSafeArea)
            {
                Resize();
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (PointerInput.BackPressed()) Back();
            HandlePointer();

            for (int i = returns.Count - 1; i >= 0; i--)
            {
                var r = returns[i];
                r.T = Mathf.Min(1f, r.T + dt / ReturnTime);
                if (r.T >= 1f) returns.RemoveAt(i);
            }

            effects.Update(dt);
            Render();
        }

        void HandlePointer()
        {
            PointerInput.Read(out var screenPos, out bool held);
            var p = ToLogical(screenPos);

            if (held && !pointerWasHeld) Down(p.x, p.y);
            else if (held) Move(p.x, p.y);
            else if (pointerWasHeld) Up();

            pointerWasHeld = held;
        }

        Vector2 ToLogical(Vector2 screenPos)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, screenPos, null, out var local);
            return new Vector2(local.x + layout.ViewW * 0.5f, layout.ViewH * 0.5f - local.y);
        }

        void Down(float x, float y)
        {
            if (Layout.Hit(layout.Sound, x, y, Layout.IconPad))
            {
                sfx.Enabled = !sfx.Enabled;
                sfx.Pick();
                return;
            }

            if (screen == ScreenId.Start)
            {
                if (Layout.Hit(layout.StartBtn, x, y)) StartGame();
                else if (CanQuit && Layout.Hit(layout.StartExitBtn, x, y)) Quit();
                return;
            }

            if (screen == ScreenId.Over)
            {
                if (Layout.Hit(layout.OverBtn, x, y)) StartGame();
                // Партия кончилась, терять нечего, поэтому без подтверждения
                else if (CanQuit && Layout.Hit(layout.Exit, x, y, Layout.IconPad)) Quit();
                return;
            }

            if (screen == ScreenId.Exit)
            {
                if (Layout.Hit(layout.AskYes, x, y))
                {
                    Quit();
                }
                else if (Layout.Hit(layout.AskNo, x, y) || !Layout.Hit(layout.AskPanel, x, y, 0f))
                {
                    screen = ScreenId.Play;
                    sfx.Pick();
                }
                return;
            }

            if (screen == ScreenId.Ask)
            {
                if (Layout.Hit(layout.AskYes, x, y))
                {
                    CommitBest();
                    StartGame();
                }
                else if (Layout.Hit(layout.AskNo, x, y) || !Layout.Hit(layout.AskPanel, x, y, 0f))
                {
                    // Отмена безопаснее перезапуска, поэтому тап мимо панели тоже отменяет
                    screen = ScreenId.Play;
                    sfx.Pick();
                }
                return;
            }

            if (Layout.Hit(layout.Restart, x, y, Layout.IconPad))
            {
                screen = ScreenId.Ask;
                sfx.Pick();
                return;
            }

            if (CanQuit && Layout.Hit(layout.Exit, x, y, Layout.IconPad))
            {
                screen = ScreenId.Exit;
                sfx.Pick();
                return;
            }

            int slot = HitTray(x, y);
            if (slot < 0) return;

            drag = new DragState { Slot = slot, Piece = state.Tray[slot] };
            UpdateDrag(x, y);
            sfx.Pick();
        }

        void Move(float x, float y)
        {
            if (drag != null) UpdateDrag(x, y);
        }

        void Up()
        {
            if (drag == null) return;
            if (drag.Valid) CommitMove(drag);
            else StartReturn(drag);
            drag = null;
        }

        void Cancel()
        {
            if (drag == null) return;
            StartReturn(drag);
            drag = null;
            pointerWasHeld = false;
        }

        int HitTray(float x, float y)
        {
            for (int i = 0; i < layout.Slots.Length; i++)
            {
                if (state.Tray[i] == null) continue;
                var s = layout.Slots[i];
                if (x >= s.X && x <= s.X + s.W && y >= s.Y && y <= s.Y + s.H) return i;
            }
            return -1;
        }

        // Левый верхний угол фигуры под указателем. Фигура не выходит за край кадра,
        // ограничение общее для отрисовки и для привязки к сетке
        Vector2 DragOrigin(Piece piece, float px, float py)
        {
            float w = piece.W * Layout.Cell;
            float h = piece.H * Layout.Cell;
            return new Vector2(
                Mathf.Max(Edge, Mathf.Min(layout.ViewW - w - Edge, px - w * 0.5f)),
                Mathf.Max(Edge, Mathf.Min(layout.ViewH - h - Edge, py - h * 0.5f - Lift)));
        }

        void UpdateDrag(float px, float py)
        {
            var origin = DragOrigin(drag.Piece, px, py);
            drag.Ox = origin.x;
            drag.Oy = origin.y;

            drag.Cx = RoundHalfUp((origin.x - layout.Board.X) / Layout.Cell);
            drag.Cy = RoundHalfUp((origin.y - layout.Board.Y) / Layout.Cell);
            drag.Valid = BoardOps.CanPlace(state.Board, drag.Piece, drag.Cx, drag.Cy);

            drag.Rows.Clear();
            drag.Cols.Clear();
            if (!drag.Valid) return;

            var after = BoardOps.Place(state.Board, drag.Piece, drag.Cx, drag.Cy);
            var lines = BoardOps.FindFullLines(after);
            drag.Rows.AddRange(lines.Rows);
            drag.Cols.AddRange(lines.Cols);
        }

        void StartReturn(DragState d)
        {
            var to = layout.TrayPiecePos(d.Slot, d.Piece);
            returns.Add(new ReturnAnim
            {
                Piece = d.Piece,
                FromX = d.Ox,
                FromY = d.Oy,
                ToX = to.x,
                ToY = to.y,
                T = 0f,
            });
        }

        void Restart()
        {
            state = GameRules.CreateState(rng);
            drag = null;
            returns.Clear();
            effects.Clear();
            SaveStore.ClearGame();
        }

        // Рекорд фиксируется и при ручном перезапуске, иначе его можно потерять
        bool CommitBest()
        {
            if (state.Score <= best) return false;
            SaveStore.SaveBest(state.Score);
            best = state.Score;
            return true;
        }

        // На старте играем тем набором, который уже показан под заставкой
        void StartGame()
        {
            if (screen != ScreenId.Start) Restart();
            record = false;
            bestBefore = best;
            resumed = false;
            screen = ScreenId.Play;
            sfx.Start();
        }

        void CommitMove(DragState d)
        {
            var piece = d.Piece;
            var res = GameRules.ApplyMove(state, d.Slot, d.Cx, d.Cy, rng);
            if (res == null) return;

            float c = Layout.Cell;
            float px = layout.Board.X + (d.Cx + piece.W * 0.5f) * c;
            float py = layout.Board.Y + (d.Cy + piece.H * 0.5f) * c;

            effects.SpawnPlace(piece, d.Cx, d.Cy);
            sfx.Place();

            if (res.Lines > 0)
            {
                effects.SpawnClear(layout, res.Cleared);
                sfx.Clear(res.Lines);
                effects.SpawnPop(px, py, $"+{res.Gained}", Palette.Text, 58);

                if (res.Combo > 1)
                {
                    sfx.Combo(res.Combo);
                    effects.SpawnPop(layout.Board.CenterX, py - 90f, Strings.ComboBig(res.Combo), Palette.Warn, 46);
                }
            }
            else
            {
                // Очки за установку мелкие, поэтому подсказка гаснет быстро и не засоряет поле
                effects.SpawnPop(px, py, $"+{res.Gained}", Palette.Muted, 36, 0.45f);
            }

            if (res.Perfect)
            {
                sfx.Perfect();
                effects.SpawnPop(layout.Board.CenterX, layout.Board.CenterY, Strings.PerfectClear, Palette.Accent, 54);
            }

            state = res.State;

            if (!state.Over) return;

            CommitBest();
            record = state.Score > bestBefore;
            SaveStore.ClearGame();
            screen = ScreenId.Over;
            sfx.GameOver();
            // Место для межстраничной рекламы, сейчас заглушка ничего не делает
            Ads.ShowInterstitial();
        }

        void Render()
        {
            BoardPreview? preview = null;
            if (drag != null && drag.Valid)
            {
                preview = new BoardPreview
                {
                    Piece = drag.Piece,
                    Cx = drag.Cx,
                    Cy = drag.Cy,
                    Rows = drag.Rows,
                    Cols = drag.Cols,
                };
            }

            boardView.Render(state.Board, effects.Bounce, preview, Time.time);
            effects.Render();
            trayView.Render(state.Tray, drag != null ? drag.Slot : -1);
            RenderReturns();
            hudView.Render(state.Score, state.Combo, best, sfx.Enabled,
                InGame, CanQuit && (InGame || screen == ScreenId.Over));
            RenderDrag();
            overlayView.Render(screen, state.Score, best, record, resumed, CanQuit);
        }

        // Фигуры, плавно возвращающиеся в лоток
        void RenderReturns()
        {
            for (int i = 0; i < returns.Count; i++)
            {
                var r = returns[i];
                float t = r.T * r.T * (3f - 2f * r.T);
                float x = Mathf.LerpUnclamped(r.FromX, r.ToX, t);
                float y = Mathf.LerpUnclamped(r.FromY, r.ToY, t);
                float cell = Layout.Cell + (Layout.TrayCell - Layout.Cell) * t;
                ReturnView(i).Show(r.Piece, x, y, cell, 0.9f);
            }

            for (int i = returns.Count; i < returnViews.Count; i++) returnViews[i].Hide();
        }

        // Над полем фигура прилипает к сетке, иначе свободно следует за пальцем
        void RenderDrag()
        {
            if (drag == null)
            {
                dragView.Hide();
                return;
            }

            if (drag.Valid)
            {
                var pos = layout.CellPos(drag.Cx, drag.Cy);
                dragView.Show(drag.Piece, pos.x, pos.y, Layout.Cell);
            }
            else
            {
                dragView.Show(drag.Piece, drag.Ox, drag.Oy, Layout.Cell, 0.6f);
            }
        }

        PieceView ReturnView(int index)
        {
            while (returnViews.Count <= index) returnViews.Add(new PieceView(returnLayer));
            return returnViews[index];
        }

        // Math.round в JS округляет .5 вверх, Mathf.RoundToInt — к чётному
        static int RoundHalfUp(float value) => Mathf.FloorToInt(value + 0.5f);
    }
}
