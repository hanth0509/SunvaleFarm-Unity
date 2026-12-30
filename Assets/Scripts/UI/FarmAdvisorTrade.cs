using System;
using System.Text.RegularExpressions;
using Inventory;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class FarmAdvisorTrade
{
    internal enum Action { None, Buy, Sell, NoProduce, NoGold, HasSeed }

    internal static (string Instruction, string Rewrite) Reply(string question, bool nextStep)
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene != "Home" && scene != "Farm")
            return default;

        string text = FarmAdvisorAnswers.NormalizeQuestion(question);
        bool sell = Regex.IsMatch(text, @"\b(sell(?:ing)?|ban (?:nong san|rau|cu qua|ca rot|hang|do thu hoach))\b");
        bool buy = (Regex.IsMatch(text, @"\b(buy(?:ing)?|purchase)\b") && Regex.IsMatch(text, @"\bseeds?\b")) ||
            (!Regex.IsMatch(question, @"\bmùa\b", RegexOptions.IgnoreCase) &&
             Regex.IsMatch(text, @"\bmua (?:them )?(?:goi )?(?:hat|giong)\b"));
        bool afterTutorial = nextStep && GameSave.GameSaveManager.Instance?.FarmTutorialProgress == GameSave.FarmTutorialStep.Complete;
        if (!buy && !sell && !afterTutorial)
            return default;
        if (!buy && !sell && FarmAdvisorAnswers.TrackedCropState().HasValue)
            return default;

        var inventory = InventoryManager.Instance;
        var bag = inventory?.ItemSlots;
        bool hasSeed = (inventory?.HoldingItemSlot?.Quantity > 0 && inventory.HoldingItemSlot.ItemData is SeedData) ||
            (bag != null && Array.Exists(bag, slot => slot?.Quantity > 0 && slot.ItemData is SeedData));
        bool hasProduce = bag != null && Array.Exists(bag, ShopManager.IsSellableProduce);
        var shop = UnityEngine.Object.FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);
        int? cheapestSeed = shop?.CheapestSeedPrice;
        int? gold = CurrencyManager.Instance?.GetBalance();
        bool cannotAfford = cheapestSeed.HasValue && gold.HasValue && gold.Value < cheapestSeed.Value;
        bool needsSeed = buy && Regex.IsMatch(text, @"\b((?:co |toi |minh )?can mua|need to buy|should i buy)\b");
        var action = ChooseAction(sell, buy, afterTutorial, bag != null, hasSeed, hasProduce, cannotAfford, needsSeed);
        return Describe(action, FarmAdvisorAnswers.IsVietnameseQuestion(question) ||
            Regex.IsMatch(text, @"\b(mua hat|mua giong|ban nong san|ban rau|ban ca rot|ban hang)\b"));
    }

    internal static Action ChooseAction(bool sell, bool buy, bool afterTutorial, bool knowsBag,
        bool hasSeed, bool hasProduce, bool cannotAfford, bool needsSeed)
    {
        if (sell && !buy)
            return knowsBag && !hasProduce ? Action.NoProduce : Action.Sell;
        if (buy && !sell)
        {
            if (needsSeed && hasSeed)
                return Action.HasSeed;
            return cannotAfford ? Action.NoGold : Action.Buy;
        }
        if (buy && sell)
            return default;
        if (afterTutorial && knowsBag)
        {
            if (!hasSeed && !cannotAfford)
                return Action.Buy;
            if (hasProduce)
                return Action.Sell;
        }
        return default;
    }

    internal static (string Instruction, string Rewrite) Describe(Action action, bool vietnamese)
    {
        if (action == Action.Buy)
            return vietnamese
                ? ("Ở Farm, bấm nút bàn tay gần người bán rồi chọn hạt giống để xem giá và mua.", "Đến người bán ở Farm, bấm nút bàn tay rồi chọn hạt giống để xem giá và mua.")
                : ("At the farm shop, tap the hand button near the shopkeeper, then select a seed to check its price and buy it.", "Tap the hand button by the farm shopkeeper, then pick a seed to view its price and buy it.");
        if (action == Action.Sell)
            return vietnamese
                ? ("Ở Farm, bấm nút bàn tay gần người bán rồi chọn nông sản trong mục bán.", "Đến người bán ở Farm, bấm nút bàn tay rồi chọn nông sản ở mục bán.")
                : ("At the farm shop, tap the hand button near the shopkeeper, then choose your produce in the sell section.", "Tap the hand button by the farm shopkeeper, then select your produce in the sell section.");
        return action switch
        {
            Action.NoProduce => (vietnamese ? "Trong túi hiện chưa có nông sản để bán." : "There is no produce in your bag to sell.", null),
            Action.NoGold => (vietnamese ? "Bạn chưa đủ vàng để mua hạt giống rẻ nhất trong cửa hàng." : "You don't have enough gold for the cheapest seed in the shop.", null),
            Action.HasSeed => (vietnamese ? "Bạn đang có hạt giống. Có thể dùng hạt hiện có để trồng trước." : "You already have seeds. You can plant those before buying more.", null),
            _ => default
        };
    }

    internal static string ApproveRewrite(string reply, string approved)
    {
        if (reply == null || approved == null)
            return null;

        // Normalize equivalent GGUF output before checking the approved action.
        string normalized = reply.Replace("then picks a seed", "then pick a seed")
            .Replace("then selects a seed to check its price", "then pick a seed to view its price")
            .Replace("then selects your produce", "then select your produce")
            .Replace("Đến người bán, bấm nút bàn tay", "Đến người bán ở Farm, bấm nút bàn tay");
        return normalized == approved ? normalized : null;
    }
}
