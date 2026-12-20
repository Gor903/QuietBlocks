using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace QuietBlocks.EditorTools
{
    // Релизная сборка .aab из командной строки, пароли берутся только из окружения
    public static class BuildAndroid
    {
        // Сборки — артефакт, они лежат вне репозитория: game-artifacts/QuietBlocks/builds
        static string OutputDir => ArtifactPaths.Dir("builds");

        const string EnvKeystore = "QUIETBLOCKS_KEYSTORE";
        const string EnvKeystorePass = "QUIETBLOCKS_KEYSTORE_PASS";
        const string EnvAlias = "QUIETBLOCKS_KEY_ALIAS";
        const string EnvAliasPass = "QUIETBLOCKS_KEY_PASS";

        [MenuItem("Tools/Quiet Blocks/Собрать .aab", false, 40)]
        public static void Aab()
        {
            // Android-часть редакторских скриптов компилируется только под этой платформой
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Fail("сначала переключите платформу на Android");
                return;
            }

            ReleaseSetup.Apply();

            var problems = ReleaseSetup.Problems();
            if (problems.Count > 0)
            {
                foreach (var p in problems) Debug.LogError($"Quiet Blocks: {p}");
                Fail("проект не готов к релизной сборке");
                return;
            }

            bool signed = ApplySigning();

            string version = PlayerSettings.bundleVersion;
            int code = PlayerSettings.Android.bundleVersionCode;
            string suffix = signed ? "" : "-UNSIGNED";
            string path = Path.Combine(OutputDir, $"QuietBlocks-{version}-{code}{suffix}.aab");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/QuietBlocks.unity" },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                ClearSigning();
            }

            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Fail($"сборка завершилась со статусом {summary.result}, ошибок {summary.totalErrors}");
                return;
            }

            // summary.totalSize для бандла считает промежуточный Gradle-проект, а не сам .aab
            double megabytes = new FileInfo(path).Length / (1024.0 * 1024.0);
            Debug.Log($"Quiet Blocks: собран {path}, {megabytes:F1} МБ, " +
                      $"за {summary.totalTime.TotalMinutes:F1} мин");

            if (!signed)
            {
                Debug.LogWarning("Quiet Blocks: сборка подписана отладочным ключом и НЕ ГОДИТСЯ для Google Play. " +
                                 $"Задайте {EnvKeystore}, {EnvKeystorePass}, {EnvAlias}, {EnvAliasPass}");
            }

            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // Пароли живут в памяти процесса и стираются после сборки, в ProjectSettings они не попадают
        static bool ApplySigning()
        {
            string keystore = Environment.GetEnvironmentVariable(EnvKeystore);
            string keystorePass = Environment.GetEnvironmentVariable(EnvKeystorePass);
            string alias = Environment.GetEnvironmentVariable(EnvAlias);
            string aliasPass = Environment.GetEnvironmentVariable(EnvAliasPass);

            if (string.IsNullOrEmpty(keystore) || string.IsNullOrEmpty(keystorePass) ||
                string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(aliasPass))
            {
                ClearSigning();
                return false;
            }

            if (!File.Exists(keystore))
            {
                Fail($"хранилище ключей {keystore} не найдено");
                return false;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(keystore);
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = aliasPass;
            return true;
        }

        static void ClearSigning()
        {
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
        }

        static void Fail(string message)
        {
            Debug.LogError($"Quiet Blocks: {message}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
