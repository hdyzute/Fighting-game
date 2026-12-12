using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace GamePK.Runtime
{
    public readonly struct AutoCaptureConfig
    {
        public bool Enabled { get; }
        public string OutputDirectory { get; }

        public AutoCaptureConfig(bool enabled, string outputDirectory)
        {
            Enabled = enabled;
            OutputDirectory = outputDirectory ?? string.Empty;
        }

        public static bool TryParse(string[] args, out AutoCaptureConfig config, out string error)
        {
            config = new AutoCaptureConfig(false, string.Empty);
            error = null;

            if (args == null || args.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < args.Length; i++)
            {
                if (!string.Equals(args[i], "-chupanh", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (i + 1 >= args.Length)
                {
                    error = "Missing output directory argument after -chupanh.";
                    return false;
                }

                string dir = args[i + 1];
                if (string.IsNullOrWhiteSpace(dir) || dir.StartsWith("-", StringComparison.Ordinal))
                {
                    error = "Invalid or missing output directory after -chupanh.";
                    return false;
                }

                config = new AutoCaptureConfig(true, dir.Trim());
                return true;
            }

            return true;
        }
    }

    public static class AutoCaptureSession
    {
        private static bool _parsed;
        private static AutoCaptureConfig _config;
        private static bool _titleCaptured;
        private static int _skipStatsFrames;
        private static readonly List<float> _frameTimesMs = new List<float>(2048);

        public static bool IsEnabled
        {
            get
            {
                EnsureParsed();
                return _config.Enabled;
            }
        }

        public static string OutputDirectory
        {
            get
            {
                EnsureParsed();
                return _config.OutputDirectory;
            }
        }

        public static bool TitleCaptured
        {
            get => _titleCaptured;
            set => _titleCaptured = value;
        }

        private static void EnsureParsed()
        {
            if (_parsed)
            {
                return;
            }

            _parsed = true;
            if (!AutoCaptureConfig.TryParse(Environment.GetCommandLineArgs(), out _config, out string error))
            {
                Debug.LogError("[AutoCapture] " + error);
                _config = new AutoCaptureConfig(false, string.Empty);
                QuitWithCode(1);
                return;
            }

            if (_config.Enabled)
            {
                Directory.CreateDirectory(_config.OutputDirectory);
                Debug.Log($"[AutoCapture] Enabled. Output directory: {_config.OutputDirectory}");
            }
        }

        public static AutoCaptureScript AttachIfEnabled(MatchRunner runner)
        {
            if (!IsEnabled || runner == null)
            {
                return null;
            }

            AutoCaptureScript script = runner.gameObject.AddComponent<AutoCaptureScript>();
            script.Initialize(runner);
            return script;
        }

        public static void RecordGameplayFrame(float unscaledDeltaTime)
        {
            if (!IsEnabled || unscaledDeltaTime <= 0f)
            {
                return;
            }

            if (_skipStatsFrames > 0)
            {
                _skipStatsFrames--;
                return;
            }

            if (unscaledDeltaTime > 0.25f)
            {
                return;
            }

            _frameTimesMs.Add(unscaledDeltaTime * 1000f);
        }

        public static string SavePng(string fileName, Texture2D tex)
        {
            string fullPath = Path.Combine(OutputDirectory, fileName);
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(fullPath, png);
            // Bỏ qua 3 khung kế tiếp sau khi ghi PNG ra đĩa để không tính độ trễ I/O vào khung hình gameplay.
            _skipStatsFrames = 3;
            Debug.Log($"[AutoCapture] Saved {fullPath} ({tex.width}x{tex.height})");
            return fullPath;
        }

        public static void WriteFrameStatsAndQuit(int exitCode)
        {
            if (IsEnabled && _frameTimesMs.Count > 0)
            {
                // Bỏ qua 25 khung đầu lúc nạp scene và làm nóng shader để đo chính xác hiệu năng ổn định.
                int start = _frameTimesMs.Count > 35 ? 25 : 0;
                double sum = 0.0;
                float maxMs = 0f;
                int count = 0;

                for (int i = start; i < _frameTimesMs.Count; i++)
                {
                    float ms = _frameTimesMs[i];
                    sum += ms;
                    if (ms > maxMs) maxMs = ms;
                    count++;
                }

                double avgMs = count > 0 ? sum / count : 0.0;
                string statsPath = Path.Combine(OutputDirectory, "frame_stats.txt");
                string text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Resolution={0}x{1}\nSamples={2}\nAvgMs={3:F2}\nMaxMs={4:F2}\nAvgFps={5:F1}\n",
                    Screen.width,
                    Screen.height,
                    count,
                    avgMs,
                    maxMs,
                    avgMs > 0.01 ? 1000.0 / avgMs : 0.0);
                File.WriteAllText(statsPath, text);
                Debug.Log($"[AutoCapture] Frame stats: avg={avgMs:F2}ms, max={maxMs:F2}ms ({count} frames)");
            }

            QuitWithCode(exitCode);
        }

        private static void QuitWithCode(int exitCode)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(exitCode);
#endif
        }
    }
}
