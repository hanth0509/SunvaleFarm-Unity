using System;
using Layer_lab._3D_Casual_Character;
using SceneTransition;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class BagOutfitPanel : MonoBehaviour
    {
        [Serializable]
        private class Slot
        {
            public PartsType type;
            public string label;
            public Image icon;
            public Image background;
            public TMP_Text itemLabel;
        }

        [SerializeField] private GameObject bag;
        [SerializeField] private Slot[] slots;

        private void OnEnable()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            var skin = player != null ? player.GetComponentInChildren<PlayerSkinController>() : null;
            var parts = skin != null ? skin.GetComponentsInChildren<Parts>() : Array.Empty<Parts>();

            foreach (var slot in slots)
            {
                var part = Array.Find(parts, candidate => candidate.PartsType == slot.type);
                int index = part == null ? -1 : part.parts.FindIndex(item => item.gameObject.activeSelf);
                bool equipped = index >= 0;

                slot.icon.color = equipped ? new Color32(255, 239, 196, 255) : new Color32(255, 255, 255, 105);
                slot.background.color = equipped ? new Color32(74, 124, 82, 235) : new Color32(46, 36, 20, 77);
                slot.itemLabel.color = equipped ? new Color32(255, 245, 223, 255) : new Color32(255, 245, 223, 160);
                slot.itemLabel.text = equipped ? $"{slot.label} {index + 1:D2}" : slot.label;
            }
        }

        public void ChangeOutfit()
        {
            var transition = SceneTransitionManager.Instance;
            if (transition != null && transition.TryOpenOutfitEditor(ReopenBag))
                bag.SetActive(false);
        }

        private void ReopenBag() => bag.SetActive(true);
    }
}
