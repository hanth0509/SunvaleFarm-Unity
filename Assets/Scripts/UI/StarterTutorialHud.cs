using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utilities;

internal sealed class StarterTutorialHud
{
    private readonly GameObject _prompt;
    private readonly TextMeshProUGUI _label;
    private readonly Image _tail;
    private RectTransform _advisor;
    private readonly RectTransform _arrow;
    private readonly AudioClip _notificationSound;
    private RectTransform _arrowViewport;
    private Canvas _hudCanvas;
    private Camera _worldCamera;
    private bool _notificationPending;

    public bool IsVisible => _prompt.activeInHierarchy;

    public void Update(string message, Transform target, float arrowHeight, bool showOffscreenArrow = false, RectTransform messagePanel = null)
    {
        if (!string.IsNullOrEmpty(message) && _label.text != message)
        {
            _label.text = message;
            _notificationPending = true;
        }

        if (_arrowViewport == null)
            AttachToGameplayHud();

        PositionPrompt(messagePanel);

        if (_notificationPending)
        {
            if (IsVisible)
            {
                if (_notificationSound != null)
                    AudioManager.Instance?.PlaySFX(_notificationSound, 1);
                _notificationPending = false;
            }
        }

        if (_worldCamera == null)
            _worldCamera = Camera.main;

        if (target == null || !target.gameObject.activeInHierarchy || _worldCamera == null || _arrowViewport == null)
        {
            _arrow.gameObject.SetActive(false);
            return;
        }

        Vector3 screen = _worldCamera.WorldToScreenPoint(target.position + Vector3.up * arrowHeight);
        Rect viewport = _worldCamera.pixelRect;
        bool visible = screen.z > 0f && viewport.Contains(screen);
        _arrow.gameObject.SetActive(visible || showOffscreenArrow);
        if (!visible && !showOffscreenArrow)
            return;

        float pulse = Mathf.Sin(Time.unscaledTime * 5f) * 5f;
        Vector2 screenPosition = screen;
        _arrow.localRotation = Quaternion.identity;
        if (!visible)
        {
            Vector2 center = viewport.center;
            Vector2 direction = screenPosition - center;
            if (screen.z < 0f)
                direction = -direction;
            if (direction.sqrMagnitude < 1f)
                direction = Vector2.down;

            Vector2 halfBounds = viewport.size * 0.43f;
            float edgeRatio = Mathf.Max(Mathf.Abs(direction.x) / halfBounds.x, Mathf.Abs(direction.y) / halfBounds.y);
            screenPosition = center + direction / edgeRatio;
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, direction));
        }

        Camera uiCamera = _hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _hudCanvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_arrowViewport, screenPosition, uiCamera, out Vector2 position))
        {
            if (visible)
                position.y += 16f + pulse;
            _arrow.anchoredPosition = position;
        }
    }

    public void Destroy()
    {
        if (_prompt != null)
            Object.Destroy(_prompt);
        if (_arrow != null)
            Object.Destroy(_arrow.gameObject);
    }

    private void AttachToGameplayHud()
    {
        var advisor = GameUIManager.Instance?.FarmAdvisorButton;
        if (advisor == null || advisor.parent is not RectTransform viewport)
            return;

        var canvas = advisor.GetComponentInParent<Canvas>(true);
        if (canvas == null)
            return;

        _hudCanvas = canvas.rootCanvas;
        _arrowViewport = viewport;
        _arrow.SetParent(viewport, false);
        _arrow.anchorMin = _arrow.anchorMax = viewport.pivot;
        _arrow.SetAsFirstSibling();

        _advisor = advisor;
    }

    private void PositionPrompt(RectTransform messagePanel)
    {
        if (_advisor == null)
            return;

        bool inPanel = messagePanel != null;
        RectTransform parent = inPanel ? messagePanel : _advisor;
        var bubble = (RectTransform)_prompt.transform;
        if (bubble.parent == parent)
            return;

        bubble.SetParent(parent, false);
        bubble.anchorMin = bubble.anchorMax = inPanel ? new Vector2(0.5f, 1f) : new Vector2(1f, 0.5f);
        bubble.pivot = inPanel ? new Vector2(0.5f, 1f) : new Vector2(0f, 0.5f);
        bubble.anchoredPosition = inPanel ? new Vector2(0f, -24f) : new Vector2(24f, 0f);
        _tail.gameObject.SetActive(!inPanel);
        _prompt.SetActive(true);
    }

    public StarterTutorialHud(Transform parent, Sprite bubbleBackground, TMP_FontAsset bubbleFont, AudioClip notificationSound)
    {
        _notificationSound = notificationSound;
        _prompt = new GameObject("Tutorial Chat Bubble", typeof(RectTransform));
        _prompt.transform.SetParent(parent, false);
        ((RectTransform)_prompt.transform).sizeDelta = new Vector2(410f, 94f);
        _prompt.SetActive(false);

        Color bubbleColor = new Color32(255, 246, 218, 255);
        _tail = new GameObject("Bubble Tail", typeof(Image)).GetComponent<Image>();
        _tail.transform.SetParent(_prompt.transform, false);
        _tail.rectTransform.anchorMin = _tail.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        _tail.rectTransform.anchoredPosition = new Vector2(1f, 0f);
        _tail.rectTransform.sizeDelta = new Vector2(27f, 27f);
        _tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        _tail.color = bubbleColor;
        _tail.raycastTarget = false;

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
        _arrow.SetParent(parent, false);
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
