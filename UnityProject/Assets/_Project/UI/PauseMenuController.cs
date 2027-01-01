using UnityEngine;
using UnityEngine.UI;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.UI
{
    public sealed class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private GameObject gameOverRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Text statusFeedbackText;

        private IGameStateService _gameState;
        private ISaveService _saveService;
        private ISceneLoader _sceneLoader;

        private void OnEnable()
        {
            EventBus.Global.Subscribe<GameStateChangedEvent>(HandleGameStateChanged);
            EventBus.Global.Subscribe<SaveCompletedEvent>(HandleSaveCompleted);
        }

        private void OnDisable()
        {
            EventBus.Global.Unsubscribe<GameStateChangedEvent>(HandleGameStateChanged);
            EventBus.Global.Unsubscribe<SaveCompletedEvent>(HandleSaveCompleted);
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _gameState);
            ServiceRegistry.Instance.TryResolve(out _saveService);
            ServiceRegistry.Instance.TryResolve(out _sceneLoader);

            resumeButton?.onClick.AddListener(() => _gameState?.ResumeGame());
            saveButton?.onClick.AddListener(() => _saveService?.SaveSlot(0));
            loadButton?.onClick.AddListener(() =>
            {
                if (_saveService != null && _saveService.LoadSlot(0))
                {
                    _gameState?.ResumeGame();
                }
            });
            settingsButton?.onClick.AddListener(() =>
            {
                if (settingsPanel != null) settingsPanel.SetActive(!settingsPanel.activeSelf);
            });
            mainMenuButton?.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                if (_gameState != null && _gameState.TryTransitionTo(GameState.MainMenu))
                {
                    _sceneLoader?.LoadRoute(SceneRoute.MainMenu);
                }
            });

            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (gameOverRoot != null) gameOverRoot.SetActive(false);
        }

        private void HandleGameStateChanged(GameStateChangedEvent evt)
        {
            if (pauseRoot != null)
            {
                pauseRoot.SetActive(evt.Current == GameState.Paused);
                if (evt.Current != GameState.Paused && settingsPanel != null)
                {
                    settingsPanel.SetActive(false);
                }
            }

            if (gameOverRoot != null)
            {
                gameOverRoot.SetActive(evt.Current == GameState.GameOver);
            }
        }

        private void HandleSaveCompleted(SaveCompletedEvent evt)
        {
            if (statusFeedbackText != null)
            {
                statusFeedbackText.text = evt.Message;
            }
        }
    }
}
