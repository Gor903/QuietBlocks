using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    // Вся графика рисуется кодом, в проекте нет ни одной картинки
    public static class Shapes
    {
        // Скруглённый прямоугольник один на всю игру, радиус задаётся через 9-slice
        const int RoundedRadius = 32;
        const int RoundedSize = RoundedRadius * 2 + 2;

        // Значки рисуются в коробке 76 единиц и растеризуются с двойным запасом
        const float IconBox = Layout.Icon;
        const int IconScale = 2;
        const int IconPx = (int)IconBox * IconScale;

        static Sprite rounded;
        static Sprite restartArrow;
        static Sprite speakerBody;
        static Sprite speakerWaves;
        static Sprite speakerMute;
        static Sprite power;

        public static Sprite Rounded => rounded != null ? rounded : rounded = BuildRounded();
        public static Sprite RestartArrow => restartArrow != null ? restartArrow : restartArrow = BuildRestart();
        public static Sprite SpeakerBody => speakerBody != null ? speakerBody : speakerBody = BuildSpeakerBody();
        public static Sprite SpeakerWaves => speakerWaves != null ? speakerWaves : speakerWaves = BuildSpeakerWaves();
        public static Sprite SpeakerMute => speakerMute != null ? speakerMute : speakerMute = BuildSpeakerMute();
        public static Sprite Power => power != null ? power : power = BuildPower();

        // Радиус в единицах кадра получается делением рамки спрайта на множитель
        public static void ApplyRounded(Image image, float radius)
        {
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = RoundedRadius / Mathf.Max(0.5f, radius);
        }

        public static void ApplyIcon(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Simple;
        }

        public static void Dispose()
        {
            Release(ref rounded);
            Release(ref restartArrow);
            Release(ref speakerBody);
            Release(ref speakerWaves);
            Release(ref speakerMute);
            Release(ref power);
        }

        static void Release(ref Sprite sprite)
        {
            if (sprite == null) return;
            var tex = sprite.texture;
            Object.Destroy(sprite);
            if (tex != null) Object.Destroy(tex);
            sprite = null;
        }

        static Sprite BuildRounded()
        {
            var alpha = new float[RoundedSize * RoundedSize];
            float half = RoundedSize * 0.5f;
            for (int y = 0; y < RoundedSize; y++)
            {
                for (int x = 0; x < RoundedSize; x++)
                {
                    var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    alpha[y * RoundedSize + x] = Coverage(SdRoundedBox(p, new Vector2(half, half), RoundedRadius));
                }
            }

            var border = new Vector4(RoundedRadius, RoundedRadius, RoundedRadius, RoundedRadius);
            return MakeSprite("QuietBlocks.Rounded", alpha, RoundedSize, RoundedSize, border, false);
        }

        // Круговая стрелка: дуга с разрывом и треугольник по касательной на конце
        static Sprite BuildRestart()
        {
            float c = IconBox * 0.5f;
            var center = new Vector2(c, c);
            float rad = IconBox * 0.25f;
            float halfWidth = IconBox * 0.085f * 0.5f;
            const float start = Mathf.PI * 0.35f;
            const float end = Mathf.PI * 1.75f;

            var tip = center + new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * rad;
            var tangent = new Vector2(-Mathf.Sin(end), Mathf.Cos(end));
            var normal = new Vector2(Mathf.Cos(end), Mathf.Sin(end));
            float s = IconBox * 0.15f;

            var tri = new[]
            {
                tip + tangent * s,
                tip - normal * (s * 0.9f) - tangent * (s * 0.35f),
                tip + normal * (s * 0.9f) - tangent * (s * 0.35f),
            };

            return Rasterize("QuietBlocks.Restart", p =>
            {
                float arc = SdArc(p, center, rad, start, end) - halfWidth;
                return Mathf.Min(arc, SdPolygon(p, tri));
            });
        }

        // Значок выхода: кольцо с разрывом сверху и черта в разрыве, как у кнопки питания
        static Sprite BuildPower()
        {
            float c = IconBox * 0.5f;
            var center = new Vector2(c, c + IconBox * 0.03f);
            float rad = IconBox * 0.24f;
            float halfWidth = IconBox * 0.085f * 0.5f;

            // Ось Y вниз, поэтому верх круга лежит на угле -PI/2
            const float gap = 0.75f;
            const float from = -Mathf.PI * 0.5f + gap;
            const float to = Mathf.PI * 1.5f - gap;

            var a = new Vector2(center.x, center.y - rad * 1.25f);
            var b = new Vector2(center.x, center.y - rad * 0.2f);

            return Rasterize("QuietBlocks.Power", p =>
            {
                float ring = SdArc(p, center, rad, from, to) - halfWidth;
                float bar = SdSegment(p, a, b) - halfWidth;
                return Mathf.Min(ring, bar);
            });
        }

        static Sprite BuildSpeakerBody()
        {
            SpeakerFrame(out var c, out float s);
            var poly = new[]
            {
                new Vector2(c.x - s * 1.2f, c.y - s * 0.45f),
                new Vector2(c.x - s * 0.5f, c.y - s * 0.45f),
                new Vector2(c.x + s * 0.2f, c.y - s * 1.15f),
                new Vector2(c.x + s * 0.2f, c.y + s * 1.15f),
                new Vector2(c.x - s * 0.5f, c.y + s * 0.45f),
                new Vector2(c.x - s * 1.2f, c.y + s * 0.45f),
            };

            return Rasterize("QuietBlocks.SpeakerBody", p => SdPolygon(p, poly));
        }

        static Sprite BuildSpeakerWaves()
        {
            SpeakerFrame(out var c, out float s);
            var arcCenter = new Vector2(c.x + s * 0.35f, c.y);
            float halfWidth = IconBox * 0.055f * 0.5f;

            return Rasterize("QuietBlocks.SpeakerWaves", p =>
            {
                float inner = SdArc(p, arcCenter, s * 0.8f, -0.95f, 0.95f) - halfWidth;
                float outer = SdArc(p, arcCenter, s * 1.3f, -0.95f, 0.95f) - halfWidth;
                return Mathf.Min(inner, outer);
            });
        }

        static Sprite BuildSpeakerMute()
        {
            SpeakerFrame(out var c, out float s);
            float halfWidth = IconBox * 0.055f * 0.5f;

            var a0 = new Vector2(c.x + s * 0.6f, c.y - s * 0.6f);
            var a1 = new Vector2(c.x + s * 1.5f, c.y + s * 0.6f);
            var b0 = new Vector2(c.x + s * 1.5f, c.y - s * 0.6f);
            var b1 = new Vector2(c.x + s * 0.6f, c.y + s * 0.6f);

            return Rasterize("QuietBlocks.SpeakerMute", p =>
            {
                float a = SdSegment(p, a0, a1) - halfWidth;
                float b = SdSegment(p, b0, b1) - halfWidth;
                return Mathf.Min(a, b);
            });
        }

        static void SpeakerFrame(out Vector2 center, out float s)
        {
            center = new Vector2(IconBox * 0.5f - IconBox * 0.06f, IconBox * 0.5f);
            s = IconBox * 0.2f;
        }

        // Значки растеризуются в координатах канваса, ось Y вниз
        static Sprite Rasterize(string name, System.Func<Vector2, float> sdf)
        {
            var alpha = new float[IconPx * IconPx];
            for (int y = 0; y < IconPx; y++)
            {
                for (int x = 0; x < IconPx; x++)
                {
                    var p = new Vector2((x + 0.5f) / IconScale, (y + 0.5f) / IconScale);
                    alpha[y * IconPx + x] = Coverage(sdf(p) * IconScale);
                }
            }
            return MakeSprite(name, alpha, IconPx, IconPx, Vector4.zero, true);
        }

        static Sprite MakeSprite(string name, float[] alpha, int w, int h, Vector4 border, bool flipY)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                // Текстура Unity растёт снизу вверх, канвас сверху вниз
                int src = flipY ? (h - 1 - y) : y;
                for (int x = 0; x < w; x++)
                {
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha[src * w + x]) * 255f);
                    pixels[y * w + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

        static float SdRoundedBox(Vector2 p, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (half - Vector2.one * radius);
            var outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float denom = Vector2.Dot(ba, ba);
            float t = denom <= 0f ? 0f : Mathf.Clamp01(Vector2.Dot(pa, ba) / denom);
            return (pa - ba * t).magnitude;
        }

        // Дуга с круглыми концами, углы заданы как в канвасе
        static float SdArc(Vector2 p, Vector2 center, float radius, float from, float to)
        {
            var d = p - center;
            float angle = Mathf.Atan2(d.y, d.x);
            const float twoPi = Mathf.PI * 2f;

            while (angle < from) angle += twoPi;
            if (angle <= to) return Mathf.Abs(d.magnitude - radius);

            var a = center + new Vector2(Mathf.Cos(from), Mathf.Sin(from)) * radius;
            var b = center + new Vector2(Mathf.Cos(to), Mathf.Sin(to)) * radius;
            return Mathf.Min((p - a).magnitude, (p - b).magnitude);
        }

        static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float sign = 1f;

            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                var e = v[j] - v[i];
                var w = p - v[i];
                float denom = Vector2.Dot(e, e);
                float t = denom <= 0f ? 0f : Mathf.Clamp01(Vector2.Dot(w, e) / denom);
                var b = w - e * t;
                d = Mathf.Min(d, Vector2.Dot(b, b));

                bool c0 = p.y >= v[i].y;
                bool c1 = p.y < v[j].y;
                bool c2 = e.x * w.y > e.y * w.x;
                if ((c0 && c1 && c2) || (!c0 && !c1 && !c2)) sign = -sign;
            }

            return sign * Mathf.Sqrt(d);
        }
    }
}
