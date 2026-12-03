using System.Runtime.InteropServices;
using DG.Tweening;
using GameDateTime;
using Inventory;
using SceneTransition;
using TMPro;
using UnityEngine;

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

        private void Awake()
        {
            Instance = this;
        }

        public void Init()
        {
            AnimationUI.Init();
            PartsUI.Init();
        }

        public void SetPlayAnimationName(string name)
        {
            AnimationUI.textAnimationName.text = name;
        }

        public void OpenNameUI()
        {
            CharacterSkinController.Instance.SaveActivePartsIndexes();
            NameUI.SetActive(true);
        }

        public void SavePlayerName()
        {
            PlayerPrefs.SetString("PlayerName", playerName.text);
            PlayerPrefs.Save();
        }

        public void ResultPlayer(){
            SavePlayerName();
            NameUI.SetActive(false);
            resultPlayerName.text = playerName.text;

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