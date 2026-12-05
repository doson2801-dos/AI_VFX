namespace SlotFive
{
    /// <summary>
    /// Art of a forest slot event (plan_2026-12-05_todo.md 2, art lead Q2 default): when the reels stop on EXP, a stat or a
    /// chest, the event art (light motes + a floating event icon on the path) stays up until the player presses the story
    /// button (NHẬN / Mở rương / Đánh). No timer ever releases it. Pure logic, no Unity: the view (SlotFiveGame.Forest.cs)
    /// shows / hides the art and asks when to replay the non-looping motes.
    /// </summary>
    public sealed class ForestEventHold
    {
        public static readonly string[] StatIcons = { "T_SF_Forest_Strength", "T_SF_Forest_Agility", "T_SF_Forest_Vitality" };
        public static readonly string[] ChestIcons = { "T_SF_Chest_WoodClosed", "T_SF_Chest_SilverClosed", "T_SF_Chest_GoldClosed" };
        public const string ExpIcon = "T_SF_Forest_Exp";

        /// <summary>Art is up and waits for the button press.</summary>
        public bool Holding { get; private set; }
        public ForestRoll Roll { get; private set; }
        private float _nextReplay;

        /// <summary>Events with event art: EXP, stat, chest. A monster has its own art (it walks onto the path).</summary>
        public static bool HasArt(ForestEvent e) => e == ForestEvent.Exp || e == ForestEvent.Stat || e == ForestEvent.Chest;

        /// <summary>Resources/SlotFive/Forest sprite of the floating event icon; null for a monster.</summary>
        public static string IconName(ForestRoll r)
        {
            switch (r.Event)
            {
                case ForestEvent.Exp: return ExpIcon;
                case ForestEvent.Stat: return StatIcons[Clamp((int)r.Stat, StatIcons.Length)];
                case ForestEvent.Chest: return ChestIcons[Clamp((int)r.Chest, ChestIcons.Length)];
                default: return null;
            }
        }

        /// <summary>Reels stopped on r at time now: holds the art when the event has some. replayEvery &gt; 0 = the motes
        /// play again every replayEvery seconds while held. Returns Holding.</summary>
        public bool Begin(ForestRoll r, float now, float replayEvery)
        {
            Roll = r;
            Holding = HasArt(r.Event) && !r.Calm;   // 3 different symbols (combos): no event, no art
            _nextReplay = replayEvery > 0f ? now + replayEvery : float.MaxValue;
            return Holding;
        }

        /// <summary>True once per replayEvery seconds while held (time alone never releases the art).</summary>
        public bool ShouldReplay(float now, float replayEvery)
        {
            if (!Holding || replayEvery <= 0f || now < _nextReplay) return false;
            _nextReplay = now + replayEvery;
            return true;
        }

        /// <summary>Story button pressed (or popup closed, forest reset, fight entered): the art goes. Returns whether it was up.</summary>
        public bool Release()
        {
            bool was = Holding;
            Holding = false;
            _nextReplay = float.MaxValue;
            return was;
        }

        private static int Clamp(int i, int n) => i < 0 ? 0 : i >= n ? n - 1 : i;
    }
}
