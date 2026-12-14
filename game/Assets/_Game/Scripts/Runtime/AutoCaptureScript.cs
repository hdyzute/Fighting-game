using System;
using System.Collections;
using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    public sealed partial class AutoCaptureScript : MonoBehaviour
    {
        private enum Stage
        {
            WaitIdleShot02,
            CloseUpShot11,
            SwordCloseUpShot12,
            WalkToHeavyShowcaseRange,
            ExecuteHeavyShot03And08,
            WalkToHeavyHitRange,
            ExecuteHeavyForFlashAndHit,
            WalkToP1HitRange,
            ExecuteP2HeavyForP1FlashShot06,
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
                    case Stage.CloseUpShot11: return "11_can_canh";
                    case Stage.SwordCloseUpShot12: return "12_kiem_can_canh";
                    case Stage.WalkToHeavyShowcaseRange:
                    case Stage.ExecuteHeavyShot03And08: return _shot03Captured ? "08_hitbox" : "03_chem_manh";
                    case Stage.WalkToHeavyHitRange:
                    case Stage.ExecuteHeavyForFlashAndHit: return "10_nhay_sang";
                    case Stage.WalkToP1HitRange:
                    case Stage.ExecuteP2HeavyForP1FlashShot06: return "06_bi_trung";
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

        private void StartCloseUpCapture(float p1X, Action onDone)
        {
            _captureBusy = true;
            StartCoroutine(CaptureCloseUpRoutine(p1X, onDone));
        }

        private IEnumerator CaptureCloseUpRoutine(float p1X, Action onDone)
        {
            // Camera phía trước mặt Lăng Sương, lệch nhẹ qua phía trái (z=+0.35) ngang tầm mặt để thấy rõ cả hai mắt, không bị tay phải che.
            Vector3 camPos = new Vector3(p1X + 3.05f, 1.48f, 0.35f);
            Vector3 lookAt = new Vector3(p1X + 0.04f, 0.96f, 0f);
            _runner.SetDebugBoxesForAutoCapture(false);
            _runner.SetCaptureCameraOverride(camPos, lookAt);
            yield return null;
            yield return new WaitForEndOfFrame();
            CaptureNow("11_can_canh.png");
            _runner.SetCaptureCameraOverride(null, null);
            _captureBusy = false;
            onDone?.Invoke();
        }

        private void StartSwordCloseUpCapture(Action onDone)
        {
            _captureBusy = true;
            StartCoroutine(CaptureSwordCloseUpRoutine(onDone));
        }

        private IEnumerator CaptureSwordCloseUpRoutine(Action onDone)
        {
            Vector3 handPos = _runner.GetP1RightHandPositionForAutoCapture();
            Vector3 camPos = handPos + new Vector3(1.05f, 0.18f, -1.70f);
            Vector3 lookAt = handPos + new Vector3(-0.08f, 0.24f, -0.10f);
            _runner.SetDebugBoxesForAutoCapture(false);
            _runner.SetCaptureCameraOverride(camPos, lookAt);
            yield return null;
            yield return new WaitForEndOfFrame();
            CaptureNow("12_kiem_can_canh.png");
            _runner.SetCaptureCameraOverride(null, null);
            _captureBusy = false;
            onDone?.Invoke();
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
