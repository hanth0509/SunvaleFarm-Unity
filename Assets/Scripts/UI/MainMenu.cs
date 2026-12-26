using SceneTransition;
using UnityEngine;
using DG.Tweening;
using System.Collections;
using UI;
using GameDateTime;
using Farming;
using Inventory;
using Inventory.UI;
using UI.GameSave;
using GameSave;
using UI.UIScreen;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Container")]
    [SerializeField] private CanvasGroup mainMenuContainer;
    [SerializeField] private CanvasGroup settingContainer;
    [SerializeField] private TextMeshProUGUI playLabel;

    [Header("Reset Target")]
    [SerializeField] private GameButton settingBackButton;

    [Header("Tween")]
    [SerializeField] private float tweenDuration = 0.15f;
    private static readonly Color MenuGreen = new Color32(53, 84, 58, 255);
    private GameObject _newGameConfirmation;

    private void Awake()
    {
        StartCoroutine(Initialize());
    }

    private IEnumerator Initialize()
    {
        yield return new WaitForEndOfFrame();
        settingContainer.gameObject.SetActive(false);
        if (GameSaveManager.Instance.SaveExist("SaveGame"))
        {
            playLabel.text = "Continue";
            CreateNewGameMenu();
        }
    }

    private void CreateNewGameMenu()
    {
        RectTransform menu = (RectTransform)mainMenuContainer.transform;
        RectTransform continueRect = playLabel.rectTransform;
        continueRect.anchoredPosition += Vector2.up * 44f;
        TextMeshProUGUI newGameLabel = CreateMenuLabel(menu, "New Game", playLabel.fontSize,
            playLabel.color, Vector2.zero, continueRect.sizeDelta);
        newGameLabel.fontSharedMaterial = playLabel.fontSharedMaterial;
        newGameLabel.gameObject.name = "New Game Button";
        newGameLabel.rectTransform.anchorMin = newGameLabel.rectTransform.anchorMax = new Vector2(0.5f, 0);
        newGameLabel.rectTransform.anchoredPosition = new Vector2(0, 116);
        newGameLabel.raycastTarget = true;
        Button newGame = newGameLabel.gameObject.AddComponent<Button>();
        newGame.targetGraphic = newGameLabel;
        newGame.transition = Selectable.Transition.None;
        newGame.navigation = new Navigation { mode = Navigation.Mode.None };

        Image overlay = new GameObject("New Game Confirmation", typeof(Image)).GetComponent<Image>();
        _newGameConfirmation = overlay.gameObject;
        overlay.transform.SetParent(menu, false);
        overlay.color = new Color(0, 0, 0, 0.55f);
        overlay.rectTransform.anchorMin = Vector2.zero;
        overlay.rectTransform.anchorMax = Vector2.one;
        overlay.rectTransform.offsetMin = overlay.rectTransform.offsetMax = Vector2.zero;

        Image panel = new GameObject("Confirmation Panel", typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(overlay.transform, false);
        panel.rectTransform.sizeDelta = new Vector2(640, 300);
        panel.color = new Color32(249, 239, 216, 255);
        CreateMenuLabel(panel.rectTransform, "Start a new game?", 42, MenuGreen,
            new Vector2(0, 87), new Vector2(560, 60));
        CreateMenuLabel(panel.rectTransform, "Starting over will replace your current save.", 28, MenuGreen,
            new Vector2(0, 15), new Vector2(540, 80));

        Button cancel = CreateButton(panel.rectTransform, "Cancel", new Vector2(-139, -90),
            new Vector2(230, 60), new Color32(226, 214, 185, 255), MenuGreen);
        Button confirm = CreateButton(panel.rectTransform, "New Game", new Vector2(139, -90),
            new Vector2(230, 60), MenuGreen, Color.white);
        cancel.onClick.AddListener(CloseNewGameConfirmation);
        // This UI preview leaves the saved game untouched.
        confirm.onClick.AddListener(CloseNewGameConfirmation);
        newGame.onClick.AddListener(() =>
        {
            _newGameConfirmation.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(cancel.gameObject);
        });
        _newGameConfirmation.SetActive(false);
    }

    private void CloseNewGameConfirmation()
    {
        _newGameConfirmation.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    private Button CreateButton(RectTransform parent, string label, Vector2 position, Vector2 size,
        Color background, Color textColor)
    {
        Button button = new GameObject(label + " Button", typeof(Image), typeof(Button)).GetComponent<Button>();
        RectTransform rect = (RectTransform)button.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = button.GetComponent<Image>();
        image.color = background;
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        CreateMenuLabel(rect, label, 32, textColor, Vector2.zero, size);
        return button;
    }

    private TextMeshProUGUI CreateMenuLabel(RectTransform parent, string label, float size, Color color,
        Vector2 position, Vector2 dimensions)
    {
        TextMeshProUGUI text = new GameObject("Label", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = dimensions;
        text.font = playLabel.font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = label;
        return text;
    }

    public void StartNewGame()
    {
        if (!GameSaveManager.Instance.SaveExist("SaveGame"))
        {
            SceneTransitionManager.Instance.SwitchScene(SceneLocation.Skin);
        }
        else
        {
            if (GameMenu.Instance != null)
            {
                GameMenu.Instance.EnableShortcuts();
            }

            GameMenu.Instance?.ToggleGameMenu(false);
            FadeScreenManager.Instance.Loading(true);
            GameManager.Instance?.Player?.Disable();
            
            // Load Game Save Data
            GameSaveData saveData = GameSaveManager.Instance.Load("SaveGame");

            // Load data
            // Load into inventory manager
            ItemSlot[] itemSlots = GameSaveManager.SerializeArray(saveData.items);
            ItemSlot holdingItemSlot = GameSaveManager.SerializeData(saveData.holdingSlot);


            InventoryManager.Instance.Load(itemSlots, holdingItemSlot);
            GameSaveManager.Instance.RestoreHomeStarterTools(saveData, itemSlots, holdingItemSlot);

            // Load farm
            if (saveData.farmSaveDatas != null)
                FarmLandSaveManager.Load(GameSaveManager.SerializeArray(saveData.farmSaveDatas));

            // Load Game Time
            GameTimeManager.Instance.Load(saveData.gameTime);
            GameStateManager.Instance.LoadRecordTime(saveData.playtime);

            // Load player status
            // GameManager.Instance.Player.PlayerStatus.Load(saveData.playerStatus);

            SceneTransitionManager.Instance.SetSceneLocation(SceneLocation.MainMenu);
            SceneTransitionManager.Instance.SwitchScene(SceneLocation.Home); // Always back to home after load a save
        }

    }

    public void OpenSetting()
    {
        settingContainer.gameObject.SetActive(true);
        settingContainer.alpha = 0f;
        settingContainer.DOFade(1f, tweenDuration).SetLink(settingContainer.gameObject);

        mainMenuContainer.alpha = 1f;
        mainMenuContainer.DOFade(0f, tweenDuration).SetLink(mainMenuContainer.gameObject).OnComplete(() =>
        {
            mainMenuContainer.gameObject.SetActive(false);
        });
    }

    public void CloseSetting()
    {
        settingContainer.alpha = 1f;
        settingContainer.DOFade(0f, tweenDuration).SetLink(settingContainer.gameObject).OnComplete(() => settingContainer.gameObject.SetActive(false));

        mainMenuContainer.gameObject.SetActive(true);
        mainMenuContainer.alpha = 0f;
        mainMenuContainer.DOFade(1f, tweenDuration).SetLink(mainMenuContainer.gameObject);
        settingBackButton?.ResetUI();
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
