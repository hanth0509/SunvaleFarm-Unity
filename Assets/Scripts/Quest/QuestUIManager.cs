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
    }

    public List<QuestUIElement> questUIElements;

    public void UpdateQuestUI(string questName, int currentProgress, int targetAmount)
    {
        foreach (var questUI in questUIElements)
        {
            if (questUI.questName == questName)
            {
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
