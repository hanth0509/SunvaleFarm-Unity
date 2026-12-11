using DG.Tweening;
using Entity;
using GameDateTime;
using Inventory;
using Inventory.UI;
using MapMinimap;
using System;
using System.Collections;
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

    private RectTransform experienceFill;
    private TextMeshProUGUI experienceGainText;
    private Sequence experienceFillAnimation;
    private Sequence experienceGainAnimation;
    private int displayedExperienceLevel;
    private long displayedExperienceGain;

    public void ShowExperienceGain(int amount)
    {
        var status = GameManager.Instance?.Player?.PlayerStatus;
        if (status == null || amount <= 0 || playerNameText == null)
            return;

        var (level, currentXp, requiredXp) = status.GetExperienceProgress();
        if (experienceFill == null)
            InitializeExperienceHud(status);

        experienceFillAnimation?.Kill();
        experienceFillAnimation = DOTween.Sequence().SetUpdate(true).SetLink(experienceFill.gameObject);
        if (level > displayedExperienceLevel)
        {
            experienceFillAnimation.Append(AnimateExperienceFill(1f, .25f));
            experienceFillAnimation.AppendCallback(() => SetExperienceFill(0f));
        }
        displayedExperienceLevel = level;
        if (playerLevelText != null)
            playerLevelText.text = level.ToString();
        experienceFillAnimation.Append(AnimateExperienceFill((float)currentXp / requiredXp, .5f));

        RectTransform gain = experienceGainText.rectTransform;
        displayedExperienceGain = gain.gameObject.activeSelf ? displayedExperienceGain + amount : amount;
        experienceGainAnimation?.Kill();
        experienceGainText.text = $"+{displayedExperienceGain} XP";
        experienceGainText.alpha = 1f;
        Vector2 gainStart = new Vector2(154f, 3f);
        gain.anchoredPosition = gainStart;
        gain.gameObject.SetActive(true);
        experienceGainAnimation = DOTween.Sequence().SetUpdate(true).SetLink(gain.gameObject);
        experienceGainAnimation.Append(gain.DOAnchorPosY(gainStart.y + 24f, .45f).SetEase(Ease.OutCubic));
        experienceGainAnimation.AppendInterval(.7f);
        experienceGainAnimation.Append(experienceGainText.DOFade(0f, .3f));
        experienceGainAnimation.OnComplete(() => gain.gameObject.SetActive(false));
    }

    private void InitializeExperienceHud(PlayerStatus status)
    {
        if (playerNameText == null || status == null)
            return;

        CreateExperienceHud();
        var (level, currentXp, requiredXp) = status.GetExperienceProgress();
        displayedExperienceLevel = level;
        if (playerLevelText != null)
            playerLevelText.text = level.ToString();
        SetExperienceFill((float)currentXp / requiredXp);
    }

    private Tween AnimateExperienceFill(float progress, float duration)
    {
        return DOTween.To(() => experienceFill.anchorMax.x, SetExperienceFill, progress, duration)
            .SetEase(Ease.OutCubic);
    }

    private void SetExperienceFill(float progress)
    {
        experienceFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
    }

    private void CreateExperienceHud()
    {
        if (experienceFill != null)
            return;

        Image track = CreateExperienceBar("HUD XP Track", playerNameText.rectTransform, new Color32(33, 44, 29, 255));
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = trackRect.anchorMax = Vector2.zero;
        trackRect.pivot = Vector2.zero;
        trackRect.anchoredPosition = new Vector2(0f, 1f);
        trackRect.sizeDelta = new Vector2(145f, 10f);
        experienceFill = CreateExperienceBar("XP Fill", trackRect, new Color32(255, 204, 79, 255)).rectTransform;

        var label = new GameObject("XP Gain", typeof(RectTransform), typeof(TextMeshProUGUI));
        experienceGainText = label.GetComponent<TextMeshProUGUI>();
        RectTransform rect = experienceGainText.rectTransform;
        rect.SetParent(trackRect, false);
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0f, .5f);
        rect.sizeDelta = new Vector2(180f, 40f);
        experienceGainText.font = playerNameText.font;
        experienceGainText.fontSize = 32f;
        experienceGainText.fontStyle = FontStyles.Bold;
        experienceGainText.alignment = TextAlignmentOptions.MidlineLeft;
        experienceGainText.color = new Color32(255, 224, 121, 255);
        experienceGainText.raycastTarget = false;

        var outline = label.AddComponent<Outline>();
        outline.effectColor = new Color32(32, 31, 21, 255);
        outline.effectDistance = new Vector2(2f, -2f);
        label.SetActive(false);
    }

    private static Image CreateExperienceBar(string name, RectTransform parent, Color color)
    {
        var bar = new GameObject(name, typeof(RectTransform), typeof(Image));
        Image image = bar.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return image;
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
        InitializeExperienceHud(status);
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
        currencyText.text = CurrencyManager.Instance.GetBalance().ToString();
        currencyShopText.text = CurrencyManager.Instance.GetBalance().ToString();
        currencyShopSellText.text = CurrencyManager.Instance.GetBalance().ToString();
    }

    public void OpenPlayMenu()
    {
        playMenu.SetActive(true);
        playMenu.transform.DOLocalMoveX(-300, 0.5f).SetEase(Ease.OutCubic); // Di chuyển sang vị trí 0 trong 0.5s với hiệu ứng Ease.OutCubic
    }

    public void ClosePlayMenu()
    {
        playMenu.transform.DOLocalMoveX(300, 0.5f).SetEase(Ease.OutCubic).onComplete = () => playMenu.SetActive(false); // Di chuyển sang vị trí 0 trong 0.5s với hiệu ứng Ease.OutCubic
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
