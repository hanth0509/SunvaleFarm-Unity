using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MapMinimap
{
    /// <summary>
    /// UI that displays the map
    /// </summary>

    public class MapUI : UIPanel
    {
        public float map_zoom = 0.5f;
        [SerializeField] private RectTransform mapFrame;
        [SerializeField] private Sprite homeCloseSprite;
        private Vector2 defaultMapFrameSize;
        private Image outerBackground;
        private Image mapBackground;
        private Color defaultOuterColor;
        private Color defaultMapColor;
        private RectMask2D homeMapMask;
        private Image homeBackdrop;
        private Image closeBackground;
        private Image closeIcon;
        private Image closeBorder;
        private Sprite defaultCloseSprite;
        private Color defaultCloseColor;

        public UnityAction<Vector2> onClick; //Vector2 is the map position -1 to 1

        private MapViewer viewer;
        private Canvas canvas;

        private static MapUI _instance;

        protected override void Awake()
        {
            base.Awake();
            _instance = this;
            canvas = GetComponent<Canvas>();
            viewer = GetComponentInChildren<MapViewer>();
            if (mapFrame != null)
            {
                defaultMapFrameSize = mapFrame.sizeDelta;
                outerBackground = mapFrame.parent.Find("Bg")?.GetComponent<Image>();
                Transform close = mapFrame.parent.Find("Button_Close");
                if (close != null)
                {
                    closeBackground = close.Find("Bg")?.GetComponent<Image>();
                    closeIcon = close.Find("Icon")?.GetComponent<Image>();
                    closeBorder = close.Find("Border")?.GetComponent<Image>();
                    if (closeBackground != null)
                    {
                        defaultCloseSprite = closeBackground.sprite;
                        defaultCloseColor = closeBackground.color;
                    }
                }
                if (outerBackground != null)
                    defaultOuterColor = outerBackground.color;
            }
            if (viewer != null)
            {
                mapBackground = viewer.transform.Find("Black")?.GetComponent<Image>();
                if (mapBackground != null)
                    defaultMapColor = mapBackground.color;
            }

            Hide(true);
        }

        protected override void Start()
        {
            base.Start();

            if (canvas.worldCamera == null)
                canvas.worldCamera = Camera.main;

            if (viewer != null)
                viewer.onClick += (Vector2 pos) => { if (onClick != null) onClick.Invoke(pos); };

            MapManager manager = MapManager.Get();
            if (manager == null)
            {
                Debug.LogError("There are no MapManager in the scene, make sure to add the prefab to the scene!");
                gameObject.SetActive(false);
            }
        }

        protected override void Update()
        {
            base.Update();

            if (IsVisible())
            {
                MapControls controls = MapControls.Get();

                //Cancel
                if (controls.IsPressCancel())
                    Hide();

            }
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            string sceneName = SceneManager.GetActiveScene().name;
            bool home = sceneName == "Home";
            bool useSunvaleStyle = home || sceneName == "Farm";
            if (useSunvaleStyle && homeBackdrop == null)
            {
                var backdrop = new GameObject("Sunvale Map Backdrop", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)backdrop.transform;
                rect.SetParent(transform, false);
                rect.SetAsFirstSibling();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                homeBackdrop = backdrop.GetComponent<Image>();
                homeBackdrop.color = new Color32(82, 110, 73, 255);
            }
            if (homeBackdrop != null)
                homeBackdrop.gameObject.SetActive(useSunvaleStyle);
            if (homeCloseSprite != null && closeBackground != null)
            {
                closeBackground.sprite = useSunvaleStyle ? homeCloseSprite : defaultCloseSprite;
                closeBackground.color = useSunvaleStyle ? Color.white : defaultCloseColor;
                if (closeIcon != null)
                    closeIcon.enabled = !useSunvaleStyle;
                if (closeBorder != null)
                    closeBorder.enabled = !useSunvaleStyle;
            }
            if (outerBackground != null)
                outerBackground.color = useSunvaleStyle ? new Color32(82, 110, 73, 255) : defaultOuterColor;
            if (mapBackground != null)
                mapBackground.color = useSunvaleStyle ? new Color32(248, 241, 223, 255) : defaultMapColor;

            if (mapFrame != null)
                mapFrame.sizeDelta = defaultMapFrameSize;
            bool farm = sceneName == "Farm";
            viewer.RefreshMap(map_zoom, fitZoneOnOpen: true, mapFrame: mapFrame, compactFrame: home,
                coverFrame: farm && mapFrame != null);
            if (useSunvaleStyle && mapFrame != null && viewer.FitsFullMap)
            {
                if (homeMapMask == null)
                    homeMapMask = viewer.gameObject.AddComponent<RectMask2D>();
                Vector2 opening = Vector2.Scale(mapFrame.rect.size, new Vector2(1796f / 1920f, 956f / 1080f));
                Vector2 inset = Vector2.Max(Vector2.zero, (viewer.GetRect().rect.size - opening) / 2f);
                homeMapMask.padding = new Vector4(inset.x, inset.y, inset.x, inset.y);
                homeMapMask.enabled = true;
            }
            else if (homeMapMask != null)
            {
                homeMapMask.enabled = false;
            }
        }

        public MapViewer GetViewer()
        {
            return viewer;
        }

        public static MapUI Get()
        {
            return _instance;
        }
    }

}
