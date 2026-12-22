using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace QuietBlocks.EditorTools
{
    // Все настройки релизной сборки под Android живут здесь, а не в чужой памяти
    public static class ReleaseSetup
    {
        const string ScenePath = "Assets/Scenes/QuietBlocks.unity";
        const string IconDir = "Assets/QuietBlocks/Art/Icons";
        const string ApplicationId = "com.gorbeglaryan.quietblocks";

        // Ярлык под иконкой один на все языки, латиница читается в любой локали
        const string ProductName = "Quiet Blocks";
        const string MainManifest = "Assets/Plugins/Android/AndroidManifest.xml";

        // Google Play требует API 36 для новых приложений с 31 августа 2026
        const int TargetSdk = 36;
        const int MinSdk = 26;

        [MenuItem("Tools/Quiet Blocks/Применить настройки релиза", false, 30)]
        public static void Apply()
        {
            var android = NamedBuildTarget.Android;

            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            PlayerSettings.productName = ProductName;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetSdk;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinSdk;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);

            // Игра портретная и рисует себя внутри безопасной зоны
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // Unity 6 разрешает убрать заставку и на Personal, игра начинается с тишины
            PlayerSettings.SplashScreen.show = false;

            EditorUserBuildSettings.buildAppBundle = true;
            // Символы нужны, чтобы стеки падений в Play Console были читаемыми
#if UNITY_ANDROID
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
#endif
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;

            OnlyGameSceneInBuild();
            ApplyIcons(android);

            AssetDatabase.SaveAssets();
            // SaveAssets не пишет ProjectSettings.asset, из окна редактора нужен явный Save Project
            if (!Application.isBatchMode) EditorApplication.ExecuteMenuItem("File/Save Project");

            Debug.Log($"Quiet Blocks: релизные настройки применены, targetSdk={TargetSdk}, " +
                      $"версия {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode})");
        }

        // Настройки сборки под iOS. Команда Apple и подпись задаются в Xcode, здесь их нет
        public static void ApplyIos()
        {
            var ios = NamedBuildTarget.iOS;

            PlayerSettings.SetApplicationIdentifier(ios, ApplicationId);
            PlayerSettings.productName = ProductName;
            // iPad требует своих скриншотов и отдельной проверки, игра под него не рисовалась
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.SetManagedStrippingLevel(ios, ManagedStrippingLevel.Low);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;

            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;

            OnlyGameSceneInBuild();
            AssetDatabase.SaveAssets();
        }

        internal static List<string> ProblemsIos()
        {
            var problems = new List<string>();
            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);

            if (id != ApplicationId) problems.Add($"идентификатор приложения {id}");
            if (PlayerSettings.productName != ProductName)
            {
                problems.Add($"ярлык приложения {PlayerSettings.productName}, нужен {ProductName}");
            }
            if (PlayerSettings.iOS.targetDevice != iOSTargetDevice.iPhoneOnly)
            {
                problems.Add($"целевое устройство {PlayerSettings.iOS.targetDevice}, нужен только iPhone");
            }
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
            {
                problems.Add("ориентация не портретная");
            }
            if (EditorUserBuildSettings.development) problems.Add("включена отладочная сборка");
            CheckScenes(problems);

            return problems;
        }

        // Шаблонные сцены Unity не должны попасть в магазин вместе с игрой
        static void OnlyGameSceneInBuild()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // Минимальный API 26, поэтому хватает адаптивной иконки, остальные виды устарели
        static void ApplyIcons(NamedBuildTarget android)
        {
            var background = LoadIcon("icon_background");
            var foreground = LoadIcon("icon_foreground");
            if (background == null || foreground == null) return;

#if UNITY_ANDROID
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            var icons = PlayerSettings.GetPlatformIcons(android, kind);
            // Слои адаптивной иконки идут в порядке фон, передний план
            foreach (var icon in icons) icon.SetTextures(background, foreground);
            PlayerSettings.SetPlatformIcons(android, kind, icons);
#endif
        }

        static void CheckScenes(List<string> problems)
        {
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length != 1 || scenes[0].path != ScenePath || !scenes[0].enabled)
            {
                problems.Add("в списке сборки должна быть одна сцена " + ScenePath);
            }
        }

        static Texture2D LoadIcon(string name)
        {
            string path = $"{IconDir}/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"Quiet Blocks: иконка {path} не найдена");
                return null;
            }

            // Иконку читает сборщик, поэтому без сжатия и без mip-уровней
            if (importer.textureType != TextureImporterType.Default || importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Каждая загрузка в Play должна иметь номер больше предыдущего
        [MenuItem("Tools/Quiet Blocks/Поднять номер сборки", false, 31)]
        public static void BumpVersionCode()
        {
            PlayerSettings.Android.bundleVersionCode++;
            AssetDatabase.SaveAssets();
            Debug.Log($"Quiet Blocks: versionCode = {PlayerSettings.Android.bundleVersionCode}");
        }

        // Проверка перед загрузкой в Play Console, список проблем печатается в лог
        [MenuItem("Tools/Quiet Blocks/Проверить готовность к публикации", false, 32)]
        public static void Verify()
        {
            var problems = Problems();
            if (problems.Count == 0)
            {
                Debug.Log("Quiet Blocks: проверка пройдена, проект готов к релизной сборке");
                return;
            }

            foreach (var p in problems) Debug.LogError($"Quiet Blocks: {p}");
        }

        internal static List<string> Problems()
        {
            var problems = new List<string>();
            var android = NamedBuildTarget.Android;

            if ((int)PlayerSettings.Android.targetSdkVersion != TargetSdk)
            {
                problems.Add($"targetSdkVersion = {(int)PlayerSettings.Android.targetSdkVersion}, нужно {TargetSdk}");
            }

            if (PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP)
            {
                problems.Add("скриптовый бэкенд не IL2CPP");
            }

            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            {
                problems.Add("нет архитектуры ARM64, Google Play её требует");
            }

            if (PlayerSettings.GetApplicationIdentifier(android) != ApplicationId)
            {
                problems.Add($"идентификатор приложения {PlayerSettings.GetApplicationIdentifier(android)}");
            }

            if (PlayerSettings.productName != ProductName)
            {
                problems.Add($"ярлык приложения {PlayerSettings.productName}, нужен {ProductName}");
            }

            if (!EditorUserBuildSettings.buildAppBundle) problems.Add("сборка не в формате App Bundle");
            if (EditorUserBuildSettings.development) problems.Add("включена отладочная сборка");

            CheckScenes(problems);

#if UNITY_ANDROID
            var adaptive = PlayerSettings.GetPlatformIcons(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            if (adaptive.Length == 0 || adaptive[0].GetTextures()[0] == null)
            {
                problems.Add("не задана иконка приложения");
            }
#endif

            // Движок добавляет INTERNET сам, снимает его только свой манифест
            if (!System.IO.File.Exists(MainManifest))
            {
                problems.Add($"нет {MainManifest}, в сборку вернётся разрешение INTERNET");
            }

            return problems;
        }
    }
}
