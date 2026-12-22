using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    // Стрелка назад слева сверху, одна на все экраны, кроме заставки
    public sealed class BackView
    {
        readonly Image arrow;

        public BackView(Transform parent)
        {
            arrow = UiFactory.NewImage("BackArrow", parent, Palette.Text);
            Shapes.ApplyIcon(arrow, Shapes.BackArrow);
        }

        public void ApplyLayout(in Layout l)
        {
            UiFactory.SetBox(arrow.rectTransform, l.Back);
        }

        public void Render(bool visible)
        {
            UiFactory.SetActive(arrow, visible);
        }
    }
}
