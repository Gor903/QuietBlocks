using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    public sealed class HudView
    {
        readonly Text scoreLabel;
        readonly Text scoreValue;
        readonly Text comboLabel;
        readonly Text bestLabel;

        readonly Image restartPlate;
        readonly Image restartArrow;
        readonly Image exitPlate;
        readonly Image exitIcon;
        readonly Image soundPlate;
        readonly Image soundBody;
        readonly Image soundWaves;
        readonly Image soundMute;

        Layout layout;

        public HudView(Transform parent)
        {
            scoreLabel = UiFactory.NewText("ScoreLabel", parent, 24, true, Palette.Muted, TextAnchor.MiddleLeft);
            scoreLabel.text = Strings.ScoreLabel;
            scoreValue = UiFactory.NewText("Score", parent, 70, true, Palette.Text, TextAnchor.MiddleLeft);
            comboLabel = UiFactory.NewText("Combo", parent, 28, true, Palette.Warn, TextAnchor.MiddleLeft);
            bestLabel = UiFactory.NewText("Best", parent, 26, true, Palette.Muted, TextAnchor.MiddleRight);

            restartPlate = UiFactory.NewRounded("RestartPlate", parent, Palette.IconPlate, 22f);
            restartArrow = UiFactory.NewImage("RestartArrow", parent, Palette.Text);
            Shapes.ApplyIcon(restartArrow, Shapes.RestartArrow);

            exitPlate = UiFactory.NewRounded("ExitPlate", parent, Palette.IconPlate, 22f);
            exitIcon = UiFactory.NewImage("ExitIcon", parent, Palette.Text);
            Shapes.ApplyIcon(exitIcon, Shapes.Power);

            soundPlate = UiFactory.NewRounded("SoundPlate", parent, Palette.IconPlate, 22f);
            soundBody = UiFactory.NewImage("SoundBody", parent, Palette.Text);
            Shapes.ApplyIcon(soundBody, Shapes.SpeakerBody);
            soundWaves = UiFactory.NewImage("SoundWaves", parent, Palette.Accent);
            Shapes.ApplyIcon(soundWaves, Shapes.SpeakerWaves);
            soundMute = UiFactory.NewImage("SoundMute", parent, Palette.Muted);
            Shapes.ApplyIcon(soundMute, Shapes.SpeakerMute);
        }

        public void ApplyLayout(in Layout l)
        {
            layout = l;
            var hud = l.Hud;

            UiFactory.PlaceText(scoreLabel, hud.X + 6f, hud.Y + 28f, hud.W);
            UiFactory.PlaceText(scoreValue, hud.X + 6f, hud.Y + 98f, hud.W);
            UiFactory.PlaceText(comboLabel, hud.X + 6f, hud.Y + 140f, hud.W);
            UiFactory.PlaceText(bestLabel, hud.X + hud.W - 6f, hud.Y + 128f, hud.W);

            UiFactory.SetBox(restartPlate.rectTransform, l.Restart);
            UiFactory.SetBox(restartArrow.rectTransform, l.Restart);

            UiFactory.SetBox(exitPlate.rectTransform, l.Exit);
            UiFactory.SetBox(exitIcon.rectTransform, l.Exit);

            UiFactory.SetBox(soundPlate.rectTransform, l.Sound);
            UiFactory.SetBox(soundBody.rectTransform, l.Sound);
            UiFactory.SetBox(soundWaves.rectTransform, l.Sound);
            UiFactory.SetBox(soundMute.rectTransform, l.Sound);
        }

        // Перезапуск и выход нужны только в партии: на заставке своя кнопка выхода,
        // а в конце игры терять уже нечего
        public void Render(int score, int combo, int best, bool soundOn, bool showRestart, bool showExit)
        {
            scoreValue.text = score.ToString();

            UiFactory.SetActive(comboLabel, combo > 1);
            if (combo > 1) comboLabel.text = Strings.Combo(combo);

            bestLabel.text = Strings.Best(Mathf.Max(best, score));

            UiFactory.SetActive(restartPlate, showRestart);
            UiFactory.SetActive(restartArrow, showRestart);

            UiFactory.SetActive(exitPlate, showExit);
            UiFactory.SetActive(exitIcon, showExit);

            soundBody.color = soundOn ? Palette.Text : Palette.Muted;
            UiFactory.SetActive(soundWaves, soundOn);
            UiFactory.SetActive(soundMute, !soundOn);
        }
    }
}
