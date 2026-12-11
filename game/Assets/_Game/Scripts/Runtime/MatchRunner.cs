using System.Collections.Generic;
using GamePK.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GamePK.Runtime
{
    public sealed class MatchRunner : MonoBehaviour
    {
        private const float CameraMinX = -2.5f;
        private const float CameraMaxX = 2.5f;
        private const float BaseCapsuleWidth = 0.75f;
        private const float StandingCapsuleScaleY = 0.9f;  // Chiều cao 1,8 m (capsule gốc 2 m)
        private const float CrouchingCapsuleScaleY = 0.55f; // Chiều cao 1,1 m
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;

        [SerializeField] private Transform fighter1Visual;
        [SerializeField] private Transform fighter2Visual;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraFollowSpeed = 10f;

        [Header("Data Assets")]
        [SerializeField] private MoveAsset lightMove;
        [SerializeField] private MoveAsset mediumMove;
        [SerializeField] private MoveAsset heavyMove;
        [SerializeField] private FeelSettings feelSettings;

        [Header("Feel Components")]
        [SerializeField] private HitEffects hitEffects;
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private CombatAudio combatAudio;
        [SerializeField] private Material swordTrailMaterial;

        private Match _match;
        private TickClock _clock;
        private PlayerInputReader _inputReader;
        private MoveSet _sharedMoveSet;
        private FeelSettings _activeFeel;
        private FeelSettings _fallbackFeel;

        private FrameInput _lastP1Input;
        private FrameInput _lastP2Input;
        private bool _showDebugBoxes;
        private bool _debugSlowMo;
        private bool _koSlowMoPending;
        private float _koSlowMoRemaining;

        private float _p1Squash;
        private float _p2Squash;
        private Vector3 _cameraBasePosition;

        private CombatVisualOverlay _overlay;
        private SwordVisual _p1Sword;
        private SwordVisual _p2Sword;
        private MeshRenderer _fighter1Renderer;
        private MeshRenderer _fighter2Renderer;
        private Material _fighter1BaseMat;
        private Material _fighter2BaseMat;

        private Texture2D _whiteTexture;
        private GUIStyle _debugLabelStyle;
        private GUIStyle _healthTextStyle;
        private GUIStyle _koTitleStyle;
        private GUIStyle _koSubtitleStyle;

        public Match Match => _match;

        private void Awake()
        {
            _clock = new TickClock();
            _inputReader = new PlayerInputReader();
            _sharedMoveSet = BuildMoveSet();
            _overlay = new CombatVisualOverlay();

            if (feelSettings != null)
            {
                _activeFeel = feelSettings;
            }
            else
            {
                _fallbackFeel = ScriptableObject.CreateInstance<FeelSettings>();
                _activeFeel = _fallbackFeel;
            }

            if (hitEffects == null) hitEffects = GetComponent<HitEffects>() ?? gameObject.AddComponent<HitEffects>();
            if (cameraShake == null) cameraShake = GetComponent<CameraShake>() ?? gameObject.AddComponent<CameraShake>();
            if (combatAudio == null) combatAudio = GetComponent<CombatAudio>() ?? gameObject.AddComponent<CombatAudio>();

            _p1Sword = gameObject.AddComponent<SwordVisual>();
            _p1Sword.Initialize("P1", new Color(0.20f, 0.65f, 1.0f, 1f), swordTrailMaterial);

            _p2Sword = gameObject.AddComponent<SwordVisual>();
            _p2Sword.Initialize("P2", new Color(1.0f, 0.25f, 0.22f, 1f), swordTrailMaterial);

            CacheFighterRenderers();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform != null)
            {
                _cameraBasePosition = cameraTransform.position;
            }

            _whiteTexture = new Texture2D(1, 1);
            _whiteTexture.SetPixel(0, 0, Color.white);
            _whiteTexture.Apply();

            ResetMatch();
        }

        private void OnDestroy()
        {
            _overlay?.Dispose();
            if (_whiteTexture != null) Destroy(_whiteTexture);
            if (_fallbackFeel != null) Destroy(_fallbackFeel);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame)
                {
                    _showDebugBoxes = !_showDebugBoxes;
                }

                if (kb.f2Key.wasPressedThisFrame)
                {
                    cameraShake.ToggleEnabled();
                }

                if (kb.f3Key.wasPressedThisFrame)
                {
                    _debugSlowMo = !_debugSlowMo;
                }

                if (kb.f5Key.wasPressedThisFrame)
                {
                    ResetMatch();
                    return;
                }
            }

            float rawDt = Time.unscaledDeltaTime;

            // K.O. chậm ×0.3 trong 1 giây thời gian thực ngay sau khi hết đứng hình K.O.
            if (_koSlowMoPending && _match.State.HitstopTicks == 0)
            {
                _koSlowMoPending = false;
                _koSlowMoRemaining = _activeFeel.KoSlowMoDuration;
            }

            float timeScale = 1f;
            if (_koSlowMoRemaining > 0f)
            {
                _koSlowMoRemaining = Mathf.Max(0f, _koSlowMoRemaining - rawDt);
                timeScale *= _activeFeel.KoSlowMoScale;
            }

            if (_debugSlowMo)
            {
                timeScale *= _activeFeel.DebugSlowMoScale;
            }

            float simDt = rawDt * timeScale;

            _lastP1Input = _inputReader.ReadPlayer1();
            _lastP2Input = _inputReader.ReadPlayer2();

            int ticks = _clock.Advance(simDt);
            for (int i = 0; i < ticks; i++)
            {
                _match.Tick(_lastP1Input, _lastP2Input);
                DispatchEvents(_match.Events, _match.State);
            }

            UpdateSquashRecovery(rawDt);
            hitEffects.TickVisuals(simDt);
            SyncVisuals();
            UpdateCamera(rawDt);
        }

        private void OnGUI()
        {
            if (_match == null)
            {
                return;
            }

            EnsureGuiStyles();
            MatchState state = _match.State;

            DrawHealthBars(state);
            DrawDebugInfo(state);

            if (state.IsOver)
            {
                DrawKoBanner(state);
            }
        }

        private void DispatchEvents(IReadOnlyList<CombatEvent> events, MatchState state)
        {
            if (events == null || events.Count == 0)
            {
                return;
            }

            bool koOccurredThisTick = false;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == CombatEventType.KO)
                {
                    koOccurredThisTick = true;
                    break;
                }
            }

            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent ev = events[i];
                switch (ev.Type)
                {
                    case CombatEventType.AttackStarted:
                        combatAudio.PlaySwing(ev.Strength);
                        break;

                    case CombatEventType.Hit:
                    {
                        Vector3 hitPos = new Vector3(ev.X * UnitsToMeters, ev.Y * UnitsToMeters, 0f);
                        int attackDirX = ev.Player == 1
                            ? (state.P1.FacingRight ? 1 : -1)
                            : (state.P2.FacingRight ? 1 : -1);

                        if (!koOccurredThisTick)
                        {
                            StrengthFeelProfile profile = _activeFeel.GetProfile(ev.Strength, false);
                            float hitstopSec = state.HitstopTicks / (float)TickClock.TicksPerSecond;

                            hitEffects.SpawnHit(hitPos, attackDirX, ev.Strength, false, _activeFeel);
                            cameraShake.Trigger(profile.CameraShakeAmplitude, hitstopSec);
                            combatAudio.PlayHit(ev.Strength);
                            ApplyTargetSquash(ev.Target, profile.SquashPercent);
                        }
                        break;
                    }

                    case CombatEventType.KO:
                    {
                        Vector3 koPos = new Vector3(ev.X * UnitsToMeters, ev.Y * UnitsToMeters, 0f);
                        int attackDirX = ev.Player == 1
                            ? (state.P1.FacingRight ? 1 : -1)
                            : ev.Player == 2
                                ? (state.P2.FacingRight ? 1 : -1)
                                : 1;

                        StrengthFeelProfile koProfile = _activeFeel.GetProfile(ev.Strength, true);
                        float koHitstopSec = CombatConfig.KoHitstop / (float)TickClock.TicksPerSecond;

                        hitEffects.SpawnHit(koPos, attackDirX, ev.Strength, true, _activeFeel);
                        cameraShake.Trigger(koProfile.CameraShakeAmplitude, koHitstopSec);
                        combatAudio.PlayKO();

                        if (ev.Target == 1 || ev.Target == 0) ApplyTargetSquash(1, koProfile.SquashPercent);
                        if (ev.Target == 2 || ev.Target == 0) ApplyTargetSquash(2, koProfile.SquashPercent);

                        _koSlowMoPending = true;
                        _koSlowMoRemaining = 0f;
                        break;
                    }

                    case CombatEventType.JumpStarted:
                    {
                        Vector3 footPos = new Vector3(ev.X * UnitsToMeters, ev.Y * UnitsToMeters, 0f);
                        hitEffects.SpawnDust(footPos, false);
                        break;
                    }

                    case CombatEventType.Landed:
                    {
                        Vector3 footPos = new Vector3(ev.X * UnitsToMeters, ev.Y * UnitsToMeters, 0f);
                        FighterState lander = ev.Player == 1 ? state.P1 : state.P2;
                        bool isBigKoLanding = lander.Action == FighterAction.KnockedDown;
                        hitEffects.SpawnDust(footPos, isBigKoLanding);
                        break;
                    }
                }
            }
        }

        private void ApplyTargetSquash(int targetPlayer, float squashAmount)
        {
            if (targetPlayer == 1)
            {
                _p1Squash = Mathf.Max(_p1Squash, squashAmount);
            }
            else if (targetPlayer == 2)
            {
                _p2Squash = Mathf.Max(_p2Squash, squashAmount);
            }
        }

        private void UpdateSquashRecovery(float deltaTime)
        {
            bool inHitstop = _match.State.HitstopTicks > 0;
            float recoverRate = 1f / Mathf.Max(0.01f, _activeFeel.SquashRecoverSeconds);

            if (!(inHitstop && _match.State.P1.WasHitInCurrentHitstop))
            {
                _p1Squash = Mathf.MoveTowards(_p1Squash, 0f, recoverRate * deltaTime);
            }

            if (!(inHitstop && _match.State.P2.WasHitInCurrentHitstop))
            {
                _p2Squash = Mathf.MoveTowards(_p2Squash, 0f, recoverRate * deltaTime);
            }
        }

        private MoveSet BuildMoveSet()
        {
            return new MoveSet(
                lightMove != null ? lightMove.ToMoveData() : null,
                mediumMove != null ? mediumMove.ToMoveData() : null,
                heavyMove != null ? heavyMove.ToMoveData() : null);
        }

        private void CacheFighterRenderers()
        {
            if (fighter1Visual != null)
            {
                _fighter1Renderer = fighter1Visual.GetComponent<MeshRenderer>();
                if (_fighter1Renderer != null) _fighter1BaseMat = _fighter1Renderer.sharedMaterial;
            }

            if (fighter2Visual != null)
            {
                _fighter2Renderer = fighter2Visual.GetComponent<MeshRenderer>();
                if (_fighter2Renderer != null) _fighter2BaseMat = _fighter2Renderer.sharedMaterial;
            }
        }

        private void ResetMatch()
        {
            _sharedMoveSet = BuildMoveSet();
            _match = new Match(_sharedMoveSet, _sharedMoveSet);
            _clock.Reset();
            _lastP1Input = default;
            _lastP2Input = default;
            _koSlowMoPending = false;
            _koSlowMoRemaining = 0f;
            _p1Squash = 0f;
            _p2Squash = 0f;

            hitEffects?.ResetAll();
            cameraShake?.ResetShake();
            _p1Sword?.ResetVisual();
            _p2Sword?.ResetVisual();

            SyncVisuals();
            SnapCamera();
        }

        private void SyncVisuals()
        {
            if (_match == null)
            {
                return;
            }

            MatchState state = _match.State;
            bool inHitstop = state.HitstopTicks > 0;

            ApplyFighterVisual(fighter1Visual, _fighter1Renderer, _fighter1BaseMat, state.P1, _p1Squash, inHitstop);
            ApplyFighterVisual(fighter2Visual, _fighter2Renderer, _fighter2BaseMat, state.P2, _p2Squash, inHitstop);

            _p1Sword?.UpdateFromState(state.P1, _activeFeel, inHitstop);
            _p2Sword?.UpdateFromState(state.P2, _activeFeel, inHitstop);

            _overlay?.UpdateOverlay(state, _showDebugBoxes);
        }

        private void ApplyFighterVisual(
            Transform target,
            MeshRenderer renderer,
            Material baseMaterial,
            FighterState fighter,
            float squash,
            bool inHitstop)
        {
            if (target == null)
            {
                return;
            }

            float xMeters = fighter.X * UnitsToMeters;
            float yMeters = fighter.Y * UnitsToMeters;
            float facingSign = fighter.FacingRight ? 1f : -1f;

            if (fighter.Action == FighterAction.KnockedDown)
            {
                target.localScale = new Vector3(BaseCapsuleWidth, StandingCapsuleScaleY, BaseCapsuleWidth);
                target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? 90f : -90f);
                target.position = new Vector3(xMeters, BaseCapsuleWidth * 0.5f, 0f);
            }
            else
            {
                bool isLow = fighter.Action == FighterAction.Crouching || fighter.Action == FighterAction.JumpSquat;
                float baseScaleY = isLow ? CrouchingCapsuleScaleY : StandingCapsuleScaleY;

                float scaleX = BaseCapsuleWidth;
                float scaleY = baseScaleY;
                float scaleZ = BaseCapsuleWidth;
                float forwardLeanOffset = 0f;

                if (squash > 0.001f)
                {
                    scaleX = BaseCapsuleWidth * (1f - squash);
                    scaleY = baseScaleY * (1f + squash * 0.5f);
                    scaleZ = BaseCapsuleWidth * (1f + squash * 0.35f);
                }
                else if (AttackSystem.GetPhase(fighter) == AttackPhase.Active)
                {
                    float stretch = _activeFeel.ActiveStretchPercent;
                    scaleX = BaseCapsuleWidth * (1f + stretch);
                    scaleY = baseScaleY * (1f - stretch * 0.25f);
                    forwardLeanOffset = facingSign * 0.06f;
                }

                target.localScale = new Vector3(scaleX, scaleY, scaleZ);

                if (fighter.Action == FighterAction.KoLaunched)
                {
                    float tumbleDeg = Mathf.Clamp(fighter.ActionTick * 4.5f, 0f, 85f);
                    target.rotation = Quaternion.Euler(0f, 0f, fighter.FacingRight ? tumbleDeg : -tumbleDeg);
                }
                else
                {
                    target.rotation = Quaternion.identity;
                }

                target.position = new Vector3(xMeters + forwardLeanOffset, yMeters + scaleY, 0f);
            }

            if (renderer != null && _overlay != null)
            {
                bool flashWhite = inHitstop && fighter.WasHitInCurrentHitstop;
                renderer.sharedMaterial = flashWhite ? _overlay.HitFlashMaterial : baseMaterial;
            }
        }

        private void SnapCamera()
        {
            if (cameraTransform == null || _match == null)
            {
                return;
            }

            _cameraBasePosition.x = ComputeTargetCameraX();
            cameraTransform.position = _cameraBasePosition;
        }

        private void UpdateCamera(float deltaTime)
        {
            if (cameraTransform == null || _match == null)
            {
                return;
            }

            float targetX = ComputeTargetCameraX();
            float t = 1f - Mathf.Exp(-cameraFollowSpeed * deltaTime);
            _cameraBasePosition.x = Mathf.Lerp(_cameraBasePosition.x, targetX, t);

            Vector3 shakeOffset = cameraShake != null ? cameraShake.SampleOffset(deltaTime) : Vector3.zero;
            cameraTransform.position = _cameraBasePosition + shakeOffset;
        }

        private float ComputeTargetCameraX()
        {
            MatchState state = _match.State;
            float midpointMeters = ((state.P1.X + state.P2.X) * 0.5f) * UnitsToMeters;
            return Mathf.Clamp(midpointMeters, CameraMinX, CameraMaxX);
        }

        private void EnsureGuiStyles()
        {
            if (_debugLabelStyle == null)
            {
                _debugLabelStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 14,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(10, 10, 6, 6)
                };
                _debugLabelStyle.normal.textColor = Color.white;
            }

            if (_healthTextStyle == null)
            {
                _healthTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _healthTextStyle.normal.textColor = Color.white;
            }

            if (_koTitleStyle == null)
            {
                _koTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 72,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _koTitleStyle.normal.textColor = new Color(1f, 0.85f, 0.15f);
            }

            if (_koSubtitleStyle == null)
            {
                _koSubtitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 26,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _koSubtitleStyle.normal.textColor = Color.white;
            }
        }

        private void DrawHealthBars(MatchState state)
        {
            float margin = 20f;
            float centerGap = 60f;
            float barWidth = Mathf.Max(160f, (Screen.width - margin * 2f - centerGap) * 0.5f);
            float barHeight = 28f;
            float top = 14f;

            float p1Ratio = Mathf.Clamp01(state.P1.Health / (float)CombatConfig.MaxHealth);
            Rect p1Bg = new Rect(margin, top, barWidth, barHeight);
            DrawRect(p1Bg, new Color(0.12f, 0.12f, 0.14f, 0.9f));
            Rect p1Fill = new Rect(margin + barWidth * (1f - p1Ratio), top + 2f, barWidth * p1Ratio, barHeight - 4f);
            DrawRect(p1Fill, new Color(0.18f, 0.55f, 0.98f, 1f));
            GUI.Label(p1Bg, $"P1: {state.P1.Health} / {CombatConfig.MaxHealth}", _healthTextStyle);

            float p2Left = margin + barWidth + centerGap;
            float p2Ratio = Mathf.Clamp01(state.P2.Health / (float)CombatConfig.MaxHealth);
            Rect p2Bg = new Rect(p2Left, top, barWidth, barHeight);
            DrawRect(p2Bg, new Color(0.12f, 0.12f, 0.14f, 0.9f));
            Rect p2Fill = new Rect(p2Left, top + 2f, barWidth * p2Ratio, barHeight - 4f);
            DrawRect(p2Fill, new Color(0.92f, 0.24f, 0.24f, 1f));
            GUI.Label(p2Bg, $"P2: {state.P2.Health} / {CombatConfig.MaxHealth}", _healthTextStyle);
        }

        private void DrawDebugInfo(MatchState state)
        {
            FighterState p1 = state.P1;
            FighterState p2 = state.P2;
            string p1Facing = p1.FacingRight ? "Right" : "Left";
            string p2Facing = p2.FacingRight ? "Right" : "Left";
            string boxesState = _showDebugBoxes ? "ON" : "OFF";
            string shakeState = cameraShake != null && cameraShake.ShakeEnabled ? "ON" : "OFF";
            string slowState = _debugSlowMo ? "0.25x" : "1.0x";

            string text =
                $"Tick: {state.Tick} | Hitstop: {state.HitstopTicks} | F1 Boxes: {boxesState} | F2 Shake: {shakeState} | F3 Slow: {slowState} | F5 Reset\n" +
                $"P1: HP={p1.Health} X={p1.X} Y={p1.Y} Facing={p1Facing} Action={p1.Action}({p1.ActionTick}) | Input: {_lastP1Input.Buttons}\n" +
                $"P2: HP={p2.Health} X={p2.X} Y={p2.Y} Facing={p2Facing} Action={p2.Action}({p2.ActionTick}) | Input: {_lastP2Input.Buttons}";

            GUI.Label(new Rect(20f, 52f, 820f, 72f), text, _debugLabelStyle);
        }

        private void DrawKoBanner(MatchState state)
        {
            float boxW = 460f;
            float boxH = 170f;
            Rect bg = new Rect((Screen.width - boxW) * 0.5f, (Screen.height - boxH) * 0.45f, boxW, boxH);
            DrawRect(bg, new Color(0f, 0f, 0f, 0.72f));

            GUI.Label(new Rect(bg.x, bg.y + 8f, bg.width, 84f), "K.O.", _koTitleStyle);

            string winnerText = state.Winner == MatchWinner.Player1
                ? "Người 1 thắng — F5 để chơi lại"
                : state.Winner == MatchWinner.Player2
                    ? "Người 2 thắng — F5 để chơi lại"
                    : "Hòa — F5 để chơi lại";

            GUI.Label(new Rect(bg.x, bg.y + 98f, bg.width, 52f), winnerText, _koSubtitleStyle);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTexture);
            GUI.color = prev;
        }
    }
}
