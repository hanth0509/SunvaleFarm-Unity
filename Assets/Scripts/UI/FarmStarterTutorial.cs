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

    private static FarmStarterTutorial _active;
    private GameSaveManager _save;
    private FarmLand _plot;
    private StarterTutorialHud _hud;
    private RectTransform _pulsingBagButton;
    private Vector3 _bagButtonScale;
    private Image _highlightedSeedSlot;
    private Outline _seedOutline;
    private float _welcomeHideAt = float.PositiveInfinity;
    private float _completionHideAt = float.PositiveInfinity;

    private void LateUpdate()
    {
        if (_save == null)
            _save = GameSaveManager.Instance;
        if (_save == null || _save.FarmTutorialProgress == FarmTutorialStep.Inactive)
            return;

        if (_save.FarmTutorialProgress == FarmTutorialStep.Complete)
        {
            if (Time.unscaledTime >= _completionHideAt)
                Hide();
            return;
        }

        if (_hud == null)
            _hud = new StarterTutorialHud(transform, bubbleBackground, bubbleFont, notificationSound);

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
            Advance(FarmTutorialStep.Complete);

        var bagPanel = GameUIManager.Instance?.BagPanel;
        bool bagOpen = bagPanel != null && bagPanel.gameObject.activeInHierarchy;
        bool learningToPlant = _save.FarmTutorialProgress == FarmTutorialStep.Plant;
        bool holdingSeed = InventoryManager.Instance?.GetHoldingItem() == carrotSeed;
        UpdateBagGuidance(learningToPlant && !bagOpen && !holdingSeed, learningToPlant && bagOpen && !holdingSeed);

        string message = _save.FarmTutorialProgress switch
        {
            FarmTutorialStep.Hoe => "Follow the yellow arrow to the plot. Equip the hoe and tap the tool button to till it.",
            FarmTutorialStep.GiveSeed => "Your bag is full. Free a slot to receive a carrot seed.",
            FarmTutorialStep.Plant when bagOpen && !holdingSeed => "Tap the highlighted carrot seed to equip it.",
            FarmTutorialStep.Plant when bagOpen && holdingSeed => "Close your bag to return to the marked plot.",
            FarmTutorialStep.Plant when holdingSeed => "Tap the tool button on the marked plot to plant the carrot seed.",
            FarmTutorialStep.Plant => "You got a carrot seed! Tap the backpack icon to open your bag.",
            FarmTutorialStep.Water => "Equip the watering can and tap the tool button to water the seed.",
            _ => "Nice work! Your carrots are growing."
        };
        bool finished = _save.FarmTutorialProgress == FarmTutorialStep.Complete;
        bool showPlot = !finished && (!learningToPlant || holdingSeed && !bagOpen);
        _hud.Update(message, showPlot ? _plot.transform : null, 0.65f, showOffscreenArrow: true,
            messagePanel: learningToPlant && bagOpen ? bagPanel : null);
        if (finished)
            _completionHideAt = Time.unscaledTime + 5f;
    }

    private void UpdateBagGuidance(bool pulseBag, bool highlightSeed)
    {
        var bagButton = pulseBag ? GameUIManager.Instance?.BagButton : null;
        if (_pulsingBagButton != bagButton)
        {
            if (_pulsingBagButton != null)
                _pulsingBagButton.localScale = _bagButtonScale;

            _pulsingBagButton = bagButton;
            if (_pulsingBagButton != null)
                _bagButtonScale = bagButton.localScale;
        }

        float pulse = (1f + Mathf.Sin(Time.unscaledTime * 6f)) * 0.5f;
        if (_pulsingBagButton != null)
            _pulsingBagButton.localScale = _bagButtonScale * (1f + pulse * 0.12f);

        var seedSlot = highlightSeed ? InventoryUIManager.Instance?.FindVisibleItemSlot(carrotSeed)?.SlotBackground : null;
        if (_highlightedSeedSlot != seedSlot)
        {
            if (_seedOutline != null)
            {
                _seedOutline.enabled = false;
                Destroy(_seedOutline);
            }

            _highlightedSeedSlot = seedSlot;
            _seedOutline = seedSlot != null ? seedSlot.gameObject.AddComponent<Outline>() : null;
            if (_seedOutline != null)
                _seedOutline.effectDistance = new Vector2(6f, -6f);
        }

        if (_seedOutline != null)
            _seedOutline.effectColor = new Color(1f, 0.86f, 0.26f, Mathf.Lerp(0.65f, 1f, pulse));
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
        UpdateBagGuidance(false, false);
        _hud?.Destroy();
        _hud = null;
        if (_active == this)
            _active = null;
        enabled = false;
    }

    private void OnDestroy() => Hide();
}
