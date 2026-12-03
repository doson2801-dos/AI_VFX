using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>Plays a <see cref="SpriteAnimSet"/> on a uGUI Image. Play(name) never cuts a clip in the middle:
    /// the request waits for the current clip's boundary frame (looping clips: their first / last frame), and a
    /// bridge clip is inserted when the poses differ (stand → run: run_start, run → stand: run_stop). One-shot
    /// clips return to idle / run by their exit pose; "die" is sticky until ResetTo.</summary>
    public sealed class SpriteSheetAnimator : MonoBehaviour
    {
        public SpriteAnimSet set;
        public Image target;

        private SpriteAnimSet.Clip _clip;
        private int _frame;
        private float _t;
        private readonly Queue<string> _queue = new Queue<string>();

        public string Current => _clip != null ? _clip.name : null;
        public int Frame => _frame;
        public bool Busy => _clip != null && !_clip.loop;

        public void ResetTo(string clipName)
        {
            _queue.Clear();
            Begin(set.Get(clipName) ?? set.Get(set.defaultClip));
        }

        /// <summary>Request a clip. A repeated request for the clip that is playing or already queued is ignored.</summary>
        public void Play(string clipName)
        {
            if (set == null || set.Get(clipName) == null) return;
            if (_clip == null) { ResetTo(clipName); return; }
            if (_clip.name == "die") return;
            if (clipName == "die") { _queue.Clear(); _queue.Enqueue("die"); return; }
            if (_queue.Contains(clipName) || (_clip.name == clipName && !_clip.loop && _queue.Count == 0)) return;
            if (clipName == "hit") _queue.Clear();               // a hit replaces whatever was waiting
            _queue.Enqueue(clipName);
        }

        /// <summary>Advance by dtMs (the game's Step drives it, so tests and paused tools stay deterministic).</summary>
        public void Tick(float dtMs)
        {
            if (set == null) return;
            if (_clip == null) ResetTo(set.defaultClip);
            _t += dtMs;
            int guard = 64;
            while (guard-- > 0 && _t >= Duration(_frame))
            {
                _t -= Duration(_frame);
                bool last = _frame >= _clip.frames.Length - 1;
                if (!last) { _frame++; continue; }
                // boundary: last frame == next clip's first frame, so the next clip starts on its frame 1
                var next = Next();
                if (next == null) { _t = 0; break; }               // die holds its last frame
                Begin(next, 1);
            }
            Apply();
        }

        private float Duration(int i) =>
            _clip.durationsMs != null && i < _clip.durationsMs.Length ? Mathf.Max(1, _clip.durationsMs[i]) : 83f;

        private SpriteAnimSet.Clip Next()
        {
            string pose = _clip.exitPose;
            if (pose == "end") return null;
            if (_queue.Count > 0)
            {
                var want = set.Get(_queue.Peek());
                if (want.enterPose == pose) { _queue.Dequeue(); return want; }
                // bridge clip from this pose to the wanted one
                var bridge = set.clips.Find(c => c.enterPose == pose && c.exitPose == want.enterPose && !c.loop);
                if (bridge != null) return bridge;
                _queue.Dequeue();
                return want;                                      // no bridge: accept the pop
            }
            if (_clip.loop) return _clip;
            return set.clips.Find(c => c.loop && c.enterPose == pose) ?? set.Get(set.defaultClip);
        }

        private void Begin(SpriteAnimSet.Clip clip, int frame = 0)
        {
            _clip = clip;
            _frame = Mathf.Min(frame, clip.frames.Length - 1);
            Apply();
        }

        private void Apply()
        {
            if (target != null && _clip != null && _clip.frames.Length > 0) target.sprite = _clip.frames[_frame];
        }
    }
}
