using System.Collections.Generic;
using QuietBlocks.Core;
using UnityEngine;
using UnityEngine.UI;

namespace QuietBlocks.Game
{
    // Вспышки, частицы, всплывающий текст и упругая установка блоков
    public sealed class EffectsView
    {
        public const float PopTime = 0.9f;

        const float FlashTime = 0.32f;
        const float BounceTime = 0.26f;
        const float Gravity = 900f;

        // Шаг, с которым пересчитывается скругление у растущих и тающих фигурок
        const float RadiusStep = 0.75f;

        sealed class Flash
        {
            public Image Tinted;
            public Image White;
            public float X;
            public float Y;
            public float T;
            public Color Color;
            public float AppliedSize;
        }

        sealed class Particle
        {
            public Image Image;
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Size;
            public float Rot;
            public float Spin;
            public float T;
            public float Life;
            public Color Color;
            public float AppliedSize;
        }

        sealed class Pop
        {
            public Text Text;
            public float X;
            public float Y;
            public float T;
            public float Life;
            public int Size;
            public Color Color;
        }

        readonly Transform flashLayer;
        readonly Transform particleLayer;
        readonly Transform popLayer;

        readonly List<Flash> flashes = new List<Flash>();
        readonly List<Particle> particles = new List<Particle>();
        readonly List<Pop> pops = new List<Pop>();
        readonly Dictionary<int, float> bounce = new Dictionary<int, float>();
        readonly List<int> bounceKeys = new List<int>();

        readonly System.Random random = new System.Random();

        int flashCount;
        int particleCount;
        int popCount;

        public Dictionary<int, float> Bounce => bounce;

        public EffectsView(Transform flashLayer, Transform particleLayer, Transform popLayer)
        {
            this.flashLayer = flashLayer;
            this.particleLayer = particleLayer;
            this.popLayer = popLayer;
        }

        public void Clear()
        {
            flashCount = 0;
            particleCount = 0;
            popCount = 0;
            bounce.Clear();
            HideTail();
        }

        public void SpawnPlace(Piece piece, int cx, int cy)
        {
            foreach (var c in piece.Cells) bounce[(cy + c.Y) * BoardOps.Size + (cx + c.X)] = 0f;
        }

        public void SpawnClear(in Layout layout, List<ClearedCell> cells)
        {
            float c = Layout.Cell;
            var board = layout.Board;

            // На больших очистках частиц на клетку меньше, иначе их становятся сотни
            int per = cells.Count > 24 ? 2 : 4;

            foreach (var cell in cells)
            {
                float px = board.X + cell.X * c + c * 0.5f;
                float py = board.Y + cell.Y * c + c * 0.5f;
                var color = Palette.Block(cell.ColorIndex);

                var flash = TakeFlash();
                flash.X = px;
                flash.Y = py;
                flash.T = 0f;
                flash.Color = color;

                for (int i = 0; i < per; i++)
                {
                    float a = Rand() * Mathf.PI * 2f;
                    float speed = 110f + Rand() * 260f;

                    var p = TakeParticle();
                    p.X = px;
                    p.Y = py;
                    p.Vx = Mathf.Cos(a) * speed;
                    p.Vy = Mathf.Sin(a) * speed - 140f;
                    p.Size = 9f + Rand() * 12f;
                    p.Rot = Rand() * Mathf.PI;
                    p.Spin = (Rand() - 0.5f) * 10f;
                    p.Color = color;
                    p.T = 0f;
                    p.Life = 0.5f + Rand() * 0.4f;
                }
            }
        }

        public void SpawnPop(float x, float y, string text, Color color, int size = 42, float life = PopTime)
        {
            var pop = TakePop();
            pop.X = x;
            pop.Y = y;
            pop.T = 0f;
            pop.Life = life;
            pop.Size = size;
            pop.Color = color;
            pop.Text.text = text;
        }

        public void Update(float dt)
        {
            for (int i = particleCount - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.T += dt / p.Life;
                p.Vy += Gravity * dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Rot += p.Spin * dt;
                if (p.T >= 1f) RemoveParticle(i);
            }

            for (int i = flashCount - 1; i >= 0; i--)
            {
                var f = flashes[i];
                f.T += dt / FlashTime;
                if (f.T >= 1f) RemoveFlash(i);
            }

            for (int i = popCount - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.T += dt / p.Life;
                if (p.T >= 1f) RemovePop(i);
            }

            UpdateBounce(dt);
        }

        void UpdateBounce(float dt)
        {
            if (bounce.Count == 0) return;

            bounceKeys.Clear();
            foreach (var key in bounce.Keys) bounceKeys.Add(key);

            foreach (int key in bounceKeys)
            {
                float next = bounce[key] + dt / BounceTime;
                if (next >= 1f) bounce.Remove(key);
                else bounce[key] = next;
            }
        }

        public void Render()
        {
            RenderFlashes();
            RenderParticles();
            RenderPops();
            HideTail();
        }

        void RenderFlashes()
        {
            float c = Layout.Cell;
            for (int i = 0; i < flashCount; i++)
            {
                var f = flashes[i];
                float t = f.T;
                float s = c * (1f + 0.5f * t);

                SetCentered(f.Tinted.rectTransform, f.X, f.Y, s);
                SetCentered(f.White.rectTransform, f.X, f.Y, s);

                // Радиус пересчитывается не каждый кадр, иначе меш перестраивается зря
                if (Mathf.Abs(f.AppliedSize - s) > RadiusStep)
                {
                    f.AppliedSize = s;
                    Shapes.ApplyRounded(f.Tinted, s * 0.24f);
                    Shapes.ApplyRounded(f.White, s * 0.24f);
                }

                f.Tinted.color = Palette.WithAlpha(f.Color, (1f - t) * 0.85f);
                f.White.color = new Color(1f, 1f, 1f, (1f - t) * 0.6f);
            }
        }

        void RenderParticles()
        {
            for (int i = 0; i < particleCount; i++)
            {
                var p = particles[i];
                float s = p.Size * (1f - 0.45f * p.T);

                SetCentered(p.Image.rectTransform, p.X, p.Y, s);
                p.Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -p.Rot * Mathf.Rad2Deg);

                if (Mathf.Abs(p.AppliedSize - s) > RadiusStep)
                {
                    p.AppliedSize = s;
                    Shapes.ApplyRounded(p.Image, s * 0.3f);
                }

                p.Image.color = Palette.WithAlpha(p.Color, 1f - p.T * p.T);
            }
        }

        void RenderPops()
        {
            for (int i = 0; i < popCount; i++)
            {
                var p = pops[i];
                float t = p.T;
                float rise = 95f * EaseOutCubic(t);
                float alpha = t < 0.12f ? t / 0.12f : t > 0.62f ? 1f - (t - 0.62f) / 0.38f : 1f;
                float scale = t < 0.12f ? 0.6f + 0.4f * (t / 0.12f) : 1f;

                var text = p.Text;
                if (text.fontSize != p.Size)
                {
                    text.fontSize = p.Size;
                    var outline = text.GetComponent<Outline>();
                    outline.effectDistance = new Vector2(p.Size * 0.09f, p.Size * 0.09f);
                }

                var rt = text.rectTransform;
                rt.sizeDelta = new Vector2(Layout.BoardPx, p.Size * 1.8f);
                rt.anchoredPosition = new Vector2(p.X, -(p.Y - rise));
                rt.localScale = new Vector3(scale, scale, 1f);
                text.color = Palette.WithAlpha(p.Color, Mathf.Max(0f, alpha));
            }
        }

        void HideTail()
        {
            for (int i = flashCount; i < flashes.Count; i++)
            {
                UiFactory.SetActive(flashes[i].Tinted, false);
                UiFactory.SetActive(flashes[i].White, false);
            }
            for (int i = particleCount; i < particles.Count; i++) UiFactory.SetActive(particles[i].Image, false);
            for (int i = popCount; i < pops.Count; i++) UiFactory.SetActive(pops[i].Text, false);
        }

        Flash TakeFlash()
        {
            if (flashCount == flashes.Count)
            {
                flashes.Add(new Flash
                {
                    Tinted = UiFactory.NewRounded("Flash", flashLayer, Color.clear, 1f),
                    White = UiFactory.NewRounded("FlashGlow", flashLayer, Color.clear, 1f),
                });
            }

            var flash = flashes[flashCount++];
            flash.AppliedSize = -1f;
            CenterPivot(flash.Tinted.rectTransform);
            CenterPivot(flash.White.rectTransform);
            UiFactory.SetActive(flash.Tinted, true);
            UiFactory.SetActive(flash.White, true);
            return flash;
        }

        Particle TakeParticle()
        {
            if (particleCount == particles.Count)
            {
                particles.Add(new Particle
                {
                    Image = UiFactory.NewRounded("Particle", particleLayer, Color.clear, 1f),
                    AppliedSize = -1f,
                });
            }

            var p = particles[particleCount++];
            p.AppliedSize = -1f;
            CenterPivot(p.Image.rectTransform);
            UiFactory.SetActive(p.Image, true);
            return p;
        }

        Pop TakePop()
        {
            if (popCount == pops.Count)
            {
                var text = UiFactory.NewText("Pop", popLayer, 42, true, Color.white, TextAnchor.MiddleCenter);
                var outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = Palette.PopOutline;
                outline.effectDistance = new Vector2(4f, 4f);
                CenterPivot(text.rectTransform);
                pops.Add(new Pop { Text = text });
            }

            var pop = pops[popCount++];
            CenterPivot(pop.Text.rectTransform);
            UiFactory.SetActive(pop.Text, true);
            return pop;
        }

        void RemoveFlash(int index)
        {
            flashCount--;
            Swap(flashes, index, flashCount);
            UiFactory.SetActive(flashes[flashCount].Tinted, false);
            UiFactory.SetActive(flashes[flashCount].White, false);
        }

        void RemoveParticle(int index)
        {
            particleCount--;
            Swap(particles, index, particleCount);
            UiFactory.SetActive(particles[particleCount].Image, false);
        }

        void RemovePop(int index)
        {
            popCount--;
            Swap(pops, index, popCount);
            UiFactory.SetActive(pops[popCount].Text, false);
        }

        static void Swap<T>(List<T> list, int a, int b)
        {
            if (a == b) return;
            (list[a], list[b]) = (list[b], list[a]);
        }

        static void CenterPivot(RectTransform rt)
        {
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        static void SetCentered(RectTransform rt, float x, float y, float size)
        {
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        float Rand() => (float)random.NextDouble();
    }
}
