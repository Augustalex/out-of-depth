using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>How something leaves the mouth, depending on how long the player held on.</summary>
    public readonly struct Shot
    {
        public readonly float Speed;
        /// <summary>For each piece that hits.</summary>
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

        /// <summary>A mouthful of bones goes all at once, and spreads out.</summary>
        /// <param name="power">From 0, a tap, to 1.</param>
        public static Shot Bones(float power) =>
            new(Mathf.Lerp(10f, 25f, power), Mathf.Lerp(0.5f, 1.2f, power), Mathf.Lerp(10f, 5f, power), 1f, 0f);

        public static Shot For(ItemKind kind, float power)
        {
            if (kind.IsPebble) return new Shot(Mathf.Lerp(12f, kind.Speed, power), Mathf.Lerp(1f, kind.Damage, power), 0f, 0.8f, 0.12f);
            float gravity = (kind.Fuse > 0f ? Projectile.HeavyFall : Projectile.LightFall) / Mathf.Abs(Physics2D.gravity.y);
            return new Shot(kind.Speed * Mathf.Lerp(0.6f, 1.15f, power), kind.Damage, 0f, Projectile.Drag, gravity);
        }
    }
}
