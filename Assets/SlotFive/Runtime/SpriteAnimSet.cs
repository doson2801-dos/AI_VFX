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
            [Tooltip("Named clip times (ms, start of a key frame: attack hit / follow / recover, skill crouch / " +
                     "takeoff / apex / hit / land / rise), from kb_*.json markers; lets code follow frame inserts.")]
            public string[] markerNames = new string[0];
            public int[] markerMs = new int[0];

            /// <summary>Clip time (ms) of the named marker, or <paramref name="fallback"/> when the clip has none.</summary>
            public float Marker(string markerName, float fallback)
            {
                if (markerNames == null || markerMs == null) return fallback;
                int i = Array.IndexOf(markerNames, markerName);
                return i >= 0 && i < markerMs.Length ? markerMs[i] : fallback;
            }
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
