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

            UiFactory.SetBox(soundPlate.rectTransform, l.Sound);
            UiFactory.SetBox(soundBody.rectTransform, l.Sound);
            UiFactory.SetBox(soundWaves.rectTransform, l.Sound);
            UiFactory.SetBox(soundMute.rectTransform, l.Sound);
        }

        // Перезапуск нужен только в партии, на заставке и в конце игры он лишний
        public void Render(int score, int combo, int best, bool soundOn, bool showRestart)
        {
            scoreValue.text = score.ToString();

            UiFactory.SetActive(comboLabel, combo > 1);
            if (combo > 1) comboLabel.text = Strings.Combo(combo);

            bestLabel.text = Strings.Best(Mathf.Max(best, score));

            UiFactory.SetActive(restartPlate, showRestart);
            UiFactory.SetActive(restartArrow, showRestart);

            soundBody.color = soundOn ? Palette.Text : Palette.Muted;
            UiFactory.SetActive(soundWaves, soundOn);
            UiFactory.SetActive(soundMute, !soundOn);
        }
    }
}
