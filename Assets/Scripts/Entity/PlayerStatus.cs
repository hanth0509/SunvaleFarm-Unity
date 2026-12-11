using UnityEngine;

namespace Entity
{
    [System.Serializable]
    public struct PlayerStatusSave
    {
        public int stamina;

        public PlayerStatusSave(int stamina)
        {
            this.stamina = stamina;
        }
    }

    public class PlayerStatus : CharacterStatusBase
    {
        [Header("Player Status")]
        [Tooltip("Stamina bar to use tool and skill, use up all stamina will go to sleep or die?")]
        [SerializeField] private int maxStamina = 100;
        private int _stamina;

        protected override long TotalExperience => QuestManager.Instance != null
            ? QuestManager.Instance.EarnedExperience
            : 0;

        public int MaxStamina { get { return maxStamina; } }
        public int Stamina { get { return _stamina; } }
        public PlayerStatusSave StatusSave { get
            {
                return new PlayerStatusSave(_stamina);
            } 
        }

        protected override void CharacterStatusAwake()
        {
            _stamina = maxStamina;
        }

        public override void Load(CharacterStatusBase source)
        {
            base.Load(source);
            _stamina = ((PlayerStatus)source)._stamina;

            GameUIManager.Instance.UpdatePlayerStatusUI(this);
        }

        public void Load(PlayerStatusSave save)
        {
            _stamina = save.stamina;

            GameUIManager.Instance.UpdatePlayerStatusUI(this);
        }

        public void Reset()
        {
            _stamina = maxStamina;
        }
        
        public void UpdateStatus(int hp = -1, int stamina = -1)
        {
            if(stamina > 0)
            {
                _stamina -= stamina;
            }

            GameUIManager.Instance.UpdatePlayerStatusUI(this);
        }

        public void Recover(float multiplier = 1f)
        {
            _stamina = (int)(MaxStamina * multiplier);
            GameUIManager.Instance.UpdatePlayerStatusUI(this);
        }
    }
}