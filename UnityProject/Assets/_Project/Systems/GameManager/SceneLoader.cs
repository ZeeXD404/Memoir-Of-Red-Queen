using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using RedQueen.Systems.Core;

namespace RedQueen.Systems.GameManager
{
    public sealed class SceneLoader : MonoBehaviour, ISceneLoader
    {
        public SceneRoute ActiveRoute { get; private set; } = SceneRoute.Boot;
        private bool _isLoading;

        private void Awake()
        {
            ServiceRegistry.Instance.Register<ISceneLoader>(this);
        }

        private void OnDestroy()
        {
            ServiceRegistry.Instance.Unregister<ISceneLoader>();
        }

        public void LoadRoute(SceneRoute route, Action onComplete = null)
        {
            if (_isLoading)
            {
                return;
            }

            StartCoroutine(LoadSceneAsyncRoutine(route, onComplete));
        }

        private IEnumerator LoadSceneAsyncRoutine(SceneRoute route, Action onComplete)
        {
            _isLoading = true;
            string sceneName = route.ToString();

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                _isLoading = false;
                yield break;
            }

            while (!op.isDone)
            {
                yield return null;
            }

            ActiveRoute = route;
            _isLoading = false;
            onComplete?.Invoke();
        }
    }
}
