using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace QuietBlocks.EditorTools
{
    // Экспорт проекта Xcode. Подпись и отправка в TestFlight делаются уже Xcode на macOS
    public static class BuildIOS
    {
        const string ScenePath = "Assets/Scenes/QuietBlocks.unity";
        const string IconPath = "Assets/QuietBlocks/Art/Icons/icon_ios.png";
        // Номер сборки для TestFlight должен расти, CI передаёт номер запуска
        const string EnvBuildNumber = "QUIETBLOCKS_IOS_BUILD";

        [MenuItem("Tools/Quiet Blocks/Собрать проект Xcode (iOS)", false, 41)]
        public static void Xcode()
        {
            string number = Environment.GetEnvironmentVariable(EnvBuildNumber);
            if (!string.IsNullOrEmpty(number)) PlayerSettings.iOS.buildNumber = number;

            ReleaseSetup.ApplyIos();

            var problems = ReleaseSetup.ProblemsIos();
            if (problems.Count > 0)
            {
                foreach (var p in problems) Debug.LogError($"Quiet Blocks: {p}");
                Fail("проект не готов к сборке под iOS");
                return;
            }

            if (!ApplyIcon())
            {
                Fail($"иконка {IconPath} не найдена");
                return;
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ArtifactPaths.Dir("builds", "ios"),
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            };

            var summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Fail($"сборка завершилась со статусом {summary.result}, ошибок {summary.totalErrors}");
                return;
            }

            Debug.Log($"Quiet Blocks: проект Xcode в {options.locationPathName}");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // Все размеры Unity получает из одной картинки 1024x1024 без прозрачности
        static bool ApplyIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) return false;

            var ios = NamedBuildTarget.iOS;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(ios))
            {
                var slots = PlayerSettings.GetPlatformIcons(ios, kind);
                foreach (var slot in slots) slot.SetTextures(icon);
                PlayerSettings.SetPlatformIcons(ios, kind, slots);
            }

            return true;
        }

        static void Fail(string message)
        {
            Debug.LogError($"Quiet Blocks: {message}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
