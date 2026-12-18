using System.Collections;
using QuietBlocks.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace QuietBlocks.Tests
{
    // Сцена строится кодом, поэтому проверяем, что она действительно строится
    public class SceneSmokeTests
    {
        GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator GameRootBuildsWholeScene()
        {
            root = new GameObject("QuietBlocks", typeof(GameRoot));
            yield return null;

            // Пошаговая игра не держит экран включённым: гаснет по системному таймауту
            Assert.AreEqual(SleepTimeout.SystemSetting, Screen.sleepTimeout, "экран не гаснет");

            var canvas = root.GetComponentInChildren<Canvas>();
            Assert.IsNotNull(canvas, "канвас не построен");
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);

            var frame = canvas.transform.Find("Frame") as RectTransform;
            Assert.IsNotNull(frame, "кадр не построен");
            Assert.AreEqual(720f, frame.sizeDelta.x, "ширина кадра зафиксирована");
            Assert.Greater(frame.sizeDelta.y, 0f, "высота кадра не посчитана");

            foreach (var layer in new[] { "Board", "Flash", "Particle", "Tray", "Return", "Hud", "Pop", "Drag", "Overlay" })
            {
                Assert.IsNotNull(frame.Find(layer), $"нет слоя {layer}");
            }

            // Поле это 64 клетки плюс панель, лоток, HUD и экраны
            Assert.Greater(root.GetComponentsInChildren<Image>(true).Length, 64);
            Assert.IsNotNull(root.GetComponent<AudioSource>(), "звук не подключён");
        }

        [UnityTest]
        public IEnumerator GameRootTicksWithoutErrors()
        {
            root = new GameObject("QuietBlocks", typeof(GameRoot));
            for (int i = 0; i < 30; i++) yield return null;

            var frame = root.GetComponentInChildren<Canvas>().transform.Find("Frame");
            Assert.IsTrue(frame.gameObject.activeInHierarchy);

            // Заставка показана, значит экран старта лежит поверх разложенной партии
            var start = frame.Find("Overlay/Start");
            Assert.IsNotNull(start);
            Assert.IsTrue(start.gameObject.activeSelf, "заставка не показана");
        }

        [UnityTest]
        public IEnumerator ProceduralSpritesAreGenerated()
        {
            root = new GameObject("QuietBlocks", typeof(GameRoot));
            yield return null;

            Assert.IsNotNull(Shapes.Rounded);
            Assert.IsNotNull(Shapes.RestartArrow);
            Assert.IsNotNull(Shapes.SpeakerBody);
            Assert.IsNotNull(Shapes.SpeakerWaves);
            Assert.IsNotNull(Shapes.SpeakerMute);

            var border = Shapes.Rounded.border;
            Assert.Greater(border.x, 0f, "у скруглённого спрайта нет рамки для 9-slice");
        }
    }
}
