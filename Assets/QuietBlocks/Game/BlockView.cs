using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    // Блок: тело со скруглением и блик сверху, который даёт объём без градиентов
    public sealed class BlockView
    {
        readonly RectTransform root;
        readonly Image body;
        readonly Image gloss;

        float appliedSize = -1f;

        BlockView(RectTransform root, Image body, Image gloss)
        {
            this.root = root;
            this.body = body;
            this.gloss = gloss;
        }

        public static BlockView Create(Transform parent)
        {
            var go = new GameObject("Block", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            // Пивот по центру, иначе упругая установка масштабировала бы блок от угла
            rt.pivot = new Vector2(0.5f, 0.5f);

            var body = UiFactory.NewRounded("Body", rt, Color.white, 1f);
            var gloss = UiFactory.NewRounded("Gloss", rt, Color.white, 1f);
            return new BlockView(rt, body, gloss);
        }

        public void SetActive(bool active)
        {
            if (root.gameObject.activeSelf != active) root.gameObject.SetActive(active);
        }

        public void SetScale(float scale)
        {
            root.localScale = new Vector3(scale, scale, 1f);
        }

        public void SetRotation(float degrees)
        {
            root.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        public void Set(float x, float y, float size, Color color, float alpha = 1f)
        {
            root.sizeDelta = new Vector2(size, size);
            root.anchoredPosition = new Vector2(x + size * 0.5f, -(y + size * 0.5f));

            if (!Mathf.Approximately(appliedSize, size))
            {
                appliedSize = size;
                Resize(size);
            }

            body.color = Palette.WithAlpha(color, alpha);
            gloss.color = new Color(1f, 1f, 1f, 0.20f * alpha);
        }

        void Resize(float size)
        {
            float pad = size * 0.055f;
            float inner = size - pad * 2f;

            UiFactory.SetBox(body.rectTransform, pad, pad, inner, inner);
            Shapes.ApplyRounded(body, size * 0.24f);

            UiFactory.SetBox(gloss.rectTransform, pad * 2.2f, pad * 2.2f, inner - pad * 2.4f, inner * 0.34f);
            Shapes.ApplyRounded(gloss, size * 0.16f);
        }
    }
}
