using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using TMPro; // Sử dụng TextMeshPro để hiển thị text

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
