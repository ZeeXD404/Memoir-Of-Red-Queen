using UnityEngine;
using UnityEngine.UI;
using RedQueen.Systems.Core;
using RedQueen.Systems.GameManager;

namespace RedQueen.UI
{
    public sealed class MainMenuPresenter : MonoBehaviour
    {
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Text subtitleStatusText;

        private ISaveService _saveService;
        private GameManager _gameManager;

        private void Start()
        {
            ServiceRegistry.Instance.TryResolve(out _saveService);
            _gameManager = FindFirstObjectByType<GameManager>();

            bool hasSave = _saveService != null && _saveService.HasSaveSlot(0);
            if (continueButton != null)
            {
                continueButton.interactable = hasSave;
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            newGameButton?.onClick.AddListener(OnNewGameClicked);
            settingsButton?.onClick.AddListener(OnSettingsClicked);
            quitButton?.onClick.AddListener(OnQuitClicked);

            if (quitButton != null && Application.isMobilePlatform)
            {
                quitButton.gameObject.SetActive(false);
            }

            if (subtitleStatusText != null)
            {
                subtitleStatusText.text = hasSave ? "Save Slot 0 Detected" : "New Research Session";
            }
        }

        private void OnNewGameClicked()
        {
            _gameManager?.StartNewGame(SceneRoute.Laboratory);
        }

        private void OnContinueClicked()
        {
            _gameManager?.ContinueFromSlot(0);
        }

        private void OnSettingsClicked()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(!settingsPanel.activeSelf);
            }
        }

        private void OnQuitClicked()
        {
            Application.Quit();
        }
    }
}
