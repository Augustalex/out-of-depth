using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LightSnack
{
    /// <summary>
    /// Lets go of keys that the game believes are held although nobody holds them. Macs sometimes never tell a game that
    /// a key was released: after a slow frame, a swipe to another desktop, or while command is held.
    /// </summary>
    public sealed class StuckKeys
    {
        /// <summary>The system and the game may disagree for this long, while a message is on its way (seconds).</summary>
        const float Patience = 0.12f;

        readonly Func<Key, bool> isReallyDown;
        readonly Key[] watched;
        readonly float[] doubtedSince;
        readonly List<Key> held = new();

        /// <summary>
        /// Whether the answers can be believed. Some systems answer that nothing is ever held, unless the game is allowed
        /// to know, so it has to have been right about a key that was down first.
        /// </summary>
        public bool IsTrusted { get; private set; }

        public StuckKeys(IEnumerable<Key> keys, Func<Key, bool> isReallyDown)
        {
            this.isReallyDown = isReallyDown;
            watched = new List<Key>(keys).ToArray();
            doubtedSince = new float[watched.Length];
            Array.Fill(doubtedSince, float.PositiveInfinity);
        }

        public void Check(Keyboard keyboard)
        {
            bool isAnyStuck = false;
            for (int i = 0; i < watched.Length; i++)
            {
                if (!keyboard[watched[i]].isPressed)
                {
                    doubtedSince[i] = float.PositiveInfinity;
                }
                else if (isReallyDown(watched[i]))
                {
                    doubtedSince[i] = float.PositiveInfinity;
                    if (!IsTrusted) Debug.Log("Keys are checked against the system");
                    IsTrusted = true;
                }
                else if (IsTrusted)
                {
                    doubtedSince[i] = Mathf.Min(doubtedSince[i], Time.unscaledTime);
                    isAnyStuck |= IsStuck(i);
                }
            }
            if (isAnyStuck) Free(keyboard);
        }

        bool IsStuck(int i) => Time.unscaledTime - doubtedSince[i] > Patience;

        void Free(Keyboard keyboard)
        {
            held.Clear();
            foreach (var key in keyboard.allKeys)
                if (key != null && key.isPressed) held.Add(key.keyCode);
            for (int i = 0; i < watched.Length; i++)
            {
                if (!IsStuck(i)) continue;
                held.Remove(watched[i]);
                doubtedSince[i] = float.PositiveInfinity;
                Debug.Log($"Let go of {watched[i]}, which was stuck");
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(held.ToArray()));
        }
    }
}
