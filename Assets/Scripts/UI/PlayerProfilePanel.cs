using GameDateTime;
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
    [SerializeField] private TMP_Text balance;
    [SerializeField] private TMP_Text date;
    [SerializeField] private TMP_Text clock;

    public void Show()
    {
        transform.SetAsLastSibling();
        Refresh();
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    private void OnEnable() => SceneManager.activeSceneChanged += CloseOnSceneChange;
    private void OnDisable() => SceneManager.activeSceneChanged -= CloseOnSceneChange;
    private void LateUpdate() => Refresh();
    private void CloseOnSceneChange(Scene previous, Scene next) => gameObject.SetActive(false);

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
        playerLevel.text = status != null ? $"Lv. {status.Level}" : "";
        balance.text = CurrencyManager.Instance != null ? CurrencyManager.Instance.GetBalance().ToString() : "";
        var time = GameTimeManager.Instance != null ? GameTimeManager.Instance.GameTime : null;
        date.text = time != null ? $"{time.CurrentSeason} {time.Day}" : "";
        clock.text = time != null ? time.TimeString() : "";
    }
}
