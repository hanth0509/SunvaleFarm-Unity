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
    [Min(0)] public int experienceReward;
    [Min(0)] public int goldReward;
}


public class QuestManager : Singleton<QuestManager>
{
    public List<Quest> quests = new List<Quest>();
    public QuestUIManager questUIManager;
    private int currentQuestIndex = 0;
    private const string SaleExperienceKey = "Sunvale.SaleExperience";
    private const string ResetProgressKey = "Sunvale.ResetQuestProgress";
    private const string ManualRewardsKey = "Sunvale.ManualQuestRewards";
    private const int Claimed = 1;
    private const int LegacyExperiencePaid = 2;

    private static string RewardKey(Quest quest) => $"{quest.questName}_reward";
    private static string ProgressKey(Quest quest) => $"{quest.questName}_progress";
    private static int RewardState(Quest quest) => PlayerPrefs.GetInt(RewardKey(quest));

    private bool CanClaim(Quest quest) => TotalRequiredItems(quest) > 0 &&
        PlayerPrefs.GetInt(ProgressKey(quest)) >= TotalRequiredItems(quest) && RewardState(quest) != Claimed;

    public long EarnedExperience { get; private set; }

    public static void ResetForNewGame()
    {
        PlayerPrefs.DeleteKey(SaleExperienceKey);
        PlayerPrefs.SetInt(ResetProgressKey, 1);
        PlayerPrefs.Save();

        if (Instance != null)
            Instance.LoadProgress();
    }

    private void Start() => LoadProgress();

    private void LoadProgress()
    {
        if (PlayerPrefs.HasKey(ResetProgressKey))
        {
            foreach (var quest in quests)
            {
                PlayerPrefs.DeleteKey(ProgressKey(quest));
                PlayerPrefs.DeleteKey(RewardKey(quest));
            }

            PlayerPrefs.DeleteKey(ResetProgressKey);
        }

        currentQuestIndex = 0;
        InitializeQuestData();
        EarnedExperience = Mathf.Max(0, PlayerPrefs.GetInt(SaleExperienceKey));
        bool migrating = !PlayerPrefs.HasKey(ManualRewardsKey);

        foreach (var quest in quests)
        {
            int target = TotalRequiredItems(quest);
            int progress = Mathf.Clamp(PlayerPrefs.GetInt($"{quest.questName}_progress"), 0, target);
            if (migrating && target > 0 && progress >= target && !PlayerPrefs.HasKey(RewardKey(quest)))
                PlayerPrefs.SetInt(RewardKey(quest), LegacyExperiencePaid);
            if (RewardState(quest) != 0)
                EarnedExperience += Mathf.Max(0, quest.experienceReward);

            questUIManager.UpdateQuestPanelProgress(quest.questName, progress, target);
            questUIManager.UpdateExperienceReward(quest.questName, quest.experienceReward);
        }
        PlayerPrefs.SetInt(ManualRewardsKey, 1);
        PlayerPrefs.Save();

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
        RefreshRewardUI();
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

    internal bool TryGetTrackedQuest(out string title, out int progress, out int target)
    {
        if (currentQuestIndex < quests.Count)
        {
            Quest currentQuest = quests[currentQuestIndex];
            title = currentQuest.questName;
            target = TotalRequiredItems(currentQuest);
            progress = Mathf.Clamp(PlayerPrefs.GetInt($"{title}_progress"), 0, target);
            return true;
        }

        title = null;
        progress = target = 0;
        return false;
    }

    internal bool TracksHarvestOf(string itemName)
    {
        if (currentQuestIndex >= quests.Count)
            return false;

        var quest = quests[currentQuestIndex];
        return quest.questName.StartsWith("Harvest ", StringComparison.OrdinalIgnoreCase) &&
            quest.requiredItems.Exists(item => item.itemName == itemName);
    }

    private void LoadCurrentQuest()
    {
        if (TryGetTrackedQuest(out string title, out int progress, out int target))
            questUIManager.UpdateQuestUI(title, progress, target);
        else
            Debug.Log("All quests completed!");
    }

    public void UpdateQuestProgress(string itemName, int amount, bool warnIfUntracked = true)
    {
        if (currentQuestIndex >= quests.Count || amount <= 0) return;

        Quest currentQuest = quests[currentQuestIndex];
        foreach (var item in currentQuest.requiredItems)
        {
            if (item.itemName == itemName)
            {
                int progressKey = PlayerPrefs.GetInt($"{currentQuest.questName}_progress");
                int target = TotalRequiredItems(currentQuest);
                int updatedProgress = (int)Math.Min((long)progressKey + amount, target);

                PlayerPrefs.SetInt($"{currentQuest.questName}_progress", updatedProgress);
                PlayerPrefs.Save();

                questUIManager.UpdateQuestUI(
                    currentQuest.questName,
                    updatedProgress,
                    target
                );

                if (target > 0 && progressKey < target && updatedProgress >= target)
                {
                    CompleteCurrentQuest();
                }
                return;
            }
        }

        if (warnIfUntracked)
            Debug.LogWarning($"Item '{itemName}' is not required for quest '{currentQuest.questName}'.");
    }

    public void RecordSale(int quantity)
    {
        if (quantity <= 0)
            return;

        int previousXp = Mathf.Max(0, PlayerPrefs.GetInt(SaleExperienceKey));
        int saleXp = (int)Math.Min(quantity, (long)int.MaxValue - previousXp);
        PlayerPrefs.SetInt(SaleExperienceKey, previousXp + saleXp);
        PlayerPrefs.Save();
        AwardExperience(saleXp);

        UpdateQuestProgress("Products", quantity, warnIfUntracked: false);
    }

    private void AwardExperience(int amount)
    {
        if (amount <= 0)
            return;

        EarnedExperience += amount;
        GameUIManager.Instance?.ShowExperienceGain(amount);
    }

    private void CompleteCurrentQuest()
    {
        Quest completedQuest = quests[currentQuestIndex];

        questUIManager.HideQuestUI(completedQuest.questName);

        currentQuestIndex++;
        LoadCurrentQuest();
        RefreshRewardUI();
    }

    internal void ClaimReward(string title)
    {
        var quest = quests.Find(entry => entry.questName == title);
        var wallet = CurrencyManager.Instance;
        if (quest == null || wallet == null || !CanClaim(quest))
            return;

        bool grantExperience = RewardState(quest) != LegacyExperiencePaid;
        PlayerPrefs.SetInt(RewardKey(quest), Claimed);
        wallet.AddCurrency(Mathf.Max(0, quest.goldReward));
        PlayerPrefs.Save();
        if (grantExperience)
            AwardExperience(quest.experienceReward);
        RefreshRewardUI();
    }

    private void RefreshRewardUI()
    {
        int pending = 0;
        foreach (var quest in quests)
        {
            bool canClaim = CanClaim(quest);
            if (canClaim)
                pending++;
            questUIManager.SetRewardState(quest.questName, canClaim, RewardState(quest) == Claimed);
        }
        questUIManager.SetPendingRewards(pending, currentQuestIndex >= quests.Count && quests.Count > 0);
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
