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
        public Color OriginalProgressColor { get; set; }
    }

    public List<QuestUIElement> questUIElements;
    [SerializeField] private RectTransform missionCard;
    [SerializeField] private GameObject questPanel;

    private Vector3 missionCardScale;
    private Tween focusTween;

    private void Awake()
    {
        if (missionCard != null)
            missionCardScale = missionCard.localScale;

        foreach (var questUI in questUIElements)
            questUI.OriginalProgressColor = questUI.questProgressText.color;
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

    public void UpdateQuestUI(string questName, int currentProgress, int targetAmount)
    {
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
