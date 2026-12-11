using System.Collections.Generic;
using GamePK.Combat;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    internal sealed class TrainingHud
    {
        private VisualElement _overlay;
        private Label _dummyLabel;
        private Label _techLabel;
        private Label _framePrefixLabel;
        private Label _frameAdvLabel;
        private readonly Label[] _inputRows = new Label[TrainingSession.MaxInputEntries];
        private bool _bound;

        public void Bind(VisualElement root)
        {
            if (root == null)
            {
                _bound = false;
                return;
            }

            _overlay = root.Q<VisualElement>("training-overlay");
            _dummyLabel = root.Q<Label>("training-dummy-label");
            _techLabel = root.Q<Label>("training-tech-label");
            _framePrefixLabel = root.Q<Label>("training-frame-prefix");
            _frameAdvLabel = root.Q<Label>("training-frame-adv");

            for (int i = 0; i < _inputRows.Length; i++)
            {
                _inputRows[i] = root.Q<Label>($"training-input-{i}");
            }

            _bound = _overlay != null && _dummyLabel != null && _techLabel != null;
            if (_overlay != null)
            {
                _overlay.style.display = DisplayStyle.None;
            }
        }

        public void Update(MatchRules rules, TrainingSession session)
        {
            if (!_bound)
            {
                return;
            }

            bool show = rules != null && rules.IsTraining && session != null;
            _overlay.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show)
            {
                return;
            }

            _dummyLabel.text = $"DUMMY: {FormatDummyMode(session.Dummy.Mode)}";
            _techLabel.text = session.Dummy.Tech == DummyTech.On ? "TECH: ON" : "TECH: OFF";

            UpdateFrameData(session.FrameTracker.Latest);
            UpdateInputList(session.InputHistoryLines);
        }

        private void UpdateFrameData(FrameAdvantageRecord record)
        {
            if (_framePrefixLabel == null || _frameAdvLabel == null)
            {
                return;
            }

            if (!record.HasValue)
            {
                _framePrefixLabel.text = "Startup -  |  ";
                _frameAdvLabel.text = "-";
                SetAdvantageClass(0);
                return;
            }

            string kindText = record.Kind == ContactKind.Hit
                ? "HIT"
                : record.Kind == ContactKind.Block
                    ? "BLOCK"
                    : "THROW";
            string advText = record.Advantage > 0
                ? $"+{record.Advantage}"
                : record.Advantage.ToString();

            _framePrefixLabel.text = $"Startup {record.Startup}  |  ";
            _frameAdvLabel.text = $"{advText} on {kindText}";
            SetAdvantageClass(record.Advantage);
        }

        private void SetAdvantageClass(int advantage)
        {
            _frameAdvLabel.EnableInClassList("training-frame-adv--plus", advantage > 0);
            _frameAdvLabel.EnableInClassList("training-frame-adv--minus", advantage < 0);
            _frameAdvLabel.EnableInClassList("training-frame-adv--neutral", advantage == 0);
        }

        private void UpdateInputList(IReadOnlyList<string> lines)
        {
            int count = lines != null ? lines.Count : 0;
            for (int i = 0; i < _inputRows.Length; i++)
            {
                Label row = _inputRows[i];
                if (row == null)
                {
                    continue;
                }

                if (i < count)
                {
                    row.text = lines[i];
                    row.style.display = DisplayStyle.Flex;
                }
                else
                {
                    row.text = string.Empty;
                    row.style.display = DisplayStyle.None;
                }
            }
        }

        private static string FormatDummyMode(DummyMode mode)
        {
            switch (mode)
            {
                case DummyMode.Off: return "OFF";
                case DummyMode.Stand: return "STAND";
                case DummyMode.Crouch: return "CROUCH";
                case DummyMode.Jump: return "JUMP";
                case DummyMode.StandBlock: return "STAND BLOCK";
                case DummyMode.CrouchBlock: return "CROUCH BLOCK";
                case DummyMode.BlockAll: return "BLOCK ALL";
                case DummyMode.BlockAfterFirstHit: return "BLOCK AFTER HIT";
                case DummyMode.RandomBlock: return "RANDOM BLOCK";
                default: return "STAND";
            }
        }
    }
}
