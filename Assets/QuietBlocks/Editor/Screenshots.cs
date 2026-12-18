using System.Collections.Generic;
using System.IO;
using QuietBlocks.Core;
using QuietBlocks.Game;
using UnityEditor;
using UnityEngine;

namespace QuietBlocks.EditorTools
{
    // Кадры для витрины Play: позиция выставляется кодом, доигрывать руками не нужно
    public static class Screenshots
    {
        // Снимки витрины — артефакт, они живут вне репозитория, в game-artifacts
        static string OutDir => ArtifactPaths.Dir("screenshots");
        const string PrefRunning = "QuietBlocks.Shots.Running";
        const string PrefBest = "QuietBlocks.Shots.BestBackup";
        const string PrefGame = "QuietBlocks.Shots.GameBackup";

        const int Width = 1080;
        const int Height = 1920;

        // Кадры на раскладку сцены, затем на дозапись файла с диска
        const int Settle = 10;
        const int Flush = 5;

        // Рекорд держится выше любого счёта на кадрах, иначе HUD подтянет его к счёту
        const int ShownBest = 6480;

        // Поле читается сверху вниз: точка это пусто, цифра это индекс цвета из PieceColor
        sealed class Shot
        {
            public string Name;
            public ScreenId Screen;
            public int Score;
            public int Combo;
            public string[] Board;
            public string[] Tray;
        }

        static readonly Shot[] Plan =
        {
            new Shot
            {
                Name = "1-start",
                Screen = ScreenId.Start,
                Score = 0,
                // Заставка полупрозрачная, поэтому под ней чистое поле, как в начале партии
                Board = new[]
                {
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                },
                Tray = new[] { "sq2", "h3", "tee-up" },
            },
            new Shot
            {
                Name = "2-play",
                Screen = ScreenId.Play,
                Score = 1480,
                Board = new[]
                {
                    "........",
                    "........",
                    "..22....",
                    "..22.1..",
                    ".44..1..",
                    ".4...1..",
                    "33366.7.",
                    "333.6677",
                },
                Tray = new[] { "ell-0", "v4", "corner-tr" },
            },
            new Shot
            {
                Name = "3-almost",
                Screen = ScreenId.Play,
                Score = 2630,
                Combo = 2,
                Board = new[]
                {
                    "........",
                    "........",
                    "........",
                    "....11..",
                    "..5.11..",
                    "..55.2..",
                    "7.55.22.",
                    "7733344.",
                },
                Tray = new[] { "single", "rect32", "s-h" },
            },
            new Shot
            {
                Name = "4-combo",
                Screen = ScreenId.Play,
                Score = 5120,
                Combo = 4,
                Board = new[]
                {
                    "..1..2..",
                    "..1..2..",
                    "..1.....",
                    "4411.33.",
                    "44.1.33.",
                    ".5566677",
                    ".55.6.77",
                    "00.6677.",
                },
                Tray = new[] { "v2", "sq3", "z-v" },
            },
            new Shot
            {
                Name = "5-over",
                Screen = ScreenId.Over,
                Score = 3870,
                Board = new[]
                {
                    "1.22.334",
                    "1.22.334",
                    "11..5544",
                    "66.7.55.",
                    "66.7..00",
                    ".7733.00",
                    "4.7733.1",
                    "44..22.1",
                },
                Tray = new[] { "sq3", "h5", "ell-2" },
            },
        };

        // Каждый кадр снимается в обеих локалях: язык берётся из Strings
        sealed class Job
        {
            public Shot Shot;
            public bool Ru;
        }

        static readonly List<Job> Jobs = BuildJobs();

        static List<Job> BuildJobs()
        {
            var jobs = new List<Job>(Plan.Length * 2);
            foreach (bool ru in new[] { true, false })
            {
                foreach (var shot in Plan) jobs.Add(new Job { Shot = shot, Ru = ru });
            }
            return jobs;
        }

        static int index;
        static int frame;
        static bool? currentRu;
        static readonly List<string> written = new List<string>();

        static string DirFor(bool ru) => Path.Combine(OutDir, ru ? "ru" : "en");

        [MenuItem("Tools/Quiet Blocks/Снять скриншоты для витрины", false, 50)]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Quiet Blocks: выйдите из Play Mode перед съёмкой");
                return;
            }

            Directory.CreateDirectory(DirFor(true));
            Directory.CreateDirectory(DirFor(false));

            // Рекорд игрока свой, на время съёмки подменяется и возвращается в конце
            EditorPrefs.SetString(PrefBest, PlayerPrefs.GetString(SaveStore.KeyBest, "0"));
            PlayerPrefs.SetString(SaveStore.KeyBest, ShownBest.ToString());
            // Сохранённая партия сменила бы «Играть» на «Продолжить» на заставке
            EditorPrefs.SetString(PrefGame, PlayerPrefs.GetString(SaveStore.KeyGame, ""));
            PlayerPrefs.SetString(SaveStore.KeyGame, "");
            PlayerPrefs.Save();

            EditorPrefs.SetBool(PrefRunning, true);
            Begin();
            EditorApplication.EnterPlaymode();
        }

        // Домен при входе в Play Mode может не перезагружаться, поэтому подписка идёт сразу
        static void Begin()
        {
            index = 0;
            frame = 0;
            currentRu = null;
            written.Clear();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        // Если домен всё же перезагрузили, подписка восстанавливается здесь
        [InitializeOnLoadMethod]
        static void Hook()
        {
            if (!EditorPrefs.GetBool(PrefRunning, false)) return;

            // Перекомпиляция вне Play Mode значит, что прошлый прогон оборвался
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorPrefs.SetBool(PrefRunning, false);
                RestoreBest();
                return;
            }

            Begin();
        }

        static void RestoreBest()
        {
            PlayerPrefs.SetString(SaveStore.KeyBest, EditorPrefs.GetString(PrefBest, "0"));
            PlayerPrefs.SetString(SaveStore.KeyGame, EditorPrefs.GetString(PrefGame, ""));
            PlayerPrefs.Save();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;

            if (index >= Jobs.Count)
            {
                Finish();
                return;
            }

            var job = Jobs[index];

            // Заголовки и кнопки берут язык в конструкторе, поэтому сцена пересобирается
            if (currentRu != job.Ru)
            {
                Recreate(job.Ru);
                currentRu = job.Ru;
                frame = 0;
                return;
            }

            var root = Object.FindAnyObjectByType<GameRoot>();
            if (root == null) return;

            frame++;

            if (frame == 1)
            {
                Apply(root, job.Shot);
                return;
            }

            if (frame == Settle)
            {
                Capture(job);
                return;
            }

            if (frame < Settle + Flush) return;

            index++;
            frame = 0;
        }

        static void Recreate(bool ru)
        {
            var old = Object.FindAnyObjectByType<GameRoot>();
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Strings.TestRussian = ru;
            new GameObject("QuietBlocks", typeof(GameRoot));
        }

        static void Apply(GameRoot root, Shot shot)
        {
            root.TestState = new GameState
            {
                Board = ParseBoard(shot.Board),
                Tray = ParseTray(shot.Tray),
                Score = shot.Score,
                Combo = shot.Combo,
                Over = shot.Screen == ScreenId.Over,
            };
            root.TestScreen = shot.Screen;
        }

        static int[] ParseBoard(string[] rows)
        {
            var board = BoardOps.CreateBoard();
            for (int y = 0; y < BoardOps.Size; y++)
            {
                string row = rows[y];
                for (int x = 0; x < BoardOps.Size; x++)
                {
                    char c = row[x];
                    if (c != '.') board[y * BoardOps.Size + x] = c - '0';
                }
            }
            return board;
        }

        static Piece[] ParseTray(string[] ids)
        {
            var tray = new Piece[BoardOps.Slots];
            for (int i = 0; i < tray.Length && i < ids.Length; i++)
            {
                tray[i] = string.IsNullOrEmpty(ids[i]) ? null : PieceSet.ById(ids[i]);
            }
            return tray;
        }

        static void Capture(Job job)
        {
            if (Screen.width != Width || Screen.height != Height)
            {
                Debug.LogWarning($"Quiet Blocks: Game view {Screen.width}x{Screen.height}, " +
                                 $"для витрины нужен {Width}x{Height} — задайте Fixed Resolution");
            }

            string path = Path.Combine(DirFor(job.Ru), job.Shot.Name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            written.Add(path);
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            EditorPrefs.SetBool(PrefRunning, false);

            // Иначе выход из Play Mode сохранит последний кадр поверх восстановленной партии игрока
            var root = Object.FindAnyObjectByType<GameRoot>();
            if (root != null) Object.DestroyImmediate(root.gameObject);

            RestoreBest();
            Strings.TestRussian = Application.systemLanguage == SystemLanguage.Russian;
            currentRu = null;

            EditorApplication.ExitPlaymode();
            Debug.Log($"Quiet Blocks: снято {written.Count} кадров в {OutDir}");
            foreach (var p in written) Debug.Log($"Quiet Blocks: {p}");
        }
    }
}
