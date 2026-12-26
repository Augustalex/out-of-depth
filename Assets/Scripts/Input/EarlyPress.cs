using System;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Remembers a press for a moment, so that one that comes a little too early still counts.</summary>
    public sealed class EarlyPress
    {
        const float Patience = 0.18f;

        readonly Func<bool> act;
        float until = float.NegativeInfinity;

        /// <param name="act">Returns whether it could be done.</param>
        public EarlyPress(Func<bool> act) => this.act = act;

        public void Update(bool wasPressed)
        {
            if (wasPressed) until = Time.time + Patience;
            if (Time.time <= until && act()) Forget();
        }

        public void Forget() => until = float.NegativeInfinity;
    }
}
