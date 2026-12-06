using System.Collections;
using System.IO;
using NUnit.Framework;
using Prismbloom.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prismbloom.Tests
{
    /// <summary>
    /// Runs the real board view and app UI in EditMode: builds a level, rotates a mirror,
    /// solves it and shows every screen. Catches missing art, shader and layout errors
    /// that the pure logic tests cannot see.
    /// </summary>
    public class GameplaySmokeTests
    {
        [UnityTest]
        public IEnumerator BoardViewBuildsRotatesAndSolves()
        {
            var art = ArtLibrary.Load();
            var cameraGo = new GameObject("Test Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -10f);

            var levelJson = Resources.Load<TextAsset>("Levels/level_01");
            Assert.IsNotNull(levelJson, "level_01.json is missing from Resources");
            var level = LevelJson.Parse(levelJson.text, 1);

            var boardGo = new GameObject("Board");
            var board = boardGo.AddComponent<IsoBoardView>();
            var solved = false;
            board.Solved += () => solved = true;
            board.InputEnabled = false;
            board.Build(level, art, camera);
            yield return null;

            Assert.IsFalse(board.IsSolved);

            var mirror = level.Tiles[level.Tiles.Count - 1];
            foreach (var t in level.Tiles)
                if (t.Type == TileType.Mirror) mirror = t;

            level.RotateTile(mirror.Pos);
            board.Recompute();
            yield return null;

            Assert.IsTrue(board.IsSolved, "Level 1 should be solved after rotating its mirror");
            Assert.IsTrue(solved, "Solved event was not raised");

            board.Celebrate();
            yield return null;

            Object.DestroyImmediate(boardGo);
            Object.DestroyImmediate(cameraGo);
        }

        [UnityTest]
        public IEnumerator UiBuildsAndShowsEveryScreen()
        {
            var art = ArtLibrary.Load();
            var uiGo = new GameObject("Ui");
            var ui = uiGo.AddComponent<GameUi>();
            ui.Build(art);
            yield return null;

            ui.ShowMainMenu();
            yield return null;
            ui.ShowLevelSelect(id => id % 4, id => id <= 3);
            yield return null;
            ui.ShowHud("Test Level", 3, 2);
            yield return null;
            ui.ShowPause(true);
            yield return null;
            ui.ShowWin(3, 2, 2, true);
            yield return null;
            ui.SetSound(true);
            ui.SetSound(false);
            yield return null;

            Object.DestroyImmediate(uiGo);
        }

        [UnityTest]
        public IEnumerator PlayButtonOpensLevelSelectAndLevelsAreSelectable()
        {
            var art = ArtLibrary.Load();
            var uiGo = new GameObject("Ui");
            var ui = uiGo.AddComponent<GameUi>();
            ui.Build(art);
            yield return null;
            ui.ShowMainMenu();

            var buttons = uiGo.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            UnityEngine.UI.Button play = null;
            foreach (var b in buttons)
            {
                var label = b.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (label != null && label.text == "PLAY") play = b;
            }
            Assert.IsNotNull(play, "PLAY button not found in the main menu");

            // Wire the handlers the same way GameApp does, then click through.
            var playPressed = false;
            ui.PlayPressed += () =>
            {
                playPressed = true;
                ui.ShowLevelSelect(id => 0, id => id <= 3);
            };
            play.onClick.Invoke();
            yield return null;

            Assert.IsTrue(playPressed, "PLAY button did not raise PlayPressed");
            var levelSelect = FindInactiveChild(uiGo.transform, "Level Select");
            Assert.IsNotNull(levelSelect, "Level Select screen not found");
            Assert.IsTrue(levelSelect.gameObject.activeSelf, "PLAY did not open the Level Select screen");

            var selected = 0;
            ui.LevelSelected += id => selected = id;
            var levelOne = FindInactiveChild(uiGo.transform, "Level 1");
            Assert.IsNotNull(levelOne, "Level 1 card not found");
            var levelButton = levelOne.GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(levelButton);
            levelButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(1, selected, "Tapping level 1 did not raise LevelSelected(1)");

            Object.DestroyImmediate(uiGo);
        }

        [Test]
        public void ProjectUsesTheNewInputSystem()
        {
            var assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            Assert.IsNotEmpty(assets, "ProjectSettings.asset not found");
            var so = new UnityEditor.SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            Assert.IsNotNull(prop, "activeInputHandler not found in ProjectSettings");
            // 0 = old Input Manager, 1 = new Input System, 2 = both.
            Assert.AreNotEqual(0, prop.intValue,
                "Active Input Handling is 'Input Manager (Old)': the Input System UI module and touch input receive nothing.");
        }

        private static Transform FindInactiveChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        [UnityTest]
        public IEnumerator EveryLevelRenders()
        {
            var art = ArtLibrary.Load();
            var cameraGo = new GameObject("Test Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -10f);

            var dir = FindLevelsDirectory();
            var files = Directory.GetFiles(dir, "level_*.json");
            Assert.AreEqual(10, files.Length);

            foreach (var file in files)
            {
                var level = LevelJson.Parse(File.ReadAllText(file));
                var boardGo = new GameObject("Board " + level.Name);
                var board = boardGo.AddComponent<IsoBoardView>();
                board.InputEnabled = false;
                board.Build(level, art, camera);
                yield return null;
                Object.DestroyImmediate(boardGo);
            }

            Object.DestroyImmediate(cameraGo);
        }

        private static string FindLevelsDirectory()
        {
            var dir = Directory.GetCurrentDirectory();
            while (!string.IsNullOrEmpty(dir))
            {
                var candidate = Path.Combine(dir, "Assets", "Resources", "Levels");
                if (Directory.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            Assert.Fail("Could not locate Assets/Resources/Levels");
            return null;
        }
    }
}
