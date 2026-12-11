using GameDateTime;
using SceneTransition;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PlayerProfilePanel : MonoBehaviour
{
    [SerializeField] private TMP_Text hudName;
    [SerializeField] private Image hudAvatar;
    [SerializeField] private Image avatar;
    [SerializeField] private TMP_Text playerName;
    [SerializeField] private TMP_Text playerLevel;
    [SerializeField] private TMP_Text experienceProgress;
    [SerializeField] private TMP_Text balance;
    [SerializeField] private TMP_Text date;
    [SerializeField] private TMP_Text clock;
    [SerializeField] private Image inventoryAvatar;
    [SerializeField] private GameObject editorPanel;
    [SerializeField] private GameObject avatarPage;
    [SerializeField] private GameObject namePage;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_Text nameError;
    [SerializeField] private Image[] avatarChoices;

    private const string AvatarKey = "Sunvale.ProfileAvatar";
    private int selectedAvatar;

    public void RestoreAvatar()
    {
        string savedAvatar = PlayerPrefs.GetString(AvatarKey);
        foreach (var choice in avatarChoices)
        {
            if (choice.sprite.name != savedAvatar)
                continue;

            ApplyAvatar(choice.sprite);
            return;
        }
    }

    public void EditAvatar()
    {
        selectedAvatar = 0;
        for (int i = 0; i < avatarChoices.Length; i++)
        {
            if (avatarChoices[i].sprite == hudAvatar.overrideSprite)
                selectedAvatar = i;
        }

        namePage.SetActive(false);
        avatarPage.SetActive(true);
        editorPanel.SetActive(true);
        SelectAvatar(selectedAvatar);
    }

    public void SelectAvatar(int index)
    {
        if (index < 0 || index >= avatarChoices.Length)
            return;

        selectedAvatar = index;
        for (int i = 0; i < avatarChoices.Length; i++)
        {
            var tile = avatarChoices[i].GetComponentInParent<Button>().targetGraphic;
            tile.color = i == index ? new Color32(183, 216, 179, 255) : new Color32(248, 236, 214, 255);
        }
    }

    public void EditName()
    {
        avatarPage.SetActive(false);
        namePage.SetActive(true);
        nameInput.SetTextWithoutNotify(hudName.text);
        nameError.text = "";
        editorPanel.SetActive(true);
        nameInput.Select();
        nameInput.ActivateInputField();
    }

    public void SaveProfileEdit()
    {
        if (avatarPage.activeSelf)
        {
            Sprite chosen = avatarChoices[selectedAvatar].sprite;
            ApplyAvatar(chosen);
            PlayerPrefs.SetString(AvatarKey, chosen.name);
        }
        else
        {
            string name = nameInput.text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                nameError.text = "Enter a name.";
                nameInput.ActivateInputField();
                return;
            }

            GameUIManager.Instance.SetPlayerName(name);
            PlayerPrefs.SetString("PlayerName", name);
        }

        PlayerPrefs.Save();
        Refresh();
        CancelProfileEdit();
    }

    public void CancelProfileEdit()
    {
        nameInput.DeactivateInputField();
        editorPanel.SetActive(false);
    }

    private void ApplyAvatar(Sprite chosen)
    {
        hudAvatar.sprite = chosen;
        inventoryAvatar.sprite = chosen;
    }

    public void ChangeOutfit()
    {
        var transition = SceneTransitionManager.Instance;
        if (transition != null && transition.TryOpenOutfitEditor(Show))
            Hide();
    }

    public void Show()
    {
        transform.SetAsLastSibling();
        Refresh();
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        CancelProfileEdit();
        gameObject.SetActive(false);
    }

    private void OnEnable() => SceneManager.activeSceneChanged += CloseOnSceneChange;
    private void OnDisable() => SceneManager.activeSceneChanged -= CloseOnSceneChange;
    private void LateUpdate() => Refresh();
    private void CloseOnSceneChange(Scene previous, Scene next) => Hide();

    private void Refresh()
    {
        if (hudAvatar != null)
        {
            avatar.sprite = hudAvatar.overrideSprite;
            avatar.color = hudAvatar.color;
            avatar.enabled = avatar.sprite != null;
        }
        else
        {
            avatar.enabled = false;
        }

        playerName.text = hudName != null ? hudName.text : PlayerPrefs.GetString("PlayerName");
        var status = GameManager.Instance != null && GameManager.Instance.Player != null
            ? GameManager.Instance.Player.PlayerStatus
            : null;
        var progression = status != null ? status.GetExperienceProgress() : default;
        playerLevel.text = status != null ? $"Lv. {progression.Level}" : "";
        if (experienceProgress != null)
            experienceProgress.text = status != null ? $"{progression.CurrentXp}/{progression.RequiredXp} XP" : "";
        balance.text = CurrencyManager.Instance != null ? CurrencyManager.Instance.GetBalance().ToString() : "";
        var time = GameTimeManager.Instance != null ? GameTimeManager.Instance.GameTime : null;
        date.text = time != null ? $"Day {time.Day} of {time.CurrentSeason}" : "";
        clock.text = time != null ? time.TimeString() : "";
    }
}
