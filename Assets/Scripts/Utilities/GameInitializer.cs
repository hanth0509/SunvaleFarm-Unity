using SceneTransition;
using StateMachine.Player;
using UI.GameSave;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Utilities
{
    public class GameInitializer : MonoBehaviour
    {
        [SerializeField] private SceneLocation defaultScene = SceneLocation.Home;

        [Header("Initialize Objects")]
        [Header("UI")]
        [SerializeField] private GameMenu gameMenu;
        [SerializeField] private GameObject playerInvent;

        [Header("OTher")]
        [SerializeField] private PlayerStateMachine player;
        [SerializeField] private EventSystem eventSystem;

        private void Start()
        {
            if(gameMenu != null && !gameMenu.gameObject.activeSelf)
            {
                gameMenu.gameObject.SetActive(true);

                // Audio
                AudioSetting[] audioSettins = gameMenu.gameObject.GetComponentsInChildren<AudioSetting>();
                foreach(AudioSetting audioSetting in audioSettins)
                {
                    audioSetting.InitializeVolume();
                }
            }

            if (playerInvent != null)
            {
                playerInvent.SetActive(true);
                playerInvent.SetActive(false);
            }

            // Spawn player to the scene
            if (player != null && GameManager.Instance.Player == null)
            {
                Transform spawnPos = StartLocationManager.Instance.GetTransform(defaultScene);
                Instantiate(player, spawnPos.position, spawnPos.rotation);
                GameManager.Instance.Camera.UpdateTargetAndInitialize(GameManager.Instance.Player.transform);

                SceneTransitionManager.Instance.OnPlayerSpawn?.Invoke();
                SceneTransitionManager.Instance.OnPlayerSpawn.RemoveAllListeners();
            }

            // Incase
            Ensure();
        }

        /// <summary>
        /// Ensure everything is properly initialize
        /// </summary>
        public void Ensure()
        {
            if (eventSystem != null && GameObject.FindFirstObjectByType<EventSystem>() == null)
            {
                Instantiate(eventSystem, Vector3.zero, Quaternion.identity);
            }
        }

        public PlayerStateMachine SpawnPlayer(Vector3 position)
        {
            if (player != null && GameManager.Instance.Player == null)
            {
                return Instantiate(player, position, Quaternion.identity);
                //GameManager.Instance.Camera.UpdateTargetAndInitialize(GameManager.Instance.Player.transform);
            }

            return null;
        }
    }

}