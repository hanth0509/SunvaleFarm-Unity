using Entity;
using GameDateTime;
using GameSave;
using Item;
using Layer_lab._3D_Casual_Character;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UI.GameSave;
using UI.UIScreen;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Utilities;
using Utilities.Audio;

namespace SceneTransition
{
    public class SceneTransitionManager : Singleton<SceneTransitionManager>
    {
        [Header("Scene Transition Manager")]
        [Tooltip("Ensure game is properly initialize every scene load")]
        [SerializeField] private GameInitializer gameInitializer;
        [SerializeField] private GameObject gameplayCanvas;
        [Tooltip("Which scene location belong to in this scene (Refer to scene name)")]
        [SerializeField] private SceneLocation _currentLocation = SceneLocation.Farm;
        public SceneLocation CurrentLocation { get { return _currentLocation; } }
        private List<GameObject> _holdingObjects = new();
        private AsyncOperation _operation;

        public delegate void SceneChangedHandler();
        public static event SceneChangedHandler OnSceneChanged;

        public List<GameObject> HoldingObjects { 
            get
            {
                return _holdingObjects;
            } 
        }
        public UnityEvent OnPlayerSpawn { get; set; } = new();

        /// <summary>
        /// Determine if scene transition to go to battle scene
        /// </summary>
        public bool Combat { get; set; } = false;
        public bool DontEnablePlayer { get; set; } = false;

        [Header("Indoor locations")]
        [SerializeField] private SceneLocation[] indoorLocations = { SceneLocation.Home };
        /// <summary>
        /// Check if player is currently indoor
        /// </summary>
        public bool Indoor
        {
            get
            {
                return indoorLocations.Contains(_currentLocation);
            }
        }

        /// <summary>
        /// Explictly set the scene location (Only use in load game function)
        /// </summary>
        /// <param name="scene"></param>
        public void SetSceneLocation(SceneLocation scene) => _currentLocation = scene;

        protected override void AwakeSingleton()
        {
            SceneManager.sceneLoaded += OnLocationLoad;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnLocationLoad;
        }

        /// <summary>
        /// Switch to the scene to the location available in the game
        /// </summary>
        /// <param name="location"></param>
        public void SwitchScene(SceneLocation location)
        {
            var gameUI = GameUIManager.Instance;
            if (gameUI != null)
            {
                string currentScene = SceneManager.GetActiveScene().name;
                bool preserveAdvisorHistory =
                    (currentScene == nameof(SceneLocation.Home) && location == SceneLocation.Farm) ||
                    (currentScene == nameof(SceneLocation.Farm) && location == SceneLocation.Home);
                gameUI.CloseAdvisorChatForSceneChange(preserveAdvisorHistory);
                gameUI.ClosePlayMenuImmediately();
            }

            var gameMenu = GameMenu.Instance;
            if (IsMenuScene(location) && gameMenu != null)
            {
                if (gameMenu.gameObject.activeInHierarchy)
                    gameMenu.ToggleGameMenu(false);
                gameMenu.DisableShortcuts();
            }

            if (loadingSlider != null)
                loadingSlider.value = 0;
            // In case there is any left over pickable item set to DontDestroy (Player hold before)
            // Need to destroy to prevent it stay change player switch scene
            PickableItem[] items = FindObjectsByType<PickableItem>(FindObjectsSortMode.InstanceID);
            foreach(PickableItem item in items)
            {
                Destroy(item.gameObject);
            }

            FadeScreenManager.Instance.FadePanel.FadeDuration = 0.5f;
            // Fade out transition
            FadeScreenManager.Instance.FadePanel.FadeOut(() =>
            {
                FadeScreenManager.Instance.Loading(true); // Scene loading start
                StartCoroutine(LoadSceneAsync(location.ToString())); // Start to load the scene after fade finish
            });

            if(!Combat && GameManager.Instance.Player != null)
                AddHoldObject(GameManager.Instance.Player.transform); // Add player instance to move it to other scene (DontDestroyObject)

            if(GameManager.Instance.Player != null)
                GameManager.Instance.Player.Disable();
        }

        private Scene outfitReturnScene;
        private Scene outfitScene;
        private Parts[] playerOutfitParts;
        private bool outfitClosing;
        private AudioListener outfitTransitionListener;

        public bool IsEditingOutfit => outfitReturnScene.IsValid();

        public bool TryOpenOutfitEditor(Action onReturn)
        {
            Scene current = SceneManager.GetActiveScene();
            string skin = nameof(SceneLocation.Skin);
            if (IsEditingOutfit || (current.name != nameof(SceneLocation.Home) && current.name != nameof(SceneLocation.Farm))
                || SceneManager.GetSceneByName(skin).isLoaded || !Application.CanStreamedLevelBeLoaded(skin))
                return false;

            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            var appearance = player != null ? player.GetComponentInChildren<PlayerSkinController>() : null;
            if (appearance == null)
                return false;

            playerOutfitParts = appearance.GetComponentsInChildren<Parts>();
            if (playerOutfitParts.Length == 0)
                return false;

            outfitReturnScene = current;
            StartCoroutine(EditOutfit(player.gameObject, onReturn));
            return true;
        }

        public void SetOutfitPreview(Parts[] preview)
        {
            if (IsEditingOutfit)
                CopyOutfit(playerOutfitParts, preview);
        }

        public void FinishOutfitEdit(Parts[] preview)
        {
            if (!IsEditingOutfit || !outfitScene.isLoaded || outfitClosing)
                return;

            if (preview != null)
                CopyOutfit(preview, playerOutfitParts);

            outfitClosing = true;
        }

        private static void CopyOutfit(Parts[] source, Parts[] destination)
        {
            foreach (var part in destination)
            {
                var corresponding = Array.Find(source, candidate => candidate.PartsType == part.PartsType);
                if (corresponding == null)
                    continue;

                int index = corresponding.parts.FindIndex(item => item.gameObject.activeSelf);
                if (index >= 0 && index < part.parts.Count || index == -1 && part.UseEmpty && corresponding.UseEmpty)
                    part.SetParts(index);
            }
        }

        private IEnumerator EditOutfit(GameObject player, Action onReturn)
        {
            var gameTime = GameTimeManager.Instance;
            bool previousPause = gameTime != null && gameTime.IsPaused;
            var gameMenu = GameMenu.Instance;
            bool restoreShortcuts = gameMenu != null && gameMenu.ShortcutsEnabled;
            var screen = FadeScreenManager.Instance;

            // Hand off audio before disabling or loading either camera.
            var suspendedAudio = new List<Behaviour>();
            SuspendBehaviours(FindObjectsByType<AudioListener>(FindObjectsSortMode.None), suspendedAudio);
            outfitTransitionListener = gameObject.AddComponent<AudioListener>();
            var suspendedRoots = new List<GameObject>();
            foreach (var root in outfitReturnScene.GetRootGameObjects())
            {
                if (!root.activeSelf || root == transform.root.gameObject)
                    continue;

                suspendedRoots.Add(root);
                root.SetActive(false);
            }
            bool restorePlayer = player.activeInHierarchy;
            if (restorePlayer)
                player.SetActive(false);

            var suspendedUI = new List<Behaviour>();
            SuspendBehaviours(transform.GetComponentsInChildren<Canvas>(), suspendedUI);
            SuspendBehaviours(transform.GetComponentsInChildren<GraphicRaycaster>(), suspendedUI);
            SuspendBehaviours(FindObjectsByType<EventSystem>(FindObjectsSortMode.None), suspendedUI);

            if (restoreShortcuts)
                gameMenu.DisableShortcuts();
            if (gameTime != null)
                gameTime.PauseTime(true);

            if (screen != null)
                screen.Loading(true);
            loadingSlider.value = 0;
            var load = SceneManager.LoadSceneAsync(nameof(SceneLocation.Skin), LoadSceneMode.Additive);
            if (load != null)
            {
                while (!load.isDone)
                {
                    loadingSlider.value = Mathf.Clamp01(load.progress / 0.9f);
                    yield return null;
                }
            }

            if (screen != null)
                screen.Loading(false);
            if (outfitScene.isLoaded && UIControl.Instance != null)
                yield return new WaitUntil(() => outfitClosing || !outfitScene.isLoaded);
            else
                Debug.LogWarning("The outfit editor could not open Skin.");

            if (outfitScene.isLoaded)
            {
                if (UIControl.Instance != null)
                    UIControl.Instance.SetSceneAudio(false);
                outfitTransitionListener.enabled = true;
                SceneManager.SetActiveScene(outfitReturnScene);
                var unload = SceneManager.UnloadSceneAsync(outfitScene);
                if (unload != null)
                    yield return unload;
            }

            foreach (var root in suspendedRoots)
                if (root != null)
                    root.SetActive(true);
            if (restorePlayer && player != null)
                player.SetActive(true);
            foreach (var behaviour in suspendedUI)
                if (behaviour != null)
                    behaviour.enabled = true;
            if (restoreShortcuts && gameMenu != null)
                gameMenu.EnableShortcuts();
            if (gameTime != null)
                gameTime.PauseTime(previousPause);

            outfitTransitionListener.enabled = false;
            Destroy(outfitTransitionListener);
            outfitTransitionListener = null;
            foreach (var listener in suspendedAudio)
                if (listener != null)
                    listener.enabled = true;
            outfitScene = default;
            outfitReturnScene = default;
            playerOutfitParts = null;
            outfitClosing = false;
            onReturn?.Invoke();
        }

        private static void SuspendBehaviours(Behaviour[] behaviours, List<Behaviour> suspended)
        {
            foreach (var behaviour in behaviours)
            {
                if (!behaviour.enabled)
                    continue;

                behaviour.enabled = false;
                suspended.Add(behaviour);
            }
        }

        [SerializeField] private Slider loadingSlider;

        IEnumerator LoadSceneAsync(string sceneName)
        {
            _operation = SceneManager.LoadSceneAsync(sceneName);
            _operation.allowSceneActivation = true;
            while (!_operation.isDone)
            {
                float progress = Mathf.Clamp01(_operation.progress / 0.9f);
                if (loadingSlider != null)
                    loadingSlider.value = progress;
                // if(loadingSlider.value == 1){
                //     FadeScreenManager.Instance.FadePanel.FadeOutIn(()=>{
                //         FadeScreenManager.Instance.Loading(false);
                //     });
                // }
                yield return null;
            }
        }

        /// <summary>
        /// Make the object as dont destroy as assign it sa child of the transition manager and detach it after scene is loaded
        /// </summary>
        /// <param name="tr"></param>
        public void AddHoldObject(Transform tr)
        {
            tr.parent = transform;
            if (!_holdingObjects.Contains(tr.gameObject))
                _holdingObjects.Add(tr.gameObject);
        }

        private static bool IsMenuScene(SceneLocation location) =>
            location == SceneLocation.MainMenu || location == SceneLocation.Skin;

        public void OnLocationLoad(Scene scene, LoadSceneMode mode)
        {
            if (IsEditingOutfit && mode == LoadSceneMode.Additive && scene.name == nameof(SceneLocation.Skin))
            {
                outfitScene = scene;
                SceneManager.SetActiveScene(scene);
                if (UIControl.Instance != null)
                {
                    if (outfitTransitionListener != null)
                        outfitTransitionListener.enabled = false;
                    UIControl.Instance.SetSceneAudio(true);
                }
                return;
            }

            if(GameStateManager.Instance != null)
            {
                GameStateManager.Instance.Ensure();
            }

            if (!Combat)
            {
                if (gameInitializer != null)
                    gameInitializer.Ensure(); // To ensure game initialize properly
            }

            // Fade screen on start
            if (FadeScreenManager.Instance.FadePanel.FadeOnStart)
            {
                FadeScreenManager.Instance.FadePanel.FadeDuration = 0.5f;
                FadeScreenManager.Instance.FadePanel.OnStart.AddListener(() => FadeScreenManager.Instance.Loading(false)); // Scene loading start
                FadeScreenManager.Instance.FadePanel.FadeIn(() => {
                    if (GameTimeManager.Instance != null)
                        GameTimeManager.Instance.LoadSunTransform();
                });
            }

            // Change BGM
            if (BGMPlayer.Instance != null && BGMPlayer.Instance.BGMData != null)
            {
                AudioManager.Instance.PlayMusic(BGMPlayer.Instance.BGMData, BGMPlayer.Instance.Fade);
            }

            // Load scene location
            SceneLocation oldLocation = _currentLocation;
            SceneLocation location = (SceneLocation)Enum.Parse(typeof(SceneLocation), scene.name);
            bool inMenu = IsMenuScene(location);
            GameUIManager.Instance?.CloseTutorial();
            if (gameplayCanvas != null)
                gameplayCanvas.SetActive(!inMenu);

            var gameplayPlayer = GameManager.Instance?.Player;
            if (gameplayPlayer != null)
                gameplayPlayer.SetGameplayHudVisible(!inMenu);

            if (inMenu)
            {
                GameMenu.Instance?.DisableShortcuts();
                if (gameplayPlayer != null)
                    gameplayPlayer.Disable();
                _currentLocation = location;
                Combat = false;
                DontEnablePlayer = false;
                return;
            }

            GameMenu.Instance?.EnableShortcuts();
            if (location == SceneLocation.Farm && GameSaveManager.Instance != null)
                GameSaveManager.Instance.CompleteHomeStarterTutorialOnFarmArrival();

            if (oldLocation == location) return; // If location same then no need to do anything

            Transform startPoint = null;
            if (StartLocationManager.Instance != null)
            {
                startPoint = StartLocationManager.Instance.GetTransform(oldLocation);
                OnSceneChanged?.Invoke();
            }

            // Change player position unload it
            if (startPoint != null)
            {
                for (int i = 0; i < _holdingObjects.Count; i++)
                {
                    if (_holdingObjects[i] == null || _holdingObjects[i].transform == null)
                    {
                        continue;
                    }
                    //Debug.Log("Transform: " + _holdingObjects[i].transform.position + " Old Location: " + oldLocation.ToString() + " Start Pos: " + startPoint.position);
                    _holdingObjects[i].transform.position = startPoint.position;
                    _holdingObjects[i].transform.rotation = startPoint.rotation;
                    _holdingObjects[i].transform.parent = null;
                }
            }

            _holdingObjects.Clear();

            if (!Combat)
            {
                if (GameStateManager.Instance.HasTempSceneData)
                {

                    TempSceneData data = GameStateManager.Instance.LoadTempData();
                    var player = gameInitializer.SpawnPlayer(data.playerPosition);
                    player.Disable();
                    player.GetComponent<PlayerStatus>().Load(data.playerStatus);


                    GameStateManager.Instance.HasTempSceneData = false;
                }

                // Set Camera
                if(GameManager.Instance.Camera != null)
                    GameManager.Instance.Camera.UpdateTargetAndInitialize(GameManager.Instance.Player.transform); // Set Camera, TODO: Dont run this if enter to combat scene
                // Set Game time
                if (GameTimeManager.Instance != null)
                {
                    if(!DontEnablePlayer)
                        StartCoroutine(EnablePlayer());
                }

                if (!GameUIManager.Instance.TimePanelActiveSelf)
                {
                    GameUIManager.Instance.DisableMenu(false);
                }
            }

            _currentLocation = location;

            if (GameTimeManager.Instance != null)
                GameTimeManager.Instance.LoadSunTransform(); // Update sun transform

            Combat = false;
            DontEnablePlayer = false;
        }

        /// <summary>
        /// Enable player back to control
        /// </summary>
        /// <returns></returns>
        private IEnumerator EnablePlayer()
        {
            yield return new WaitForSeconds(0.1f);
            GameManager.Instance.Player.Enable();
            GameUIManager.Instance.UpdatePlayerStatusUI(GameManager.Instance.Player.PlayerStatus);
            //Debug.Log("Player Pos: " + GameManager.Instance.Player.transform.position);
        }

    }
}
