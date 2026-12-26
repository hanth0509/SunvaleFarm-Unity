using SceneTransition;
using StateMachine.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsPlayerLock : MonoBehaviour
{
    private PlayerStateMachine _player;

    private void OnEnable()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != nameof(SceneLocation.Home) && sceneName != nameof(SceneLocation.Farm))
            return;

        _player = GameManager.Instance?.Player;
        if (_player == null)
            return;

        _player.AcquireMenuLock();
    }

    private void OnDisable()
    {
        if (_player != null)
            _player.ReleaseMenuLock();

        _player = null;
    }
}
