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
    private GameObject _prompt;
    private TextMeshProUGUI _label;
    private RectTransform _canvasRect;
    private RectTransform _arrow;
    private Transform _arrowTarget;
    private PickableItem _pickupTarget;
    private Camera _worldCamera;
    private Image _highlightedPickupButton;
    private Color _pickupButtonColor;
    private Vector3 _pickupButtonScale;
    private string _stepInstruction;
    private string _instructionMessage;
    private PlayerStateMachine _observedPlayer;
    private float _boundaryContactUntil;
    private bool _showingPickupHint;
    private bool _playingWelcome;
    private bool _notificationPending;
    private int _hoeId;
    private int _wateringCanId;

    private void Start()
    {
        _saveManager = GameSaveManager.Instance;
        if (_saveManager == null || !_saveManager.ShowHomeStarterTutorial)
            return;

        _hoeId = hoe.ItemData.id;
        _wateringCanId = wateringCan.ItemData.id;
        CreatePrompt();
        _saveManager.HomeStarterToolCollected += UpdateStep;
        if (!_saveManager.HomeStarterWelcomeSeen && !_saveManager.HasCollectedHomeStarterTool(_hoeId))
        {
            _playingWelcome = true;
            wateringCan.TutorialPickupBlocked = true;
            StartCoroutine(ShowWelcome());
        }
        else
        {
            UpdateStep();
        }
    }

    private IEnumerator ShowWelcome()
    {
        yield return new WaitForSecondsRealtime(0.9f);

        string playerName = PlayerPrefs.GetString("PlayerName").Trim();
        _instructionMessage = string.IsNullOrEmpty(playerName)
            ? "Welcome to Sunvale Farm!"
            : $"Welcome to Sunvale Farm, {playerName}!";
        yield return new WaitUntil(() => _prompt.activeInHierarchy);
        yield return new WaitForSecondsRealtime(welcomeDuration);

        _saveManager.MarkHomeStarterWelcomeSeen();
        _playingWelcome = false;
        UpdateStep();
    }

    private void LateUpdate()
    {
        if (_arrow == null)
            return;

        ObservePlayer(GameManager.Instance != null ? GameManager.Instance.Player : null);
        UpdatePickupHint();
        if (!string.IsNullOrEmpty(_instructionMessage))
        {
            bool touchingBoundary = Time.unscaledTime < _boundaryContactUntil;
            ShowMessage(touchingBoundary ? "You can't go this way." : _instructionMessage);
        }

        if (_notificationPending)
        {
            if (_prompt.transform.parent == _canvasRect)
                AttachPromptToAdvisor();

            if (_prompt.activeInHierarchy)
            {
                var audioManager = AudioManager.Instance;
                if (audioManager != null && notificationSound != null)
                    audioManager.PlaySFX(notificationSound, 1);
                _notificationPending = false;
            }
        }

        if (_arrowTarget == null || !_arrowTarget.gameObject.activeInHierarchy)
        {
            _arrow.gameObject.SetActive(false);
            return;
        }

        if (_worldCamera == null)
            _worldCamera = Camera.main;
        if (_worldCamera == null)
            return;

        float height = _pickupTarget != null ? 0.55f : farmArrowHeight;
        Vector3 screen = _worldCamera.WorldToScreenPoint(_arrowTarget.position + Vector3.up * height);
        bool visible = screen.z > 0f && _worldCamera.pixelRect.Contains(new Vector2(screen.x, screen.y));
        _arrow.gameObject.SetActive(visible);
        if (!visible)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 position);
        position.y += 16f + Mathf.Sin(Time.unscaledTime * 5f) * 5f;
        _arrow.anchoredPosition = position;
    }

    private void OnDestroy()
    {
        ObservePlayer(null);
        RestorePickupButton();
        if (_prompt != null)
            Destroy(_prompt);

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

    private void ShowMessage(string message)
    {
        if (_label.text == message)
            return;

        _label.text = message;
        _notificationPending = true;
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

    private void AttachPromptToAdvisor()
    {
        var advisor = GameUIManager.Instance?.FarmAdvisorButton;
        if (advisor == null)
            return;

        var bubble = (RectTransform)_prompt.transform;
        bubble.SetParent(advisor, false);
        bubble.anchorMin = bubble.anchorMax = new Vector2(1f, 0.5f);
        bubble.pivot = new Vector2(0f, 0.5f);
        bubble.anchoredPosition = new Vector2(24f, 0f);
        _prompt.SetActive(true);
    }

    private void CreatePrompt()
    {
        var canvasObject = new GameObject("Tutorial HUD", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        _canvasRect = (RectTransform)canvasObject.transform;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 450);

        _prompt = new GameObject("Tutorial Chat Bubble", typeof(RectTransform));
        _prompt.transform.SetParent(canvasObject.transform, false);
        ((RectTransform)_prompt.transform).sizeDelta = new Vector2(410f, 94f);
        _prompt.SetActive(false);

        Color bubbleColor = new Color32(255, 246, 218, 255);
        var tail = new GameObject("Bubble Tail", typeof(Image)).GetComponent<Image>();
        tail.transform.SetParent(_prompt.transform, false);
        tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        tail.rectTransform.anchoredPosition = new Vector2(1f, 0f);
        tail.rectTransform.sizeDelta = new Vector2(27f, 27f);
        tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        tail.color = bubbleColor;
        tail.raycastTarget = false;

        var panel = new GameObject("Bubble Background", typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(_prompt.transform, false);
        panel.sprite = bubbleBackground;
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 5f;
        panel.color = bubbleColor;
        panel.raycastTarget = false;
        panel.rectTransform.anchorMin = Vector2.zero;
        panel.rectTransform.anchorMax = Vector2.one;
        panel.rectTransform.offsetMin = panel.rectTransform.offsetMax = Vector2.zero;

        _label = new GameObject("Instruction", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        _label.transform.SetParent(panel.transform, false);
        _label.rectTransform.anchorMin = Vector2.zero;
        _label.rectTransform.anchorMax = Vector2.one;
        _label.rectTransform.offsetMin = new Vector2(24f, 8f);
        _label.rectTransform.offsetMax = new Vector2(-24f, -8f);
        _label.font = bubbleFont;
        _label.fontSize = 30;
        _label.enableAutoSizing = true;
        _label.fontSizeMin = 20;
        _label.fontSizeMax = 30;
        _label.richText = false;
        _label.alignment = TextAlignmentOptions.MidlineLeft;
        _label.color = new Color32(53, 84, 58, 255);
        _label.raycastTarget = false;

        var arrowLabel = new GameObject("Target Arrow", typeof(Text), typeof(Outline)).GetComponent<Text>();
        _arrow = arrowLabel.rectTransform;
        _arrow.SetParent(_canvasRect, false);
        _arrow.anchorMin = _arrow.anchorMax = new Vector2(0.5f, 0.5f);
        _arrow.sizeDelta = new Vector2(30f, 30f);
        arrowLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        arrowLabel.fontSize = 24;
        arrowLabel.alignment = TextAnchor.MiddleCenter;
        arrowLabel.text = "\u25BC";
        arrowLabel.color = new Color32(255, 221, 112, 255);
        arrowLabel.raycastTarget = false;
        var outline = arrowLabel.GetComponent<Outline>();
        outline.effectColor = new Color32(62, 47, 25, 255);
        outline.effectDistance = new Vector2(1f, -1f);
        _arrow.gameObject.SetActive(false);
    }
}
