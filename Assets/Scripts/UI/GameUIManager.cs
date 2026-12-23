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
    [SerializeField] private TMP_Text timeText;

    [Header("GameObject")]
    [SerializeField] private GameObject timePanel;

    [Header("Currency")]
    [SerializeField] private TMP_Text currencyText;
    [SerializeField] private TMP_Text currencyShopText;
    [SerializeField] private TMP_Text currencyShopSellText;

    [Header("Play Menu")]
    [SerializeField] private GameObject playMenu;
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
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.AddListener(this);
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
        playMenu.transform.DOKill();
        playMenu.SetActive(true);
        playMenu.transform.DOLocalMoveX(-300, 0.5f).SetEase(Ease.OutCubic); // Di chuyển sang vị trí 0 trong 0.5s với hiệu ứng Ease.OutCubic
    }

    public void ClosePlayMenu()
    {
        playMenu.transform.DOKill();
        playMenu.transform.DOLocalMoveX(300, 0.5f).SetEase(Ease.OutCubic).onComplete = () => playMenu.SetActive(false); // Di chuyển sang vị trí 0 trong 0.5s với hiệu ứng Ease.OutCubic
    }

    public void ClosePlayMenuImmediately()
    {
        if (playMenu == null)
            return;

        Transform menuTransform = playMenu.transform;
        menuTransform.DOKill();
        Vector3 position = menuTransform.localPosition;
        position.x = 300f;
        menuTransform.localPosition = position;
        playMenu.SetActive(false);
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
        seasonText.text = gameTime.CurrentSeason.ToString() + " " + gameTime.Day;
    timeText.text = gameTime.TimeString();
    }

    public void NewDay(GameTime gameTime)
    {
        
    }
    #endregion
}
