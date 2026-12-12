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
        private readonly struct FrameSample
        {
            public int FrameIndex { get; }
            public float Ms { get; }
            public string StepName { get; }
            public int GcDelta { get; }

            public FrameSample(int frameIndex, float ms, string stepName, int gcDelta)
            {
                FrameIndex = frameIndex;
                Ms = ms;
                StepName = stepName;
                GcDelta = gcDelta;
            }
        }

        private static bool _parsed;
        private static AutoCaptureConfig _config;
        private static bool _titleCaptured;
        private static int _skipStatsFrames;
        private static int _gameplayFrameIndex;
        private static int _lastGcTotal;
        private static readonly List<FrameSample> _samples = new List<FrameSample>(2048);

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

        public static void RecordGameplayFrame(float unscaledDeltaTime, string stepName = null)
        {
            if (!IsEnabled || unscaledDeltaTime <= 0f)
            {
                return;
            }

            _gameplayFrameIndex++;
            int gcTotal = GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2);
            int gcDelta = _gameplayFrameIndex == 1 ? 0 : gcTotal - _lastGcTotal;
            _lastGcTotal = gcTotal;

            if (_skipStatsFrames > 0)
            {
                _skipStatsFrames--;
                return;
            }

            if (unscaledDeltaTime > 0.25f)
            {
                return;
            }

            string step = string.IsNullOrEmpty(stepName) ? "khong_ro" : stepName;
            _samples.Add(new FrameSample(_gameplayFrameIndex, unscaledDeltaTime * 1000f, step, gcDelta));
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
            if (IsEnabled && _samples.Count > 0)
            {
                // Bỏ qua 25 khung đầu lúc nạp scene và làm nóng shader để đo chính xác hiệu năng ổn định.
                int start = _samples.Count > 35 ? 25 : 0;
                int count = _samples.Count - start;
                double sum = 0.0;
                FrameSample maxSample = _samples[start];
                float[] sortedMs = new float[count];

                for (int i = 0; i < count; i++)
                {
                    FrameSample sample = _samples[start + i];
                    sortedMs[i] = sample.Ms;
                    sum += sample.Ms;
                    if (sample.Ms > maxSample.Ms)
                    {
                        maxSample = sample;
                    }
                }

                Array.Sort(sortedMs);
                int p99Index = Mathf.Clamp(Mathf.CeilToInt(count * 0.99f) - 1, 0, count - 1);
                float p99Ms = sortedMs[p99Index];
                double avgMs = count > 0 ? sum / count : 0.0;
                string maxAt = $"frame {maxSample.FrameIndex}, buoc {maxSample.StepName}";

                string statsPath = Path.Combine(OutputDirectory, "frame_stats.txt");
                string text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Resolution={0}x{1}\nSamples={2}\nAvgMs={3:F2}\nP99Ms={4:F2}\nMaxMs={5:F2}\nMaxAt={6}\nAvgFps={7:F1}\n",
                    Screen.width,
                    Screen.height,
                    count,
                    avgMs,
                    p99Ms,
                    maxSample.Ms,
                    maxAt,
                    avgMs > 0.01 ? 1000.0 / avgMs : 0.0);
                File.WriteAllText(statsPath, text);
                Debug.Log($"[AutoCapture] Frame stats: avg={avgMs:F2}ms, p99={p99Ms:F2}ms, max={maxSample.Ms:F2}ms ({maxAt}, gcDelta={maxSample.GcDelta}, {count} frames)");
                LogTopSlowFrames(start);
            }

            QuitWithCode(exitCode);
        }

        private static void LogTopSlowFrames(int start)
        {
            List<FrameSample> top = new List<FrameSample>(_samples.Count - start);
            for (int i = start; i < _samples.Count; i++)
            {
                top.Add(_samples[i]);
            }

            top.Sort((a, b) => b.Ms.CompareTo(a.Ms));
            int limit = Mathf.Min(6, top.Count);
            for (int i = 0; i < limit; i++)
            {
                FrameSample s = top[i];
                Debug.Log($"[AutoCapture] Slow#{i + 1}: {s.Ms:F2}ms at frame {s.FrameIndex}, buoc {s.StepName}, gcDelta={s.GcDelta}");
            }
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
