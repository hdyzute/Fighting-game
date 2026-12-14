using System;
using UnityEngine;
using UnityEngine.UI;

namespace GamePK.Runtime
{
    /// <summary>
    /// Chế độ thử nghiệm pixel art (-pixel): vẽ camera trận đấu vào RenderTexture cao 270px lọc Point
    /// rồi phóng lên toàn màn hình phía dưới HUD (UI Toolkit giữ nguyên độ phân giải gốc cho chữ sắc nét).
    /// </summary>
    public sealed class PixelModeController : MonoBehaviour
    {
        public const int TargetPixelHeight = 270;
        public const float PixelOutlineMultiplier = 2.15f;

        private static readonly int PixelOutlineScaleId = Shader.PropertyToID("_PixelOutlineScale");
        private static bool _parsed;
        private static bool _enabled;

        private Camera _targetCamera;
        private RenderTexture _pixelRt;
        private GameObject _canvasGo;
        private RawImage _displayImage;
        private int _lastWidth;
        private int _lastHeight;

        public static bool IsEnabled
        {
            get
            {
                if (!_parsed)
                {
                    _parsed = true;
                    _enabled = HasPixelFlag(Environment.GetCommandLineArgs());
                }

                return _enabled;
            }
        }

        public static bool HasPixelFlag(string[] args)
        {
            if (args == null)
            {
                return false;
            }

            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-pixel", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public static PixelModeController AttachIfEnabled(Camera targetCamera)
        {
            Shader.SetGlobalFloat(PixelOutlineScaleId, IsEnabled ? PixelOutlineMultiplier : 1f);
            if (!IsEnabled || targetCamera == null)
            {
                return null;
            }

            PixelModeController existing = targetCamera.GetComponent<PixelModeController>();
            if (existing != null)
            {
                return existing;
            }

            PixelModeController ctrl = targetCamera.gameObject.AddComponent<PixelModeController>();
            ctrl.Initialize(targetCamera);
            return ctrl;
        }

        private void Initialize(Camera targetCamera)
        {
            _targetCamera = targetCamera;
            BuildDisplayCanvas();
            RebuildRenderTextureIfNeeded();
            Debug.Log($"[PixelMode] Enabled at {_pixelRt.width}x{_pixelRt.height} (Point filter, outline x{PixelOutlineMultiplier:F2}).");
        }

        private void LateUpdate()
        {
            RebuildRenderTextureIfNeeded();
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat(PixelOutlineScaleId, 1f);
            if (_targetCamera != null && _targetCamera.targetTexture == _pixelRt)
            {
                _targetCamera.targetTexture = null;
            }

            if (_pixelRt != null)
            {
                _pixelRt.Release();
                Destroy(_pixelRt);
                _pixelRt = null;
            }

            if (_canvasGo != null)
            {
                Destroy(_canvasGo);
                _canvasGo = null;
            }
        }

        private void BuildDisplayCanvas()
        {
            _canvasGo = new GameObject("PixelModeCanvas");
            Canvas canvas = _canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;

            GameObject imgGo = new GameObject("PixelModeDisplay");
            imgGo.transform.SetParent(_canvasGo.transform, false);
            RectTransform rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _displayImage = imgGo.AddComponent<RawImage>();
            _displayImage.color = Color.white;
            _displayImage.raycastTarget = false;
        }

        private void RebuildRenderTextureIfNeeded()
        {
            if (_targetCamera == null)
            {
                return;
            }

            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            if (_pixelRt != null && sw == _lastWidth && sh == _lastHeight)
            {
                return;
            }

            _lastWidth = sw;
            _lastHeight = sh;

            int rtHeight = TargetPixelHeight;
            int rtWidth = Mathf.Max(160, Mathf.RoundToInt(rtHeight * (sw / (float)sh)));

            if (_pixelRt != null)
            {
                if (_targetCamera.targetTexture == _pixelRt)
                {
                    _targetCamera.targetTexture = null;
                }

                _pixelRt.Release();
                Destroy(_pixelRt);
            }

            _pixelRt = new RenderTexture(rtWidth, rtHeight, 24, RenderTextureFormat.Default)
            {
                name = "GamePK_PixelRT",
                filterMode = FilterMode.Point,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            _pixelRt.Create();

            _targetCamera.targetTexture = _pixelRt;
            if (_displayImage != null)
            {
                _displayImage.texture = _pixelRt;
            }
        }
    }
}
