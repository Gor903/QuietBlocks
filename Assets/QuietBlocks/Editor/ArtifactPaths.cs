using System;
using System.IO;

namespace QuietBlocks.EditorTools
{
    // Куда пишутся сборки, скриншоты и прочие порождённые файлы: вне репозитория,
    // в ~/Desktop/games/game-artifacts/QuietBlocks, как у остальных игр (_shared/README.md).
    // QUIETBLOCKS_ARTIFACTS переопределяет корень, так CI складывает всё внутрь рабочей папки
    public static class ArtifactPaths
    {
        const string EnvRoot = "QUIETBLOCKS_ARTIFACTS";

        public static string Root
        {
            get
            {
                var overridden = Environment.GetEnvironmentVariable(EnvRoot);
                if (!string.IsNullOrEmpty(overridden)) return overridden;
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(home, "Desktop", "games", "game-artifacts", "QuietBlocks");
            }
        }

        // Root/<части...>, папка создаётся, если её нет
        public static string Dir(params string[] parts)
        {
            var all = new string[parts.Length + 1];
            all[0] = Root;
            Array.Copy(parts, 0, all, 1, parts.Length);
            var dir = Path.Combine(all);
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
}
