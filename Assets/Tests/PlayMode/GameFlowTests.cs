using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Prismbloom.Tests
{
    /// <summary>
    /// Runs the real game in play mode: loads Main, presses PLAY, opens level 1 and
    /// checks the HUD and board appear. Any error logged by the game fails these tests.
    /// </summary>
    public class GameFlowTests
    {
        [UnityTest]
        public IEnumerator PlayButtonOpensLevelSelectAndStartsLevelOne()
        {
            yield return LoadGame();

            var play = FindButton("PLAY");
            Assert.IsNotNull(play, "PLAY button not found");
            play.onClick.Invoke();
            yield return null;

            var levelSelect = Find("Level Select");
            Assert.IsNotNull(levelSelect, "Level Select screen not found");
            Assert.IsTrue(levelSelect.gameObject.activeSelf, "PLAY did not open the Level Select screen");

            var card = Find("Level 1");
            Assert.IsNotNull(card, "Level 1 card not found");
            var cardButton = card.GetComponent<Button>();
            Assert.IsNotNull(cardButton, "Level 1 card has no Button");
            Assert.IsTrue(cardButton.interactable, "Level 1 should always be unlocked");
            cardButton.onClick.Invoke();
            yield return null;
            yield return null;

            var hud = Find("HUD");
            Assert.IsNotNull(hud, "HUD not found");
            Assert.IsTrue(hud.gameObject.activeSelf, "Selecting level 1 did not open the HUD");

            var board = Object.FindFirstObjectByType<BoardView3D>();
            Assert.IsNotNull(board, "Board was not created for level 1");
            Assert.IsFalse(board.IsSolved, "Level 1 should not start solved");
        }

        [UnityTest]
        public IEnumerator PointerClickOnPlayOpensLevelSelect()
        {
            yield return LoadGame();

            var play = FindButton("PLAY");
            Assert.IsNotNull(play, "PLAY button not found");

            // The PLAY button must be the topmost clickable element at its own position...
            var rect = (RectTransform)play.transform;
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, rect.position);
            var data = new PointerEventData(EventSystem.current) { position = screenPoint };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.Greater(hits.Count, 0, "Nothing is clickable at the PLAY button position");
            Assert.AreEqual(play.gameObject, hits[0].gameObject,
                "PLAY is not the topmost element at its position, got " + hits[0].gameObject.name);

            // ...and a pointer click delivered there must open the level select.
            ExecuteEvents.Execute(play.gameObject, data, ExecuteEvents.pointerClickHandler);
            yield return null;

            var levelSelect = Find("Level Select");
            Assert.IsNotNull(levelSelect, "Level Select screen not found");
            Assert.IsTrue(levelSelect.gameObject.activeSelf, "Pointer click on PLAY did not open the Level Select screen");
        }

        [UnityTest]
        public IEnumerator BootstrapCreatesGameWhenNoGameAppExists()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            foreach (var app in Object.FindObjectsByType<GameApp>(FindObjectsSortMode.None))
                Object.Destroy(app.gameObject);
            yield return null;

            var empty = SceneManager.CreateScene("EmptyTestScene");
            SceneManager.SetActiveScene(empty);
            yield return null;
            Assert.IsEmpty(Object.FindObjectsByType<GameApp>(FindObjectsSortMode.None));

            // The startup hook calls exactly this when Play begins in a scene without the game.
            Bootstrap.EnsureGame();
            yield return null;

            Assert.IsNotEmpty(Object.FindObjectsByType<GameApp>(FindObjectsSortMode.None),
                "Bootstrap.EnsureGame did not create a GameApp");
            Bootstrap.EnsureGame();
            Assert.AreEqual(1, Object.FindObjectsByType<GameApp>(FindObjectsSortMode.None).Length,
                "EnsureGame should be idempotent");
        }

        private static IEnumerator LoadGame()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<GameApp>(), "GameApp was not created");
        }

        private static Button FindButton(string label)
        {
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var text = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (text != null && text.text == label) return b;
            }
            return null;
        }

        private static Transform Find(string name)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == name) return t;
            return null;
        }
    }
}
