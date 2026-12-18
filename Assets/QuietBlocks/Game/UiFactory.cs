using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    // Все элементы живут в координатах кадра: начало слева сверху, ось Y вниз
    public static class UiFactory
    {
        static Font font;

        public static Font Font
        {
            get
            {
                if (font != null) return font;
                font = LoadFont();
                return font;
            }
        }

        static Font LoadFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch { f = null; }

            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                catch { f = null; }
            }

            if (f == null) f = Font.CreateDynamicFontFromOSFont("Liberation Sans", 32);
            return f;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        // Слой — точка отсчёта кадра, дети задают абсолютные координаты
        public static RectTransform NewLayer(string name, Transform parent)
        {
            return NewRect(name, parent);
        }

        public static Image NewImage(string name, Transform parent, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image NewRounded(string name, Transform parent, Color color, float radius)
        {
            var img = NewImage(name, parent, color);
            Shapes.ApplyRounded(img, radius);
            return img;
        }

        public static Image NewStretched(string name, Transform parent, Color color)
        {
            var img = NewImage(name, parent, color);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        public static Text NewText(string name, Transform parent, int size, bool bold, Color color, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public static void SetBox(RectTransform rt, Box box)
        {
            SetBox(rt, box.X, box.Y, box.W, box.H);
        }

        public static void SetBox(RectTransform rt, float x, float y, float w, float h)
        {
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        // Канвас ставит текст по базовой линии, uGUI по прямоугольнику
        public static void PlaceText(Text text, float x, float baselineY, float width)
        {
            float size = text.fontSize;
            float height = size * 1.8f;
            float left = text.alignment switch
            {
                TextAnchor.MiddleCenter => x - width * 0.5f,
                TextAnchor.MiddleRight => x - width,
                _ => x,
            };
            float top = baselineY - size * 0.36f - height * 0.5f;
            SetBox(text.rectTransform, left, top, width, height);
        }

        public static void SetActive(Component c, bool active)
        {
            if (c != null && c.gameObject.activeSelf != active) c.gameObject.SetActive(active);
        }
    }
}
