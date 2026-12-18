using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    // Кнопка: заливка акцентом или только контур на панели
    public sealed class ButtonView
    {
        const float OutlineWidth = 3f;

        readonly Image fill;
        readonly Image inner;
        readonly Text label;
        readonly bool ghost;

        public ButtonView(Transform parent, string caption, bool ghost)
        {
            this.ghost = ghost;

            fill = UiFactory.NewRounded("ButtonFill", parent, ghost ? Palette.Muted : Palette.Accent, 1f);
            if (ghost) inner = UiFactory.NewRounded("ButtonInner", parent, Palette.Panel, 1f);

            label = UiFactory.NewText("ButtonLabel", parent, 40, true,
                ghost ? Palette.Muted : Palette.ButtonLabel, TextAnchor.MiddleCenter);
            label.text = caption;
        }

        public void SetCaption(string caption)
        {
            if (label.text != caption) label.text = caption;
        }

        public void SetActive(bool active)
        {
            UiFactory.SetActive(fill, active);
            if (inner != null) UiFactory.SetActive(inner, active);
            UiFactory.SetActive(label, active);
        }

        public void ApplyLayout(Box box)
        {
            float radius = box.H * 0.5f;

            UiFactory.SetBox(fill.rectTransform, box);
            Shapes.ApplyRounded(fill, radius);

            if (ghost)
            {
                UiFactory.SetBox(inner.rectTransform,
                    box.X + OutlineWidth, box.Y + OutlineWidth,
                    box.W - OutlineWidth * 2f, box.H - OutlineWidth * 2f);
                Shapes.ApplyRounded(inner, radius - OutlineWidth);
            }

            UiFactory.SetBox(label.rectTransform, box);
        }
    }
}
