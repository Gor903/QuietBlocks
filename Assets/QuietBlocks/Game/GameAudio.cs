using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuietBlocks.Game
{
    // Короткие звуки синтезируются на лету, звуковых файлов в проекте нет
    public sealed class GameAudio
    {
        const int Rate = 44100;
        const float Master = 0.9f;

        enum Wave
        {
            Triangle,
            Square,
        }

        sealed class ClipBuilder
        {
            readonly List<float> samples = new List<float>();
            readonly System.Random random = new System.Random(1);

            void Ensure(int count)
            {
                while (samples.Count < count) samples.Add(0f);
            }

            // Частота едет экспоненциально, громкость — как в Web Audio
            public ClipBuilder Tone(double at, double dur, double freq, double to, Wave wave, double gain)
            {
                int start = (int)(at * Rate);
                int n = Math.Max(1, (int)(dur * Rate));
                Ensure(start + n);

                double phase = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / Rate;
                    double f = to > 0 && Math.Abs(to - freq) > 1e-9
                        ? freq * Math.Pow(to / freq, t / dur)
                        : freq;

                    phase += 2 * Math.PI * f / Rate;
                    samples[start + i] += (float)(Shape(wave, phase) * Envelope(t, dur, gain));
                }

                return this;
            }

            // Короткий шумовой щелчок поверх тона, чтобы установка звучала плотнее
            public ClipBuilder Click(double at, double dur, double gain)
            {
                int start = (int)(at * Rate);
                int n = Math.Max(1, (int)(dur * Rate));
                Ensure(start + n);

                double rc = 1.0 / (2 * Math.PI * 1400.0);
                double alpha = rc / (rc + 1.0 / Rate);
                double prevIn = 0;
                double prevOut = 0;

                for (int i = 0; i < n; i++)
                {
                    double raw = (random.NextDouble() * 2 - 1) * (1 - (double)i / n);
                    double filtered = alpha * (prevOut + raw - prevIn);
                    prevIn = raw;
                    prevOut = filtered;
                    samples[start + i] += (float)(filtered * gain);
                }

                return this;
            }

            public AudioClip Build(string name)
            {
                // Хвост, чтобы звук не обрывался на последнем сэмпле
                Ensure(samples.Count + Rate / 20);

                var data = samples.ToArray();
                var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
                clip.SetData(data, 0);
                clip.hideFlags = HideFlags.DontSave;
                return clip;
            }

            static double Shape(Wave wave, double phase)
            {
                double s = Math.Sin(phase);
                return wave == Wave.Square ? Math.Sign(s) : 2.0 / Math.PI * Math.Asin(Math.Max(-1, Math.Min(1, s)));
            }

            static double Envelope(double t, double dur, double peak)
            {
                const double eps = 0.0001;
                const double attack = 0.01;
                if (t < attack) return eps * Math.Pow(peak / eps, t / attack);
                double u = Math.Min(1.0, (t - attack) / Math.Max(1e-6, dur - attack));
                return peak * Math.Pow(eps / peak, u);
            }
        }

        readonly AudioSource source;
        readonly AudioClip place;
        readonly AudioClip pick;
        readonly AudioClip start;
        readonly AudioClip perfect;
        readonly AudioClip gameOver;
        readonly AudioClip[] clear = new AudioClip[4];
        readonly Dictionary<int, AudioClip> combo = new Dictionary<int, AudioClip>();
        readonly List<AudioClip> owned = new List<AudioClip>();

        bool enabled;

        public GameAudio(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = Master;

            enabled = SaveStore.LoadSound();

            place = Keep(new ClipBuilder()
                .Tone(0, 0.1, 330, 170, Wave.Triangle, 0.2)
                .Click(0, 0.04, 0.06)
                .Build("place"));

            pick = Keep(new ClipBuilder()
                .Tone(0, 0.06, 520, 660, Wave.Triangle, 0.1)
                .Build("pick"));

            start = Keep(new ClipBuilder()
                .Tone(0, 0.1, 440, 0, Wave.Triangle, 0.15)
                .Tone(0.08, 0.16, 660, 0, Wave.Triangle, 0.15)
                .Build("start"));

            var perfectBuilder = new ClipBuilder();
            for (int i = 0; i < 4; i++)
            {
                perfectBuilder.Tone(0.1 + i * 0.09, 0.32, 523 * Math.Pow(1.26, i), 0, Wave.Triangle, 0.18);
            }
            perfect = Keep(perfectBuilder.Build("perfect"));

            var overBuilder = new ClipBuilder();
            for (int i = 0; i < 3; i++)
            {
                double f = 340 / Math.Pow(1.22, i);
                overBuilder.Tone(i * 0.15, 0.42, f, f * 0.92, Wave.Triangle, 0.18);
            }
            gameOver = Keep(overBuilder.Build("gameOver"));

            for (int lines = 1; lines <= clear.Length; lines++)
            {
                var builder = new ClipBuilder();
                int steps = Math.Min(lines, 4) + 1;
                for (int i = 0; i < steps; i++)
                {
                    builder.Tone(i * 0.055, 0.17, 420 * Math.Pow(1.26, i), 0, Wave.Triangle, 0.18);
                }
                clear[lines - 1] = Keep(builder.Build($"clear{lines}"));
            }
        }

        public bool Enabled
        {
            get => enabled;
            set
            {
                enabled = value;
                SaveStore.SaveSound(value);
            }
        }

        public void Place() => Play(place);

        public void Pick() => Play(pick);

        public void Start() => Play(start);

        public void Perfect() => Play(perfect);

        public void GameOver() => Play(gameOver);

        public void Clear(int lines) => Play(clear[Mathf.Clamp(lines, 1, clear.Length) - 1]);

        public void Combo(int level)
        {
            int key = Mathf.Clamp(level, 1, 8);
            if (!combo.TryGetValue(key, out var clip))
            {
                double baseFreq = 520 * Math.Pow(1.11, key);
                clip = Keep(new ClipBuilder()
                    .Tone(0.04, 0.2, baseFreq, baseFreq * 1.5, Wave.Square, 0.1)
                    .Build($"combo{key}"));
                combo[key] = clip;
            }
            Play(clip);
        }

        public void Dispose()
        {
            foreach (var clip in owned)
            {
                if (clip != null) UnityEngine.Object.Destroy(clip);
            }
            owned.Clear();
            combo.Clear();
        }

        void Play(AudioClip clip)
        {
            if (!enabled || clip == null || source == null) return;
            source.PlayOneShot(clip);
        }

        AudioClip Keep(AudioClip clip)
        {
            owned.Add(clip);
            return clip;
        }
    }
}
