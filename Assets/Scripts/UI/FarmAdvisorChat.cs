using System.Collections.Generic;
using System.Threading.Tasks;
using GameDateTime;
using Utilities;
using StateMachine.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal sealed class FarmAdvisorChat : MonoBehaviour
{
    private readonly List<(string Question, string Answer)> _messages = new();
    private const int HistoryLimit = 12;

    private Button _entryButton;
    private RectTransform _overlay;
    private RectTransform _content;
    private FarmAdvisorChatView _viewPrefab;
    private FarmAdvisorChatView _view;
    private TMP_FontAsset _chatFont;
    private TMP_InputField _input;
    private TMP_Text _farmStats;
    private float _transcriptWidth;
    private ScrollRect _scroll;
    private RectTransform _conversation;
    private Vector2 _topicsConversationMin;
    private bool _showingTopics = true;
    private bool _generating;
    private bool _keyboardSubmitPending;
    private int _conversationVersion;
    private string _locationTopic;
    private bool _lastReplyWasTutorial;
    private FarmAdvisorAnswers _answers;
    private PlayerStateMachine _lockedPlayer;
#if UNITY_EDITOR
    internal System.Action<string, string, string, string> ObserveReplyForTest;
#endif

    public void Initialize(RectTransform advisor, FarmAdvisorChatView viewPrefab)
    {
        if (advisor == null || viewPrefab == null || !advisor.TryGetComponent(out _entryButton))
            return;

        _viewPrefab = viewPrefab;
        _entryButton.onClick.AddListener(Open);
#if UNITY_ANDROID && !UNITY_EDITOR
        SceneManager.activeSceneChanged += PreloadForSceneChange;
        PreloadForSceneChange(default, SceneManager.GetActiveScene());
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void PreloadForSceneChange(Scene previous, Scene current)
    {
        if (current.name == "Home")
            _ = FarmAdvisorLocalModel.WarmUp(FarmAdvisorLocalModel.TutorialAdapter.Home);
        else if (current.name == "Farm")
            _ = FarmAdvisorLocalModel.WarmUp(FarmAdvisorLocalModel.TutorialAdapter.Farm);
    }
#endif

    private void Open()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene != "Home" && scene != "Farm" || _overlay != null && _overlay.gameObject.activeSelf)
            return;

        var player = GameManager.Instance?.Player;
        if (player == null || !player.CanAcceptGameplayInput)
            return;

        if (_overlay == null)
        {
            var canvas = _entryButton.GetComponentInParent<Canvas>();
            if (canvas == null)
                return;
            CreateView(canvas.rootCanvas.transform);
            _answers = new FarmAdvisorAnswers();
        }

        _lockedPlayer = player;
        _lockedPlayer.AcquireMenuLock();
        _overlay.SetAsLastSibling();
        _overlay.gameObject.SetActive(true);
        UpdateFarmStats();
        RefreshTranscript();
    }

    private void Update()
    {
        if (_overlay == null || !_overlay.gameObject.activeSelf)
            return;

        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            Close();
            return;
        }

        UpdateFarmStats();
        if (Mathf.Abs(_scroll.viewport.rect.width - _transcriptWidth) > 1f)
            RefreshTranscript();
    }

    private void UpdateFarmStats()
    {
        var time = GameTimeManager.Instance?.GameTime;
        var balance = CurrencyManager.Instance;
        var status = _lockedPlayer != null ? _lockedPlayer.PlayerStatus : null;
        string stats = $"Season   {time?.CurrentSeason.ToString() ?? "-"}\nDay         {time?.Day.ToString() ?? "-"}" +
            $"\nGold       {balance?.GetBalance().ToString("N0") ?? "-"}\nLevel       {status?.Level.ToString() ?? "-"}";
        if (_farmStats.text != stats)
            _farmStats.text = stats;
    }

    private void Close()
    {
        if (_overlay != null && _overlay.gameObject.activeSelf)
        {
            _input.DeactivateInputField();
            _overlay.gameObject.SetActive(false);
        }

        if (_lockedPlayer != null)
            _lockedPlayer.ReleaseMenuLock();
        _lockedPlayer = null;
    }

    public void EndScene(bool preserveHistory)
    {
        Close();
        _conversationVersion++;
        _locationTopic = null;
        if (!preserveHistory)
        {
            _lastReplyWasTutorial = false;
            _messages.Clear();
        }
        else if (_generating && _messages.Count > 0 && _messages[_messages.Count - 1].Answer == "Thinking...")
        {
            // The old scene's pending model reply is discarded by the version check.
            _messages.RemoveAt(_messages.Count - 1);
        }
        if (_view != null)
            SetTopicsVisible(_messages.Count == 0);
        if (_input != null)
            _input.SetTextWithoutNotify(string.Empty);
    }

    private void OnDisable() => Close();

    private void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        SceneManager.activeSceneChanged -= PreloadForSceneChange;
#endif
        if (_entryButton != null)
            _entryButton.onClick.RemoveListener(Open);
        if (_overlay != null)
            Destroy(_overlay.gameObject);
        if (_chatFont != null)
        {
            Destroy(_chatFont.material);
            foreach (var atlas in _chatFont.atlasTextures)
            {
                if (atlas != null)
                    Destroy(atlas);
            }
            Destroy(_chatFont);
        }
    }

    private async void Send(string question, string intent = null)
    {
        if (_generating || _overlay == null || !_overlay.gameObject.activeInHierarchy ||
            string.IsNullOrWhiteSpace(question))
            return;

        question = question.Trim();
        string category = intent ?? _answers.Classify(question);
        bool followUp = intent == null && FarmAdvisorAnswers.IsTutorialFollowUp(question);
        bool explicitNext = intent == "next" || FarmAdvisorAnswers.IsExplicitNextStepQuestion(question) ||
            (intent == null && FarmAdvisorAnswers.IsPlantingTutorialQuestion(question)) ||
            (followUp && (_lastReplyWasTutorial || _messages.Count == 0 && FarmAdvisorAnswers.HasActiveTutorial()));
        string fixedReply = FarmAdvisorAnswers.ScopeReply(question) ??
            FarmAdvisorAnswers.SeasonReply(question, GameTimeManager.Instance?.GameTime?.CurrentSeason);
        bool asksNext = explicitNext || category == "next" && !followUp;
        var trade = fixedReply == null && (!followUp || asksNext) ? FarmAdvisorTrade.Reply(question, asksNext) : default;
        bool usesTrade = trade.Instruction != null;
        string questLine = usesTrade && asksNext ? FarmAdvisorAnswers.TrackedQuestReply(question) : null;
        string tutorialInstruction = null;
        string allowedRewrite = null;
        if (fixedReply != null)
            _locationTopic = null;
        else if (usesTrade)
        {
            category = "trade";
            tutorialInstruction = trade.Instruction;
            allowedRewrite = trade.Rewrite;
            if (allowedRewrite == null)
                fixedReply = WithQuest(questLine, tutorialInstruction);
            _locationTopic = null;
        }
        else if (followUp && !explicitNext)
            fixedReply = FarmAdvisorAnswers.IsVietnameseQuestion(question)
                ? "Bạn muốn tôi nhắc lại hướng dẫn nào?" : "Which instruction would you like me to repeat?";
        else if (!explicitNext)
            fixedReply = FarmAdvisorAnswers.HomeHoeReply(question, ref _locationTopic)
                ?? FarmAdvisorLocations.Resolve(question, ref _locationTopic);
        if (fixedReply == null && !usesTrade && (explicitNext || category == "next"))
        {
            category = "next";
            tutorialInstruction = FarmAdvisorAnswers.NextStep(question, out allowedRewrite);
            if (allowedRewrite == null)
                fixedReply = tutorialInstruction;
            _locationTopic = null;
        }
        _lastReplyWasTutorial = tutorialInstruction != null;
        string fallback = WithQuest(questLine, tutorialInstruction) ?? _answers.ReplyTo(category);
        string prompt = allowedRewrite != null ? FarmAdvisorGamePrompt.BuildTutorial(question, tutorialInstruction)
            : fixedReply == null ? FarmAdvisorGamePrompt.Build(question,
                category == null ? null : fallback) : null;
        int version = _conversationVersion;

        if (_messages.Count == HistoryLimit)
            _messages.RemoveAt(0);
        _messages.Add((question, fixedReply ?? WithQuest(questLine, tutorialInstruction) ?? "Thinking..."));
        _input.DeactivateInputField(true);
        _input.SetTextWithoutNotify(string.Empty);
        _input.ForceLabelUpdate();
        SetTopicsVisible(false);
        RefreshTranscript();
        if (fixedReply != null)
        {
#if UNITY_EDITOR
            ObserveReplyForTest?.Invoke(category, tutorialInstruction, "fixed", null);
#endif
            return;
        }

        _generating = true;
        _view.SendButton.interactable = false;
        try
        {
            var adapter = FarmAdvisorLocalModel.TutorialAdapter.None;
            if (allowedRewrite != null)
                adapter = usesTrade ? FarmAdvisorLocalModel.TutorialAdapter.Trade
                    : SceneManager.GetActiveScene().name == "Home"
                        ? FarmAdvisorLocalModel.TutorialAdapter.Home : FarmAdvisorLocalModel.TutorialAdapter.Farm;
            string reply = await FarmAdvisorLocalModel.Generate(prompt, adapter);
            if (this != null && version == _conversationVersion)
            {
#if UNITY_EDITOR
                ObserveReplyForTest?.Invoke(category, tutorialInstruction, adapter.ToString(), reply);
#endif
                if (allowedRewrite != null)
                {
                    // Re-read the live step after generation in case the player changed it.
                    string currentTrade = usesTrade ? FarmAdvisorTrade.Reply(question, asksNext).Instruction : null;
                    string current = currentTrade ?? (usesTrade && !asksNext ? fallback : FarmAdvisorAnswers.NextStep(question));
                    string approved = usesTrade ? FarmAdvisorTrade.ApproveRewrite(reply, allowedRewrite)
                        : FarmAdvisorAnswers.IsApprovedTutorialRewrite(reply, allowedRewrite) ? reply : null;
                    reply = current == tutorialInstruction ? approved ?? current : current;
                    if (asksNext && currentTrade != null)
                        reply = WithQuest(FarmAdvisorAnswers.TrackedQuestReply(question), reply);
                }
                _messages[_messages.Count - 1] = (question, string.IsNullOrWhiteSpace(reply) ? fallback : reply);
            }
        }
        finally
        {
            if (this != null)
            {
                _generating = false;
                _view.SendButton.interactable = true;
                if (_overlay.gameObject.activeInHierarchy)
                    RefreshTranscript();
            }
        }
    }

    private static string WithQuest(string quest, string instruction) =>
        quest == null || instruction == null ? instruction : quest + "\n" + instruction;

    private async void SubmitFromKeyboard(string question)
    {
        if (_keyboardSubmitPending || _generating)
            return;

        _keyboardSubmitPending = true;
        int version = _conversationVersion;
        // TMP submits before finishing keyboard deactivation.
        await Task.Yield();
        if (this == null)
            return;

        _keyboardSubmitPending = false;
        if (version == _conversationVersion)
            Send(question);
    }

    private void RefreshTranscript()
    {
        foreach (Transform child in _content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        Canvas.ForceUpdateCanvases();
        _transcriptWidth = _scroll.viewport.rect.width;
        if (_transcriptWidth < 1f)
            return;

        float offset = 16f;
        AddBubble(_view.GreetingBubble, "Welcome! How can I help with your farm?", ref offset, minimumHeight: 68f);
        if (!_showingTopics)
        {
            foreach (var (question, answer) in _messages)
            {
                AddBubble(_view.PlayerBubble, question, ref offset);
                AddBubble(_view.AdvisorBubble, answer, ref offset);
            }
        }

        _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(_scroll.viewport.rect.height, offset));
        Canvas.ForceUpdateCanvases();
        _scroll.verticalNormalizedPosition = _showingTopics || _messages.Count == 0 ? 1f : 0f;
    }

    private void AddBubble(TMP_Text template, string message, ref float offset, float minimumHeight = 0f)
    {
        var bubble = Instantiate((RectTransform)template.transform.parent, _content, false);
        var text = bubble.GetComponentInChildren<TMP_Text>(true);
        if (_chatFont != null)
            text.font = _chatFont;
        // Apply the bubble palette after switching to the Vietnamese-capable font.
        text.color = template == _view.PlayerBubble
            ? new Color32(33, 62, 39, 255)
            : new Color32(65, 43, 25, 255);
        text.overrideColorTags = true;
        text.text = message;

        var textRect = text.rectTransform;
        float horizontalPadding = textRect.offsetMin.x - textRect.offsetMax.x;
        float verticalPadding = textRect.offsetMin.y - textRect.offsetMax.y;
        float width = _transcriptWidth * (bubble.anchorMax.x - bubble.anchorMin.x) - horizontalPadding;
        float height = text.GetPreferredValues(text.text, Mathf.Max(1f, width), 0f).y + verticalPadding + 2f;
        height = Mathf.Max(height, minimumHeight);
        bubble.offsetMin = new Vector2(bubble.offsetMin.x, -offset - height);
        bubble.offsetMax = new Vector2(bubble.offsetMax.x, -offset);
        offset += height + 14f;
    }

    private void SetTopicsVisible(bool visible)
    {
        _showingTopics = visible;
        _view.QuickCards.SetActive(visible);
        _view.TopicsButton.gameObject.SetActive(!visible);
        var min = _topicsConversationMin;
        if (!visible)
            min.y = ((RectTransform)_view.QuickCards.transform).anchorMin.y;
        _conversation.anchorMin = min;
    }

    private void CreateView(Transform canvas)
    {
        _view = Instantiate(_viewPrefab, canvas, false);
        _overlay = (RectTransform)_view.transform;
        _overlay.name = _viewPrefab.name;
        _overlay.gameObject.SetActive(false);
        _scroll = _view.Conversation;
        _conversation = (RectTransform)_scroll.transform;
        _topicsConversationMin = _conversation.anchorMin;
        _content = _scroll.content;
        _input = _view.Question;
        _farmStats = _view.FarmStats;

        if (_view.BodyFont != null)
        {
            _chatFont = TMP_FontAsset.CreateFontAsset(_view.BodyFont);
            if (_chatFont != null)
            {
                _input.textComponent.font = _chatFont;
                if (_input.placeholder is TMP_Text placeholder)
                    placeholder.font = _chatFont;
                _farmStats.font = _chatFont;
            }
        }

        _view.CloseButton.onClick.AddListener(Close);
        _view.NextStepButton.onClick.AddListener(() => Send("What should I do next?", "next"));
        _view.PlantingButton.onClick.AddListener(() => Send("How do I plant seeds?", "plant"));
        _view.GoldButton.onClick.AddListener(() => Send("How can I earn more gold?", "gold"));
        _view.LevelButton.onClick.AddListener(() => Send("How can I level up?", "level"));
        _view.TopicsButton.onClick.AddListener(() =>
        {
            SetTopicsVisible(true);
            RefreshTranscript();
        });
        _view.SendButton.onClick.AddListener(() => Send(_input.text));
        _input.onSubmit.AddListener(SubmitFromKeyboard);
    }
}
