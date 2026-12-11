using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class CombatAudio : MonoBehaviour
    {
        private const float MinPitch = 0.95f;
        private const float MaxPitch = 1.05f;

        [SerializeField] private AudioClip[] swingClips;
        [SerializeField] private AudioClip[] lightHitClips;
        [SerializeField] private AudioClip[] mediumHitClips;
        [SerializeField] private AudioClip[] heavyHitClips;
        [SerializeField] private AudioClip[] blockClips;
        [SerializeField] private AudioClip[] koClips;

        private AudioSource _source;
        private int _swingCursor;
        private int _lightCursor;
        private int _mediumCursor;
        private int _heavyCursor;
        private int _blockCursor;
        private int _koCursor;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
            }

            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        public void PlaySwing(AttackStrength strength)
        {
            float volume = strength == AttackStrength.Heavy ? 0.65f
                : strength == AttackStrength.Medium ? 0.50f
                : 0.38f;
            PlayNext(swingClips, ref _swingCursor, volume);
        }

        public void PlayHit(AttackStrength strength)
        {
            switch (strength)
            {
                case AttackStrength.Heavy:
                    PlayNext(heavyHitClips, ref _heavyCursor, 0.95f);
                    break;
                case AttackStrength.Medium:
                    PlayNext(mediumHitClips, ref _mediumCursor, 0.80f);
                    break;
                case AttackStrength.Light:
                default:
                    PlayNext(lightHitClips, ref _lightCursor, 0.65f);
                    break;
            }
        }

        public void PlayBlock(AttackStrength strength)
        {
            float volume = strength == AttackStrength.Heavy ? 0.85f
                : strength == AttackStrength.Medium ? 0.72f
                : 0.60f;
            PlayNext(blockClips, ref _blockCursor, volume);
        }

        public void PlayKO()
        {
            PlayNext(koClips, ref _koCursor, 1.0f);
        }

        private void PlayNext(AudioClip[] clips, ref int cursor, float volume)
        {
            if (_source == null || clips == null || clips.Length == 0)
            {
                return;
            }

            // Xoay vòng qua các mẫu để không nghe lặp.
            for (int attempt = 0; attempt < clips.Length; attempt++)
            {
                int idx = (cursor + attempt) % clips.Length;
                AudioClip clip = clips[idx];
                if (clip != null)
                {
                    cursor = (idx + 1) % clips.Length;
                    _source.pitch = Random.Range(MinPitch, MaxPitch);
                    _source.PlayOneShot(clip, volume);
                    return;
                }
            }
        }
    }
}
