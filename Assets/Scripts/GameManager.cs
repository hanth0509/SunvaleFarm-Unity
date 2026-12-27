using StateMachine.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utilities;
using SceneTransition;
using GameSave;
using GameDateTime;
using Inventory;
using Entity;
using System.Linq;

public class GameManager : Singleton<GameManager>
{
    [SerializeField] private PlayerStateMachine player;
    private bool _applicationQuitting;
    public PlayerStateMachine Player 
    { 
        get 
        {
            // Keep player reference available
            if (player == null)
            {
                GameObject go = GameObject.FindGameObjectWithTag(TagCollection.PLAYER_TAG);
                if(go != null)
                {
                    player = go.GetComponent<PlayerStateMachine>();
                }
            }
            return player;
        } 
    }

    [SerializeField] private TopDownCamera.TopDownCamera _topDownCamera;
    public TopDownCamera.TopDownCamera Camera
    {
        get
        {
            if(_topDownCamera == null)
            {
                //_topDownCamera = UnityEngine.Camera.main.GetComponent<TopDownCamera.TopDownCamera>();
                _topDownCamera = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<TopDownCamera.TopDownCamera>();
            }
            return _topDownCamera;
        }
    }

    public void MainMenu()
    {
        GameStateManager.Instance.StopRecordTime();
        SaveGameIfReady();
        SceneTransitionManager.Instance.DontEnablePlayer = true;
        SceneTransitionManager.Instance.SwitchScene(SceneLocation.MainMenu);
    }

    protected override void AwakeSingleton()
    {
        if (player == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag(TagCollection.PLAYER_TAG);
            if (go != null)
            {
                player = go.GetComponent<PlayerStateMachine>();
            }
        }

        if(_topDownCamera == null)
        {
            _topDownCamera = UnityEngine.Camera.main.GetComponent<TopDownCamera.TopDownCamera>();
        }
    }

    private void OnApplicationQuit()
    {
        _applicationQuitting = true;
        SaveGameIfReady();
    }

    private void OnDestroy()
    {
        if (!_applicationQuitting)
        {
            SaveGameIfReady();
        }
    }

    private void SaveGameIfReady()
    {
        if (Instance != this)
        {
            return;
        }

        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == nameof(SceneLocation.MainMenu) || sceneName == nameof(SceneLocation.Skin))
            return;

        var saveManager = GameSaveManager.Instance;
        var inventoryManager = InventoryManager.Instance;
        var timeManager = GameTimeManager.Instance;
        if (saveManager == null || GameStateManager.Instance == null ||
            inventoryManager == null || inventoryManager.ItemSlots == null ||
            timeManager == null || timeManager.GameTime == null)
        {
            return;
        }

        var currentPlayer = Player;
        if (currentPlayer == null || currentPlayer.PlayerStatus == null)
        {
            return;
        }

        GameSaveData saveData = saveManager.ExportSaveData();
        saveManager.Save(saveData, "SaveGame");
    }
}
