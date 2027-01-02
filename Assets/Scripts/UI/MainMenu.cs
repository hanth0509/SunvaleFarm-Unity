using SceneTransition;
using UnityEngine;
using DG.Tweening;
using System.Collections;
using UI;
using GameDateTime;
using Farming;
using Inventory;
using Inventory.UI;
using UI.GameSave;
using GameSave;
using UI.UIScreen;

public class MainMenu : MonoBehaviour
{
    [Header("Container")]
    [SerializeField] private CanvasGroup mainMenuContainer;
    [SerializeField] private CanvasGroup settingContainer;
    [SerializeField] private GameObject continueButton;
    [SerializeField] private UITextPulse newGamePulse;
    [SerializeField] private GameObject newGameConfirmation;

    [Header("Reset Target")]
    [SerializeField] private GameButton settingBackButton;

    [Header("Tween")]
    [SerializeField] private float tweenDuration = 0.15f;

    private void Awake()
    {
        StartCoroutine(Initialize());
    }

    private IEnumerator Initialize()
    {
        yield return new WaitForEndOfFrame();
        settingContainer.gameObject.SetActive(false);
        SetSaveButtons(GameSaveManager.Instance.SaveExist("SaveGame"));
        newGameConfirmation.SetActive(false);
    }

    private void SetSaveButtons(bool hasSave)
    {
        continueButton.SetActive(hasSave);
        newGamePulse.enabled = !hasSave;
    }

    public void SelectNewGame()
    {
        if (!GameSaveManager.Instance.SaveExist("SaveGame"))
        {
            StartNewGame();
            return;
        }

        newGameConfirmation.SetActive(true);
    }

    public void CloseNewGameConfirmation()
    {
        newGameConfirmation.SetActive(false);
    }

    public void ConfirmNewGame()
    {
        if (!newGameConfirmation.activeInHierarchy)
            return;

        try
        {
            GameSaveManager.Instance.ResetMainSave();
        }
        catch (System.IO.IOException exception)
        {
            Debug.LogException(exception);
            return;
        }
        catch (System.UnauthorizedAccessException exception)
        {
            Debug.LogException(exception);
            return;
        }

        FarmLandSaveManager.Reset();
        InventoryManager.Instance.Reset();
        GameTimeManager.Instance.Reset();
        GameTimeManager.Instance.PauseTime(false);
        GameStateManager.Instance.HasTempSceneData = false;
        CurrencyManager.Instance?.ResetBalance();
        QuestManager.ResetForNewGame();
        SetSaveButtons(false);
        CloseNewGameConfirmation();
        GameSaveManager.Instance.BeginHomeStarterTutorial();
        SceneTransitionManager.Instance.SwitchScene(SceneLocation.Skin);
    }

    public void StartNewGame()
    {
        if (!GameSaveManager.Instance.SaveExist("SaveGame"))
        {
            CurrencyManager.Instance?.ResetBalance();
            QuestManager.ResetForNewGame();
            GameSaveManager.Instance.BeginHomeStarterTutorial();
            SceneTransitionManager.Instance.SwitchScene(SceneLocation.Skin);
        }
        else
        {
            if (GameMenu.Instance != null)
            {
                GameMenu.Instance.EnableShortcuts();
            }

            GameMenu.Instance?.ToggleGameMenu(false);
            FadeScreenManager.Instance.Loading(true);
            GameManager.Instance?.Player?.Disable();
            
            // Load Game Save Data
            GameSaveData saveData = GameSaveManager.Instance.Load("SaveGame");

            // Load data
            // Load into inventory manager
            ItemSlot[] itemSlots = GameSaveManager.SerializeArray(saveData.items);
            ItemSlot holdingItemSlot = GameSaveManager.SerializeData(saveData.holdingSlot);


            InventoryManager.Instance.Load(itemSlots, holdingItemSlot);
            GameSaveManager.Instance.RestoreHomeStarterTools(saveData, itemSlots, holdingItemSlot);

            // Load farm
            if (saveData.farmSaveDatas != null)
                FarmLandSaveManager.Load(GameSaveManager.SerializeArray(saveData.farmSaveDatas));

            // Load Game Time
            GameTimeManager.Instance.Load(saveData.gameTime);
            GameUIManager.Instance?.ClockUpdate(saveData.gameTime);
            GameStateManager.Instance.LoadRecordTime(saveData.playtime);

            // Load player status
            // GameManager.Instance.Player.PlayerStatus.Load(saveData.playerStatus);

            SceneTransitionManager.Instance.SetSceneLocation(SceneLocation.MainMenu);
            GameSaveManager.Instance.ResumeWelcomePending = true;
            SceneTransitionManager.Instance.SwitchScene(SceneLocation.Home); // Always back to home after load a save
        }

    }

    public void OpenSetting()
    {
        settingContainer.gameObject.SetActive(true);
        settingContainer.alpha = 0f;
        settingContainer.DOFade(1f, tweenDuration).SetLink(settingContainer.gameObject);

        mainMenuContainer.alpha = 1f;
        mainMenuContainer.DOFade(0f, tweenDuration).SetLink(mainMenuContainer.gameObject).OnComplete(() =>
        {
            mainMenuContainer.gameObject.SetActive(false);
        });
    }

    public void CloseSetting()
    {
        settingContainer.alpha = 1f;
        settingContainer.DOFade(0f, tweenDuration).SetLink(settingContainer.gameObject).OnComplete(() => settingContainer.gameObject.SetActive(false));

        mainMenuContainer.gameObject.SetActive(true);
        mainMenuContainer.alpha = 0f;
        mainMenuContainer.DOFade(1f, tweenDuration).SetLink(mainMenuContainer.gameObject);
        settingBackButton?.ResetUI();
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
