using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>Plays a <see cref="SpriteAnimSet"/> on a uGUI Image. Play(name) never cuts a clip in the middle:
    /// the request waits for the current clip's boundary frame (looping clips: their first / last frame), and a
    /// bridge clip is inserted when the poses differ (stand → run: run_start, run → stand: run_stop). One-shot
    /// clips return to idle / run by their exit pose; "die" is sticky until ResetTo.
    /// Added for the Slot Five hero (SlotFiveHeroSpine sprite mode, 2026-12-02): a play <see cref="speed"/>,
    /// <see cref="Cut"/> (switch now, for places where the game logic cuts an anim), <see cref="Then"/> (queue a clip
    /// as is, no bridge), reversed playback (exit / enter poses swap) and <see cref="ShowAt"/> (frame set from an
    /// outside clock, e.g. the time-warped jump).</summary>
    public sealed class SpriteSheetAnimator : MonoBehaviour
    {
        public SpriteAnimSet set;
        public Image target;
        [Tooltip("Play speed (x the JSON durations).")]
        public float speed = 1f;
        [Tooltip("While this clip plays only its frame 0 is shown (no frame stepping), and a requested clip starts at " +
                 "once (frame 0 is that clip's boundary pose). Hero idle as one still image + breathing scale " +
                 "(SlotFiveHeroSpine.idleSingleFrame, 2026-12-02). Empty: every clip plays its frames.")]
        public string holdClip;

        private struct Req { public string name; public bool reverse, raw; }

        private SpriteAnimSet.Clip _clip;
        private int _frame;
        private float _t;
        private bool _reverse;
        private bool _driven;            // frame set by ShowAt, Tick does not advance
        private readonly Queue<Req> _queue = new Queue<Req>();

        public string Current => _clip != null ? _clip.name : null;
        public int Frame => _frame;
        public bool Reversed => _reverse;
        public bool Busy => _clip != null && !_clip.loop;
        /// <summary>Clip time (ms, JSON durations, clip order) of the pose shown, continuous between frames: the
        /// ShowAt time when driven, else frame start + time spent in the frame (reversed: counted back from its end).
        /// Used by the hero's secondary motion to move smoothly while the frames step.</summary>
        public float ClipTimeMs
        {
            get
            {
                if (_clip == null) return 0f;
                if (_driven) return _drivenMs;
                float d = Dur(_clip, _frame), t = Mathf.Clamp(_t, 0f, d);
                return FrameStartMs(_clip, _frame) + (_reverse ? d - t : t);
            }
        }
        private float _drivenMs;

        public void ResetTo(string clipName)
        {
            _queue.Clear();
            _driven = false;
            _reverse = false;
            _t = 0;
            Begin(set.Get(clipName) ?? set.Get(set.defaultClip));
        }

        /// <summary>Request a clip. A repeated request for the clip that is playing or already queued is ignored.</summary>
        public void Play(string clipName)
        {
            if (set == null || set.Get(clipName) == null) return;
            if (_clip == null || _driven) { ResetTo(clipName); return; }
            if (_clip.name == "die") return;
            if (clipName == "die") { _queue.Clear(); _queue.Enqueue(new Req { name = "die" }); return; }
            foreach (var q in _queue) if (q.name == clipName) return;
            if (_clip.name == clipName && !_clip.loop && _queue.Count == 0) return;
            if (clipName == "hit") _queue.Clear();               // a hit replaces whatever was waiting
            _queue.Enqueue(new Req { name = clipName });
        }

        /// <summary>Switch to a clip at once (no wait for the boundary, no bridge), from <paramref name="frame"/>
        /// (counted in play order). Drops the queue.</summary>
        public void Cut(string clipName, bool reverse = false, int frame = 0)
        {
            var c = set != null ? set.Get(clipName) : null;
            if (c == null) return;
            _queue.Clear();
            _driven = false;
            _reverse = reverse;
            _t = 0;
            Begin(c, frame);
        }

        /// <summary>Queue a clip to start at the current clip's boundary as is (no bridge, no pose check).</summary>
        public void Then(string clipName, bool reverse = false)
        {
            if (set == null || set.Get(clipName) == null) return;
            _queue.Enqueue(new Req { name = clipName, reverse = reverse, raw = true });
        }

        /// <summary>Drop the clips waiting (the current one plays on).</summary>
        public void ClearQueue() => _queue.Clear();

        /// <summary>Show the frame of a clip at <paramref name="timeMs"/> (clip time, JSON durations); Tick does not
        /// advance it until the next Cut / Play / ResetTo.</summary>
        public void ShowAt(string clipName, float timeMs)
        {
            var c = set != null ? set.Get(clipName) : null;
            if (c == null) return;
            _queue.Clear();
            _driven = true;
            _reverse = false;
            _clip = c;
            _frame = FrameAt(c, timeMs);
            _drivenMs = Mathf.Clamp(timeMs, 0f, ClipMs(c));
            _t = 0;
            Apply();
        }

        /// <summary>Total length of a clip, ms at speed 1.</summary>
        public float ClipMs(string clipName) => ClipMs(set != null ? set.Get(clipName) : null);

        public static float ClipMs(SpriteAnimSet.Clip c)
        {
            if (c == null || c.frames == null) return 0f;
            float s = 0;
            for (int i = 0; i < c.frames.Length; i++) s += Dur(c, i);
            return s;
        }

        /// <summary>Clip time (ms) the frame starts at.</summary>
        public static float FrameStartMs(SpriteAnimSet.Clip c, int frame)
        {
            float s = 0;
            for (int i = 0; i < frame && i < c.frames.Length; i++) s += Dur(c, i);
            return s;
        }

        public static int FrameAt(SpriteAnimSet.Clip c, float timeMs)
        {
            float s = 0;
            for (int i = 0; i < c.frames.Length; i++)
            {
                s += Dur(c, i);
                if (timeMs < s) return i;
            }
            return c.frames.Length - 1;
        }

        /// <summary>Advance by dtMs (the game's Step drives it, so tests and paused tools stay deterministic).</summary>
        public void Tick(float dtMs)
        {
            if (set == null) return;
            if (_clip == null) ResetTo(set.defaultClip);
            if (_driven) { Apply(); return; }
            if (Held)
            {
                // Still image: no frame stepping; its frame 0 == its boundary pose, so a queued clip starts now.
                _t = 0;
                if (_queue.Count > 0)
                {
                    var next = Next(out bool rev);
                    if (next != null && next != _clip) { _reverse = rev; Begin(next, 1); }
                }
                Apply();
                return;
            }
            _t += dtMs * Mathf.Max(0f, speed);
            int guard = 64;
            while (guard-- > 0 && _t >= Dur(_clip, _frame))
            {
                _t -= Dur(_clip, _frame);
                bool last = _reverse ? _frame <= 0 : _frame >= _clip.frames.Length - 1;
                if (!last) { _frame += _reverse ? -1 : 1; continue; }
                // boundary: last frame == next clip's first frame, so the next clip starts on its frame 1
                var next = Next(out bool rev);
                if (next == null) { _t = 0; break; }               // die holds its last frame
                _reverse = rev;
                Begin(next, 1);
            }
            Apply();
        }

        private static float Dur(SpriteAnimSet.Clip c, int i) =>
            c.durationsMs != null && i < c.durationsMs.Length ? Mathf.Max(1, c.durationsMs[i]) : 83f;

        private static string EnterOf(SpriteAnimSet.Clip c, bool reverse) => reverse ? c.exitPose : c.enterPose;

        private SpriteAnimSet.Clip Next(out bool reverse)
        {
            reverse = false;
            string pose = _reverse ? _clip.enterPose : _clip.exitPose;
            if (pose == "end") return null;
            if (_queue.Count > 0)
            {
                var req = _queue.Peek();
                var want = set.Get(req.name);
                if (req.raw || EnterOf(want, req.reverse) == pose) { _queue.Dequeue(); reverse = req.reverse; return want; }
                // bridge clip from this pose to the wanted one
                var bridge = set.clips.Find(c => c.enterPose == pose && c.exitPose == want.enterPose && !c.loop);
                if (bridge != null) return bridge;
                _queue.Dequeue();
                return want;                                      // no bridge: accept the pop
            }
            if (_clip.loop) { reverse = _reverse; return _clip; }
            return set.clips.Find(c => c.loop && c.enterPose == pose) ?? set.Get(set.defaultClip);
        }

        /// <summary>Starts a clip at play-order frame <paramref name="frame"/> (reversed: counted from the end).</summary>
        private void Begin(SpriteAnimSet.Clip clip, int frame = 0)
        {
            _clip = clip;
            int f = Mathf.Clamp(frame, 0, clip.frames.Length - 1);
            _frame = _reverse ? clip.frames.Length - 1 - f : f;
            Apply();
        }

        /// <summary>The current clip is shown as its frame 0 only (<see cref="holdClip"/>).</summary>
        public bool Held => _clip != null && !_driven && !string.IsNullOrEmpty(holdClip) && _clip.name == holdClip;

        private void Apply()
        {
            if (Held) { _frame = 0; _reverse = false; }
            if (target != null && _clip != null && _clip.frames.Length > 0) target.sprite = _clip.frames[_frame];
        }
    }
}
