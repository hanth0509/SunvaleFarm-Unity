using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MapUIManager : MonoBehaviour
{
    [Header("UI Elements for each map area")]
    public RectTransform farmUI;
    public RectTransform cityUI;
    public RectTransform agencyUI;
    public RectTransform campUI;

    public GameObject point;

    void Start()
    {
        UpdateUIBasedOnScene();
    }

    void UpdateUIBasedOnScene()
    {
        string currentScene = SceneManager.GetActiveScene().name;


        // Highlight the correct one based on scene name
        switch (currentScene)
        {
            case "Farm":
                SetCurrentPoint(farmUI.gameObject);
                break;
            case "City":
                SetCurrentPoint(cityUI.gameObject);
                break;
            case "Agency":
                SetCurrentPoint(agencyUI.gameObject);
                break;
            case "Camp":
                SetCurrentPoint(campUI.gameObject);
                break;
            default:
                Debug.LogWarning("Unknown scene: " + currentScene);
                break;
        }
    }

    void SetCurrentPoint(GameObject gameObject)
    {
        point.SetActive(true);
        Vector3 startPos = gameObject.transform.localPosition + Vector3.up * 140f;
        point.transform.localPosition = startPos;

        point.transform.DOKill();

        point.transform
            .DOLocalMoveY(startPos.y + 20f, 0.5f)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }
}
