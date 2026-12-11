using System.Collections.Generic;
using GamePK.Combat;

namespace GamePK.Runtime
{
    public sealed class TrainingSession
    {
        public const int MaxInputEntries = 12;

        private readonly List<string> _inputLines = new List<string>(MaxInputEntries);
        private bool _hasRecordedInput;
        private int _lastDir = 5;
        private InputButtons _lastAttackButtons;

        public DummyController Dummy { get; }
        public FrameAdvantageTracker FrameTracker { get; }
        public IReadOnlyList<string> InputHistoryLines => _inputLines;

        public TrainingSession(uint dummySeed = 12345u)
        {
            Dummy = new DummyController(DummyMode.Stand, DummyTech.Off, dummySeed);
            FrameTracker = new FrameAdvantageTracker();
        }

        public void OnEnterTrainingMode()
        {
            Dummy.SetMode(DummyMode.Stand);
            Dummy.SetTech(DummyTech.Off);
            ResetDisplayState();
        }

        public void OnResetMatch()
        {
            Dummy.ResetTransientState();
            ResetDisplayState();
        }

        public void OnTrainingAutoReset()
        {
            Dummy.ResetTransientState();
        }

        public void CycleDummyMode()
        {
            Dummy.CycleMode();
        }

        public void ToggleDummyTech()
        {
            Dummy.ToggleTech();
        }

        public FrameInput ResolveP2Input(MatchState state, MatchRules rules, FrameInput humanP2Input)
        {
            if (Dummy.IsControllingP2(rules))
            {
                return Dummy.ComputeInput(state, rules);
            }

            return humanP2Input;
        }

        public void ObserveTick(
            MatchState state,
            MatchRules rules,
            IReadOnlyList<CombatEvent> events,
            FrameInput p1Input)
        {
            if (rules == null || !rules.IsTraining)
            {
                return;
            }

            FrameTracker.Observe(state, events);
            RecordP1InputChange(p1Input);
        }

        private void ResetDisplayState()
        {
            FrameTracker.Reset();
            _inputLines.Clear();
            _hasRecordedInput = false;
            _lastDir = 5;
            _lastAttackButtons = InputButtons.None;
        }

        private void RecordP1InputChange(FrameInput input)
        {
            int dir = 5 + input.HorizontalDirection + input.VerticalDirection * 3;
            InputButtons atk = input.Buttons & (InputButtons.Light | InputButtons.Medium | InputButtons.Heavy | InputButtons.Special | InputButtons.Super);

            if (!_hasRecordedInput)
            {
                if (dir == 5 && atk == InputButtons.None)
                {
                    return;
                }

                _hasRecordedInput = true;
            }
            else if (dir == _lastDir && atk == _lastAttackButtons)
            {
                return;
            }

            _lastDir = dir;
            _lastAttackButtons = atk;

            string entry = FormatInputEntry(dir, atk);
            _inputLines.Insert(0, entry);
            if (_inputLines.Count > MaxInputEntries)
            {
                _inputLines.RemoveAt(_inputLines.Count - 1);
            }
        }

        private static string FormatInputEntry(int numpadDir, InputButtons atk)
        {
            bool l = (atk & InputButtons.Light) != 0;
            bool m = (atk & InputButtons.Medium) != 0;
            bool h = (atk & InputButtons.Heavy) != 0;
            bool sp = (atk & InputButtons.Special) != 0;
            bool su = (atk & InputButtons.Super) != 0;

            if (!l && !m && !h && !sp && !su)
            {
                return numpadDir.ToString();
            }

            string buttons = string.Empty;
            if (l) buttons = "L";
            if (m) buttons = buttons.Length > 0 ? buttons + " M" : "M";
            if (h) buttons = buttons.Length > 0 ? buttons + " H" : "H";
            if (sp) buttons = buttons.Length > 0 ? buttons + " U" : "U";
            if (su) buttons = buttons.Length > 0 ? buttons + " I" : "I";
            return $"{numpadDir}  {buttons}";
        }
    }
}
