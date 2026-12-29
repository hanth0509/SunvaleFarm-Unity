using System.Runtime.InteropServices;
using DG.Tweening;
using GameDateTime;
using Inventory;
using SceneTransition;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Layer_lab._3D_Casual_Character
{
    public class UIControl : MonoBehaviour
    {
        public static UIControl Instance { get; private set; }
        
        [field: SerializeField] public PartsUI PartsUI { get; set; }
        [field: SerializeField] public AnimationUI AnimationUI { get; set; }
        [field: SerializeField] public GameObject NameUI { get; set; }
        [SerializeField] private TextMeshProUGUI playerName;
        [SerializeField] private TextMeshProUGUI resultPlayerName;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text playLabel;
        [SerializeField] private Button randomButton;
        [SerializeField] private TMP_Text randomLabel;
        [SerializeField] private AudioListener sceneAudioListener;

        private void Awake()
        {
            Instance = this;
            var transition = SceneTransitionManager.Instance;
            if (transition == null || !transition.IsEditingOutfit)
                SetSceneAudio(true);
        }

        public void SetSceneAudio(bool enabled)
        {
            if (sceneAudioListener != null)
                sceneAudioListener.enabled = enabled;
        }

        public void Init()
        {
            AnimationUI.Init();
            PartsUI.Init();

            var transition = SceneTransitionManager.Instance;
            if (transition == null || !transition.IsEditingOutfit)
                return;

            playLabel.text = "Equip";
            randomLabel.text = "Cancel";
            for (int i = 0; i < randomButton.onClick.GetPersistentEventCount(); i++)
                randomButton.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
            randomButton.onClick.AddListener(() => transition.FinishOutfitEdit(null));
        }

        public void SetPlayAnimationName(string name)
        {
            AnimationUI.textAnimationName.text = name;
        }

        public void OpenNameUI()
        {
            var transition = SceneTransitionManager.Instance;
            if (transition != null && transition.IsEditingOutfit)
            {
                transition.FinishOutfitEdit(CharacterSkinController.Instance.GetOutfitParts());
                return;
            }

            CharacterSkinController.Instance.SaveActivePartsIndexes();
            NameUI.SetActive(true);
        }

        public void ResultPlayer()
        {
            if (!NameUI.activeInHierarchy)
                return;

            var nameInput = playerName.GetComponentInParent<TMP_InputField>();
            string farmerName = nameInput.text.Trim();
            if (string.IsNullOrWhiteSpace(farmerName))
            {
                nameInput.text = string.Empty;
                if (nameInput.placeholder is TMP_Text hint)
                    hint.text = "Please enter your name";
                nameInput.ActivateInputField();
                return;
            }

            PlayerPrefs.SetString("PlayerName", farmerName);
            PlayerPrefs.Save();
            resultPlayerName.text = farmerName;
            NameUI.SetActive(false);
            resultPanel.SetActive(true);

            DOVirtual.DelayedCall(2f, () => StartNewGame());
        }

        public void StartNewGame()
        {
            if (GameTimeManager.Instance != null)
            {
                GameTimeManager.Instance.Reset();
            }
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.Reset();
                // InventoryUIManager.Instance.UpdateInventoryUI();
            }

            if (GameMenu.Instance != null)
            {
                GameMenu.Instance.EnableShortcuts();
            }
            GameStateManager.Instance.RecordTime();

            if (GameManager.Instance.Player != null)
            {
                GameManager.Instance.Player.PlayerStatus.Reset();
            }

            SceneTransitionManager.Instance.SwitchScene(SceneLocation.Home);
        }
    }
}