using Environment;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace Player
{
    public class PlayerAudioController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private AudioSource playerAudioSource;

        [Header("Jump & Fall audio")]
        [SerializeField] private AudioClip jump;
        [SerializeField] private AudioClip fallHitGround;
        [SerializeField] private AudioClip sleepFall;

        [Header("Footstep audio")]
        [SerializeField] private GroundType groundStanding = GroundType.Default;
        [SerializeField] private FootstepAudio[] footstepAudios;
        private FootstepAudio _currentFootstep;

        public AudioClip Jump { get { return jump; } }
        public AudioClip FallHitGround { get { return fallHitGround; } }

        private void Awake()
        {
            _currentFootstep = footstepAudios[0];
        }
        
        private void Start()
        {
            playerAudioSource = GetComponentInParent<AudioSource>();
        }

        public void PlayFootstep()
        {
            if (_currentFootstep.footsteps.Length > 0)
            {
                playerAudioSource.PlayOneShot(_currentFootstep.footsteps[Random.Range(0, _currentFootstep.footsteps.Length)]);
            }
        }

        public void PlayerSleepFall()
        {
            playerAudioSource.PlayOneShot(sleepFall);
        }

        public void UpdateGroundType(GroundType type)
        {
            if (groundStanding == type) return; // No need to do anything if the type is same

            groundStanding = type;
            FootstepAudio targetAudio = footstepAudios.Where(x => x.type == groundStanding).FirstOrDefault();
            if(targetAudio.footsteps != null)
            {
                _currentFootstep = targetAudio;
            }
        }

        public void PlayAudio(AudioClip clip)
        {
            playerAudioSource.PlayOneShot(clip);
        }
    }
}
