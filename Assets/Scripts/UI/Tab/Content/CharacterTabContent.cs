using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

namespace UI.Tab.Content
{
    public class CharacterTabContent : TabContent
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private GameObject content;

        [Header("Tween")]
        [SerializeField] private float tweenDuration = 0.15f;
        // Retain the serialized offset for existing prefabs.
#pragma warning disable CS0414
        [SerializeField] private float tweenDistance = -40f;
#pragma warning restore CS0414
        [SerializeField] private float titleTweenDistance = 100f;

        [SerializeField] private Vector3[] _originalPositions;
        [SerializeField] private CanvasGroup[] _canvasGroups;

        [Header("Details")]
        [Header("HP")]
        [SerializeField] private ProgressBar hpBar;
        [SerializeField] private TextMeshProUGUI hpText;
        [Header("Stamina")]
        [SerializeField] private ProgressBar staminaBar;
        [SerializeField] private TextMeshProUGUI staminaText;
        [Header("Playtime")]
        [SerializeField] private TextMeshProUGUI playtimeText;

        private void Awake()
        {
            //if(_originalPositions == null || _originalPositions.Length == 0)
            //{
                _originalPositions = new Vector3[3];
                _originalPositions[2] = titleText.transform.localPosition; // 2 => Title text
            //}

            _canvasGroups = new CanvasGroup[4];
            _canvasGroups[2] = titleText.GetComponent<CanvasGroup>();
            _canvasGroups[3] = content.GetComponent<CanvasGroup>();
        }

        private void Update()
        {
            playtimeText.text = "Playtime: " + GameStateManager.Instance.PlayTimeString;
        }

        public override void Open()
        {
            base.Open();
            titleText.transform.localPosition = new Vector3(_originalPositions[2].x, _originalPositions[2].y + titleTweenDistance, _originalPositions[2].z);

            titleText.transform.DOLocalMove(_originalPositions[2], tweenDuration);

            _canvasGroups[0].alpha = 0f;
            _canvasGroups[1].alpha = 0f;
            _canvasGroups[2].alpha = 0f;
            _canvasGroups[3].alpha = 0f;
            _canvasGroups[0].DOFade(1f, tweenDuration).SetLink(_canvasGroups[0].gameObject);
            _canvasGroups[1].DOFade(1f, tweenDuration).SetLink(_canvasGroups[1].gameObject);
            _canvasGroups[2].DOFade(1f, tweenDuration).SetLink(_canvasGroups[2].gameObject);
            _canvasGroups[3].DOFade(1f, tweenDuration).SetLink(_canvasGroups[3].gameObject);

            staminaText.text = "Stamina: " + GameManager.Instance.Player.PlayerStatus.Stamina + "/" + GameManager.Instance.Player.PlayerStatus.MaxStamina;
            staminaBar.UpdateValues(0, GameManager.Instance.Player.PlayerStatus.MaxStamina);
            staminaBar.UpdateValue(GameManager.Instance.Player.PlayerStatus.Stamina);
        }

        public override void Close()
        {
            titleText.transform.DOLocalMove(new Vector3(_originalPositions[2].x, _originalPositions[2].y + titleTweenDistance, _originalPositions[2].z), tweenDuration);

            _canvasGroups[0].alpha = 1f;
            _canvasGroups[1].alpha = 1f;
            _canvasGroups[2].alpha = 1f;
            _canvasGroups[3].alpha = 1f;
            _canvasGroups[0].DOFade(0f, tweenDuration).SetLink(_canvasGroups[0].gameObject).OnComplete(() =>
            {
                base.Close();
            });
            _canvasGroups[1].DOFade(0f, tweenDuration).SetLink(_canvasGroups[1].gameObject);
            _canvasGroups[2].DOFade(0f, tweenDuration).SetLink(_canvasGroups[2].gameObject);
            _canvasGroups[3].DOFade(0f, tweenDuration).SetLink(_canvasGroups[3].gameObject);
        }
    }

}