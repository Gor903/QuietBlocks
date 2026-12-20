// Модуль Android есть не везде, например в образе CI для iOS
#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace QuietBlocks.EditorTools
{
    // Нативные библиотеки читаются прямо из пакета, а не распаковываются на диск при установке.
    // Player Setting для этого нет, Unity всегда пишет в launcher/build.gradle useLegacyPackaging true
    public class AndroidPackaging : IPostGenerateGradleAndroidProject
    {
        const string Legacy = "useLegacyPackaging true";
        const string Direct = "useLegacyPackaging false";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string gradle = LauncherGradle(path);
            if (gradle == null)
            {
                Debug.LogError($"Quiet Blocks: не найден launcher/build.gradle рядом с {path}, " +
                               "библиотеки останутся распаковываемыми");
                return;
            }

            string text = File.ReadAllText(gradle);
            if (text.Contains(Direct)) return;

            if (!text.Contains(Legacy))
            {
                Debug.LogError($"Quiet Blocks: в {gradle} нет строки \"{Legacy}\", Unity сменила разметку — " +
                               "проверьте extractNativeLibs в собранном артефакте");
                return;
            }

            File.WriteAllText(gradle, text.Replace(Legacy, Direct));
        }

        // Unity передаёт путь к модулю unityLibrary, launcher лежит с ним рядом
        static string LauncherGradle(string path)
        {
            string[] candidates =
            {
                Path.Combine(Path.GetDirectoryName(path) ?? "", "launcher", "build.gradle"),
                Path.Combine(path, "launcher", "build.gradle"),
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate)) return candidate;
            }

            return null;
        }
    }
}
#endif
