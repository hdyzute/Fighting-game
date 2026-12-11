using System.Collections.Generic;

namespace GamePK.Combat
{
    public enum ContactKind
    {
        None,
        Hit,
        Block,
        Throw
    }

    public readonly struct FrameAdvantageRecord
    {
        public bool HasValue { get; }
        public int Attacker { get; }
        public int Defender { get; }
        public ContactKind Kind { get; }
        public int Startup { get; }
        public int Advantage { get; }
        public int ResolvedTick { get; }

        public FrameAdvantageRecord(
            int attacker,
            int defender,
            ContactKind kind,
            int startup,
            int advantage,
            int resolvedTick)
        {
            HasValue = kind != ContactKind.None;
            Attacker = attacker;
            Defender = defender;
            Kind = kind;
            Startup = startup;
            Advantage = advantage;
            ResolvedTick = resolvedTick;
        }
    }

    public sealed class FrameAdvantageTracker
    {
        private readonly int[] _attackStartTick = { -1, -1 };
        private readonly int[] _throwStartTick = { -1, -1 };
        private readonly int[] _pendingThrowStartup = { 0, 0 };

        private bool _tracking;
        private int _attacker;
        private int _defender;
        private ContactKind _trackedKind;
        private int _trackedStartup;
        private int _contactTick;
        private int _attackerFreeTick;
        private int _defenderFreeTick;
        private int _prevSuperFreezeTicks;

        public FrameAdvantageRecord Latest { get; private set; }
        public bool IsTracking => _tracking;

        public void Reset()
        {
            _attackStartTick[0] = -1;
            _attackStartTick[1] = -1;
            _throwStartTick[0] = -1;
            _throwStartTick[1] = -1;
            _pendingThrowStartup[0] = 0;
            _pendingThrowStartup[1] = 0;
            _tracking = false;
            _attacker = 0;
            _defender = 0;
            _trackedKind = ContactKind.None;
            _trackedStartup = 0;
            _contactTick = -1;
            _attackerFreeTick = -1;
            _defenderFreeTick = -1;
            _prevSuperFreezeTicks = 0;
            Latest = default;
        }

        public void Observe(MatchState state, IReadOnlyList<CombatEvent> events)
        {
            if (state == null)
            {
                return;
            }

            if (state.Phase != MatchPhase.Fighting || state.IsRoundOver)
            {
                _tracking = false;
                _prevSuperFreezeTicks = 0;
                return;
            }

            // Bỏ qua đúng 40 tick dừng tuyệt kỹ khỏi phép đếm Startup của chiêu vừa kích hoạt.
            if (_prevSuperFreezeTicks > 0)
            {
                if (_attackStartTick[0] > 0) _attackStartTick[0]++;
                if (_attackStartTick[1] > 0) _attackStartTick[1]++;
                _prevSuperFreezeTicks = state.SuperFreezeTicks;
                return;
            }

            _prevSuperFreezeTicks = state.SuperFreezeTicks;

            bool p1StartedAttack = false;
            bool p2StartedAttack = false;
            bool startedNewContactThisTick = false;

            if (state.HitstopTicks == 0)
            {
                if (state.P1.Action == FighterAction.ThrowAttempt && state.P1.ActionTick == 1)
                {
                    _throwStartTick[0] = state.Tick;
                }

                if (state.P2.Action == FighterAction.ThrowAttempt && state.P2.ActionTick == 1)
                {
                    _throwStartTick[1] = state.Tick;
                }
            }

            if (events != null)
            {
                bool sawKo = false;
                for (int i = 0; i < events.Count; i++)
                {
                    if (events[i].Type == CombatEventType.KO)
                    {
                        sawKo = true;
                        break;
                    }
                }

                for (int i = 0; i < events.Count; i++)
                {
                    CombatEvent ev = events[i];
                    switch (ev.Type)
                    {
                        case CombatEventType.AttackStarted:
                            if (ev.Player == 1)
                            {
                                _attackStartTick[0] = ev.Tick;
                                p1StartedAttack = true;
                            }
                            else if (ev.Player == 2)
                            {
                                _attackStartTick[1] = ev.Tick;
                                p2StartedAttack = true;
                            }
                            break;

                        case CombatEventType.ThrowGrab:
                            if (ev.Player == 1 || ev.Player == 2)
                            {
                                int idx = ev.Player - 1;
                                int start = _throwStartTick[idx];
                                _pendingThrowStartup[idx] = start > 0 && ev.Tick >= start
                                    ? ev.Tick - start + 1
                                    : CombatConfig.ThrowStartup;
                            }
                            break;

                        case CombatEventType.ThrowTech:
                            _tracking = false;
                            break;

                        case CombatEventType.Hit:
                        case CombatEventType.Blocked:
                            if (!sawKo && (ev.Player == 1 || ev.Player == 2))
                            {
                                int idx = ev.Player - 1;
                                FighterState attackerState = ev.Player == 1 ? state.P1 : state.P2;
                                int start = _attackStartTick[idx];
                                int startup = start > 0 && ev.Tick >= start
                                    ? ev.Tick - start + 1
                                    : (attackerState.CurrentMove != null ? attackerState.CurrentMove.Startup : 0);
                                ContactKind kind = ev.Type == CombatEventType.Hit ? ContactKind.Hit : ContactKind.Block;
                                BeginTracking(ev.Player, ev.Target, kind, startup, ev.Tick);
                                // Nếu người bắn chưởng đã xong hồi chiêu từ trước khi quả chạm, coi như tự do ngay lúc chạm.
                                if (IsFighterFree(attackerState, startedNewAttackThisTick: false))
                                {
                                    _attackerFreeTick = ev.Tick;
                                }
                                startedNewContactThisTick = true;
                            }
                            break;

                        case CombatEventType.ThrowLand:
                            if (!sawKo && (ev.Player == 1 || ev.Player == 2))
                            {
                                int idx = ev.Player - 1;
                                int startup = _pendingThrowStartup[idx] > 0
                                    ? _pendingThrowStartup[idx]
                                    : CombatConfig.ThrowStartup;
                                BeginTracking(ev.Player, ev.Target, ContactKind.Throw, startup, ev.Tick);
                                startedNewContactThisTick = true;
                            }
                            break;
                    }
                }

                if (sawKo)
                {
                    _tracking = false;
                    return;
                }
            }

            if (!_tracking || startedNewContactThisTick || state.Tick <= _contactTick || state.HitstopTicks > 0)
            {
                return;
            }

            FighterState attacker = _attacker == 1 ? state.P1 : state.P2;
            FighterState defender = _defender == 1 ? state.P1 : state.P2;
            bool attackerStartedNewAttack = _attacker == 1 ? p1StartedAttack : p2StartedAttack;
            bool defenderStartedNewAttack = _defender == 1 ? p1StartedAttack : p2StartedAttack;

            if (_attackerFreeTick < 0)
            {
                if (IsInterrupted(attacker.Action))
                {
                    _tracking = false;
                    return;
                }

                // Nếu người đánh hủy đòn sang đòn khác (chain cancel), đòn cũ không kết thúc recovery bình thường.
                if (attacker.Action == FighterAction.Attacking &&
                    attackerStartedNewAttack &&
                    attacker.StartedViaChainCancel)
                {
                    _tracking = false;
                    return;
                }

                if (IsFighterFree(attacker, attackerStartedNewAttack))
                {
                    _attackerFreeTick = state.Tick;
                }
            }

            if (_defenderFreeTick < 0)
            {
                if (IsFighterFree(defender, defenderStartedNewAttack))
                {
                    _defenderFreeTick = state.Tick;
                }
            }

            if (_attackerFreeTick >= 0 && _defenderFreeTick >= 0)
            {
                int advantage = _defenderFreeTick - _attackerFreeTick;
                Latest = new FrameAdvantageRecord(
                    _attacker,
                    _defender,
                    _trackedKind,
                    _trackedStartup,
                    advantage,
                    state.Tick);
                _tracking = false;
            }
        }

        private void BeginTracking(int attacker, int defender, ContactKind kind, int startup, int contactTick)
        {
            _tracking = true;
            _attacker = attacker;
            _defender = defender;
            _trackedKind = kind;
            _trackedStartup = startup;
            _contactTick = contactTick;
            _attackerFreeTick = -1;
            _defenderFreeTick = -1;
        }

        private static bool IsFighterFree(FighterState fighter, bool startedNewAttackThisTick)
        {
            switch (fighter.Action)
            {
                case FighterAction.Standing:
                case FighterAction.Crouching:
                case FighterAction.JumpSquat:
                case FighterAction.ThrowAttempt:
                    return true;
                case FighterAction.Attacking:
                    return startedNewAttackThisTick && fighter.ActionTick == 1 && !fighter.StartedViaChainCancel;
                default:
                    return false;
            }
        }

        private static bool IsInterrupted(FighterAction action)
        {
            return action == FighterAction.Hitstun ||
                   action == FighterAction.AirHitstun ||
                   action == FighterAction.Blockstun ||
                   action == FighterAction.KnockedDown ||
                   action == FighterAction.Thrown ||
                   action == FighterAction.KoLaunched;
        }
    }
}
