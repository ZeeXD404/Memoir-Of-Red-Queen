using System.IO;
using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;
using RedQueen.Systems.Save;

namespace RedQueen.Systems.GameManager
{
    public sealed class GameManager : MonoBehaviour, IGameStateService
    {
        [SerializeField] private SceneRoute initialRouteAfterBoot = SceneRoute.MainMenu;
        [SerializeField] private bool autoStartInLaboratoryInEditor;

        private GameStateMachine _stateMachine;
        private AtomicJsonSaveService _saveService;
        private IInputStateSource _input;
        private ISceneLoader _sceneLoader;

        public GameState CurrentState => _stateMachine.CurrentState;
        public string LastGameOverReason { get; private set; } = string.Empty;

        private void Awake()
        {
            if (ServiceRegistry.Instance.TryResolve<IGameStateService>(out _))
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            _stateMachine = new GameStateMachine();
            _stateMachine.OnStateChanged += HandleStateChanged;

            string saveDir = Path.Combine(Application.persistentDataPath, "Saves");
            _saveService = new AtomicJsonSaveService(saveDir);

            ServiceRegistry.Instance.Register<IGameStateService>(this);
            ServiceRegistry.Instance.Register<ISaveService>(_saveService);
            ServiceRegistry.Instance.Register<AtomicJsonSaveService>(_saveService);
        }

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _input);
            ServiceRegistry.Instance.TryResolve(out _sceneLoader);

            if (autoStartInLaboratoryInEditor && Application.isEditor)
            {
                TryTransitionTo(GameState.Playing);
            }
            else
            {
                TryTransitionTo(initialRouteAfterBoot == SceneRoute.Laboratory ? GameState.Playing : GameState.MainMenu);
            }
        }

        private void Update()
        {
            if (_input == null && !ServiceRegistry.Instance.TryResolve(out _input))
            {
                return;
            }

            if (_input.PausePressedThisFrame)
            {
                if (CurrentState == GameState.Playing)
                {
                    PauseGame();
                }
                else if (CurrentState == GameState.Paused)
                {
                    ResumeGame();
                }
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && Application.isMobilePlatform && CurrentState == GameState.Playing)
            {
                PauseGame();
            }
        }

        private void OnDestroy()
        {
            if (_stateMachine != null)
            {
                _stateMachine.OnStateChanged -= HandleStateChanged;
            }

            Time.timeScale = 1f;
            ServiceRegistry.Instance.Unregister<IGameStateService>();
        }

        public bool TryTransitionTo(GameState targetState)
        {
            return _stateMachine.TryTransitionTo(targetState);
        }

        public void PauseGame()
        {
            TryTransitionTo(GameState.Paused);
        }

        public void ResumeGame()
        {
            TryTransitionTo(GameState.Playing);
        }

        public void TriggerGameOver(string reason)
        {
            LastGameOverReason = reason ?? "Fatal incident.";
            TryTransitionTo(GameState.GameOver);
        }

        public void StartNewGame(SceneRoute targetRoute = SceneRoute.Prologue)
        {
            if (!TryTransitionTo(GameState.Loading))
            {
                return;
            }

            if (_sceneLoader != null)
            {
                _sceneLoader.LoadRoute(targetRoute, () => TryTransitionTo(GameState.Playing));
            }
            else
            {
                TryTransitionTo(GameState.Playing);
            }
        }

        public void ContinueFromSlot(int slotIndex)
        {
            if (!_saveService.HasSaveSlot(slotIndex))
            {
                return;
            }

            if (!TryTransitionTo(GameState.Loading))
            {
                return;
            }

            if (_saveService.TryLoadRawData(slotIndex, out GameSaveData data, out _))
            {
                if (_sceneLoader != null)
                {
                    _sceneLoader.LoadRoute(data.activeRoute, () =>
                    {
                        _saveService.LoadSlot(slotIndex);
                        TryTransitionTo(GameState.Playing);
                    });
                }
                else
                {
                    _saveService.LoadSlot(slotIndex);
                    TryTransitionTo(GameState.Playing);
                }
            }
            else
            {
                TryTransitionTo(GameState.MainMenu);
            }
        }

        private void HandleStateChanged(GameState prev, GameState next)
        {
            bool isPlaying = next == GameState.Playing;
            Time.timeScale = next == GameState.Paused ? 0f : 1f;

            if (_input == null)
            {
                ServiceRegistry.Instance.TryResolve(out _input);
            }

            _input?.SetGameplayInputEnabled(isPlaying);

            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = isPlaying ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !isPlaying;
            }

            EventBus.Global.Publish(new GameStateChangedEvent(prev, next));
        }
    }
}
