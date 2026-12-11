using GamePK.Combat;

namespace GamePK.Runtime
{
    public sealed class MatchOpponentManager
    {
        private readonly CpuProfile _easyProfile;
        private readonly CpuProfile _normalProfile;
        private readonly CpuProfile _hardProfile;
        private readonly CpuController _cpu;
        private uint _seedCounter = 1001u;

        public CpuOpponentMode Mode { get; private set; }

        public MatchOpponentManager(CpuProfile easy, CpuProfile normal, CpuProfile hard)
        {
            _easyProfile = easy ?? CpuProfile.Easy;
            _normalProfile = normal ?? CpuProfile.Normal;
            _hardProfile = hard ?? CpuProfile.Hard;

            // Mặc định khi mở game: CPU NORMAL để chơi thử được ngay.
            Mode = CpuOpponentMode.CpuNormal;
            _cpu = new CpuController(2, _normalProfile, _seedCounter);
        }

        public bool IsCpuActive(MatchRules rules)
        {
            return rules != null && !rules.IsTraining && Mode != CpuOpponentMode.Human;
        }

        public void SetMode(CpuOpponentMode mode)
        {
            Mode = mode;
            ApplyCurrentProfile();
        }

        public CpuOpponentMode CycleMode()
        {
            int next = ((int)Mode + 1) % 4;
            Mode = (CpuOpponentMode)next;
            ApplyCurrentProfile();
            return Mode;
        }

        public void OnResetMatch()
        {
            _seedCounter += 7919u;
            ApplyCurrentProfile();
        }

        public FrameInput ResolveP2Input(MatchState state, MatchRules rules, FrameInput humanP2Input)
        {
            if (IsCpuActive(rules))
            {
                return _cpu.ComputeInput(state);
            }

            return humanP2Input;
        }

        public string GetHudLabel(MatchRules rules)
        {
            if (!IsCpuActive(rules))
            {
                return string.Empty;
            }

            switch (Mode)
            {
                case CpuOpponentMode.CpuEasy:
                    return "CPU EASY";
                case CpuOpponentMode.CpuNormal:
                    return "CPU NORMAL";
                case CpuOpponentMode.CpuHard:
                    return "CPU HARD";
                default:
                    return string.Empty;
            }
        }

        public string GetDebugStatus(MatchRules rules)
        {
            if (rules != null && rules.IsTraining)
            {
                return "DUMMY";
            }

            if (Mode == CpuOpponentMode.Human)
            {
                return "HUMAN";
            }

            return $"{GetHudLabel(rules)} [{_cpu.CurrentStatus}]";
        }

        private void ApplyCurrentProfile()
        {
            CpuProfile profile;
            switch (Mode)
            {
                case CpuOpponentMode.CpuEasy:
                    profile = _easyProfile;
                    break;
                case CpuOpponentMode.CpuHard:
                    profile = _hardProfile;
                    break;
                case CpuOpponentMode.CpuNormal:
                default:
                    profile = _normalProfile;
                    break;
            }

            _cpu.SetProfile(profile);
        }
    }
}
