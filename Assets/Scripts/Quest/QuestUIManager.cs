using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using TMPro; // Sử dụng TextMeshPro để hiển thị text
using UnityEngine.UI;

public class QuestUIManager : MonoBehaviour
{
    [System.Serializable]
    public class QuestUIElement
    {
        public string questName;
        public TextMeshProUGUI questTitleText;
        public TextMeshProUGUI questProgressText;
        public TextMeshProUGUI panelProgressText;
        public TextMeshProUGUI panelExperienceRewardText;
        public GameObject panelCompletedHighlight;
        public GameObject panelCompletedCheck;
        public Color OriginalPanelProgressColor { get; set; }
        public Color OriginalProgressColor { get; set; }
        internal Button ClaimButton { get; set; }
    }

    public List<QuestUIElement> questUIElements;
    [SerializeField] private RectTransform missionCard;
    [SerializeField] private GameObject questPanel;
    [SerializeField] private RectTransform questCloseButton;

    internal RectTransform MissionCard => missionCard;
    internal bool IsQuestPanelOpen => questPanel != null && questPanel.activeInHierarchy;

    internal RectTransform QuestCloseButton => questCloseButton;

    internal RectTransform FindQuestRow(string title) =>
        questUIElements.Find(entry => entry.questName == title)?.panelCompletedHighlight?.transform.parent as RectTransform;

    private Vector3 missionCardScale;
    private Tween focusTween;
    private TextMeshProUGUI _rewardBadge;

    private void Awake()
    {
        if (missionCard != null)
            missionCardScale = missionCard.localScale;

        foreach (var questUI in questUIElements)
        {
            questUI.OriginalProgressColor = questUI.questProgressText.color;
            if (questUI.panelProgressText != null)
                questUI.OriginalPanelProgressColor = questUI.panelProgressText.color;
        }
    }

    public void FocusCurrentQuest()
    {
        focusTween?.Kill();
        if (missionCard == null)
            return;

        if (!missionCard.gameObject.activeInHierarchy)
        {
            OpenQuestPanel();
            return;
        }

        missionCard.localScale = missionCardScale;
        focusTween = missionCard.DOPunchScale(missionCardScale * 0.16f, 0.6f, 3, 0.5f)
            .SetUpdate(true)
            .SetLink(missionCard.gameObject)
            .OnComplete(OpenQuestPanel);
    }

    private void OpenQuestPanel()
    {
        if (questPanel != null)
            questPanel.SetActive(true);
    }

    public void UpdateExperienceReward(string questName, int reward)
    {
        foreach (var questUI in questUIElements)
        {
            if (questUI.questName == questName && questUI.panelExperienceRewardText != null)
                questUI.panelExperienceRewardText.text = Mathf.Max(0, reward).ToString();
        }
    }

    public void UpdateQuestPanelProgress(string questName, int currentProgress, int targetAmount)
    {
        foreach (var questUI in questUIElements)
        {
            if (questUI.questName != questName || questUI.panelProgressText == null)
                continue;

            bool completed = currentProgress >= targetAmount;
            questUI.panelProgressText.text = completed
                ? $"{currentProgress} / {targetAmount}  •  Completed"
                : $"{currentProgress} / {targetAmount}";
            questUI.panelProgressText.color = completed
                ? new Color32(48, 73, 34, 255)
                : questUI.OriginalPanelProgressColor;

            if (questUI.panelCompletedHighlight != null)
                questUI.panelCompletedHighlight.SetActive(completed);
            if (questUI.panelCompletedCheck != null)
                questUI.panelCompletedCheck.SetActive(completed);
            return;
        }
    }

    public void UpdateQuestUI(string questName, int currentProgress, int targetAmount)
    {
        UpdateQuestPanelProgress(questName, currentProgress, targetAmount);

        foreach (var questUI in questUIElements)
        {
            if (questUI.questName == questName)
            {
                questUI.questTitleText.gameObject.SetActive(true);
                questUI.questProgressText.gameObject.SetActive(true);
                questUI.questProgressText.color = questUI.OriginalProgressColor;
                questUI.questTitleText.text = questName;
                questUI.questProgressText.text = $"{currentProgress}/{targetAmount}";

                if (currentProgress >= targetAmount)
                {
                    questUI.questProgressText.text += " (Completed)";
                    questUI.questProgressText.color = Color.green; 
                }
                return;
            }
        }
    }

    internal void SetRewardState(string questName, bool canClaim, bool claimed)
    {
        var entry = questUIElements.Find(element => element.questName == questName);
        if (entry == null)
            return;

        if (canClaim && entry.ClaimButton == null && FindQuestRow(questName) is RectTransform row)
        {
            var image = CreateRewardImage(row, "Claim Reward", new Vector2(148f, 54f),
                new Vector2(-90f, 42f), Vector2.right, new Color32(59, 107, 66, 255));
            entry.ClaimButton = image.gameObject.AddComponent<Button>();
            entry.ClaimButton.targetGraphic = image;
            entry.ClaimButton.onClick.AddListener(() => QuestManager.Instance?.ClaimReward(questName));
            CreateRewardLabel(image.rectTransform, entry.panelProgressText, 28f).text = "Claim";
        }
        if (entry.ClaimButton != null)
            entry.ClaimButton.gameObject.SetActive(canClaim);
        if (entry.panelCompletedCheck != null)
            entry.panelCompletedCheck.SetActive(claimed);
    }

    internal void SetPendingRewards(int count, bool allObjectivesComplete)
    {
        if (missionCard == null || questUIElements.Count == 0)
            return;

        var entry = questUIElements[0];
        if (allObjectivesComplete)
        {
            entry.questTitleText.gameObject.SetActive(true);
            entry.questTitleText.text = count > 0 ? "Quest rewards" : "Quests complete";
            entry.questProgressText.gameObject.SetActive(false);
        }

        if (count > 0 && _rewardBadge == null)
        {
            var image = CreateRewardImage(missionCard, "Unclaimed Reward Count", new Vector2(42f, 42f),
                new Vector2(-18f, -15f), Vector2.one, new Color32(166, 70, 45, 255));
            image.raycastTarget = false;
            _rewardBadge = CreateRewardLabel(image.rectTransform, entry.questTitleText, 26f);
        }
        if (_rewardBadge != null)
        {
            _rewardBadge.text = count.ToString();
            _rewardBadge.transform.parent.gameObject.SetActive(count > 0);
        }
    }

    private Image CreateRewardImage(RectTransform parent, string objectName, Vector2 size, Vector2 position,
        Vector2 anchor, Color color)
    {
        var image = new GameObject(objectName, typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var sample = questUIElements[0].panelCompletedHighlight;
        if (sample != null && sample.TryGetComponent<Image>(out var background))
        {
            image.sprite = background.sprite;
            image.type = Image.Type.Sliced;
        }
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateRewardLabel(RectTransform parent, TMP_Text template, float size)
    {
        var text = new GameObject("Label", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var rect = text.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        text.font = template.font;
        text.fontSize = size;
        text.color = new Color32(255, 244, 218, 255);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    public void HideQuestUI(string questName)
    {
        foreach (var questUI in questUIElements)
        {
            if (questUI.questName == questName)
            {
                questUI.questTitleText.gameObject.SetActive(false);
                questUI.questProgressText.gameObject.SetActive(false);
                return;
            }
        }
    }
}
