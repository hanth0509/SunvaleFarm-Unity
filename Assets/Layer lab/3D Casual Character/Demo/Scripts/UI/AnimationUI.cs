using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Layer_lab._3D_Casual_Character
{
    public class AnimationUI : MonoBehaviour
    {
        [SerializeField] public TMP_Text textAnimationName;
        [SerializeField] private AnimationClip[] animDance;
        [SerializeField] private AnimationClip[] animIdle;
        [SerializeField] private AnimationClip[] animReaction;
        [SerializeField] private AnimationClip[] animInteraction;
        [SerializeField] private AnimationClip[] animEmoji;
        [SerializeField] private AnimationClip[] animAction;

        [SerializeField] private ButtonAnimation button;
        [SerializeField] private Transform content;

        [SerializeField] private Sprite[] spriteIcons;
        [SerializeField] private bool highlightSelection;
        [SerializeField] private bool useFriendlyNames;
        [SerializeField] private Color selectedAnimationColor = new Color32(129, 87, 56, 255);

        private Button _selectedButton;
        private Color _unselectedButtonColor;


        public void Init()
        {
            textAnimationName.text = GetAnimationLabel("Stand_Idle1");
            SpawnAnimationButton(animIdle, "idle");
            SpawnAnimationButton(animAction, "action");
            SpawnAnimationButton(animReaction, "reaction");
            SpawnAnimationButton(animInteraction, "interaction");
            SpawnAnimationButton(animEmoji, "emotion");
            SpawnAnimationButton(animDance, "dance");
            
            button.gameObject.SetActive(false);
        }


        private Sprite GetSprite(string name)
        {
            foreach (var sprite in spriteIcons)
            {
                if (sprite.name.Contains(name))
                {
                    return sprite;
                }
            }

            return null;
        }
    
        public void SpawnAnimationButton(AnimationClip[] animationClips, string name)
        {
            for (var i = 0; i < animationClips.Length; i++)
            {
                var buttonAnimation = Instantiate(button, content, false);
                var clip = animationClips[i];
                string label = GetAnimationLabel(clip.name);
                buttonAnimation.SetButton(clip, GetSprite(name), label);

                if (highlightSelection && buttonAnimation.TryGetComponent<Button>(out var animationButton))
                {
                    animationButton.onClick.AddListener(() => HighlightAnimation(animationButton));
                    if (_selectedButton == null && label == textAnimationName.text)
                    {
                        HighlightAnimation(animationButton);
                    }
                }
            }
        }

        private string GetAnimationLabel(string clipName)
        {
            if (!useFriendlyNames)
            {
                return clipName;
            }

            var label = Regex.Replace(clipName, @"^(Action|Reaction|Interaction|Emoji|Emotion)[_ -]+", "",
                RegexOptions.IgnoreCase);
            label = Regex.Replace(label, @"^Stand[_ -]*Idle", "Idle Pose", RegexOptions.IgnoreCase);
            label = Regex.Replace(label, @"[_-]+", " ");
            label = Regex.Replace(label, @"(?<=[a-z])(?=[A-Z])|(?<=[A-Za-z])(?=\d)", " ").Trim();

            return label switch
            {
                "Idle Pose 1" => "Idle",
                "Hi" => "Wave",
                "Pickup" => "Pick Up",
                "Item Put" => "Put Item Down",
                _ => label
            };
        }

        private void HighlightAnimation(Button animationButton)
        {
            if (_selectedButton == animationButton)
            {
                return;
            }

            if (_selectedButton != null)
            {
                _selectedButton.targetGraphic.color = _unselectedButtonColor;
            }

            _unselectedButtonColor = animationButton.targetGraphic.color;
            animationButton.targetGraphic.color = selectedAnimationColor;
            _selectedButton = animationButton;
        }
    }
}
