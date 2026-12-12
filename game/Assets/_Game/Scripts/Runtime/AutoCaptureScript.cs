using System;
using System.Collections;
using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed class AutoCaptureScript : MonoBehaviour
    {
        private enum Stage
        {
            WaitIdleShot02,
            WalkToHeavyShowcaseRange,
            ExecuteHeavyShot03And08,
            WalkToHeavyHitRange,
            ExecuteHeavyForFlashAndHit,
            WaitHitstunShot06,
            WalkToSweepRange,
            ExecuteSweepShot04,
            WalkToAirRange,
            JumpAndAirHeavyShot05,
            WaitMeterAndSuperShot07,
            WalkBackForPanoramaShot09,
            SettlePanoramaShot09,
            Done
        }

        private MatchRunner _runner;
        private Stage _stage = Stage.WaitIdleShot02;
        private bool _captureBusy;
        private bool _attackPressed;
        private bool _jumpPressed;
        private bool _shot03Captured;
        private bool _shot10Captured;
        private int _stageTicks;
        private Texture2D _captureBuffer;

        public bool IsCapturingFrame => _captureBusy;

        public string CurrentStepName
        {
            get
            {
                switch (_stage)
                {
                    case Stage.WaitIdleShot02: return "02_dung_thu";
                    case Stage.WalkToHeavyShowcaseRange:
                    case Stage.ExecuteHeavyShot03And08: return _shot03Captured ? "08_hitbox" : "03_chem_manh";
                    case Stage.WalkToHeavyHitRange:
                    case Stage.ExecuteHeavyForFlashAndHit: return "10_nhay_sang";
                    case Stage.WaitHitstunShot06: return "06_bi_trung";
                    case Stage.WalkToSweepRange:
                    case Stage.ExecuteSweepShot04: return "04_quet_thap";
                    case Stage.WalkToAirRange:
                    case Stage.JumpAndAirHeavyShot05: return "05_chem_tren_khong";
                    case Stage.WaitMeterAndSuperShot07: return "07_tuyet_ky";
                    case Stage.WalkBackForPanoramaShot09:
                    case Stage.SettlePanoramaShot09: return "09_toan_canh";
                    default: return "hoan_tat";
                }
            }
        }

        public void Initialize(MatchRunner runner)
        {
            _runner = runner;
            _stage = Stage.WaitIdleShot02;
            _captureBusy = false;
            _attackPressed = false;
            _jumpPressed = false;
            _shot03Captured = false;
            _shot10Captured = false;
            _stageTicks = 0;
        }

        public FrameInput NextP1Input(MatchState state)
        {
            if (_captureBusy || state == null || _stage == Stage.Done)
            {
                return default;
            }

            int dist = Math.Abs(state.P2.X - state.P1.X);
            switch (_stage)
            {
                case Stage.WaitIdleShot02:
                    return default;

                case Stage.WalkToHeavyShowcaseRange:
                    // Đứng ở khoảng 1.42 m (ngay ngoài tầm va chạm) để ảnh 03 và 08 hiện trọn đòn và khung hitbox đỏ.
                    return dist > 1420 ? new FrameInput(InputButtons.Right) : default;

                case Stage.ExecuteHeavyShot03And08:
                    if (!_attackPressed)
                    {
                        _attackPressed = true;
                        return new FrameInput(InputButtons.Heavy);
                    }

                    return default;

                case Stage.WalkToHeavyHitRange:
                    return dist > 860 ? new FrameInput(InputButtons.Right) : default;

                case Stage.ExecuteHeavyForFlashAndHit:
                    if (!_attackPressed)
                    {
                        _attackPressed = true;
                        return new FrameInput(InputButtons.Heavy);
                    }

                    return default;

                case Stage.WaitHitstunShot06:
                    return default;

                case Stage.WalkToSweepRange:
                    return dist > 900 ? new FrameInput(InputButtons.Right) : default;

                case Stage.ExecuteSweepShot04:
                    if (!_attackPressed)
                    {
                        _attackPressed = true;
                        return new FrameInput(InputButtons.Down | InputButtons.Heavy);
                    }

                    return new FrameInput(InputButtons.Down);

                case Stage.WalkToAirRange:
                    return dist > 1650 ? new FrameInput(InputButtons.Right) : default;

                case Stage.JumpAndAirHeavyShot05:
                    if (!_jumpPressed)
                    {
                        _jumpPressed = true;
                        return new FrameInput(InputButtons.Up | InputButtons.Right);
                    }

                    // Ra Không Mạnh ngay gần đỉnh nhảy để ActiveStartTick (tick 9) rơi đúng lúc nhân vật đang trên không.
                    if (!_attackPressed &&
                        state.P1.Action == FighterAction.Airborne &&
                        state.P1.VelY <= 24)
                    {
                        _attackPressed = true;
                        return new FrameInput(InputButtons.Heavy);
                    }

                    return default;

                case Stage.WaitMeterAndSuperShot07:
                    if (state.P1.Meter >= CombatConfig.MaxMeter && !_attackPressed)
                    {
                        _attackPressed = true;
                        return new FrameInput(InputButtons.Super);
                    }

                    return default;

                case Stage.WalkBackForPanoramaShot09:
                    // Lùi rộng để camera kéo lùi toàn cảnh, hiện trọn Phá Cảnh Đài và kiến trúc Trung Hoa.
                    return dist < 6200 ? new FrameInput(InputButtons.Left) : default;

                case Stage.SettlePanoramaShot09:
                    return default;

                default:
                    return default;
            }
        }

        public bool AfterTick(MatchState state)
        {
            if (_captureBusy || state == null || _stage == Stage.Done)
            {
                return _captureBusy;
            }

            _stageTicks++;
            int dist = Math.Abs(state.P2.X - state.P1.X);

            switch (_stage)
            {
                case Stage.WaitIdleShot02:
                    if (state.Tick >= 60)
                    {
                        StartCapture("02_dung_thu.png", showHitboxes: false, () => AdvanceTo(Stage.WalkToHeavyShowcaseRange));
                        return true;
                    }
                    break;

                case Stage.WalkToHeavyShowcaseRange:
                    if (dist <= 1420 && state.P1.Action == FighterAction.Standing)
                    {
                        AdvanceTo(Stage.ExecuteHeavyShot03And08);
                    }
                    break;

                case Stage.ExecuteHeavyShot03And08:
                    if (IsAtActiveStart(state.P1) && !_shot03Captured)
                    {
                        _shot03Captured = true;
                        StartDualHeavyCapture();
                        return true;
                    }
                    break;

                case Stage.WalkToHeavyHitRange:
                    if (dist <= 860 && state.P1.Action == FighterAction.Standing)
                    {
                        AdvanceTo(Stage.ExecuteHeavyForFlashAndHit);
                    }
                    break;

                case Stage.ExecuteHeavyForFlashAndHit:
                    // Chụp 10_nhay_sang.png ngay đúng khoảnh khắc trúng đòn đang nháy sáng trong hitstop.
                    if (!_shot10Captured && state.HitstopTicks > 0 && state.P2.WasHitInCurrentHitstop)
                    {
                        _shot10Captured = true;
                        StartCapture("10_nhay_sang.png", showHitboxes: false, () => AdvanceTo(Stage.WaitHitstunShot06));
                        return true;
                    }

                    if (state.P2.Action == FighterAction.Hitstun && state.HitstopTicks == 0)
                    {
                        AdvanceTo(Stage.WaitHitstunShot06);
                    }
                    break;

                case Stage.WaitHitstunShot06:
                    if (state.HitstopTicks == 0 && state.P2.Action == FighterAction.Hitstun && state.P2.ActionTick >= 5)
                    {
                        StartCapture("06_bi_trung.png", showHitboxes: false, () =>
                        {
                            _runner.ResetForAutoCapture();
                            AdvanceTo(Stage.WalkToSweepRange);
                        });
                        return true;
                    }
                    break;

                case Stage.WalkToSweepRange:
                    if (dist <= 900 && state.P1.Action == FighterAction.Standing)
                    {
                        AdvanceTo(Stage.ExecuteSweepShot04);
                    }
                    break;

                case Stage.ExecuteSweepShot04:
                    if (IsAtActiveStart(state.P1))
                    {
                        StartCapture("04_quet_thap.png", showHitboxes: false, () =>
                        {
                            _runner.ResetForAutoCapture();
                            AdvanceTo(Stage.WalkToAirRange);
                        });
                        return true;
                    }
                    break;

                case Stage.WalkToAirRange:
                    if (dist <= 1650 && state.P1.Action == FighterAction.Standing)
                    {
                        AdvanceTo(Stage.JumpAndAirHeavyShot05);
                    }
                    break;

                case Stage.JumpAndAirHeavyShot05:
                    if (IsAtActiveStart(state.P1))
                    {
                        StartCapture("05_chem_tren_khong.png", showHitboxes: false, () =>
                        {
                            _runner.ResetForAutoCapture();
                            AdvanceTo(Stage.WaitMeterAndSuperShot07);
                        });
                        return true;
                    }
                    break;

                case Stage.WaitMeterAndSuperShot07:
                    if (state.SuperFreezeTicks > 0 && state.SuperFreezeTicks <= 14)
                    {
                        StartCapture("07_tuyet_ky.png", showHitboxes: false, () =>
                        {
                            _runner.ResetForAutoCapture();
                            AdvanceTo(Stage.WalkBackForPanoramaShot09);
                        });
                        return true;
                    }
                    break;

                case Stage.WalkBackForPanoramaShot09:
                    if (dist >= 6200 && state.P1.Action == FighterAction.Standing)
                    {
                        AdvanceTo(Stage.SettlePanoramaShot09);
                    }
                    break;

                case Stage.SettlePanoramaShot09:
                    if (_stageTicks >= 36)
                    {
                        StartCapture("09_toan_canh.png", showHitboxes: false, () =>
                        {
                            _stage = Stage.Done;
                            AutoCaptureSession.WriteFrameStatsAndQuit(0);
                        });
                        return true;
                    }
                    break;
            }

            if (_stageTicks > 480)
            {
                Debug.LogError($"[AutoCapture] Timed out in stage {_stage} at tick {state.Tick}.");
                _stage = Stage.Done;
                AutoCaptureSession.WriteFrameStatsAndQuit(1);
                return true;
            }

            return false;
        }

        private void AdvanceTo(Stage next)
        {
            _stage = next;
            _attackPressed = false;
            _jumpPressed = false;
            _stageTicks = 0;
        }

        private void StartCapture(string fileName, bool showHitboxes, Action onDone)
        {
            _captureBusy = true;
            StartCoroutine(CaptureSingleRoutine(fileName, showHitboxes, onDone));
        }

        private void StartDualHeavyCapture()
        {
            _captureBusy = true;
            StartCoroutine(CaptureHeavyAndHitboxRoutine());
        }

        private IEnumerator CaptureSingleRoutine(string fileName, bool showHitboxes, Action onDone)
        {
            _runner.SetDebugBoxesForAutoCapture(showHitboxes);
            yield return new WaitForEndOfFrame();
            CaptureNow(fileName);
            _runner.SetDebugBoxesForAutoCapture(false);
            _captureBusy = false;
            onDone?.Invoke();
        }

        private IEnumerator CaptureHeavyAndHitboxRoutine()
        {
            _runner.SetDebugBoxesForAutoCapture(false);
            yield return new WaitForEndOfFrame();
            CaptureNow("03_chem_manh.png");

            _runner.SetDebugBoxesForAutoCapture(true);
            yield return null;
            yield return new WaitForEndOfFrame();
            CaptureNow("08_hitbox.png");

            _runner.SetDebugBoxesForAutoCapture(false);
            _captureBusy = false;
            _runner.ResetForAutoCapture();
            AdvanceTo(Stage.WalkToHeavyHitRange);
        }

        private void OnDestroy()
        {
            if (_captureBuffer != null)
            {
                Destroy(_captureBuffer);
                _captureBuffer = null;
            }
        }

        private void CaptureNow(string fileName)
        {
            int w = Screen.width;
            int h = Screen.height;
            if (_captureBuffer == null || _captureBuffer.width != w || _captureBuffer.height != h)
            {
                if (_captureBuffer != null) Destroy(_captureBuffer);
                _captureBuffer = new Texture2D(w, h, TextureFormat.RGB24, false);
            }

            _captureBuffer.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            AutoCaptureSession.SavePng(fileName, _captureBuffer);
        }

        private static bool IsAtActiveStart(FighterState fighter)
        {
            return fighter.Action == FighterAction.Attacking &&
                   fighter.CurrentMove != null &&
                   fighter.ActionTick == fighter.CurrentMove.ActiveStartTick;
        }
    }
}
