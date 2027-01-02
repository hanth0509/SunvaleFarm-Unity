using DG.Tweening;
using Entity;
using GameDateTime;
using Inventory;
using Inventory.UI;
using MapMinimap;
using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.UI;
using Utilities;

public class GameUIManager : Singleton<GameUIManager>, ITimeChecker
{
    [Header("Player Status")]
    [SerializeField] private ProgressBar staminaProgress;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private TextMeshProUGUI playerNameIVText;

    [Header("Inventory")]
    [SerializeField] private InventorySlot equipedItem;

    [Header("Texts")]
    [SerializeField] private TMP_Text seasonText;
    [SerializeField] private GameObject[] seasonIcons;
    [SerializeField] private TMP_Text timeText;

    [Header("GameObject")]
    [SerializeField] private GameObject timePanel;

    [Header("Currency")]
    [SerializeField] private TMP_Text currencyText;
    [SerializeField] private TMP_Text currencyShopText;
    [SerializeField] private TMP_Text currencyShopSellText;

    [Header("Play Menu")]
    [SerializeField] private GameObject playMenu;
    [SerializeField] private RectTransform playMenuPanel;
    [SerializeField] private GameObject playMenuDimmed;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private RectTransform farmAdvisorButton;
    [SerializeField] private FarmAdvisorChatView farmAdvisorChatView;
    public RectTransform FarmAdvisorButton => farmAdvisorButton;
    private FarmAdvisorChat _advisorChat;
    public void CloseAdvisorChatForSceneChange(bool preserveHistory) => _advisorChat?.EndScene(preserveHistory);
    [SerializeField] private RectTransform bagButton;
    public RectTransform BagButton => bagButton;
    [SerializeField] private RectTransform bagPanel;
    public RectTransform BagPanel => bagPanel;
    [SerializeField] private RectTransform bagCloseButton;
    public RectTransform BagCloseButton => bagCloseButton;
    [SerializeField] private PlayerProfilePanel playerProfilePanel;
    [SerializeField] private TMP_Text playerLevelText;
    [SerializeField] private Image playerExperienceFill;

    public void ShowExperienceGain(int amount)
    {
        if (amount > 0)
            RefreshProgression(GameManager.Instance?.Player?.PlayerStatus);
    }

    private void RefreshProgression(PlayerStatus status)
    {
        if (status == null)
            return;

        var progression = status.GetExperienceProgress();
        if (playerLevelText != null)
            playerLevelText.text = progression.Level.ToString();
        if (playerExperienceFill != null)
            playerExperienceFill.fillAmount = Mathf.Clamp01(progression.CurrentXp / (float)progression.RequiredXp);
    }

    protected override void AwakeSingleton()
    {
        //GameTimeManager.Instance.AddListener(this); // No need to remove as it will persists throughout the game
        StartCoroutine(Initialize());
    }

    private IEnumerator Initialize()
    {
        yield return new WaitForEndOfFrame();
        var clock = GameTimeManager.Instance;
        if (clock != null)
        {
            clock.AddListener(this);
            ClockUpdate(clock.GameTime);
        }
        var status = GameManager.Instance.Player.PlayerStatus;
        UpdatePlayerStatusUI(status);
    }

    public void UpdateEquipedItem(ItemSlot data)
    {
        if(equipedItem != null)
        {
            equipedItem.Display(data);
        }
        else
        {
            Debug.LogWarning("[Game UI Manager] Equiped Item Slot is null");
        }
    }

    private void Start()
    {
        var tutorialButton = playMenuPanel != null
            ? playMenuPanel.Find("ScrollRect/ViewPort/Content/Button_Tutorial")?.GetComponent<Button>()
            : null;
        if (tutorialButton != null && tutorialPanel != null)
            tutorialButton.onClick.AddListener(OpenTutorial);

        if (farmAdvisorButton != null && farmAdvisorChatView != null)
        {
            _advisorChat = gameObject.AddComponent<FarmAdvisorChat>();
            _advisorChat.Initialize(farmAdvisorButton, farmAdvisorChatView);
        }

        playerNameText.outlineColor = new Color32(32, 42, 28, 255);
        playerNameText.outlineWidth = 0.18f;
        SetPlayerName(PlayerPrefs.GetString("PlayerName"));
        playerProfilePanel?.RestoreAvatar();
    }

    public void SetPlayerName(string playerName)
    {
        playerNameText.richText = false;
        playerNameIVText.richText = false;
        playerNameText.text = playerName;
        playerNameIVText.text = playerName;
    }
    private void Update()
    {
        UpdateCurrencyUI();
    }

    public void UpdatePlayerStatusUI(PlayerStatus playerStatus)
    {
        RefreshProgression(playerStatus);
        staminaProgress.UpdateValues(0, playerStatus.MaxStamina);

        staminaProgress.UpdateValue(playerStatus.Stamina);
    }
    public void DisableMenu(bool v)
    {
        timePanel.SetActive(!v);
    }

    public bool TimePanelActiveSelf
    {
        get { return timePanel.activeSelf; }
    }
    public void UpdateCurrencyUI()
    {
        int balance = CurrencyManager.Instance.GetBalance();
        currencyText.text = balance.ToString("N0", CultureInfo.InvariantCulture);
        currencyShopText.text = balance.ToString();
        currencyShopSellText.text = currencyShopText.text;
    }

    public void OpenPlayMenu()
    {
        playMenuPanel.DOKill();
        if (!playMenu.activeSelf)
            playMenuPanel.anchoredPosition = new Vector2(playMenuPanel.rect.width / 2f, playMenuPanel.anchoredPosition.y);
        playMenuDimmed.SetActive(true);
        playMenu.SetActive(true);
        playMenuPanel.DOAnchorPosX(-playMenuPanel.rect.width / 2f, 0.5f).SetEase(Ease.OutCubic);
    }

    public void ClosePlayMenu()
    {
        playMenuDimmed.SetActive(false);
        playMenuPanel.DOKill();
        playMenuPanel.DOAnchorPosX(playMenuPanel.rect.width / 2f, 0.5f).SetEase(Ease.OutCubic).OnComplete(() => playMenu.SetActive(false));
    }

    public void ClosePlayMenuImmediately()
    {
        if (playMenu == null)
            return;

        playMenuDimmed.SetActive(false);
        playMenuPanel.DOKill();
        playMenu.SetActive(false);
    }

    internal void OpenTutorial()
    {
        if (tutorialPanel == null)
            return;

        tutorialPanel.SetActive(true);
        ClosePlayMenuImmediately();
    }

    public void CloseTutorial()
    {
        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);
    }

    public void OpenMyInfo()
    {
        if (playerProfilePanel == null)
            return;

        ClosePlayMenu();
        playerProfilePanel.Show();
    }

    public void OpenMap()
    {
        MapUI.Get().Show();
    }

    #region ITimeChecker
    public void ClockUpdate(GameTime gameTime)
    {
        if (gameTime == null)
            return;

        if (seasonText != null)
            seasonText.text = gameTime.CurrentSeason.ToString();
        if (seasonIcons != null)
        {
            for (int index = 0; index < seasonIcons.Length; index++)
            {
                var icon = seasonIcons[index];
                bool isCurrent = index == (int)gameTime.CurrentSeason;
                if (icon != null && icon.activeSelf != isCurrent)
                    icon.SetActive(isCurrent);
            }
        }
        if (timeText != null)
            timeText.text = gameTime.TimeString();
    }

    public void NewDay(GameTime gameTime)
    {
        
    }
    #endregion
}
