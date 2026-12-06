using System.Collections;
using NUnit.Framework;
using ProjectX.Core;
using ProjectX.Daiva;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectX.Tests
{
    /// <summary>
    /// Boots the real game and walks every act for a few seconds. Any exception or error log fails the test,
    /// so this catches broken scene wiring before a WebGL build does.
    /// </summary>
    public sealed class SmokeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            PlayerPrefs.DeleteKey(SaveSystem.Key);
            // Services live across scenes, so only the first test boots. Later tests go back to the title.
            if (Services.TryGet<GameManager>(out var running)) running.ReturnToTitle();
            else yield return SceneManager.LoadSceneAsync("Boot");
            yield return WaitFor(() => Services.TryGet<GameManager>(out var game) && game.Mode == GameMode.Title, 20f,
                "title screen");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            PlayerPrefs.DeleteKey(SaveSystem.Key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryAct_LoadsAndRuns()
        {
            var game = Services.Get<GameManager>();
            game.NewGame();
            foreach (string scene in game.Config.startChapter.scenes)
            {
                if (SceneManager.GetActiveScene().name != scene) game.GoToScene(scene);
                yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && game.InRun && game.Player != null,
                    30f, scene);
                Assert.IsNotNull(game.Player.Health, scene);
                for (int i = 0; i < 180; i++) yield return null;
                Assert.IsFalse(game.Player.Health.IsDead, $"The hero died while idle in {scene}.");
            }
        }

        [UnityTest]
        public IEnumerator EveryFateEvent_RunsInsideTheFormation()
        {
            var game = Services.Get<GameManager>();
            game.NewGame();
            game.GoToScene("Act3_Vyuha");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Act3_Vyuha" && game.InRun && game.Player != null,
                30f, "Act3_Vyuha");
            var daiva = Services.Get<DaivaDirector>();
            foreach (var evt in game.Chapter.daivaPool)
            {
                daiva.Trigger(evt);
                for (int i = 0; i < 30; i++) yield return null;
            }
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float timeout, string what)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > timeout) Assert.Fail($"Timed out waiting for {what}.");
                yield return null;
            }
        }
    }
}
