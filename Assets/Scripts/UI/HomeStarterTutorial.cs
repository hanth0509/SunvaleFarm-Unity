using System.Collections;
using GameSave;
using Item;
using StateMachine.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utilities;

public sealed class HomeStarterTutorial : MonoBehaviour
{
    [SerializeField] private PickableItem hoe;
    [SerializeField] private PickableItem wateringCan;
    [SerializeField] private Transform farmEntranceMarker;
    [SerializeField, Min(0f)] private float farmArrowHeight = 2f;
    [SerializeField] private Transform homeBoundary;
    [SerializeField] private Sprite bubbleBackground;
    [SerializeField] private TMP_FontAsset bubbleFont;
    [SerializeField, Min(0f)] private float welcomeDuration = 5f;
    [SerializeField] private AudioClip notificationSound;

    private GameSaveManager _saveManager;
    private StarterTutorialHud _hud;
    private Transform _arrowTarget;
    private PickableItem _pickupTarget;
    private Image _highlightedPickupButton;
    private Color _pickupButtonColor;
    private Vector3 _pickupButtonScale;
    private string _stepInstruction;
    private string _instructionMessage;
    private PlayerStateMachine _observedPlayer;
    private float _boundaryContactUntil;
    private bool _showingPickupHint;
    private bool _playingWelcome;
    private int _hoeId;
    private int _wateringCanId;

    internal bool HasAvailableHoe => IsAvailable(hoe);
    internal bool HasAvailableWateringCan => IsAvailable(wateringCan);

    private static bool IsAvailable(PickableItem item) =>
        item != null && item.isActiveAndEnabled && !item.Attaching && !item.TutorialPickupBlocked;

    private void Start()
    {
        _saveManager = GameSaveManager.Instance;
        if (_saveManager == null)
            return;

        bool resumed = _saveManager.ResumeWelcomePending;
        _saveManager.ResumeWelcomePending = false;
        bool tutorialActive = _saveManager.ShowHomeStarterTutorial;
        _hud = new StarterTutorialHud(transform, bubbleBackground, bubbleFont, notificationSound);
        if (tutorialActive)
        {
            _hoeId = hoe.ItemData.id;
            _wateringCanId = wateringCan.ItemData.id;
            _saveManager.HomeStarterToolCollected += UpdateStep;
        }

        if (resumed || (tutorialActive && !_saveManager.HomeStarterWelcomeSeen &&
            !_saveManager.HasCollectedHomeStarterTool(_hoeId)))
        {
            _playingWelcome = true;
            if (tutorialActive)
                wateringCan.TutorialPickupBlocked = !_saveManager.HasCollectedHomeStarterTool(_hoeId);
            StartCoroutine(ShowWelcome(resumed));
        }
        else if (tutorialActive)
        {
            UpdateStep();
        }
    }

    private IEnumerator ShowWelcome(bool resumed)
    {
        yield return new WaitForSecondsRealtime(0.9f);

        string playerName = PlayerPrefs.GetString("PlayerName").Trim();
        string greeting = resumed ? "Welcome back" : "Welcome to Sunvale Farm";
        _instructionMessage = string.IsNullOrEmpty(playerName) ? greeting + "!" : $"{greeting}, {playerName}!";
        yield return new WaitUntil(() => _hud.IsVisible);
        yield return new WaitForSecondsRealtime(welcomeDuration);

        _playingWelcome = false;
        _instructionMessage = null;
        if (_saveManager.ShowHomeStarterTutorial)
        {
            _saveManager.MarkHomeStarterWelcomeSeen();
            UpdateStep();
        }
    }

    private void LateUpdate()
    {
        if (_hud == null)
            return;

        ObservePlayer(GameManager.Instance != null ? GameManager.Instance.Player : null);
        UpdatePickupHint();
        bool touchingBoundary = Time.unscaledTime < _boundaryContactUntil;
        _hud.Update(touchingBoundary ? "You can't go this way." : _instructionMessage,
            _arrowTarget, _pickupTarget != null ? 0.55f : farmArrowHeight);
    }

    private void OnDestroy()
    {
        ObservePlayer(null);
        RestorePickupButton();
        _hud?.Destroy();

        if (_saveManager != null)
            _saveManager.HomeStarterToolCollected -= UpdateStep;

        if (hoe != null)
            hoe.SetTutorialHighlight(false);
        if (wateringCan != null)
        {
            wateringCan.SetTutorialHighlight(false);
            wateringCan.TutorialPickupBlocked = false;
        }
    }

    private void UpdateStep()
    {
        if (_playingWelcome)
            return;

        bool hasHoe = _saveManager.HasCollectedHomeStarterTool(_hoeId);
        bool hasWateringCan = _saveManager.HasCollectedHomeStarterTool(_wateringCanId);
        if (hoe != null)
            hoe.SetTutorialHighlight(!hasHoe);
        if (wateringCan != null)
        {
            wateringCan.TutorialPickupBlocked = !hasHoe;
            wateringCan.SetTutorialHighlight(hasHoe && !hasWateringCan);
        }

        RestorePickupButton();
        _showingPickupHint = false;
        if (hasHoe && hasWateringCan)
        {
            _stepInstruction = "Go to the farm";
            _pickupTarget = null;
            _arrowTarget = farmEntranceMarker;
            _saveManager.MarkHomeTutorialReadyForFarm();
        }
        else
        {
            _stepInstruction = hasHoe ? "Pick up the watering can" : "Pick up the hoe";
            _pickupTarget = hasHoe ? wateringCan : hoe;
            _arrowTarget = _pickupTarget.transform;
        }

        _instructionMessage = _stepInstruction;
    }

    private void UpdatePickupHint()
    {
        var player = _observedPlayer;
        bool showHint = _pickupTarget != null && player != null && player.CanAcceptGameplayInput &&
            ReferenceEquals(player.PlayerInteractor?.SelectedtInteractable, _pickupTarget);

        if (_showingPickupHint != showHint)
        {
            _showingPickupHint = showHint;
            _instructionMessage = showHint ? "Tap the hand button to pick it up" : _stepInstruction;
        }

        var button = showHint ? player.PickupButtonGraphic : null;
        if (_highlightedPickupButton != button)
        {
            RestorePickupButton();
            if (button != null)
            {
                _highlightedPickupButton = button;
                _pickupButtonColor = button.color;
                _pickupButtonScale = button.rectTransform.localScale;
            }
        }

        if (_highlightedPickupButton == null)
            return;

        float pulse = (1f + Mathf.Sin(Time.unscaledTime * 6f)) * 0.5f;
        Color glow = _pickupButtonColor;
        glow.a = Mathf.Clamp01(glow.a + Mathf.Lerp(0.12f, 0.32f, pulse));
        _highlightedPickupButton.color = glow;
        _highlightedPickupButton.rectTransform.localScale = _pickupButtonScale * (1f + pulse * 0.1f);
    }

    private void ObservePlayer(PlayerStateMachine player)
    {
        if (_observedPlayer == player)
            return;

        if (_observedPlayer != null)
            _observedPlayer.ControllerHit -= OnPlayerControllerHit;

        _observedPlayer = player;
        if (_observedPlayer != null)
            _observedPlayer.ControllerHit += OnPlayerControllerHit;
    }

    private void OnPlayerControllerHit(ControllerColliderHit hit)
    {
        if (homeBoundary == null || !hit.transform.IsChildOf(homeBoundary) ||
            Mathf.Abs(hit.normal.y) > 0.5f || Vector3.Dot(hit.moveDirection, hit.normal) >= -0.1f)
            return;

        // Keep the warning steady across brief gaps between collision callbacks.
        _boundaryContactUntil = Time.unscaledTime + 0.15f;
    }

    private void RestorePickupButton()
    {
        if (_highlightedPickupButton != null)
        {
            _highlightedPickupButton.color = _pickupButtonColor;
            _highlightedPickupButton.rectTransform.localScale = _pickupButtonScale;
        }

        _highlightedPickupButton = null;
    }

}
