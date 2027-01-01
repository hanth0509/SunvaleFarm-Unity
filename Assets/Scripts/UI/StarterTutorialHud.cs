using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utilities;

internal sealed class StarterTutorialHud
{
    private readonly GameObject _prompt;
    private readonly TextMeshProUGUI _label;
    private RectTransform _advisor;
    private readonly RectTransform _arrow;
    private readonly AudioClip _notificationSound;
    private RectTransform _arrowViewport;
    private Canvas _hudCanvas;
    private Camera _worldCamera;
    private Image _harvestMarker;
    private bool _notificationPending;

    public bool IsVisible => _prompt.activeInHierarchy;

    public void Update(string message, Transform target, float arrowHeight, bool showOffscreenArrow = false,
        float arrowRightOffset = 0f, Transform directionOrigin = null)
    {
        bool hasMessage = !string.IsNullOrWhiteSpace(message);
        if (hasMessage && _label.text != message)
        {
            _label.text = message;
            _notificationPending = true;
        }

        if (_arrowViewport == null)
            AttachToGameplayHud();

        bool showPrompt = hasMessage && _advisor != null;
        if (_prompt.activeSelf != showPrompt)
        {
            _prompt.SetActive(showPrompt);
            _notificationPending = showPrompt;
        }

        if (showPrompt && _notificationPending)
            _label.ForceMeshUpdate();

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

        var arrowLabel = _arrow.GetComponent<Text>();
        arrowLabel.fontSize = directionOrigin != null ? 46 : 24;
        _arrow.sizeDelta = directionOrigin != null ? new Vector2(58f, 58f) : new Vector2(30f, 30f);
        Vector3 arrowPosition = target.position + Vector3.up * arrowHeight;
        Vector3 screen = _worldCamera.WorldToScreenPoint(arrowPosition);
        Rect viewport = _worldCamera.pixelRect;
        bool visible = screen.z > 0f && viewport.Contains(screen);
        _arrow.gameObject.SetActive(visible || showOffscreenArrow || directionOrigin != null);
        if (!visible && !showOffscreenArrow && directionOrigin == null)
            return;

        float pulse = Mathf.Sin(Time.unscaledTime * 5f) * 5f;
        Vector2 screenPosition = screen;
        if (visible && arrowRightOffset != 0f)
        {
            Vector3 shifted = _worldCamera.WorldToScreenPoint(
                arrowPosition + _worldCamera.transform.right * arrowRightOffset);
            screenPosition.x = Mathf.Clamp(shifted.x, viewport.xMin, viewport.xMax);
        }
        _arrow.localRotation = Quaternion.identity;
        if (directionOrigin != null)
        {
            Vector3 feet = directionOrigin.position;
            Vector3 heading = Vector3.ProjectOnPlane(target.position - feet, Vector3.up).normalized;
            Vector3 from = _worldCamera.WorldToScreenPoint(feet);
            Vector3 toward = _worldCamera.WorldToScreenPoint(feet + heading);
            Vector2 direction = ((Vector2)(toward - from)).normalized;
            if (from.z <= 0f || direction.sqrMagnitude < 0.01f)
            {
                _arrow.gameObject.SetActive(false);
                return;
            }
            screenPosition = (Vector2)from + direction * (viewport.height * 0.085f + pulse);
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, direction));
        }
        else if (!visible)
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
            if (visible && directionOrigin == null)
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
        if (_harvestMarker != null)
            Object.Destroy(_harvestMarker.gameObject);
    }

    public void ShowHarvestIcon(Transform crop, Sprite icon)
    {
        if (crop == null || icon == null || _worldCamera == null || _arrowViewport == null)
        {
            if (_harvestMarker != null)
                _harvestMarker.gameObject.SetActive(false);
            return;
        }

        if (_harvestMarker == null)
        {
            _harvestMarker = new GameObject("Harvest Ready Icon", typeof(Image)).GetComponent<Image>();
            _harvestMarker.raycastTarget = false;
            _harvestMarker.preserveAspect = true;
            var marker = _harvestMarker.rectTransform;
            marker.SetParent(_arrowViewport, false);
            marker.SetAsFirstSibling();
            marker.anchorMin = marker.anchorMax = _arrowViewport.pivot;
            marker.sizeDelta = new Vector2(58f, 58f);
        }

        Vector3 screen = _worldCamera.WorldToScreenPoint(crop.position + Vector3.up * 1.2f);
        Camera uiCamera = _hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _hudCanvas.worldCamera;
        bool visible = screen.z > 0 && _worldCamera.pixelRect.Contains(screen);
        _harvestMarker.gameObject.SetActive(visible);
        if (visible && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _arrowViewport, screen, uiCamera, out Vector2 position))
        {
            _harvestMarker.sprite = icon;
            position.y += Mathf.Sin(Time.unscaledTime * 5f) * 5f;
            _harvestMarker.rectTransform.anchoredPosition = position;
        }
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
        var bubble = (RectTransform)_prompt.transform;
        bubble.SetParent(advisor, false);
        bubble.anchorMin = bubble.anchorMax = new Vector2(1f, 0.5f);
        bubble.pivot = new Vector2(0f, 0.5f);
        bubble.anchoredPosition = new Vector2(24f, 0f);
    }

    public StarterTutorialHud(Transform parent, Sprite bubbleBackground, TMP_FontAsset bubbleFont, AudioClip notificationSound)
    {
        _notificationSound = notificationSound;
        _prompt = new GameObject("Tutorial Chat Bubble", typeof(RectTransform));
        _prompt.transform.SetParent(parent, false);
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
