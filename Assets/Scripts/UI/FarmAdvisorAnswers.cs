using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using GameDateTime;
using GameSave;
using Inventory;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class FarmAdvisorAnswers
{
    [Serializable]
    private sealed class Model
    {
        public string[] terms;
        public Intent[] intents;
    }

    [Serializable]
    private sealed class Intent
    {
        public string id;
        public float[] weights;
    }

    private const int HoeId = 1;
    private const int WateringCanId = 3;
    private const int CarrotSeedId = 200;
    private readonly Model _model;

    public FarmAdvisorAnswers()
    {
        var asset = Resources.Load<TextAsset>("FarmAdvisor/demo");
        if (asset != null)
            _model = JsonUtility.FromJson<Model>(asset.text);
    }

    public string Reply(string question) => ReplyTo(Classify(question));

    internal string Classify(string question)
    {
        if (_model?.terms == null || _model.intents == null || string.IsNullOrWhiteSpace(question))
            return null;

        string normalized = NormalizeQuestion(question);

        var terms = new System.Collections.Generic.HashSet<string>();
        foreach (Match token in Regex.Matches(normalized, "[a-z0-9]+"))
            terms.Add(token.Value);

        string bestIntent = null;
        float best = 0f;
        float second = 0f;
        int knownTerms = Array.FindAll(_model.terms, terms.Contains).Length;
        if (knownTerms == 0)
            return null;

        float normalization = Mathf.Sqrt(knownTerms);
        foreach (var intent in _model.intents)
        {
            if (intent?.weights == null || intent.weights.Length != _model.terms.Length)
                continue;

            float score = 0f;
            for (int i = 0; i < _model.terms.Length; i++)
            {
                if (terms.Contains(_model.terms[i]))
                    score += intent.weights[i];
            }
            score /= normalization;

            if (score > best)
            {
                second = best;
                best = score;
                bestIntent = intent.id;
            }
            else if (score > second)
            {
                second = score;
            }
        }

        return best >= 0.18f && best - second >= 0.035f ? bestIntent : null;
    }

    internal static string NormalizeQuestion(string question)
    {
        var normalized = new StringBuilder(question.Length);
        foreach (char letter in question.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
                normalized.Append(letter);
        }
        return normalized.ToString();
    }

    public string ReplyTo(string intent) => intent switch
    {
        "next" => NextStep(),
        "hoe" => "Equip the hoe from your bag, aim at untilled soil and tap the tool button. Follow the yellow arrow during the tutorial.",
        "plant" => "Till the plot first. Open your bag, tap a seed to equip it, close the bag and tap the tool button on the tilled plot.",
        "water" => "Equip the watering can from your bag. Aim at the tilled plot and tap the tool button to water it.",
        "gold" => "Sell harvested crops at the farm shop. You can also earn gold by completing quests and claiming their rewards.",
        "level" => "Complete quests and sell crops to earn experience. Check My Info to see your current level and progress.",
        "shop" => "On the farm, approach the shopkeeper and tap the hand button. Choose a seed in the shop to see its price.",
        "land" => $"Reach level {AreaManager.RequiredLevel} and save {AreaManager.AreaPrice:N0} gold. Then approach the claim sign and tap the hand button.",
        "bag" => "Tap the backpack icon on the left. Tap an item slot to equip it, then close the bag with X.",
        "harvest" => "When a crop is ready, approach and aim at it, then tap the hand button to harvest.",
        _ => "I'm not sure about that. Try asking about your next step, the bag, planting, watering, harvesting or the shop."
    };

    internal static bool IsExplicitNextStepQuestion(string question) =>
        Regex.IsMatch(NormalizeQuestion(question).Trim(),
            @"^(?:what (?:should i do (?:now|next)|do i do (?:now|next|after this)|is my next (?:task|step|objective))|" +
            @"what[\x27’]s (?:next|left (?:in|of) the tutorial)|what(?: is)? left (?:in|of) the tutorial|" +
            @"(?:(?:bay gio|gio) )?(?:(?:toi|minh) )?(?:(?:can|nen|phai|chua biet) )?lam gi (?:tiep(?: theo| nua)?|nua)|" +
            @"(?:bay gio|gio) (?:(?:toi|minh) )?(?:can |nen |phai )?lam gi|" +
            @"(?:(?:toi|minh) )?(?:can |nen |phai )?lam gi (?:bay gio|gio|bay)|buoc tiep theo la gi)[?.!]*$");

    internal static bool IsTutorialFollowUp(string question)
    {
        string text = Regex.Replace(NormalizeQuestion(question), @"[^a-z0-9]+", " ").Trim();
        return Regex.IsMatch(text, @"^(?:roi sao|tiep theo|gio sao|bam dau|what now|and then|then what|" +
            @"(?:toi |minh )?muon tiep tuc|(?:ban )?noi lai(?: duoc khong| giup minh)?|" +
            @"(?:minh |toi )?chua hieu(?: buoc nay)?|(?:can you |could you |please )?repeat(?: that| it| the instruction)?|" +
            @"say that again|i want to continue)$");
    }

    internal static bool IsPlantingTutorialQuestion(string question)
    {
        if (SceneManager.GetActiveScene().name != "Farm" ||
            GameSaveManager.Instance?.FarmTutorialProgress != FarmTutorialStep.Plant)
            return false;

        string text = Regex.Replace(NormalizeQuestion(question), @"[^a-z0-9]+", " ");
        bool seed = Regex.IsMatch(text, @"\b(hat|seed|seeds)\b");
        bool situation = Regex.IsMatch(text, @"\b(chon hat roi|cam hat roi|da chon hat|da cam hat|tui da mo|tui dang mo|" +
            @"selected (?:the |a )?seed|chose (?:the |a )?seed|holding (?:the |a )?seed|bag is open)\b");
        bool asksAction = Regex.IsMatch(text, @"\b(bam dau|bam gi|nut nao|chon o|lam gi|what|where|which|next)\b");
        return seed && situation && asksAction;
    }

    internal static bool HasActiveTutorial()
    {
        var save = GameSaveManager.Instance;
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Farm")
            return save?.FarmTutorialProgress is FarmTutorialStep.Hoe or FarmTutorialStep.GiveSeed
                or FarmTutorialStep.Plant or FarmTutorialStep.Water or FarmTutorialStep.OpenQuest
                or FarmTutorialStep.ReadQuest or FarmTutorialStep.BuySeed or FarmTutorialStep.ExitBuyShop
                or FarmTutorialStep.HarvestCrop or FarmTutorialStep.SellCrop or FarmTutorialStep.ExitSellShop;
        if (scene != "Home")
            return false;

        var home = UnityEngine.Object.FindFirstObjectByType<HomeStarterTutorial>();
        return save?.ShowHomeStarterTutorial == true || home?.HasAvailableHoe == true || home?.HasAvailableWateringCan == true;
    }

    internal static bool IsVietnameseQuestion(string question) => question != null &&
        (Regex.IsMatch(question, @"[à-ỹđĐ]") ||
         Regex.IsMatch(NormalizeQuestion(question), @"\b(bay gio|lam gi|buoc|tiep theo|tiep nua|nhiem vu|" +
             @"huong dan|moi vao|di dau|vao game|roi sao|gio sao|bam dau|noi lai|tiep tuc|chua hieu|cau ca|chon hat|cam hat)\b"));

    internal static string ScopeReply(string question)
    {
        string text = NormalizeQuestion(question);
        bool vietnamese = IsVietnameseQuestion(question);
        if (Regex.IsMatch(text, @"\b(fishing|catch (?:a )?fish|fish(?:ing)? rod|cau ca|can cau)\b"))
            return vietnamese ? "Tôi chưa có thông tin để hướng dẫn câu cá." :
                "I don't have information on how to fish in Sunvale Farm.";
        if (Regex.IsMatch(text, @"\b(khong muon lam nhiem vu|huy nhiem vu|bo qua (?:nhiem vu|huong dan)|" +
            @"dung nhiem vu|skip (?:this |the )?(?:quest|tutorial)|(?:quit|cancel|stop|abandon) (?:this |the |my )?(?:quest|mission|tutorial))\b"))
            return vietnamese ? "Bạn không thể hủy hoặc bỏ qua nhiệm vụ từ Farm Advisor. Tôi có thể nhắc lại bước hiện tại." :
                "Farm Advisor can't cancel or skip a quest. I can remind you of your current step.";
        return null;
    }

    internal static string SeasonReply(string question, Season? season)
    {
        string normalized = NormalizeQuestion(question).Trim();
        bool vietnamese = Regex.IsMatch(normalized,
            @"^(?:(?:bay gio|gio|hien tai) la mua (?:gi|nao)|dang (?:la )?mua (?:gi|nao)|mua hien tai la (?:gi|mua nao))[?.!]*$");
        bool english = Regex.IsMatch(normalized,
            @"^(?:what season (?:is it|are we in)(?: (?:now|right now))?|what is the current season|(?:the )?current season)[?.!]*$");
        if (!vietnamese && !english)
            return null;
        if (!season.HasValue)
            return vietnamese ? "Chưa đọc được mùa hiện tại." : "The current season is unavailable.";
        if (!vietnamese)
            return $"The current season is {season.Value}.";

        return season.Value switch
        {
            Season.Spring => "Bây giờ là mùa xuân.",
            Season.Summer => "Bây giờ là mùa hè.",
            Season.Fall => "Bây giờ là mùa thu.",
            Season.Winter => "Bây giờ là mùa đông.",
            _ => "Chưa đọc được mùa hiện tại."
        };
    }

    public static string NextStep(string question = null) => NextStep(question, out _);

    internal static bool IsApprovedTutorialRewrite(string reply, string approved) =>
        reply == approved || (approved == "Ra khỏi nhà qua cổng để tới Farm." && reply == "Ra khỏi nhà qua cổng.");

    internal static string HomeHoeReply(string question, ref string topic)
    {
        if (SceneManager.GetActiveScene().name != "Home")
            return null;

        var save = GameSaveManager.Instance;
        var home = UnityEngine.Object.FindFirstObjectByType<HomeStarterTutorial>();
        var reply = DescribeHomeHoe(question, topic, save?.ShowHomeStarterTutorial == true,
            save?.HasCollectedHomeStarterTool(HoeId) == true,
            save?.HasCollectedHomeStarterTool(WateringCanId) == true,
            home?.HasAvailableHoe == true, home?.HasAvailableWateringCan == true);
        if (reply != null)
            topic = "home_hoe";
        return reply;
    }

    internal static string DescribeHomeHoe(string question, string topic, bool tutorial, bool hasHoe, bool hasWateringCan,
        bool hoeAvailable = false, bool wateringCanAvailable = false)
    {
        string text = Regex.Replace(NormalizeQuestion(question), "[^a-z0-9]+", " ").Trim();
        bool vietnamese = Regex.IsMatch(text, @"\b(cuoc|dau|cho nao|vi tri|tui)\b");
        bool followUp = topic == "home_hoe" &&
            Regex.IsMatch(text, @"^(where(?: is it| exactly)?|(?:no |cuoc )?(?:nam )?(?:o )?dau|cho nao)$");
        bool asksAboutHoe = Regex.IsMatch(text, @"\b(hoe|cuoc)\b") &&
            Regex.IsMatch(text, @"\b(where|find|locate|get|pick up|nhat|lay|tim|dau|cho nao|vi tri)\b");
        if (!followUp && !asksAboutHoe)
            return null;

        string next = DescribeNextStep(vietnamese, true, tutorial, hasHoe, hasWateringCan,
            FarmTutorialStep.Inactive, -1, false, hoeAvailable, wateringCanAvailable);
        if (hasHoe)
            return (vietnamese ? "Bạn đã nhặt cuốc hướng dẫn rồi. " : "You already picked up the starter hoe. ") + next;
        if (!tutorial && !hoeAvailable)
            return (vietnamese ? "Hiện tại bạn không ở bước nhặt cuốc trong nhà. " :
                "Picking up the starter hoe isn't your current step. ") + next;
        return next;
    }

    internal static string NextStep(string question, out string allowedRewrite)
    {
        bool vietnamese = IsVietnameseQuestion(question);
        var save = GameSaveManager.Instance;
        var heldItem = InventoryManager.Instance?.GetHoldingItem();
        var bagPanel = GameUIManager.Instance?.BagPanel;
        string scene = SceneManager.GetActiveScene().name;
        var step = save?.FarmTutorialProgress ?? FarmTutorialStep.Inactive;
        int heldItemId = heldItem?.id ?? -1;
        bool bagOpen = bagPanel != null && bagPanel.gameObject.activeInHierarchy;
        if (step == FarmTutorialStep.Complete)
        {
            allowedRewrite = null;
            string quest = TrackedQuestReply(question);
            if (quest != null)
            {
                string action = TrackedHarvestInstruction(vietnamese, scene);
                return action == null ? quest : quest + "\n" + action;
            }
            return DescribeNextStep(vietnamese, false, false, false, false, step, heldItemId, bagOpen);
        }

        if (scene == "Farm" && step == FarmTutorialStep.Plant)
        {
            var planting = PlantingStep(vietnamese, heldItemId, bagOpen);
            allowedRewrite = planting.Rewrite;
            return planting.Instruction;
        }

        if (scene == "Home")
        {
            var home = UnityEngine.Object.FindFirstObjectByType<HomeStarterTutorial>();
            var instruction = HomeStep(vietnamese, save?.ShowHomeStarterTutorial == true,
                save?.HasCollectedHomeStarterTool(HoeId) == true, save?.HasCollectedHomeStarterTool(WateringCanId) == true,
                home?.HasAvailableHoe == true, home?.HasAvailableWateringCan == true);
            allowedRewrite = instruction.Rewrite;
            return instruction.Instruction;
        }

        allowedRewrite = null;
        return DescribeNextStep(vietnamese, false, false, false, false, step, heldItemId, bagOpen);
    }

    internal static string TrackedQuestReply(string question)
    {
        var quests = QuestManager.Instance;
        if (quests == null || !quests.TryGetTrackedQuest(out string title, out int progress, out int target))
            return null;

        return IsVietnameseQuestion(question) ? $"Nhiệm vụ đang theo dõi: {title} ({progress}/{target})."
            : $"Your current quest is {title} ({progress}/{target}).";
    }

    internal static Farming.CropState? TrackedCropState()
    {
        var quests = QuestManager.Instance;
        if (quests == null || SceneManager.GetActiveScene().name != "Farm")
            return null;

        Farming.CropState? found = null;
        foreach (var crop in UnityEngine.Object.FindObjectsByType<Farming.Crop>(FindObjectsSortMode.None))
        {
            if (crop.YieldItem == null || !quests.TracksHarvestOf(crop.YieldItem.name))
                continue;
            if (crop.State == Farming.CropState.Harvest)
                return crop.State;
            if (crop.State == Farming.CropState.Grow)
                found = crop.State;
        }
        return found;
    }

    private static string TrackedHarvestInstruction(bool vietnamese, string scene)
    {
        var quests = QuestManager.Instance;
        if (quests == null || !quests.TryGetTrackedQuest(out string title, out _, out _) ||
            !title.StartsWith("Harvest ", StringComparison.OrdinalIgnoreCase))
            return null;
        if (scene == "Home")
            return vietnamese ? "Ra Farm để chăm sóc hoặc thu hoạch cây theo nhiệm vụ."
                : "Go to the farm to tend or harvest the quest crop.";
        return TrackedCropState() switch
        {
            Farming.CropState.Harvest => vietnamese ? "Đến cây đã chín và bấm nút bàn tay để thu hoạch."
                : "Approach a ripe quest crop and tap the hand button to harvest it.",
            Farming.CropState.Grow => vietnamese ? "Giữ cây được tưới và bấm nút bàn tay khi cây chín."
                : "Keep the quest crop watered, then tap the hand button once it is ripe.",
            _ => vietnamese ? "Gieo và tưới loại hạt của nhiệm vụ, rồi bấm nút bàn tay khi cây chín."
                : "Plant and water the matching seeds, then use the hand button when the crops are ripe."
        };
    }

    internal static (string Instruction, string Rewrite) HomeStep(
        bool vietnamese, bool tutorial, bool hasHoe, bool hasWateringCan, bool hoeAvailable, bool wateringCanAvailable)
    {
        if (tutorial && !hasHoe)
            return vietnamese
                ? ("Đi theo mũi tên vàng tới cây cuốc, rồi bấm nút bàn tay để nhặt.", "Theo mũi tên vàng và bấm nút bàn tay để nhặt cuốc.")
                : ("Follow the yellow arrow to the hoe and tap the hand button to pick it up.", "Follow the yellow arrow and use the hand button to pick up the hoe.");
        if (tutorial && !hasWateringCan)
            return vietnamese
                ? ("Đi theo mũi tên vàng tới bình tưới, rồi bấm nút bàn tay để nhặt.", "Theo mũi tên vàng và bấm nút bàn tay để nhặt bình tưới.")
                : ("Follow the yellow arrow to the watering can and tap the hand button to pick it up.", "Follow the yellow arrow and use the hand button to pick up the watering can.");
        if (!hasHoe && hoeAvailable)
            return vietnamese
                ? ("Bấm nút bàn tay để nhặt cây cuốc trong nhà.", "Nhặt cuốc trong nhà bằng nút bàn tay.")
                : ("Pick up the hoe in your house with the hand button.", "Use the hand button to pick up the hoe in your house.");
        if (!hasWateringCan && wateringCanAvailable)
            return vietnamese
                ? ("Bấm nút bàn tay để nhặt bình tưới trong nhà.", "Nhặt bình tưới trong nhà bằng nút bàn tay.")
                : ("Pick up the watering can in your house with the hand button.", "Use the hand button to pick up the watering can in your house.");
        return vietnamese
            ? ("Đi qua cổng ra khỏi nhà để tới Farm.", "Ra khỏi nhà qua cổng để tới Farm.")
            : ("Go through the exit to reach your farm.", "Take the exit from your house to reach the farm.");
    }

    internal static (string Instruction, string Rewrite) PlantingStep(bool vietnamese, int heldItemId, bool bagOpen)
    {
        if (heldItemId == CarrotSeedId && bagOpen)
            return vietnamese ? ("Bấm nút X để đóng túi.", "Bấm X để đóng túi.")
                : ("Close the bag with the X button.", "Tap X to close your bag.");
        if (heldItemId == CarrotSeedId)
            return vietnamese ? ("Bấm nút công cụ trên ô đất được đánh dấu để gieo hạt cà rốt.",
                    "Nhắm ô đất đánh dấu rồi bấm nút công cụ để gieo hạt cà rốt.")
                : ("Use the tool button on the marked plot to plant the carrot seed.",
                    "Aim at the marked plot and tap the tool button to sow the carrot seed.");
        if (bagOpen)
            return vietnamese ? ("Chọn ô hạt cà rốt đang sáng trong túi.", "Chạm ô hạt cà rốt đang sáng để cầm hạt.")
                : ("Select the highlighted carrot seed in the bag.", "Tap the highlighted carrot seed slot to equip it.");
        return vietnamese ? ("Mở túi bằng biểu tượng ba lô.", "Bấm biểu tượng ba lô để mở túi.")
            : ("Open the bag using the backpack icon.", "Tap the backpack icon to open your bag.");
    }

    internal static string DescribeNextStep(bool vietnamese, bool atHome, bool homeTutorial,
        bool hasHoe, bool hasWateringCan, FarmTutorialStep step, int heldItemId, bool bagOpen,
        bool hoeAvailable = false, bool wateringCanAvailable = false)
    {
        string Text(string en, string vi) => vietnamese ? vi : en;

        if (atHome)
            return HomeStep(vietnamese, homeTutorial, hasHoe, hasWateringCan, hoeAvailable, wateringCanAvailable).Instruction;

        return step switch
        {
            FarmTutorialStep.Hoe when heldItemId == HoeId =>
                Text("Follow the yellow arrow, aim at the marked plot and tap the tool button to till it.",
                    "Đi theo mũi tên vàng, nhắm đúng ô đất được đánh dấu rồi bấm nút công cụ để cuốc."),
            FarmTutorialStep.Hoe =>
                Text("Equip the hoe from your bag, then follow the yellow arrow to till the marked plot.",
                    "Mở túi lấy cuốc ra cầm, rồi đi theo mũi tên vàng để cuốc ô đất được đánh dấu."),
            FarmTutorialStep.GiveSeed =>
                Text("Free one bag slot to receive your tutorial carrot seed.",
                    "Chừa một ô trống trong túi để nhận hạt cà rốt hướng dẫn."),
            FarmTutorialStep.Plant => PlantingStep(vietnamese, heldItemId, bagOpen).Instruction,
            FarmTutorialStep.Water when heldItemId == WateringCanId =>
                Text("Aim at the marked plot and tap the tool button to water the seed.",
                    "Nhắm ô đất được đánh dấu và bấm nút công cụ để tưới hạt."),
            FarmTutorialStep.Water =>
                Text("Equip the watering can from your bag, then water the marked plot.",
                    "Mở túi lấy bình tưới ra cầm, rồi tưới ô đất được đánh dấu."),
            FarmTutorialStep.OpenQuest =>
                Text("Tap the quest card to open your quest list.", "Bấm thẻ nhiệm vụ để mở danh sách."),
            FarmTutorialStep.ReadQuest =>
                Text("Read the tracked quest, then close the quest panel.", "Đọc nhiệm vụ đang theo dõi rồi đóng bảng nhiệm vụ."),
            FarmTutorialStep.BuySeed =>
                Text("Follow the yellow arrow to the farm shop. Tap the hand button, choose Buy Seed, and confirm a purchase.",
                    "Đi theo mũi tên vàng tới cửa hàng. Bấm nút bàn tay, chọn mua hạt rồi xác nhận."),
            FarmTutorialStep.ExitBuyShop =>
                Text("Tap X to close the seed shop.", "Bấm X để đóng cửa hàng hạt giống."),
            FarmTutorialStep.HarvestCrop =>
                Text("Return to your first plot. When the carrot is ripe, face it and tap the hand button.",
                    "Quay lại ô đất đầu tiên. Khi cà rốt chín, nhắm vào cây và bấm nút bàn tay."),
            FarmTutorialStep.SellCrop =>
                Text("Return to the shop, tap the hand button, choose Sell, and select your carrot.",
                    "Quay lại cửa hàng, bấm nút bàn tay, chọn Sell rồi chọn cà rốt."),
            FarmTutorialStep.ExitSellShop =>
                Text("Your carrot is sold. Tap X to close the shop.", "Đã bán cà rốt. Bấm X để đóng cửa hàng."),
            FarmTutorialStep.Complete =>
                Text("The starter tutorial is complete. Check your quests for your next goal.",
                    "Bạn đã hoàn thành hướng dẫn đầu game. Mở Nhiệm vụ để xem mục tiêu tiếp theo."),
            _ => Text("Check your quests for a goal, or visit the shopkeeper for more seeds.",
                "Mở Nhiệm vụ để xem mục tiêu hoặc ghé quầy hàng mua thêm hạt giống.")
        };
    }
}
