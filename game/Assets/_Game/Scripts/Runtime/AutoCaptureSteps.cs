using System;
using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed partial class AutoCaptureScript
    {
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
                case Stage.CloseUpShot11:
                case Stage.SwordCloseUpShot12:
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

                case Stage.WalkToP1HitRange:
                    return dist > 860 ? new FrameInput(InputButtons.Right) : default;

                case Stage.ExecuteP2HeavyForP1FlashShot06:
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

        public FrameInput NextP2Input(MatchState state)
        {
            if (_captureBusy || state == null || _stage == Stage.Done)
            {
                return default;
            }

            if (_stage == Stage.ExecuteP2HeavyForP1FlashShot06 && !_attackPressed)
            {
                _attackPressed = true;
                return new FrameInput(InputButtons.Heavy);
            }

            return default;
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
                        StartCapture("02_dung_thu.png", showHitboxes: false, () => AdvanceTo(Stage.CloseUpShot11));
                        return true;
                    }
                    break;

                case Stage.CloseUpShot11:
                    if (_stageTicks >= 1)
                    {
                        float p1X = state.P1.X / (float)MatchState.UnitsPerMeter;
                        StartCloseUpCapture(p1X, () => AdvanceTo(Stage.SwordCloseUpShot12));
                        return true;
                    }
                    break;

                case Stage.SwordCloseUpShot12:
                    if (_stageTicks >= 1)
                    {
                        StartSwordCloseUpCapture(() => AdvanceTo(Stage.WalkToHeavyShowcaseRange));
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
                    // Chụp 10_nhay_sang.png ngay đúng khoảnh khắc P2 trúng đòn đang nháy sáng trong hitstop.
                    if (!_shot10Captured && state.HitstopTicks > 0 && state.P2.WasHitInCurrentHitstop)
                    {
                        _shot10Captured = true;
                        StartCapture("10_nhay_sang.png", showHitboxes: false, () =>
                        {
                            _runner.ResetForAutoCapture();
                            AdvanceTo(Stage.WalkToP1HitRange);
                        });
                        return true;
                    }
                    break;

                case Stage.WalkToP1HitRange:
                    if (dist <= 860 && state.P1.Action == FighterAction.Standing)
                    {
                        AdvanceTo(Stage.ExecuteP2HeavyForP1FlashShot06);
                    }
                    break;

                case Stage.ExecuteP2HeavyForP1FlashShot06:
                    // Chụp 06_bi_trung.png đúng lúc P1 (Lăng Sương) trúng đòn đang nháy sáng trong hitstop.
                    if (state.HitstopTicks > 0 && state.P1.WasHitInCurrentHitstop)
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
    }
}
