using System.Collections.Generic;
using SceneTransition;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Layer_lab._3D_Casual_Character
{
    public class PartsUI : MonoBehaviour
    {
        [SerializeField] private ButtonParts button;
        [SerializeField] private Transform content;
        [SerializeField] private GameObject previewControls;
        [SerializeField] private Button previousPartButton;
        [SerializeField] private Button nextPartButton;
        [SerializeField] private TMP_Text selectedPartLabel;
        [SerializeField] private Color selectedCategoryColor = new Color32(118, 134, 70, 255);

        private readonly List<ButtonParts> _buttonParts = new();
        private ButtonParts _selectedParts;
        private Button _selectedCategory;
        private Color _previousCategoryColor;

        private void Awake()
        {
            if (previewControls == null)
            {
                return;
            }

            previewControls.SetActive(false);
            previousPartButton.onClick.AddListener(SelectPreviousPart);
            nextPartButton.onClick.AddListener(SelectNextPart);
        }

        public void Init()
        {
            var transition = SceneTransitionManager.Instance;
            bool editing = transition != null && transition.IsEditingOutfit;
            var availableParts = editing ? CharacterSkinController.Instance.GetOutfitParts() : FindObjectsByType<Parts>(FindObjectsSortMode.InstanceID);
            foreach (var parts in availableParts)
            {
                var buttonParts = Instantiate(button, content, false);
                _buttonParts.Add(buttonParts);
                buttonParts.SetButton(parts, editing);

                if (previewControls != null && buttonParts.TryGetComponent<Button>(out var category))
                {
                    string categoryName = parts.PartsType.ToString();
                    category.onClick.AddListener(() => SelectCategory(buttonParts, category, categoryName));
                }
            }
            button.gameObject.SetActive(false);
        }


        private void SelectCategory(ButtonParts parts, Button category, string categoryName)
        {
            if (_selectedCategory != category)
            {
                if (_selectedCategory != null)
                {
                    _selectedCategory.targetGraphic.color = _previousCategoryColor;
                }

                _previousCategoryColor = category.targetGraphic.color;
                category.targetGraphic.color = selectedCategoryColor;
                _selectedCategory = category;
            }

            _selectedParts = parts;
            selectedPartLabel.text = categoryName;
            previewControls.SetActive(true);
        }

        private void SelectPreviousPart()
        {
            _selectedParts?.OnClick_Previous();
        }

        private void SelectNextPart()
        {
            _selectedParts?.OnClick_Next();
        }

        public void SetAllRandom()
        {
            foreach (var t in _buttonParts) t.SetRandom();
        }

    }
}
