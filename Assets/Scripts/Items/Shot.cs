using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>How something leaves the mouth, depending on how long the player held on.</summary>
    public readonly struct Shot
    {
        public readonly float Speed;
        /// <summary>For each bone or pebble that hits.</summary>
        public readonly float Damage;
        /// <summary>Most degrees that it goes astray.</summary>
        public readonly float Spread;
        /// <summary>How the water slows it down.</summary>
        public readonly float Damping;
        public readonly float Gravity;

        Shot(float speed, float damage, float spread, float damping, float gravity)
        {
            Speed = speed;
            Damage = damage;
            Spread = spread;
            Damping = damping;
            Gravity = gravity;
        }

        /// <summary>Pebbles go far and straight, one at a time. A mouthful of bones spreads out.</summary>
        /// <param name="power">From 0, a tap, to 1.</param>
        public static Shot For(bool isPebble, float power) => isPebble
            ? new Shot(Mathf.Lerp(12f, 33f, power), Mathf.Lerp(1f, 3.5f, power), 0f, 0.8f, 0.12f)
            : new Shot(Mathf.Lerp(10f, 25f, power), Mathf.Lerp(0.5f, 1.2f, power), Mathf.Lerp(10f, 5f, power), 1f, 0f);
    }
}
