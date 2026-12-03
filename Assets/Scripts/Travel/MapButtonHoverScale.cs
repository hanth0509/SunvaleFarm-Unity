using SceneTransition;
using UnityEngine;
using UnityEngine.EventSystems;

public class MapButtonHoverScale : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        SceneTransitionManager.Instance.SwitchScene(SceneLocation.City);
    }
}
