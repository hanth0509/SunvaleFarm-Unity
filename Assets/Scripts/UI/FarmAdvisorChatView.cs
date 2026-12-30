using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class FarmAdvisorChatView : MonoBehaviour
{
    [SerializeField] private TMP_InputField question;
    [SerializeField] private TMP_Text farmStats;
    [SerializeField] private ScrollRect conversation;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button nextStepButton;
    [SerializeField] private Button plantingButton;
    [SerializeField] private Button goldButton;
    [SerializeField] private Button levelButton;
    [SerializeField] private Button topicsButton;
    [SerializeField] private GameObject quickCards;
    [SerializeField] private Button sendButton;
    [SerializeField] private TMP_Text advisorBubble;
    [SerializeField] private TMP_Text playerBubble;
    [SerializeField] private TMP_Text greetingBubble;
    [SerializeField] private Font bodyFont;

    public TMP_InputField Question => question;
    public TMP_Text FarmStats => farmStats;
    public ScrollRect Conversation => conversation;
    public Button CloseButton => closeButton;
    public Button NextStepButton => nextStepButton;
    public Button PlantingButton => plantingButton;
    public Button GoldButton => goldButton;
    public Button LevelButton => levelButton;
    public Button TopicsButton => topicsButton;
    public GameObject QuickCards => quickCards;
    public Button SendButton => sendButton;
    public TMP_Text AdvisorBubble => advisorBubble;
    public TMP_Text PlayerBubble => playerBubble;
    public TMP_Text GreetingBubble => greetingBubble;
    public Font BodyFont => bodyFont;
}
