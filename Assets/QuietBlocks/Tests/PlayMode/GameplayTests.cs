using System.Collections;
using QuietBlocks.Core;
using QuietBlocks.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
using UnityEngine.TestTools;

namespace QuietBlocks.Tests
{
    // Партия проигрывается синтезированным указателем, как настоящим пальцем
    public class GameplayTests
    {
        const int Size = BoardOps.Size;
        const int Filled = 0;

        GameObject root;
        GameRoot game;
        Mouse mouse;
        Touchscreen touchscreen;
        Keyboard keyboard;
        int quits;

        string savedBest;
        string savedSound;
        string savedGame;
        InputSettings.BackgroundBehavior savedBackground;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode savedEditorInput;
#endif

        [SetUp]
        public void SetUp()
        {
            savedBest = PlayerPrefs.GetString(SaveStore.KeyBest, "0");
            savedSound = PlayerPrefs.GetString(SaveStore.KeySound, "1");
            savedGame = PlayerPrefs.GetString(SaveStore.KeyGame, "");
            PlayerPrefs.SetString(SaveStore.KeyBest, "0");
            PlayerPrefs.SetString(SaveStore.KeySound, "1");
            PlayerPrefs.SetString(SaveStore.KeyGame, "");

            // Выход не закрывает прогон, а только считается
            quits = 0;
            GameRoot.TestQuitHook = () => quits++;

            // Без фокуса окна редактор сбрасывает устройства каждый кадр,
            // и синтезированный указатель не доживает до Update
            savedBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            savedEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif

            mouse = InputSystem.AddDevice<Mouse>();
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.Destroy(root);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (touchscreen != null && touchscreen.added) InputSystem.RemoveDevice(touchscreen);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            GameRoot.TestQuitHook = null;

            InputSystem.settings.backgroundBehavior = savedBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorInput;
#endif

            PlayerPrefs.SetString(SaveStore.KeyBest, savedBest);
            PlayerPrefs.SetString(SaveStore.KeySound, savedSound);
            PlayerPrefs.SetString(SaveStore.KeyGame, savedGame);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator DragFromTrayPlacesPieceOnBoard()
        {
            yield return StartGame();

            var single = PieceSet.ById("single");
            SetState(BoardOps.CreateBoard(), single, "h2", "v2");
            yield return null;

            yield return Press(TraySlot(0));
            yield return MoveTo(DropPoint(single, 3, 3));
            yield return Release();

            var state = game.TestState;
            Assert.AreNotEqual(BoardOps.Empty, state.Board[3 * Size + 3], "фигура не встала в клетку (3,3)");
            Assert.AreEqual(1, CountFilled(state.Board), "на поле не ровно одна клетка");
            Assert.AreEqual(1, state.Score, "очко за клетку не начислено");
            Assert.IsNull(state.Tray[0], "слот лотка не освободился");
            Assert.IsNotNull(state.Tray[1], "соседний слот зря очистился");
        }

        [UnityTest]
        public IEnumerator InvalidDropReturnsPieceToTray()
        {
            yield return StartGame();

            var board = BoardOps.CreateBoard();
            board[3 * Size + 3] = Filled;
            var single = PieceSet.ById("single");
            SetState(board, single, "h2", "v2", score: 5);
            yield return null;

            // Клетка занята, поэтому фигура должна вернуться в лоток
            yield return Press(TraySlot(0));
            Assert.AreEqual(1, ActiveChildren(Layer("Drag")), "фигуру вообще не подняли из лотка");

            yield return MoveTo(DropPoint(single, 3, 3));
            yield return Release();

            var state = game.TestState;
            Assert.AreEqual(1, CountFilled(state.Board), "поле изменилось после невозможного хода");
            Assert.AreEqual(5, state.Score, "очки начислены за невозможный ход");
            Assert.AreSame(single, state.Tray[0], "фигура не вернулась в лоток");
        }

        [UnityTest]
        public IEnumerator PreviewShowsShadowAndLineWhileDragging()
        {
            yield return StartGame();

            var single = PieceSet.ById("single");
            SetState(RowAlmostFull(), single, "h2", "v2");
            yield return null;

            var boardLayer = Layer("Board");
            Assert.AreEqual(0, ActiveNamed(boardLayer, "Shadow"), "след виден до начала перетаскивания");

            yield return Press(TraySlot(0));
            yield return MoveTo(DropPoint(single, 7, 3));

            Assert.AreEqual(1, ActiveNamed(boardLayer, "Shadow"), "нет следа установки под фигурой");
            Assert.AreEqual(1, ActiveNamed(boardLayer, "RowHighlight"), "строка, которая очистится, не подсвечена");
            Assert.AreEqual(0, ActiveNamed(boardLayer, "ColHighlight"), "подсвечен лишний столбец");
            Assert.AreEqual(1, ActiveChildren(Layer("Drag")), "фигура под пальцем не рисуется");

            yield return Release();

            Assert.AreEqual(0, ActiveNamed(boardLayer, "Shadow"), "след остался после отпускания");
            Assert.AreEqual(0, ActiveChildren(Layer("Drag")), "фигура осталась висеть под пальцем");
        }

        [UnityTest]
        public IEnumerator ClearingRowScoresAndSpawnsEffects()
        {
            yield return StartGame();

            var single = PieceSet.ById("single");
            SetState(RowAlmostFull(), single, "h2", "v2");
            yield return null;

            yield return Press(TraySlot(0));
            yield return MoveTo(DropPoint(single, 7, 3));
            yield return Release();

            var state = game.TestState;
            for (int x = 0; x < Size; x++)
            {
                Assert.AreEqual(BoardOps.Empty, state.Board[3 * Size + x], $"клетка ({x},3) не очистилась");
            }

            // 1 очко за клетку плюс 1*1*10 за строку при множителе x1
            Assert.AreEqual(1 + Tuning.ClearUnit, state.Score);
            Assert.AreEqual(1, state.Combo, "серия не началась");
            Assert.AreEqual(1, CountFilled(state.Board), "на поле осталась не одна клетка");

            Assert.Greater(ActiveChildren(Layer("Particle")), 0, "частицы не разлетелись");
            Assert.Greater(ActiveChildren(Layer("Flash")), 0, "вспышки не сработали");
            Assert.Greater(ActiveChildren(Layer("Pop")), 0, "очки не всплыли");
        }

        [UnityTest]
        public IEnumerator GameOverShowsFinalScreenAndSavesBest()
        {
            yield return StartGame();

            var single = PieceSet.ById("single");
            SetState(DeadEndBoard(), single, "h2", "v2", score: 123);
            yield return null;

            yield return Press(TraySlot(0));
            yield return MoveTo(DropPoint(single, 0, 0));
            yield return Release();

            var state = game.TestState;
            Assert.IsTrue(state.Over, "партия не распознала конец игры");
            Assert.AreEqual(124, state.Score);
            Assert.AreEqual(ScreenId.Over, game.TestScreen);
            Assert.IsTrue(Layer("Overlay").Find("Over").gameObject.activeSelf, "экран конца игры не показан");
            Assert.AreEqual(124, game.TestBest, "рекорд не обновился");
            Assert.AreEqual(124, SaveStore.LoadBest(), "рекорд не сохранён");
            Assert.AreEqual("", SaveStore.LoadGame(), "законченная партия осталась сохранённой");
        }

        // Android выгружает свёрнутую игру без предупреждения: партия должна пережить это
        [UnityTest]
        public IEnumerator PauseSavesGameAndNextLaunchResumesIt()
        {
            yield return StartGame();

            var board = RowAlmostFull();
            SetState(board, PieceSet.ById("single"), "h2", "v2", score: 42);
            yield return null;

            root.SendMessage("OnApplicationPause", true);
            Assert.AreNotEqual("", SaveStore.LoadGame(), "партия не сохранилась при сворачивании");
            Assert.AreEqual(42, SaveStore.LoadBest(), "рекорд не сохранился при сворачивании");

            Object.Destroy(root);
            yield return null;

            root = new GameObject("QuietBlocks", typeof(GameRoot));
            game = root.GetComponent<GameRoot>();
            yield return null;

            Assert.IsTrue(game.TestResumed, "сохранённая партия не подхватилась");
            Assert.AreEqual(ScreenId.Start, game.TestScreen, "после запуска должна быть заставка");
            Assert.AreEqual(42, game.TestState.Score, "счёт не восстановился");
            CollectionAssert.AreEqual(board, game.TestState.Board, "поле не восстановилось");
            Assert.AreEqual("h2", game.TestState.Tray[1].Id, "лоток не восстановился");
            Assert.AreEqual(Strings.Resume, StartButtonCaption(), "на заставке не «Продолжить»");

            yield return Tap(Center(game.TestLayout.StartBtn));
            Assert.AreEqual(ScreenId.Play, game.TestScreen);
            Assert.AreEqual(42, game.TestState.Score, "«Продолжить» начало новую партию");
        }

        [UnityTest]
        public IEnumerator FreshStartScreenIsNotSavedAsAGame()
        {
            yield return StartGame(ScreenId.Start);

            root.SendMessage("OnApplicationPause", true);
            Assert.AreEqual("", SaveStore.LoadGame(), "нетронутый набор под заставкой записан как партия");
            Assert.AreEqual(Strings.Play, StartButtonCaption());
        }

        [UnityTest]
        public IEnumerator BackArrowGoesHomeAndKeepsTheGame()
        {
            yield return StartGame();

            var board = RowAlmostFull();
            SetState(board, PieceSet.ById("single"), "h2", "v2", score: 7);
            yield return null;

            Assert.IsTrue(BackArrowShown(), "стрелки назад нет в партии");

            yield return Tap(Center(game.TestLayout.Back));
            Assert.AreEqual(ScreenId.Start, game.TestScreen, "стрелка не вернула на заставку");
            Assert.IsFalse(BackArrowShown(), "на заставке возвращаться некуда");
            Assert.AreEqual(Strings.Resume, StartButtonCaption(), "на заставке не «Продолжить»");
            Assert.AreNotEqual("", SaveStore.LoadGame(), "партия не сохранилась при возврате");
            Assert.AreEqual(7, SaveStore.LoadBest());
            Assert.AreEqual(0, quits, "стрелка закрыла игру");

            yield return Tap(Center(game.TestLayout.StartBtn));
            Assert.AreEqual(ScreenId.Play, game.TestScreen);
            Assert.AreEqual(7, game.TestState.Score, "«Продолжить» начало новую партию");
            CollectionAssert.AreEqual(board, game.TestState.Board, "поле не сохранилось");
        }

        // Рекорд побит до возврата на заставку: конец игры всё равно должен его отметить
        [UnityTest]
        public IEnumerator RecordSurvivesGoingHomeAndBack()
        {
            yield return StartGame(ScreenId.Start);
            yield return Tap(Center(game.TestLayout.StartBtn));

            var single = PieceSet.ById("single");
            SetState(DeadEndBoard(), single, "h2", "v2", score: 123);
            yield return null;

            yield return Tap(Center(game.TestLayout.Back));
            yield return Tap(Center(game.TestLayout.StartBtn));

            // Последний ход очков сверх уже записанного рекорда не добавляет
            game.TestState.Score = 122;
            yield return Press(TraySlot(0));
            yield return MoveTo(DropPoint(single, 0, 0));
            yield return Release();

            Assert.AreEqual(ScreenId.Over, game.TestScreen);
            var note = Layer("Overlay").Find("Over/Note").GetComponent<UnityEngine.UI.Text>().text;
            Assert.AreEqual(Strings.NewRecord, note, "новый рекорд потерялся после возврата");
        }

        [UnityTest]
        public IEnumerator BackArrowAfterGameOverGoesHomeToAFreshGame()
        {
            yield return StartGame();

            SetState(RowAlmostFull(), PieceSet.ById("single"), "h2", "v2", score: 42);
            game.TestState.Over = true;
            game.TestScreen = ScreenId.Over;
            yield return null;

            Assert.IsTrue(BackArrowShown(), "стрелки назад нет в конце игры");

            yield return Tap(Center(game.TestLayout.Back));
            Assert.AreEqual(ScreenId.Start, game.TestScreen, "стрелка не вернула на заставку");
            Assert.AreEqual(Strings.Play, StartButtonCaption(), "законченную партию предлагают продолжить");
            Assert.AreEqual(0, game.TestState.Score);
            Assert.AreEqual(0, CountFilled(game.TestState.Board), "под заставкой осталась законченная партия");
            Assert.AreEqual("", SaveStore.LoadGame());
        }

        // Системная «Назад» на Android приходит как Escape и ведёт туда же, куда стрелка
        [UnityTest]
        public IEnumerator SystemBackFollowsTheArrowAndQuitsFromHome()
        {
            yield return StartGame();

            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;

            yield return Tap(Center(game.TestLayout.Restart));
            Assert.AreEqual(ScreenId.Ask, game.TestScreen);
            Assert.IsFalse(BackArrowShown(), "стрелка видна поверх диалога");
            yield return PressBack();
            Assert.AreEqual(ScreenId.Play, game.TestScreen, "«Назад» не отменило перезапуск");

            yield return PressBack();
            Assert.AreEqual(ScreenId.Start, game.TestScreen, "«Назад» в партии не вернуло на заставку");
            Assert.AreEqual(0, quits);

            yield return PressBack();
            Assert.AreEqual(1, quits, "«Назад» на заставке не закрыло игру");
            Assert.AreNotEqual("", SaveStore.LoadGame(), "партия не сохранилась перед выходом");
        }

        [UnityTest]
        public IEnumerator RestartAsksFirstThenStartsNewGame()
        {
            yield return StartGame();

            SetState(RowAlmostFull(), PieceSet.ById("single"), "h2", "v2", score: 42);
            yield return null;

            yield return Tap(Center(game.TestLayout.Restart));
            Assert.AreEqual(ScreenId.Ask, game.TestScreen, "перезапуск не спросил подтверждения");
            Assert.IsTrue(Layer("Overlay").Find("Ask").gameObject.activeSelf);
            Assert.AreEqual(42, game.TestState.Score, "счёт потерян до подтверждения");

            yield return Tap(Center(game.TestLayout.AskYes));
            Assert.AreEqual(ScreenId.Play, game.TestScreen);
            Assert.AreEqual(0, game.TestState.Score, "счёт не обнулился");
            Assert.AreEqual(0, CountFilled(game.TestState.Board), "поле не очистилось");
            Assert.AreEqual(42, SaveStore.LoadBest(), "рекорд не зафиксирован при ручном перезапуске");
        }

        [UnityTest]
        public IEnumerator TapOutsideAskPanelCancelsRestart()
        {
            yield return StartGame();

            SetState(RowAlmostFull(), PieceSet.ById("single"), "h2", "v2", score: 42);
            yield return null;

            yield return Tap(Center(game.TestLayout.Restart));
            Assert.AreEqual(ScreenId.Ask, game.TestScreen);

            // Отмена безопаснее перезапуска, поэтому тап мимо панели тоже отменяет
            yield return Tap(new Vector2(game.TestLayout.ViewW * 0.5f, 20f));
            Assert.AreEqual(ScreenId.Play, game.TestScreen, "тап мимо панели не отменил перезапуск");
            Assert.AreEqual(42, game.TestState.Score, "счёт потерян при отмене");
        }

        [UnityTest]
        public IEnumerator SoundToggleIsSaved()
        {
            yield return StartGame();

            Assert.IsTrue(SaveStore.LoadSound(), "звук должен быть включён по умолчанию");

            yield return Tap(Center(game.TestLayout.Sound));
            Assert.IsFalse(SaveStore.LoadSound(), "звук не выключился");

            yield return Tap(Center(game.TestLayout.Sound));
            Assert.IsTrue(SaveStore.LoadSound(), "звук не включился обратно");
        }

        [UnityTest]
        public IEnumerator StartScreenButtonBeginsTheGame()
        {
            yield return StartGame(ScreenId.Start);

            Assert.IsTrue(Layer("Overlay").Find("Start").gameObject.activeSelf, "заставка не показана");

            // Случайный тап мимо кнопки не должен начинать партию
            yield return Tap(new Vector2(game.TestLayout.ViewW * 0.5f, 20f));
            Assert.AreEqual(ScreenId.Start, game.TestScreen, "партия началась от тапа мимо кнопки");

            yield return Tap(Center(game.TestLayout.StartBtn));
            Assert.AreEqual(ScreenId.Play, game.TestScreen, "кнопка не начала партию");
            Assert.IsFalse(Layer("Overlay").Find("Start").gameObject.activeSelf, "заставка не убралась");
        }

        [UnityTest]
        public IEnumerator ThreeMovesRefillTheTray()
        {
            yield return StartGame();

            var single = PieceSet.ById("single");
            SetState(BoardOps.CreateBoard(), single, "single", "single");
            yield return null;

            for (int slot = 0; slot < BoardOps.Slots; slot++)
            {
                yield return Press(TraySlot(slot));
                yield return MoveTo(DropPoint(single, slot * 2, 5));
                yield return Release();
            }

            var state = game.TestState;
            Assert.AreEqual(3, CountFilled(state.Board), "встали не все три фигуры");
            Assert.AreEqual(3, state.Score);
            foreach (var piece in state.Tray) Assert.IsNotNull(piece, "лоток не добрался");
        }

        // На телефоне работает именно эта ветка ввода, а не мышиная
        [UnityTest]
        public IEnumerator TouchDragPlacesPieceOnBoard()
        {
            yield return StartGame();

            touchscreen = InputSystem.AddDevice<Touchscreen>();
            yield return null;

            var single = PieceSet.ById("single");
            SetState(BoardOps.CreateBoard(), single, "h2", "v2");
            yield return null;

            yield return SendTouch(TraySlot(0), TouchPhase.Began);
            Assert.AreEqual(1, ActiveChildren(Layer("Drag")), "палец не поднял фигуру из лотка");

            yield return SendTouch(DropPoint(single, 2, 2), TouchPhase.Moved);
            yield return SendTouch(DropPoint(single, 2, 2), TouchPhase.Ended);

            var state = game.TestState;
            Assert.AreNotEqual(BoardOps.Empty, state.Board[2 * Size + 2], "фигура не встала под пальцем");
            Assert.AreEqual(1, state.Score);
            Assert.IsNull(state.Tray[0]);
        }

        // --- вспомогательное ---

        bool BackArrowShown() => Layer("Back").Find("BackArrow").gameObject.activeSelf;

        string StartButtonCaption()
        {
            var start = Layer("Overlay").Find("Start");
            return start.Find("ButtonLabel").GetComponent<UnityEngine.UI.Text>().text;
        }

        // Событие ставится в очередь без ручного InputSystem.Update: тогда нажатие
        // разбирается в том же кадре, что и Update игры, и wasPressedThisFrame его видит
        IEnumerator PressBack()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        IEnumerator StartGame(ScreenId screen = ScreenId.Play)
        {
            root = new GameObject("QuietBlocks", typeof(GameRoot));
            game = root.GetComponent<GameRoot>();
            yield return null;
            game.TestScreen = screen;
            yield return null;
        }

        void SetState(int[] board, Piece first, string second, string third, int score = 0)
        {
            game.TestState = new GameState
            {
                Board = board,
                Tray = new[] { first, PieceSet.ById(second), PieceSet.ById(third) },
                Score = score,
                Combo = 0,
                Over = false,
            };
        }

        // Строка 3 заполнена кроме правой клетки, плюс одна клетка в углу,
        // чтобы очистка строки не превратилась в полную очистку поля
        static int[] RowAlmostFull()
        {
            var board = BoardOps.CreateBoard();
            for (int x = 0; x < Size - 1; x++) board[3 * Size + x] = Filled;
            board[0] = Filled;
            return board;
        }

        // Поле, на котором после хода одиночным блоком не помещается ничего:
        // пустые клетки стоят по диагонали и нигде не соседствуют
        static int[] DeadEndBoard()
        {
            var board = BoardOps.CreateBoard();
            for (int i = 0; i < BoardOps.CellCount; i++) board[i] = Filled;

            for (int i = 0; i < Size; i++) board[i * Size + i] = BoardOps.Empty;
            board[0 * Size + 2] = BoardOps.Empty;
            board[2 * Size + 0] = BoardOps.Empty;
            return board;
        }

        static int CountFilled(int[] board)
        {
            int n = 0;
            foreach (int c in board)
            {
                if (c != BoardOps.Empty) n++;
            }
            return n;
        }

        Vector2 TraySlot(int index)
        {
            var slot = game.TestLayout.Slots[index];
            return new Vector2(slot.CenterX, slot.CenterY);
        }

        static Vector2 Center(Box box) => new Vector2(box.CenterX, box.CenterY);

        // Указатель держит фигуру за середину и выше на подъём
        Vector2 DropPoint(Piece piece, int cx, int cy)
        {
            var l = game.TestLayout;
            float ox = l.Board.X + cx * Layout.Cell;
            float oy = l.Board.Y + cy * Layout.Cell;
            return new Vector2(
                ox + piece.W * Layout.Cell * 0.5f,
                oy + piece.H * Layout.Cell * 0.5f + GameRoot.TestLift);
        }

        Transform Layer(string name) => game.TestFrame.Find(name);

        static int ActiveChildren(Transform parent)
        {
            int n = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).gameObject.activeSelf) n++;
            }
            return n;
        }

        static int ActiveNamed(Transform parent, string name)
        {
            int n = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.gameObject.activeSelf && child.name == name) n++;
            }
            return n;
        }

        // Кадр живёт в своих координатах, указателю нужны экранные
        Vector2 ToScreen(Vector2 framePoint)
        {
            var frame = game.TestFrame;
            var local = new Vector3(
                framePoint.x - frame.sizeDelta.x * 0.5f,
                frame.sizeDelta.y * 0.5f - framePoint.y,
                0f);
            return frame.TransformPoint(local);
        }

        IEnumerator Send(Vector2 framePoint, bool pressed)
        {
            var state = new MouseState { position = ToScreen(framePoint) };
            state = state.WithButton(MouseButton.Left, pressed);
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
            yield return null;
        }

        IEnumerator Press(Vector2 framePoint) => Send(framePoint, true);

        IEnumerator MoveTo(Vector2 framePoint) => Send(framePoint, true);

        IEnumerator Release()
        {
            var pos = mouse.position.ReadValue();
            var state = new MouseState { position = pos };
            InputSystem.QueueStateEvent(mouse, state);
            InputSystem.Update();
            yield return null;
            yield return null;
        }

        IEnumerator Tap(Vector2 framePoint)
        {
            yield return Press(framePoint);
            yield return Release();
        }

        IEnumerator SendTouch(Vector2 framePoint, TouchPhase phase)
        {
            InputSystem.QueueStateEvent(touchscreen, new TouchState
            {
                touchId = 1,
                phase = phase,
                position = ToScreen(framePoint),
            });
            InputSystem.Update();
            yield return null;
            yield return null;
        }
    }
}
