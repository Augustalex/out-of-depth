using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>What the fingers on the screen ask for in this frame.</summary>
    public sealed class TouchPresses
    {
        readonly HashSet<string> held = new();

        /// <summary>Where to swim, at most 1 long.</summary>
        public Vector2 Stick { get; internal set; }
        /// <summary>The direction to aim in, or zero.</summary>
        public Vector2 Aim { get; internal set; }
        /// <summary>The place on the screen to spit at (pixels).</summary>
        public Vector2? Pointer { get; internal set; }
        /// <summary>Above 0 zooms in and below 0 out, one step at a time.</summary>
        public float Zoom { get; internal set; }
        /// <summary>The finger changed its mind, and nothing should be spat.</summary>
        public bool IsCancelled { get; internal set; }

        internal void Hold(string act) => held.Add(act);
        internal bool Holds(string act) => held.Contains(act);

        internal void Clear()
        {
            held.Clear();
            Stick = Aim = Vector2.zero;
            Pointer = null;
            Zoom = 0f;
            IsCancelled = false;
        }
    }
}
