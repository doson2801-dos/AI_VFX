using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotFive
{
    /// <summary>Frame-by-frame sprite animations of one character (sliced sprite sheets + per-frame durations).
    /// Clips chain through shared pose frames: a clip's last frame is the next clip's first frame
    /// (exitPose == enterPose), so switching only at clip boundaries never pops. Made by
    /// Slot Five → Import Kimono B Sprite Anim (Editor/KimonoBSpriteImport.cs).</summary>
    [CreateAssetMenu(menuName = "Slot Five/Sprite Anim Set")]
    public sealed class SpriteAnimSet : ScriptableObject
    {
        [Serializable]
        public sealed class Clip
        {
            public string name;
            public Sprite[] frames;
            public int[] durationsMs;
            public bool loop;
            public string enterPose, exitPose;   // "N" stand, "R1" run, "end" (die)
        }

        public List<Clip> clips = new List<Clip>();
        [Tooltip("Frame size (px) and the origin (feet on the ground) in frame px from the top-left.")]
        public int frameSize = 256;
        public Vector2 originPx = new Vector2(137, 218);
        [Tooltip("Height (frame px) of the standing character; the view scales a frame so this fills the fighter box.")]
        public float standHeightPx = 153;
        public string defaultClip = "idle";

        public Clip Get(string clipName) => clips.Find(c => c.name == clipName);
    }
}
