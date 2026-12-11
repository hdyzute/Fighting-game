using GamePK.Flow;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class MenuAudioPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip moveClip;
        [SerializeField] private AudioClip confirmClip;
        [SerializeField] private AudioClip backClip;

        private AudioSource _source;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
            }

            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.pitch = 1f;
        }

        public void Play(FlowMenuSound sound)
        {
            if (_source == null || sound == FlowMenuSound.None)
            {
                return;
            }

            AudioClip clip;
            switch (sound)
            {
                case FlowMenuSound.Move:
                    clip = moveClip;
                    break;
                case FlowMenuSound.Confirm:
                    clip = confirmClip;
                    break;
                case FlowMenuSound.Back:
                    clip = backClip;
                    break;
                default:
                    clip = null;
                    break;
            }

            if (clip == null)
            {
                return;
            }

            float sfxVolume = GameSession.Flow.Settings.SfxVolume / (float)GameSettingsData.MaxVolume;
            if (sfxVolume <= 0f)
            {
                return;
            }

            _source.PlayOneShot(clip, sfxVolume * 0.85f);
        }
    }
}
