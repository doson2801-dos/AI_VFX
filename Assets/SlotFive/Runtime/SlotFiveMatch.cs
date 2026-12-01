using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SlotFive
{
    /// <summary>
    /// Idle: waiting for the player's swap. Spinning: the board animates the swap and every cascade wave (match-3; the
    /// name is kept from the slot version). Resolving: casts fly. FoeWait: before the foe moves. Ended: match over.
    /// </summary>
    public enum Phase { Idle, Spinning, Resolving, FoeWait, Ended, BonusWait }
    public enum Reject { None, NotYourTurn, Busy, Ended, NoMatch, NotAdjacent }

    /// <summary>One projectile of the cast schedule (brief 4.10). Times are ms from the start of resolving.</summary>
    public sealed class Cast
    {
        public int ChainIndex;
        public Kind Kind;
        public int Icon;
        /// <summary>Side the projectile flies to.</summary>
        public Side Target;
        /// <summary>Mean of the chain's cell centers, game px.</summary>
        public Vector2 From;
        /// <summary>Center of the target's fighter box, game px.</summary>
        public Vector2 To;
        public int Value;
        public int LaunchMs;
        public int ImpactMs;
        public bool Launched;
        public bool Impacted;
        /// <summary>Damage casts: part taken by the displayed shield on impact (drives sf_block).</summary>
        public int Absorbed;
        /// <summary>FX tier of its chain (Chain.FxTier, display only): 0 normal .. 4 big combo.</summary>
        public int Tier;
        /// <summary>Its chain was a critical hit / was dodged (brief_match3 14; display only).</summary>
        public bool Crit, Dodged;
    }

    /// <summary>
    /// Match flow of the match-3 scene (Docs/SlotFive/brief_match3.md; casts and displayed hp as brief 4.10): swap,
    /// cascade waves on a timeline, cast schedule, foe turn, displayed hp / shield. Plain class driven by Tick(ms), so it
    /// runs the same in the game and in EditMode tests. It only plays back what <see cref="Match3Battle"/> decided.
    /// </summary>
    public sealed class SlotFiveMatch
    {
        private readonly SlotFiveTuning _live;
        private SlotFiveTuning _tuning;
        private Match3Battle _battle;
        /// <summary>Level foe picker; null = the greedy foe (no level, or a level that keeps the default AI).</summary>
        private Match3MoveAi _foeAi;
        private double _phaseStart;
        private readonly List<(int time, bool impact, int cast)> _events = new List<(int, bool, int)>();
        private int _nextEvent;
        /// <summary>Board timeline of the current move: (ms from the swap, kind, wave). Kind 0 clear, 1 fall, 2 settled.</summary>
        private readonly List<(int time, int kind, int wave)> _board = new List<(int, int, int)>();
        private int _nextBoard;

        public SlotFiveMatch(SlotFiveTuning live)
        {
            _live = live;
            StartMatch(null, null);
        }

        // ------------------------------------------------------------ state

        public uint Seed { get; private set; }
        public int MatchIndex { get; private set; }
        public double Clock { get; private set; }
        public Phase Phase { get; private set; }
        public BattleState State => _battle.GetState();
        public int Element => _battle.Element;
        public int[] ActiveIcons => _battle.ActiveIcons;
        /// <summary>The logic board (already the result of the move being animated).</summary>
        public int[][] Grid => _battle.GetGrid();
        /// <summary>Tiers of the logic board (1 normal, 2 Power, 3 Nova; brief_match3 8).</summary>
        public int[][] Tiers => _battle.GetTiers();
        public SlotFiveTuning MatchTuning => _tuning;
        /// <summary>Level of the running match (brief_match3 12); null = no level, the global tuning as is.</summary>
        public LevelDef Level { get; private set; }
        /// <summary>Hero vs monster fight of the running match (brief_match3 13); null = none. Exclusive with Level.</summary>
        public Encounter Encounter { get; private set; }

        public Side? LastSide { get; private set; }
        /// <summary>The move being animated / just played (null before the first one).</summary>
        public Match3Move LastMove { get; private set; }
        public List<Chain> LastChains => LastMove?.Chains ?? new List<Chain>();

        public int RejectedSpins { get; private set; }
        public Reject LastReject { get; private set; }

        /// <summary>Length of the board animation of the last move (swap + every wave), ms.</summary>
        public int LastSpinMs { get; private set; }
        public int LastResolveMs { get; private set; }
        /// <summary>Waves already cleared / already fallen in the move being animated.</summary>
        public int WavesCleared { get; private set; }
        public int WavesFallen { get; private set; }

        public bool LegendOpen { get; private set; }
        public bool FastMode { get; private set; }
        public double LastTimeScale { get; private set; } = 1;
        public int LastFoeDelayMs { get; private set; }
        /// <summary>Timing of the current (or last) turn, already scaled by LastTimeScale.</summary>
        public TurnTiming Timing { get; private set; }

        public List<Cast> LastCasts { get; } = new List<Cast>();
        /// <summary>
        /// Set by a view whose effects must finish before anything flies: unscaled ms from the start of resolving to the
        /// earliest cast for these chains. The first launch is the later of this and sfCastDelayMs, and resolving grows
        /// with it. Null (tests) keeps the brief's timing.
        /// </summary>
        public Func<IReadOnlyList<Chain>, int> CastHoldMs;
        public int CastsInFlight { get; private set; }

        private readonly int[] _displayHp = new int[2];
        private readonly int[] _displayShield = new int[2];
        public int DisplayHp(Side s) => _displayHp[(int)s];
        public int DisplayShield(Side s) => _displayShield[(int)s];
        private readonly int[] _displayMp = new int[2];
        /// <summary>MP as shown: grows when a Mana cast lands (the logic adds it at the move).</summary>
        public int DisplayMp(Side s) => _displayMp[(int)s];

        /// <summary>Elapsed ms in the current phase.</summary>
        public double PhaseElapsed => Clock - _phaseStart;

        /// <summary>
        /// Art lead 2026-12-01 ("nổ lần nào bay lần đó"): each chain's cast launches right after its own wave clears,
        /// during the cascade, instead of all casts waiting for the board to settle. Off = brief 4.10 schedule.
        /// Cast.LaunchMs / ImpactMs stay relative to the (planned) resolve start, so early casts have negative times.
        /// </summary>
        public bool CastsPerWave;
        /// <summary>Match clock of the move's (planned) resolve start: Cast.LaunchMs / ImpactMs are relative to it.</summary>
        public double CastBase { get; private set; }
        /// <summary>Cast time now (ms from CastBase): use it with Cast.LaunchMs / ImpactMs in any phase.</summary>
        public double CastElapsed => Clock - CastBase;

        // ------------------------------------------------------------ events for the view

        public event Action MatchStarted;
        /// <summary>A swap that will resolve starts (side, a, b); LastMove holds the whole result.</summary>
        public event Action<Side, Cell, Cell> SwapStarted;
        /// <summary>The player's swap had no run: the gems go and come back, the turn is not used.</summary>
        public event Action<Cell, Cell> SwapRejected;
        /// <summary>Wave k clears its cells (LastMove.Steps[k]).</summary>
        public event Action<int> WaveCleared;
        /// <summary>Wave k's gems fall and the refill drops in.</summary>
        public event Action<int> WaveFalling;
        /// <summary>The board is still; true when it was reshuffled because no move was left.</summary>
        public event Action<bool> BoardSettled;
        public event Action ResolveStarted;
        public event Action<Cast> CastLaunched;
        /// <summary>Cast, then the change applied to the receiver: hp delta (signed) and shield delta (signed).</summary>
        public event Action<Cast, int, int> CastImpacted;
        public event Action<BattleStatus> MatchEnded;
        public event Action LegendChanged;

        // ------------------------------------------------------------ commands

        /// <summary>The player's swap of a and b. Rejected unless idle on the player's turn; a swap without a run bounces.</summary>
        public bool RequestSwap(Cell a, Cell b)
        {
            Reject reject = Reject.None;
            if (Phase == Phase.Ended || State.Status != BattleStatus.Playing) reject = Reject.Ended;
            else if (Phase == Phase.Spinning || Phase == Phase.Resolving) reject = Reject.Busy;
            else if (State.Turn != Side.Player || Phase == Phase.FoeWait) reject = Reject.NotYourTurn;
            else if (!Match3Rules.Inside(a) || !Match3Rules.Inside(b) || !Match3Rules.Adjacent(a, b)) reject = Reject.NotAdjacent;
            else if (!_battle.IsValidSwap(a, b)) reject = Reject.NoMatch;
            if (reject != Reject.None)
            {
                RejectedSpins++;
                LastReject = reject;
                if (reject == Reject.NoMatch)
                {
                    SnapshotTimeScale();                     // the bounce plays at the current speed
                    SwapRejected?.Invoke(a, b);
                }
                return false;
            }
            // The player's turn starts on the swap: snapshot the time scale now (brief 4.11).
            SnapshotTimeScale();
            BeginMove(Clock, a, b);
            return true;
        }

        /// <summary>A valid move for the player (the foe's pick), or null; for a hint button.</summary>
        public (Cell A, Cell B)? Hint() => State.Status == BattleStatus.Playing ? _battle.ChooseMove() : null;

        /// <summary>New match (R, #sf-new; Enter after the end). Refused while the board animates.</summary>
        public bool NewMatch()
        {
            if (Phase == Phase.Spinning) return false;
            MatchIndex++;
            StartMatch(null, null);
            return true;
        }

        /// <summary>Dev/test hook: restart the current match index with an optional seed and setup (board, refills).</summary>
        public void LoadMatch(uint? seed, BattleSetup setup) => StartMatch(seed, setup);

        /// <summary>
        /// Plays this level from now on (new matches too) and restarts the current match with it (brief_match3 12).
        /// Null goes back to the global tuning. seed / setup as LoadMatch; null = the level's fixed seed / start board.
        /// </summary>
        public void LoadLevel(LevelDef level, uint? seed = null, BattleSetup setup = null)
        {
            Level = level;
            Encounter = null;
            StartMatch(seed, setup);
        }

        /// <summary>
        /// Plays this hero vs monster fight from now on (new matches too) and restarts the match (brief_match3 13): hp and
        /// value multipliers from the level curve, monster AI from the difficulty band. Null = back to the plain match.
        /// </summary>
        public void LoadEncounter(Encounter encounter, uint? seed = null, BattleSetup setup = null)
        {
            Encounter = encounter;
            Level = null;
            StartMatch(seed, setup);
        }

        /// <summary>Queues icons for the next refills of the running match (tests, dev tools).</summary>
        public void ForceRefill(IEnumerable<int> icons) => _battle.ForceRefill(icons);

        /// <summary>F / #sf-fast. Never rejected; takes effect from the next turn.</summary>
        public void ToggleFast() => FastMode = !FastMode;

        public void ToggleLegend() => SetLegend(!LegendOpen);
        public void CloseLegend() => SetLegend(false);

        private void SetLegend(bool open)
        {
            if (LegendOpen == open) return;
            LegendOpen = open;
            LegendChanged?.Invoke();
        }

        // ------------------------------------------------------------ clock

        /// <summary>Advances the match by dt ms, firing every deadline in order (large steps are exact too).</summary>
        public void Tick(double dtMs)
        {
            double target = Clock + Math.Max(0, dtMs);
            while (true)
            {
                double next = NextDeadline();
                if (next > target) break;
                Clock = Math.Max(Clock, next);
                FireDeadline();
            }
            Clock = target;
        }

        private double NextDeadline()
        {
            switch (Phase)
            {
                case Phase.Spinning:
                {
                    double board = _nextBoard < _board.Count ? _phaseStart + _board[_nextBoard].time : _phaseStart + LastSpinMs;
                    return Math.Min(board, NextCastDeadline());
                }
                case Phase.Resolving:
                    return _nextEvent < _events.Count ? CastBase + _events[_nextEvent].time : _phaseStart + LastResolveMs;
                case Phase.FoeWait:
                    return _phaseStart + LastFoeDelayMs;
                default:
                    return double.PositiveInfinity;
            }
        }

        /// <summary>Next cast event that may fire before the resolve starts (CastsPerWave only).</summary>
        private double NextCastDeadline() =>
            CastsPerWave && _nextEvent < _events.Count && _events[_nextEvent].time < 0 ? CastBase + _events[_nextEvent].time
                : double.PositiveInfinity;

        private void FireDeadline()
        {
            switch (Phase)
            {
                case Phase.Spinning:
                {
                    double board = _nextBoard < _board.Count ? _phaseStart + _board[_nextBoard].time : _phaseStart + LastSpinMs;
                    if (NextCastDeadline() < board) FireCastEvent(_events[_nextEvent++]);   // a wave's cast, mid-cascade
                    else if (_nextBoard < _board.Count) FireBoardEvent(_board[_nextBoard++]);
                    else BeginResolving(_phaseStart + LastSpinMs);
                    break;
                }
                case Phase.Resolving:
                    if (_nextEvent < _events.Count) FireCastEvent(_events[_nextEvent++]);
                    else EndResolving(_phaseStart + LastResolveMs);
                    break;
                case Phase.FoeWait:
                    var pick = _foeAi != null ? _foeAi.Choose(_battle) : _battle.ChooseMove();
                    if (pick.HasValue) BeginMove(_phaseStart + LastFoeDelayMs, pick.Value.A, pick.Value.B);
                    else { Phase = Phase.Idle; }   // cannot happen: the board is reshuffled whenever no move is left
                    break;
            }
        }

        // ------------------------------------------------------------ phases

        private void StartMatch(uint? seed, BattleSetup setup)
        {
            // TUNING is snapshotted when a match starts (brief 4.8).
            _tuning = SlotFiveLevels.TuningOf(Level, _live);
            Seed = seed ?? Level?.FixedSeed ?? unchecked((uint)(_tuning.sfSeed + MatchIndex));
            if (Encounter != null)
            {
                _battle = Encounter.CreateBattle(_tuning, Seed, setup);
                _foeAi = Encounter.FoeAi(Seed);
            }
            else
            {
                _battle = SlotFiveLevels.CreateBattle(Level, _tuning, Seed, setup);
                _foeAi = SlotFiveLevels.FoeAi(Level, Seed);
            }
            Phase = State.Turn == Side.Player ? Phase.Idle : Phase.FoeWait;
            _phaseStart = Clock;
            LastSide = null;
            LastMove = null;
            LastReject = Reject.None;
            RejectedSpins = 0;
            LastSpinMs = 0;
            LastResolveMs = 0;
            WavesCleared = WavesFallen = 0;
            LastCasts.Clear();
            CastsInFlight = 0;
            _events.Clear();
            _nextEvent = 0;
            _board.Clear();
            _nextBoard = 0;
            var s = State;
            _displayHp[(int)Side.Player] = s.Player.Hp;
            _displayHp[(int)Side.Foe] = s.Foe.Hp;
            _displayShield[(int)Side.Player] = s.Player.Shield;
            _displayShield[(int)Side.Foe] = s.Foe.Shield;
            _displayMp[(int)Side.Player] = s.Player.Mp;
            _displayMp[(int)Side.Foe] = s.Foe.Mp;
            SetLegend(false);
            SnapshotTimeScale();
            MatchStarted?.Invoke();
        }

        private void SnapshotTimeScale()
        {
            LastTimeScale = FastMode ? _tuning.sfFastFactor : 1;
            Timing = TurnTiming.From(_tuning).Scaled(LastTimeScale);
            LastFoeDelayMs = Timing.FoeDelayMs;
        }

        private void BeginMove(double at, Cell a, Cell b)
        {
            _phaseStart = at;
            Phase = Phase.Spinning;
            SetLegend(false);
            var side = State.Turn;
            LastMove = _battle.MakeMove(a, b);
            LastSide = side;
            // The mover's displayed shield goes to 0 as the move starts (brief 4.10); an extra turn keeps it (brief_match3 11).
            if (!LastMove.WasExtraTurn) _displayShield[(int)side] = 0;
            WavesCleared = WavesFallen = 0;

            // Board timeline: swap, then for each wave clear and fall; a reshuffle adds one clear-length beat.
            var t = Timing;
            _board.Clear();
            _nextBoard = 0;
            int time = t.SwapMs;
            for (int k = 0; k < LastMove.Steps.Count; k++)
            {
                _board.Add((time, 0, k));
                time += ClearMsOf(k);
                _board.Add((time, 1, k));
                time += t.FallMs;
            }
            if (LastMove.Shuffled) time += t.ClearMs;
            _board.Add((time, 2, -1));
            LastSpinMs = time;

            CastBase = at + LastSpinMs;
            BuildCasts(side);
            var held = t;
            held.CastDelayMs = FirstLaunchMs();
            LastResolveMs = SlotFiveCast.ResolveMs(LastMove.Chains, held);
            if (CastsPerWave)
            {
                // Casts already flying during the cascade: resolving only waits for what is left.
                int last = int.MinValue;
                foreach (var c in LastCasts) last = Math.Max(last, c.ImpactMs);
                LastResolveMs = LastCasts.Count == 0 ? LastResolveMs : Math.Max(t.ResolveMs, last + t.CastTailMs);
            }
            SwapStarted?.Invoke(side, a, b);
        }

        private void FireBoardEvent((int time, int kind, int wave) e)
        {
            switch (e.kind)
            {
                case 0: WavesCleared = e.wave + 1; WaveCleared?.Invoke(e.wave); break;
                case 1: WavesFallen = e.wave + 1; WaveFalling?.Invoke(e.wave); break;
                default: BoardSettled?.Invoke(LastMove.Shuffled); break;
            }
        }

        /// <summary>
        /// Clear beat of wave k of the move being animated (scaled): a combo wave gets two beats, so the conversion,
        /// beams and wide blasts have room (brief_match3 9.5).
        /// </summary>
        public int ClearMsOf(int k) =>
            LastMove != null && k >= 0 && k < LastMove.Steps.Count && LastMove.Steps[k].Combo != null ? 2 * Timing.ClearMs : Timing.ClearMs;

        /// <summary>Resolve time of the first cast launch: sfCastDelayMs, or later while the view holds the casts.</summary>
        private int FirstLaunchMs()
        {
            int hold = CastHoldMs != null && LastMove.Chains.Count > 0 ? (int)(CastHoldMs(LastMove.Chains) * LastTimeScale) : 0;
            return Math.Max(Timing.CastDelayMs, hold);
        }

        private void BuildCasts(Side side)
        {
            LastCasts.Clear();
            _events.Clear();
            _nextEvent = 0;
            CastsInFlight = 0;
            var chains = LastMove.Chains;
            var order = SlotFiveCast.Order(chains);
            var t = Timing;
            int firstLaunch = FirstLaunchMs();
            var perWave = CastsPerWave ? WaveLaunchMs(order) : null;
            for (int k = 0; k < order.Count; k++)
            {
                var chain = chains[order[k]];
                var from = Vector2.zero;
                foreach (var c in chain.Cells) from += SlotFiveLayout.CellCenter(c.X, c.Y);
                from /= chain.Cells.Length;
                var target = chain.Kind == Kind.Damage ? Battle.Other(side) : side;
                int launch = perWave != null ? perWave[k] : firstLaunch + k * t.CastStaggerMs;
                LastCasts.Add(new Cast
                {
                    ChainIndex = order[k], Kind = chain.Kind, Icon = chain.Icon, Target = target,
                    From = from, To = SlotFiveLayout.Fighter(target).center, Value = chain.Value,
                    LaunchMs = launch, ImpactMs = launch + t.CastFlightMs, Tier = chain.FxTier, Crit = chain.Crit, Dodged = chain.Dodged,
                });
            }
            for (int k = 0; k < LastCasts.Count; k++)
            {
                _events.Add((LastCasts[k].LaunchMs, false, k));
                _events.Add((LastCasts[k].ImpactMs, true, k));
            }
            // Chronological; on a tie a launch (false) goes before an impact, then by cast order.
            _events.Sort((a, b) => a.time != b.time ? a.time - b.time : a.impact != b.impact ? (a.impact ? 1 : -1) : a.cast - b.cast);
        }

        /// <summary>
        /// CastsPerWave: launch of each fired chain (index in order), ms from the resolve start: its wave's clear on
        /// the board timeline + the view's cast hold for that wave's chains (or sfCastDelayMs), staggered within a wave.
        /// </summary>
        private int[] WaveLaunchMs(List<int> order)
        {
            var t = Timing;
            var chains = LastMove.Chains;
            var clearAt = new Dictionary<int, int>();
            foreach (var e in _board) if (e.kind == 0 && !clearAt.ContainsKey(e.wave)) clearAt[e.wave] = e.time;
            var launch = new int[order.Count];
            var countInWave = new Dictionary<int, int>();
            for (int k = 0; k < order.Count; k++)
            {
                var chain = chains[order[k]];
                int wave = chain.Cascade;
                if (!clearAt.TryGetValue(wave, out int clear)) clear = LastSpinMs;   // not on the board timeline: at the end
                var waveChains = new List<Chain>();
                foreach (var c in chains) if (c.Cascade == wave) waveChains.Add(c);
                int hold = CastHoldMs != null ? (int)(CastHoldMs(waveChains) * LastTimeScale) : 0;
                countInWave.TryGetValue(wave, out int i);
                countInWave[wave] = i + 1;
                launch[k] = clear + Math.Max(t.CastDelayMs, hold) + i * t.CastStaggerMs - LastSpinMs;
            }
            return launch;
        }

        private void BeginResolving(double at)
        {
            _phaseStart = at;
            Phase = Phase.Resolving;
            ResolveStarted?.Invoke();
        }

        private void FireCastEvent((int time, bool impact, int cast) e)
        {
            var c = LastCasts[e.cast];
            if (!e.impact)
            {
                c.Launched = true;
                CastsInFlight++;
                CastLaunched?.Invoke(c);
                return;
            }
            c.Impacted = true;
            CastsInFlight--;
            int ti = (int)c.Target;
            int hpBefore = _displayHp[ti], shieldBefore = _displayShield[ti];
            int maxHp = c.Target == Side.Player ? State.Player.MaxHp : State.Foe.MaxHp;
            switch (c.Kind)
            {
                case Kind.Heal:
                    _displayHp[ti] += Math.Min(c.Value, maxHp - _displayHp[ti]);
                    break;
                case Kind.Shield:
                    _displayShield[ti] += c.Value;
                    break;
                case Kind.Mana:
                    int maxMp = c.Target == Side.Player ? State.Player.MaxMp : State.Foe.MaxMp;
                    _displayMp[ti] += Math.Max(0, Math.Min(c.Value, maxMp - _displayMp[ti]));
                    break;
                case Kind.Damage:
                    c.Absorbed = Math.Min(_displayShield[ti], c.Value);
                    _displayShield[ti] -= c.Absorbed;
                    _displayHp[ti] = Math.Max(0, _displayHp[ti] - (c.Value - c.Absorbed));
                    break;
            }
            CastImpacted?.Invoke(c, _displayHp[ti] - hpBefore, _displayShield[ti] - shieldBefore);
        }

        private void EndResolving(double at)
        {
            _phaseStart = at;
            // After the last cast the display matches the logic.
            var s = State;
            _displayHp[(int)Side.Player] = s.Player.Hp;
            _displayHp[(int)Side.Foe] = s.Foe.Hp;
            _displayShield[(int)Side.Player] = s.Player.Shield;
            _displayShield[(int)Side.Foe] = s.Foe.Shield;
            _displayMp[(int)Side.Player] = s.Player.Mp;
            _displayMp[(int)Side.Foe] = s.Foe.Mp;

            if (s.Status != BattleStatus.Playing)
            {
                Phase = Phase.Ended;
                MatchEnded?.Invoke(s.Status);
            }
            else if (s.Turn == Side.Foe)
            {
                // The foe's turn starts on entering foeWait and keeps that scale for the whole turn.
                Phase = Phase.FoeWait;
                SnapshotTimeScale();
            }
            else
            {
                Phase = Phase.Idle;
            }
        }
    }
}
