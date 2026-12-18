using System.Collections.Generic;
using System.IO;
using QuietBlocks.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuietBlocks.EditorTools
{
    // Сцена состоит из камеры и одного объекта, остальное строится кодом
    public static class QuietBlocksMenu
    {
        const string ScenePath = "Assets/Scenes/QuietBlocks.unity";

        [MenuItem("Tools/Quiet Blocks/Открыть сцену", false, 10)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath))
            {
                RebuildScene();
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        [MenuItem("Tools/Quiet Blocks/Пересобрать сцену", false, 11)]
        public static void RebuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Bg;

            new GameObject("QuietBlocks", typeof(GameRoot));

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"Quiet Blocks: сцена пересобрана в {ScenePath}");
        }

        [MenuItem("Tools/Quiet Blocks/Сделать стартовой сценой сборки", false, 12)]
        public static void SetAsStartupScene()
        {
            var guid = AssetDatabase.AssetPathToGUID(ScenePath);
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogError($"Quiet Blocks: сцена {ScenePath} не найдена");
                return;
            }

            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path != ScenePath) scenes.Add(s);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("Quiet Blocks: сцена стоит первой в списке сборки");
        }
    }
}
