using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    // start -> play -> over -> play, плюс ask и exit поверх партии:
    // подтверждение перезапуска и подтверждение выхода
    public enum ScreenId
    {
        Start,
        Play,
        Over,
        Ask,
        Exit,
    }

    public sealed class OverlayView
    {
        readonly RectTransform startRoot;
        readonly Image startVeil;
        readonly Text startTitle;
        readonly Text startHintTop;
        readonly Text startHintBottom;
        readonly Text startBest;
        readonly ButtonView startButton;
        readonly ButtonView startExit;

        readonly RectTransform overRoot;
        readonly Image overVeil;
        readonly Image overPanel;
        readonly Text overTitle;
        readonly Text overScoreLabel;
        readonly Text overScore;
        readonly Text overNote;
        readonly ButtonView overButton;

        readonly RectTransform askRoot;
        readonly Image askVeil;
        readonly Image askPanel;
        readonly Text askTitle;
        readonly Text askSubtitle;
        readonly ButtonView askYes;
        readonly ButtonView askNo;

        Layout layout;

        public OverlayView(Transform parent)
        {
            startRoot = UiFactory.NewLayer("Start", parent);
            startVeil = UiFactory.NewImage("Veil", startRoot, Palette.Veil);
            startTitle = UiFactory.NewText("Title", startRoot, 80, true, Palette.Text, TextAnchor.MiddleCenter);
            startTitle.text = Strings.Title;
            startHintTop = UiFactory.NewText("HintTop", startRoot, 30, false, Palette.Muted, TextAnchor.MiddleCenter);
            startHintTop.text = Strings.HintTop;
            startHintBottom = UiFactory.NewText("HintBottom", startRoot, 30, false, Palette.Muted, TextAnchor.MiddleCenter);
            startHintBottom.text = Strings.HintBottom;
            startBest = UiFactory.NewText("Best", startRoot, 34, true, Palette.Warn, TextAnchor.MiddleCenter);
            startButton = new ButtonView(startRoot, Strings.Play, false);
            startExit = new ButtonView(startRoot, Strings.Exit, true);

            overRoot = UiFactory.NewLayer("Over", parent);
            overVeil = UiFactory.NewImage("Veil", overRoot, Palette.Veil);
            overPanel = UiFactory.NewRounded("Panel", overRoot, Palette.Panel, 36f);
            overTitle = UiFactory.NewText("Title", overRoot, 52, true, Palette.Text, TextAnchor.MiddleCenter);
            overTitle.text = Strings.GameOver;
            overScoreLabel = UiFactory.NewText("ScoreLabel", overRoot, 26, true, Palette.Muted, TextAnchor.MiddleCenter);
            overScoreLabel.text = Strings.ScoreLabel;
            overScore = UiFactory.NewText("Score", overRoot, 104, true, Palette.Text, TextAnchor.MiddleCenter);
            overNote = UiFactory.NewText("Note", overRoot, 36, true, Palette.Warn, TextAnchor.MiddleCenter);
            overButton = new ButtonView(overRoot, Strings.PlayAgain, false);

            askRoot = UiFactory.NewLayer("Ask", parent);
            askVeil = UiFactory.NewImage("Veil", askRoot, Palette.Veil);
            askPanel = UiFactory.NewRounded("Panel", askRoot, Palette.Panel, 36f);
            askTitle = UiFactory.NewText("Title", askRoot, 50, true, Palette.Text, TextAnchor.MiddleCenter);
            askTitle.text = Strings.RestartTitle;
            askSubtitle = UiFactory.NewText("Subtitle", askRoot, 30, false, Palette.Muted, TextAnchor.MiddleCenter);
            askYes = new ButtonView(askRoot, Strings.RestartYes, false);
            askNo = new ButtonView(askRoot, Strings.RestartNo, true);
        }

        public void ApplyLayout(in Layout l)
        {
            layout = l;
            float cx = l.ViewW * 0.5f;

            Veil(startVeil, l);
            Veil(overVeil, l);
            Veil(askVeil, l);

            float top = l.ViewH * 0.32f;
            UiFactory.PlaceText(startTitle, cx, top, l.ViewW);
            UiFactory.PlaceText(startHintTop, cx, top + 62f, l.ViewW);
            UiFactory.PlaceText(startHintBottom, cx, top + 104f, l.ViewW);
            UiFactory.PlaceText(startBest, cx, top + 182f, l.ViewW);
            startButton.ApplyLayout(l.StartBtn);
            startExit.ApplyLayout(l.StartExitBtn);

            var op = l.OverPanel;
            UiFactory.SetBox(overPanel.rectTransform, op);
            UiFactory.PlaceText(overTitle, op.CenterX, op.Y + 88f, op.W);
            UiFactory.PlaceText(overScoreLabel, op.CenterX, op.Y + 148f, op.W);
            UiFactory.PlaceText(overScore, op.CenterX, op.Y + 248f, op.W);
            UiFactory.PlaceText(overNote, op.CenterX, op.Y + 304f, op.W);
            overButton.ApplyLayout(l.OverBtn);

            var ap = l.AskPanel;
            UiFactory.SetBox(askPanel.rectTransform, ap);
            UiFactory.PlaceText(askTitle, ap.CenterX, ap.Y + 92f, ap.W);
            UiFactory.PlaceText(askSubtitle, ap.CenterX, ap.Y + 142f, ap.W);
            askYes.ApplyLayout(l.AskYes);
            askNo.ApplyLayout(l.AskNo);
        }

        // resumed: под заставкой лежит сохранённая партия, кнопка её продолжает.
        // canExit: платформа разрешает приложению закрыться самому (не iOS)
        public void Render(ScreenId screen, int score, int best, bool record, bool resumed, bool canExit)
        {
            bool start = screen == ScreenId.Start;
            UiFactory.SetActive(startRoot, start);
            if (start)
            {
                UiFactory.SetActive(startBest, best > 0);
                if (best > 0) startBest.text = Strings.BestScore(best);
                startButton.SetCaption(resumed ? Strings.Resume : Strings.Play);
                startExit.SetActive(canExit);
            }

            bool over = screen == ScreenId.Over;
            UiFactory.SetActive(overRoot, over);
            if (over)
            {
                overScore.text = score.ToString();
                overNote.text = record ? Strings.NewRecord : Strings.Best(best);
                overNote.color = record ? Palette.Warn : Palette.Muted;
                overNote.fontSize = record ? 36 : 30;
                var op = layout.OverPanel;
                UiFactory.PlaceText(overNote, op.CenterX, op.Y + 304f, op.W);
            }

            // Перезапуск и выход спрашивают одинаково, меняются только надписи
            bool ask = screen == ScreenId.Ask;
            bool exit = screen == ScreenId.Exit;
            UiFactory.SetActive(askRoot, ask || exit);
            if (ask)
            {
                askTitle.text = Strings.RestartTitle;
                askSubtitle.text = Strings.ScoreWillBeLost(score);
                askYes.SetCaption(Strings.RestartYes);
            }
            else if (exit)
            {
                askTitle.text = Strings.ExitTitle;
                askSubtitle.text = Strings.ExitSaved;
                askYes.SetCaption(Strings.Exit);
            }
        }

        static void Veil(Image veil, in Layout l)
        {
            UiFactory.SetBox(veil.rectTransform, 0f, 0f, l.ViewW, l.ViewH);
        }
    }
}
