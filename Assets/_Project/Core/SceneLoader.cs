using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectX.Core
{
    /// <summary>Screen that covers scene changes. Implemented by the UI root.</summary>
    public interface ILoadingView
    {
        IEnumerator Cover(float seconds);
        IEnumerator Reveal(float seconds);
        void SetProgress(float progress01);
    }

    /// <summary>
    /// Loads scenes behind a fade. Scenes are loaded by name from the build list. To stream later acts,
    /// swap the body of <see cref="LoadRoutine"/> for an Addressables scene load. Callers do not change.
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        public bool IsLoading { get; private set; }
        public string CurrentScene => SceneManager.GetActiveScene().name;

        public event Action<string> SceneLoaded;

        string pending;

        public void Load(string sceneName)
        {
            // A request made during a load is not dropped: the latest one runs when the current load ends.
            if (IsLoading)
            {
                pending = sceneName;
                return;
            }
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            IsLoading = true;
            Services.TryGet<ILoadingView>(out var view);
            var game = Services.Get<GameManager>();
            game.SetMode(GameMode.Loading);
            if (view != null) yield return view.Cover(0.35f);

            var operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
            {
                Debug.LogError($"Scene '{sceneName}' is not in the build list.");
                IsLoading = false;
                if (view != null) yield return view.Reveal(0.2f);
                yield break;
            }
            while (!operation.isDone)
            {
                view?.SetProgress(operation.progress);
                yield return null;
            }
            view?.SetProgress(1f);

            // One frame for the new scene's directors to spawn the player and place the camera.
            yield return null;
            IsLoading = false;
            SceneLoaded?.Invoke(sceneName);
            if (pending != null)
            {
                string next = pending;
                pending = null;
                StartCoroutine(LoadRoutine(next));
                yield break;
            }
            if (view != null) yield return view.Reveal(0.45f);
        }
    }
}
