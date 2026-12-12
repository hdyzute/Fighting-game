using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class CombatAudio : MonoBehaviour
    {
        private const float MinPitch = 0.95f;
        private const float MaxPitch = 1.05f;

        [Header("Combat SFX")]
        [SerializeField] private AudioClip[] swingClips;
        [SerializeField] private AudioClip[] lightHitClips;
        [SerializeField] private AudioClip[] mediumHitClips;
        [SerializeField] private AudioClip[] heavyHitClips;
        [SerializeField] private AudioClip[] blockClips;
        [SerializeField] private AudioClip[] koClips;
        [SerializeField] private AudioClip[] knockdownClips;
        [SerializeField] private AudioClip[] specialCastClips;
        [SerializeField] private AudioClip[] superChargeClips;

        [Header("Announcer Voiceover")]
        [SerializeField] private AudioClip round1Clip;
        [SerializeField] private AudioClip round2Clip;
        [SerializeField] private AudioClip finalRoundClip;
        [SerializeField] private AudioClip fightClip;
        [SerializeField] private AudioClip timeOverClip;
        [SerializeField] private AudioClip winnerClip;
        [SerializeField] private AudioClip tieClip;

        private AudioSource _sfxSource;
        private AudioSource _voiceSource;
        private float _sfxVolume = 1f;
        private float _voiceVolume = 1f;
        private int _swingCursor;
        private int _lightCursor;
        private int _mediumCursor;
        private int _heavyCursor;
        private int _blockCursor;
        private int _koCursor;
        private int _knockdownCursor;
        private int _specialCastCursor;
        private int _superChargeCursor;

        private void Awake()
        {
            AudioSource[] existing = GetComponents<AudioSource>();
            _sfxSource = existing.Length > 0 ? existing[0] : gameObject.AddComponent<AudioSource>();
            _voiceSource = existing.Length > 1 ? existing[1] : gameObject.AddComponent<AudioSource>();

            ConfigureSource(_sfxSource);
            ConfigureSource(_voiceSource);
            PreloadAllClips();
        }

        private void PreloadAllClips()
        {
            PreloadClips(swingClips);
            PreloadClips(lightHitClips);
            PreloadClips(mediumHitClips);
            PreloadClips(heavyHitClips);
            PreloadClips(blockClips);
            PreloadClips(koClips);
            PreloadClips(knockdownClips);
            PreloadClips(specialCastClips);
            PreloadClips(superChargeClips);
            PreloadClip(round1Clip);
            PreloadClip(round2Clip);
            PreloadClip(finalRoundClip);
            PreloadClip(fightClip);
            PreloadClip(timeOverClip);
            PreloadClip(winnerClip);
            PreloadClip(tieClip);
        }

        private static void PreloadClips(AudioClip[] clips)
        {
            if (clips == null) return;
            for (int i = 0; i < clips.Length; i++)
            {
                PreloadClip(clips[i]);
            }
        }

        private static void PreloadClip(AudioClip clip)
        {
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            {
                clip.LoadAudioData();
            }
        }

        private static void ConfigureSource(AudioSource source)
        {
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.pitch = 1f;
        }

        public void HandleEvent(CombatEvent ev, MatchState state, MatchRules rules, bool koThisTick)
        {
            switch (ev.Type)
            {
                case CombatEventType.AttackStarted:
                    PlaySwing(ev.Strength);
                    break;
                case CombatEventType.Hit:
                    if (!koThisTick)
                    {
                        PlayHit(ev.Strength);
                        FighterState target = ev.Target == 1 ? state.P1 : state.P2;
                        if (target.Action == FighterAction.KnockedDown)
                        {
                            PlayKnockdown();
                        }
                    }
                    break;
                case CombatEventType.Landed:
                {
                    FighterState lander = ev.Player == 1 ? state.P1 : state.P2;
                    if (lander.Action == FighterAction.KnockedDown)
                    {
                        PlayKnockdown();
                    }
                    break;
                }
                case CombatEventType.Blocked:
                    PlayBlock(ev.Strength);
                    break;
                case CombatEventType.KO:
                    PlayKO();
                    break;
                case CombatEventType.RoundStart:
                {
                    bool isFinal = rules != null && rules.RoundsToWin > 1 &&
                                   state.P1RoundWins >= rules.RoundsToWin - 1 &&
                                   state.P2RoundWins >= rules.RoundsToWin - 1;
                    PlayRoundStart(ev.RoundNumber, isFinal);
                    break;
                }
                case CombatEventType.Fight:
                    PlayFight();
                    break;
                case CombatEventType.TimeOver:
                    PlayTimeOver();
                    break;
                case CombatEventType.MatchWon:
                    PlayMatchWon(ev.Player);
                    break;
                case CombatEventType.ThrowGrab:
                    PlaySwing(AttackStrength.Medium);
                    break;
                case CombatEventType.ThrowLand:
                    PlayKnockdown();
                    break;
                case CombatEventType.ThrowTech:
                    PlayBlock(AttackStrength.Heavy);
                    break;
                case CombatEventType.ProjectileSpawned:
                    PlayNext(specialCastClips, ref _specialCastCursor, 0.85f);
                    break;
                case CombatEventType.ProjectileClash:
                    PlayBlock(AttackStrength.Medium);
                    break;
                case CombatEventType.SuperActivated:
                    PlayNext(superChargeClips, ref _superChargeCursor, 1.0f);
                    break;
            }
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

        public void PlayKnockdown()
        {
            PlayNext(knockdownClips, ref _knockdownCursor, 0.90f);
        }

        public void PlayRoundStart(int roundNumber, bool isFinalRound)
        {
            AudioClip clip = isFinalRound
                ? finalRoundClip
                : roundNumber == 1
                    ? round1Clip
                    : roundNumber == 2
                        ? round2Clip
                        : finalRoundClip;
            PlayVoice(clip, 0.9f);
        }

        public void PlayFight()
        {
            PlayVoice(fightClip, 0.95f);
        }

        public void PlayTimeOver()
        {
            PlayVoice(timeOverClip, 0.95f);
        }

        public void PlayMatchWon(int winnerPlayer)
        {
            PlayVoice(winnerPlayer == 0 ? tieClip : winnerClip, 0.95f);
        }

        public void SetVolumes(float sfxVolume, float voiceVolume)
        {
            _sfxVolume = Mathf.Clamp01(sfxVolume);
            _voiceVolume = Mathf.Clamp01(voiceVolume);
        }

        private void PlayVoice(AudioClip clip, float volume)
        {
            if (_voiceSource == null || clip == null || _voiceVolume <= 0f)
            {
                return;
            }

            _voiceSource.Stop();
            _voiceSource.pitch = 1f;
            _voiceSource.volume = volume * _voiceVolume;
            _voiceSource.clip = clip;
            _voiceSource.Play();
        }

        private void PlayNext(AudioClip[] clips, ref int cursor, float volume)
        {
            if (_sfxSource == null || clips == null || clips.Length == 0 || _sfxVolume <= 0f)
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
                    _sfxSource.pitch = Random.Range(MinPitch, MaxPitch);
                    _sfxSource.PlayOneShot(clip, volume * _sfxVolume);
                    return;
                }
            }
        }
    }
}
