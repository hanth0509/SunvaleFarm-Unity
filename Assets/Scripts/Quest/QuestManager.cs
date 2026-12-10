using System;
using System.Collections.Generic;
using UnityEngine;
using Utilities;
using TMPro;
[System.Serializable]
public class ItemRequirement
{
    public string itemName; 
    public int requiredAmount; 
}

[System.Serializable]
public class Quest
{
    public string questName;
    public List<ItemRequirement> requiredItems;
    public bool isCompleted;
}


public class QuestManager : Singleton<QuestManager>
{
    public List<Quest> quests = new List<Quest>();
    public QuestUIManager questUIManager;
    private int currentQuestIndex = 0;

    void Start()
    {
        InitializeQuestData();

        foreach (var quest in quests)
        {
            int target = TotalRequiredItems(quest);
            int progress = Mathf.Clamp(PlayerPrefs.GetInt($"{quest.questName}_progress"), 0, target);
            questUIManager.UpdateQuestPanelProgress(quest.questName, progress, target);
        }

        while (currentQuestIndex < quests.Count)
        {
            var quest = quests[currentQuestIndex];
            if (PlayerPrefs.GetInt($"{quest.questName}_progress") < TotalRequiredItems(quest))
                break;

            currentQuestIndex++;
        }

        if (currentQuestIndex == quests.Count && quests.Count > 0)
            questUIManager.HideQuestUI(quests[quests.Count - 1].questName);

        LoadCurrentQuest();
    }

    private void InitializeQuestData()
    {
        // PlayerPrefs.DeleteAll();
        foreach (var quest in quests)
        {
            if (!PlayerPrefs.HasKey($"{quest.questName}_progress"))
            {
                PlayerPrefs.SetInt($"{quest.questName}_progress", 0); // Tiến độ ban đầu
            }
        }
        PlayerPrefs.Save();
    }

    private void LoadCurrentQuest()
    {
        if (currentQuestIndex < quests.Count)
        {
            Quest currentQuest = quests[currentQuestIndex];
            int progress = PlayerPrefs.GetInt($"{currentQuest.questName}_progress");
            int target = TotalRequiredItems(currentQuest);

            questUIManager.UpdateQuestUI(
                currentQuest.questName,
                progress,
                target
            );
        }
        else
        {
            Debug.Log("All quests completed!");
        }
    }

    public void UpdateQuestProgress(string itemName, int amount)
    {
        if (currentQuestIndex >= quests.Count) return;

        Quest currentQuest = quests[currentQuestIndex];
        foreach (var item in currentQuest.requiredItems)
        {
            if (item.itemName == itemName)
            {
                int progressKey = PlayerPrefs.GetInt($"{currentQuest.questName}_progress");
                int updatedProgress = Mathf.Min(progressKey + amount, TotalRequiredItems(currentQuest));

                PlayerPrefs.SetInt($"{currentQuest.questName}_progress", updatedProgress);
                PlayerPrefs.Save();

                questUIManager.UpdateQuestUI(
                    currentQuest.questName,
                    updatedProgress,
                    TotalRequiredItems(currentQuest)
                );

                if (updatedProgress >= TotalRequiredItems(currentQuest))
                {
                    CompleteCurrentQuest();
                }
                return;
            }
        }

        Debug.LogWarning($"Item '{itemName}' is not required for quest '{currentQuest.questName}'.");
    }

    private void CompleteCurrentQuest()
    {
        Quest completedQuest = quests[currentQuestIndex];

        questUIManager.HideQuestUI(completedQuest.questName);

        currentQuestIndex++;
        LoadCurrentQuest();
    }

    private int TotalRequiredItems(Quest quest)
    {
        int total = 0;
        foreach (var item in quest.requiredItems)
        {
            total += item.requiredAmount;
        }
        return total;
    }

    protected override void AwakeSingleton()
    {
    }
}