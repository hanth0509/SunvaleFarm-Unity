using Farming;
using GameSave;
using Inventory;
using Inventory.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class FarmStarterTutorial : MonoBehaviour
{
    [SerializeField] private SeedData carrotSeed;
    [SerializeField] private Sprite bubbleBackground;
    [SerializeField] private TMP_FontAsset bubbleFont;
    [SerializeField] private AudioClip notificationSound;
    [SerializeField] private float plotArrowRightOffset = 0.75f;
    [SerializeField] private ShopInteractable shopkeeper;
    [SerializeField] private Sprite harvestIcon;

    private static FarmStarterTutorial _active;
    private GameSaveManager _save;
    private FarmLand _plot;
    private StarterTutorialHud _hud;
    private RectTransform _pulseTarget;
    private Vector3 _originalScale;
    private Image _pulseBackground;
    private Color _originalBackgroundColor;
    private float _questRowUntil;
    private float _welcomeHideAt = float.PositiveInfinity;
    private float _completionHideAt = float.PositiveInfinity;
    private bool _showSaleComplete;
    private float _harvestBagFullUntil;

    private void LateUpdate()
    {
        if (_save == null)
            _save = GameSaveManager.Instance;
        if (_save == null || _save.FarmTutorialProgress == FarmTutorialStep.Inactive)
            return;

        if (_save.FarmTutorialProgress == FarmTutorialStep.Complete)
        {
            if (_showSaleComplete)
            {
                if (shopkeeper != null && shopkeeper.Shop?.IsOpen == true)
                    return;

                _hud.Update("Nice work! Enjoy Sunvale Farm. You can reopen Tutorial from the gear menu.", null, 0f);
                if (_hud.IsVisible)
                {
                    _showSaleComplete = false;
                    _completionHideAt = Time.unscaledTime + 5f;
                }
            }
            if (Time.unscaledTime >= _completionHideAt)
            {
                _hud.Update(null, null, 0f);
                Hide();
                GameUIManager.Instance?.OpenTutorial();
            }
            return;
        }

        if (_hud == null)
            _hud = new StarterTutorialHud(transform, bubbleBackground, bubbleFont, notificationSound);

        if (_save.FarmTutorialProgress >= FarmTutorialStep.OpenQuest)
        {
            _active = this;
            UpdateQuestAndShopGuidance();
            return;
        }

        // A saved plot means this player has already passed the greeting.
        if (_save.FarmTutorialPlot == 0 && _save.FarmTutorialProgress == FarmTutorialStep.Hoe &&
            Time.unscaledTime < _welcomeHideAt)
        {
            _hud.Update("Welcome to the farm! Let's grow your first carrots.", null, 0f);
            if (_hud.IsVisible && float.IsPositiveInfinity(_welcomeHideAt))
                _welcomeHideAt = Time.unscaledTime + 5f;
            return;
        }

        if (_plot == null && !TryFindPlot())
            return;

        _active = this;

        if (_save.FarmTutorialProgress == FarmTutorialStep.Hoe && _plot.CurrentState != FarmLandState.Soil)
            Advance(FarmTutorialStep.GiveSeed);

        if (_save.FarmTutorialProgress == FarmTutorialStep.GiveSeed &&
            InventoryManager.Instance != null &&
            InventoryManager.Instance.PutBackItem(new ItemSlot(carrotSeed)))
        {
            Advance(FarmTutorialStep.Plant);
            InventoryUIManager.Instance?.UpdateInventoryUI();
        }

        if (_save.FarmTutorialProgress == FarmTutorialStep.Plant && _plot.PlantedSeed == carrotSeed)
            Advance(FarmTutorialStep.Water);

        if (_save.FarmTutorialProgress == FarmTutorialStep.Water && _plot.CurrentState == FarmLandState.Watered)
        {
            Advance(FarmTutorialStep.OpenQuest);
            UpdateQuestAndShopGuidance();
            return;
        }

        var ui = GameUIManager.Instance;
        var bagPanel = ui?.BagPanel;
        bool bagOpen = bagPanel != null && bagPanel.gameObject.activeInHierarchy;
        var step = _save.FarmTutorialProgress;
        var inventory = InventoryManager.Instance;
        var heldItem = inventory?.GetHoldingItem();
        bool holdingSeed = heldItem == carrotSeed;
        bool holdingWateringCan = heldItem is ToolData wateringTool &&
            wateringTool.toolType == ToolData.ToolType.WateringCan;
        bool guidingBag = step == FarmTutorialStep.Plant || step == FarmTutorialStep.Water;
        bool holdingRequiredItem = step == FarmTutorialStep.Water ? holdingWateringCan : holdingSeed;

        var player = GameManager.Instance?.Player;
        bool aimingAtPlot = !bagOpen && player != null &&
            player.CanAcceptGameplayInput && ReferenceEquals(player.PlayerInteractor?.SelectedtInteractable, _plot);
        bool holdingHoe = heldItem is ToolData tool &&
            tool.toolType == ToolData.ToolType.Hoe;

        RectTransform target = null;
        if (guidingBag && bagOpen && !holdingRequiredItem)
        {
            ItemData requiredItem = carrotSeed;
            if (step == FarmTutorialStep.Water)
            {
                var slots = inventory?.ItemSlots;
                requiredItem = slots == null ? null : System.Array.Find(slots, slot =>
                    slot != null && slot.Quantity > 0 && slot.ItemData is ToolData candidate &&
                    candidate.toolType == ToolData.ToolType.WateringCan)?.ItemData;
            }
            if (requiredItem != null)
                target = InventoryUIManager.Instance?.FindVisibleItemSlot(requiredItem)?.SlotBackground?.rectTransform;
        }
        else if (guidingBag && bagOpen)
            target = ui?.BagCloseButton;
        else if (guidingBag && !holdingRequiredItem)
            target = ui?.BagButton;
        else if (aimingAtPlot && (guidingBag || (step == FarmTutorialStep.Hoe && holdingHoe)))
            target = player.ToolButtonGraphic?.rectTransform;

        bool pulseSlotBackground = guidingBag && bagOpen && !holdingRequiredItem;
        UpdatePulse(target, pulseSlotBackground);

        string message = step switch
        {
            FarmTutorialStep.Hoe when aimingAtPlot && holdingHoe => "Tap the tool button to till this plot.",
            FarmTutorialStep.Hoe when aimingAtPlot => "Equip your hoe from the bag, then tap the tool button to till this plot.",
            FarmTutorialStep.Hoe => "Follow the yellow arrow to your first plot.",
            FarmTutorialStep.GiveSeed => "Your bag is full. Free a slot to receive a carrot seed.",
            FarmTutorialStep.Plant when bagOpen => null,
            FarmTutorialStep.Plant when holdingSeed => "Tap the tool button on the marked plot to plant the carrot seed.",
            FarmTutorialStep.Plant => "You got a carrot seed! Tap the backpack icon to open your bag.",
            FarmTutorialStep.Water when bagOpen => null,
            FarmTutorialStep.Water when !holdingWateringCan => "Open your bag and equip the watering can.",
            FarmTutorialStep.Water when aimingAtPlot => "Tap the tool button to water the seed.",
            FarmTutorialStep.Water => "Return to the marked plot to water the seed.",
            _ => null
        };
        bool showPlot = !guidingBag || holdingRequiredItem && !bagOpen;
        _hud.Update(message, showPlot ? _plot.transform : null, 0.65f, showOffscreenArrow: true,
            arrowRightOffset: plotArrowRightOffset);
    }

    private void UpdateQuestAndShopGuidance()
    {
        var quests = QuestManager.Instance;
        var questUi = quests?.questUIManager;
        if (_save.FarmTutorialProgress == FarmTutorialStep.OpenQuest)
        {
            if (questUi?.IsQuestPanelOpen != true)
            {
                UpdatePulse(questUi?.MissionCard);
                _hud.Update("Your carrots are growing! Tap the quest card to read your goal.", null, 0f);
                return;
            }
            _save.FarmTutorialProgress = FarmTutorialStep.ReadQuest;
            _questRowUntil = Time.unscaledTime + 2.5f;
        }

        if (_save.FarmTutorialProgress == FarmTutorialStep.ReadQuest)
        {
            if (questUi?.IsQuestPanelOpen == true)
            {
                var row = Time.unscaledTime < _questRowUntil &&
                    quests.TryGetTrackedQuest(out string title, out _, out _) ? questUi.FindQuestRow(title) : null;
                UpdatePulse(row != null ? row : questUi.QuestCloseButton);
                _hud.Update(null, null, 0f);
                return;
            }
            _save.FarmTutorialProgress = FarmTutorialStep.BuySeed;
        }

        var shop = shopkeeper != null ? shopkeeper.Shop : null;
        if (_save.FarmTutorialProgress == FarmTutorialStep.ExitSellShop)
        {
            if (shop?.IsOpen == true)
            {
                UpdatePulse(shop.CloseSellButton);
                _hud.Update(null, null, 0f);
                return;
            }
            _save.CompleteFarmShopTutorial();
            UpdatePulse(null);
            _showSaleComplete = true;
            return;
        }

        if (_save.FarmTutorialProgress == FarmTutorialStep.ExitBuyShop)
        {
            if (shop?.IsOpen == true)
            {
                UpdatePulse(shop.CloseBuyButton);
                _hud.Update(null, null, 0f);
                return;
            }
            _save.FarmTutorialProgress = FarmTutorialStep.HarvestCrop;
        }

        if (_save.FarmTutorialProgress == FarmTutorialStep.HarvestCrop)
        {
            UpdateHarvestGuidance();
            return;
        }

        bool selling = _save.FarmTutorialProgress == FarmTutorialStep.SellCrop;
        if (shop?.IsOpen == true)
        {
            UpdatePulse(selling ? shop.FindSellGuideTarget(carrotSeed.crop) : shop.FindBuyGuideTarget(carrotSeed));
            _hud.Update(null, null, 0f);
            return;
        }

        var player = GameManager.Instance?.Player;
        bool facingShopkeeper = shopkeeper != null && player != null && player.CanAcceptGameplayInput &&
            ReferenceEquals(player.PlayerInteractor?.SelectedtInteractable, shopkeeper);
        UpdatePulse(facingShopkeeper ? player.PickupButtonGraphic?.rectTransform : null);
        _hud.Update(facingShopkeeper ? "Tap the hand button to open the shop."
            : selling ? "Follow the yellow arrow back to the shop to sell your carrot."
                : "Follow the yellow arrow to the farm shop to buy more carrot seeds.",
            !facingShopkeeper && shopkeeper != null ? shopkeeper.transform : null, 1.6f,
            showOffscreenArrow: true, directionOrigin: player != null ? player.transform : null);
    }

    private void UpdateHarvestGuidance()
    {
        if (_plot == null && !TryFindPlot())
            return;

        var player = GameManager.Instance?.Player;
        var crop = _plot.CurrentCrop;
        var inventory = InventoryManager.Instance;
        if (crop == null && inventory?.ItemSlots != null && System.Array.Exists(inventory.ItemSlots,
            slot => slot != null && slot.Quantity > 0 && slot.ItemData == carrotSeed.crop))
        {
            _hud.ShowHarvestIcon(null, null);
            _save.FarmTutorialProgress = FarmTutorialStep.SellCrop;
            return;
        }

        bool nearPlot = player != null &&
            (_plot.CropPoint.position - player.transform.position).sqrMagnitude < 4f;
        bool ready = crop != null && crop.State == CropState.Harvest;
        bool targetingCrop = ready && player != null && player.CanAcceptGameplayInput &&
            ReferenceEquals(player.PlayerInteractor?.SelectedtInteractable, crop);
        UpdatePulse(targetingCrop ? player.PickupButtonGraphic?.rectTransform : null);
        string message = Time.unscaledTime < _harvestBagFullUntil ? "Free a slot in your bag to harvest the carrot."
            : targetingCrop ? "Tap the hand button to harvest the carrot."
            : !nearPlot ? "Follow the yellow arrow back to your first plot."
            : crop == null && inventory?.GetHoldingItem() == carrotSeed.crop
                ? "Equip another item to put your carrot in the bag."
            : crop == null || crop.State == CropState.Wilted ? "Plant and water a carrot on this plot."
            : ready ? "Face the ripe carrot to harvest it."
            : "Your carrot is still growing. Come back when it's ready to harvest.";
        _hud.Update(message, targetingCrop || (nearPlot && !ready) ? null : _plot.CropPoint, 0f,
            showOffscreenArrow: true, directionOrigin: player != null ? player.transform : null);
        _hud.ShowHarvestIcon(ready ? crop.transform : null, harvestIcon);
    }

    internal static void OnShopPurchase(ItemData item)
    {
        var guide = _active;
        if (guide == null || guide._save.FarmTutorialProgress != FarmTutorialStep.BuySeed || item is not SeedData)
            return;

        guide._save.FarmTutorialProgress = FarmTutorialStep.ExitBuyShop;
        guide.UpdatePulse(null);
        guide._hud.Update(null, null, 0f);
    }

    internal static bool IsTutorialHarvest(Crop crop) =>
        _active != null && _active._save.FarmTutorialProgress == FarmTutorialStep.HarvestCrop &&
        _active._plot != null && _active._plot.CurrentCrop == crop && crop.YieldItem == _active.carrotSeed.crop;

    internal static void ShowHarvestBagFull() => _active._harvestBagFullUntil = Time.unscaledTime + 3f;

    internal static void OnTutorialHarvest()
    {
        _active._save.FarmTutorialProgress = FarmTutorialStep.SellCrop;
        _active._hud.ShowHarvestIcon(null, null);
    }

    internal static void OnShopSale(ItemData item)
    {
        var guide = _active;
        if (guide == null || guide._save.FarmTutorialProgress != FarmTutorialStep.SellCrop || item != guide.carrotSeed.crop)
            return;

        guide._save.FarmTutorialProgress = FarmTutorialStep.ExitSellShop;
        guide.UpdatePulse(null);
        guide._hud.Update(null, null, 0f);
    }

    private void UpdatePulse(RectTransform target, bool pulseBackground = false)
    {
        if (_pulseTarget != target)
        {
            if (_pulseTarget != null)
                _pulseTarget.localScale = _originalScale;
            if (_pulseBackground != null)
                _pulseBackground.color = _originalBackgroundColor;

            _pulseTarget = target;
            _pulseBackground = pulseBackground && target != null ? target.GetComponent<Image>() : null;
            if (target != null)
                _originalScale = target.localScale;
            if (_pulseBackground != null)
                _originalBackgroundColor = _pulseBackground.color;
        }

        if (_pulseTarget == null)
            return;

        float pulse = (1f + Mathf.Sin(Time.unscaledTime * 6f)) * 0.5f;
        if (_pulseBackground != null)
        {
            var highlight = new Color(0.95f, 1f, 0.65f, _originalBackgroundColor.a);
            _pulseBackground.color = Color.Lerp(_originalBackgroundColor, highlight, pulse * 0.75f);
        }
        else
            _pulseTarget.localScale = _originalScale * (1f + pulse * 0.1f);
    }

    private bool TryFindPlot()
    {
        var farms = FarmLandSaveManager.Instance;
        var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (farms == null || player == null || carrotSeed == null)
            return false;

        int savedId = _save.FarmTutorialPlot - 1;
        float nearestDistance = float.PositiveInfinity;
        foreach (FarmLand land in farms.FarmLands)
        {
            if (land == null || !land.isActiveAndEnabled)
                continue;
            if (land.ID == savedId)
            {
                _plot = land;
                return true;
            }
            if (savedId >= 0 || land.CurrentState != FarmLandState.Soil)
                continue;

            float distance = (land.transform.position - player.transform.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                _plot = land;
                nearestDistance = distance;
            }
        }

        if (_plot == null)
            return false;

        _save.FarmTutorialPlot = _plot.ID + 1;
        return true;
    }

    private void Advance(FarmTutorialStep step)
    {
        FarmLandSaveManager.Instance.Save(_plot.SaveData);
        _save.FarmTutorialProgress = step;
    }

    internal static bool AllowsPlanting(FarmLand plot, SeedData seed)
    {
        var guide = _active;
        if (guide == null)
            return true;

        var step = guide._save.FarmTutorialProgress;
        if (plot == guide._plot && step >= FarmTutorialStep.Hoe && step < FarmTutorialStep.Water)
            return step == FarmTutorialStep.Plant && seed == guide.carrotSeed;

        // Keep the single practice seed available for the marked plot.
        return step != FarmTutorialStep.Plant || seed != guide.carrotSeed;
    }

    internal static bool AllowsWatering(FarmLand plot)
    {
        var guide = _active;
        return guide == null || plot != guide._plot || guide._save.FarmTutorialProgress >= FarmTutorialStep.Water;
    }

    private void Hide()
    {
        UpdatePulse(null);
        _hud?.Destroy();
        _hud = null;
        if (_active == this)
            _active = null;
        enabled = false;
    }

    private void OnDestroy() => Hide();
}
