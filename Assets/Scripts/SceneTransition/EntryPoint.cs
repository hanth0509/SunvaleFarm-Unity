using UnityEngine;
using Utilities;

namespace SceneTransition
{
    [RequireComponent(typeof(Collider))]
    public class EntryPoint : MonoBehaviour
    {
        [SerializeField] SceneLocation location;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(TagCollection.PLAYER_TAG))
            {
                SceneTransitionManager.Instance.SwitchScene(location);
            }
        }
    }

}