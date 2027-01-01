using Farming;
using Interactable;
using Item;
using UnityEngine;

namespace Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Valid maximum distance for the ray cast to happen")]
        [SerializeField] private float maxInteractionRay = 1f;

        public bool Selecting { get; private set; }

        #region Item Interaction
        private IInteractable _selectedInteractable;
        public IInteractable SelectedtInteractable { get { return _selectedInteractable; } }

        private bool _pausing = false;
        #endregion
        private void Update()
        {
            if (_pausing) return;

            RaycastHit hit;
            if(Physics.Raycast(transform.position, Vector3.down, out hit, maxInteractionRay))
            {
                OnInteractableHit(hit);
            }
            else
            {
                Deselect();
            }
        }

        public void Enable()
        {
            _pausing = false;
        }
        public void Disable()
        {
            _pausing = true;
            Deselect();
        }

        private void OnInteractableHit(RaycastHit hit)
        {
            Collider collider = hit.collider; // Get the collider reference

            // A crop model may have its own collider, but the whole plot is the target.
            if (collider.GetComponentInParent<Crop>() is Crop crop && crop.Plot != null)
            {
                OnSelectInteractable(crop.Plot);
                Selecting = true;
                return;
            }

            // Hitting a interactable object
            if (collider.TryGetComponent(out IInteractable interactable))
            {
                OnSelectInteractable(interactable);
                Selecting = true;
            }
            else // Not hitting anything valid item
            {
                Deselect();
            }
        }

        private void Deselect()
        {
            if (_selectedInteractable != null)
            {
                _selectedInteractable.OnSelect(false);
                _selectedInteractable = null;
            }

            Selecting = false;
        }

        private void OnSelectInteractable(IInteractable interactable)
        {
            // If its not null, deselect the previous interactable
            if (_selectedInteractable != null)
            {
                _selectedInteractable.OnSelect(false);
            }

            _selectedInteractable = interactable;
            _selectedInteractable.OnSelect(true);
        }
    }
}
