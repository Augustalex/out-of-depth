using System;
using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>Whose friend something is.</summary>
    public enum Side : byte
    {
        /// <summary>Belongs to nobody and fights nobody.</summary>
        Wild,
        Colony,
        Raiders,
        /// <summary>Enemies of everyone.</summary>
        Monsters,
        /// <summary>Good fish that go after a bad player and those who follow it, and nobody else.</summary>
        Avengers,
    }

    /// <summary>Gives something health and a side to fight on.</summary>
    public sealed class Vitals : MonoBehaviour
    {
        const float FlashTime = 0.14f;
        static readonly Color FlashColour = new(1f, 0.42f, 0.36f);
        static readonly List<Vitals> active = new();

        readonly List<(SpriteRenderer part, Color colour)> flashing = new();
        float flashEnd;

        public static IReadOnlyList<Vitals> Active => active;

        public Side Side { get; set; }
        public float MaxHealth { get; private set; } = 1f;
        public float Health { get; private set; } = 1f;
        public float Part => Health / MaxHealth;
        public bool IsDead => Health <= 0f;
        /// <summary>How big it is, for judging whether a bite reaches it.</summary>
        public float Radius { get; set; } = 1f;
        /// <summary>Multiplies the distance that enemies think it is away. Low is tempting, and high is easily missed.</summary>
        public float Stealth { get; set; } = 1f;
        public bool CanBeSeen { get; set; } = true;
        /// <summary>Bosses only: well protected for now, so that followers save their strength.</summary>
        public bool IsGuarded { get; set; }
        /// <summary>Bosses only: open to attacks, but not for long.</summary>
        public bool IsOpening { get; set; }
        /// <summary>How much more the player's bite does. Big ones have more to bite.</summary>
        public float BiteBoost { get; set; } = 1f;
        /// <summary>How far a place is from its skin, for those that aren't round.</summary>
        public Func<Vector2, float> Shape { get; set; }
        /// <summary>Changes the damage before it is taken, such as armour does.</summary>
        public Func<float, Vitals, float> Armour { get; set; }

        /// <summary>Damage taken, by whom if known, and from where.</summary>
        public event Action<float, Vitals, Vector2> Hurt;
        public event Action<Vitals> Died;

        public Vector2 Position => transform.position;

        /// <summary>How far a place is from its skin. Negative inside.</summary>
        public float Gap(Vector2 place) => Shape?.Invoke(place) ?? Vector2.Distance(place, Position) - Radius;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => active.Clear();

        void OnEnable() => active.Add(this);

        void OnDisable()
        {
            active.Remove(this);
            StopFlash();
        }

        public Vitals SetUp(Side side, float health, float radius)
        {
            Side = side;
            MaxHealth = Health = health;
            Radius = radius;
            return this;
        }

        public void Heal(float amount) => Health = Mathf.Min(MaxHealth, Health + amount);

        /// <summary>Returns the damage that it really took.</summary>
        public float TakeHit(float damage, Vitals by, Vector2 from)
        {
            if (IsDead || !isActiveAndEnabled) return 0f;
            if (Armour != null) damage = Armour(damage, by);
            if (damage <= 0f) return 0f;

            Health = Mathf.Max(0f, Health - damage);
            Flash();
            Hurt?.Invoke(damage, by, from);
            if (IsDead) Died?.Invoke(this);
            return damage;
        }

        public static bool AreEnemies(Side a, Side b)
        {
            if (a == b) return false;
            if (a == Side.Monsters || b == Side.Monsters) return true;
            return (a == Side.Colony || b == Side.Colony) && a != Side.Wild && b != Side.Wild;
        }

        /// <summary>The best target nearby that can be seen, or null.</summary>
        /// <param name="last">Only when there is nobody else.</param>
        public static Vitals FindFoe(Vitals self, Vector2 from, float range, Vitals last = null)
        {
            Vitals best = null;
            float bestDistance = range;
            bool isLastInReach = false;
            foreach (Vitals other in active)
            {
                if (other.IsDead || !other.CanBeSeen || !AreEnemies(self.Side, other.Side)) continue;
                if (other.IsGuarded && self.Side == Side.Colony) continue;
                float distance = Vector2.Distance(from, other.Position) - other.Radius;
                if (distance > range) continue;
                distance *= other.Stealth;
                if (distance >= bestDistance || !CanSee(from, other)) continue;
                if (other == last)
                {
                    isLastInReach = true;
                    continue;
                }
                best = other;
                bestDistance = distance;
            }
            return best != null || !isLastInReach ? best : last;
        }

        static bool CanSee(Vector2 from, Vitals other) => LevelMap.Current == null || LevelMap.Current.CanSee(from, other.Position);

        void Flash()
        {
            if (flashing.Count == 0)
                foreach (SpriteRenderer part in GetComponentsInChildren<SpriteRenderer>())
                {
                    flashing.Add((part, part.color));
                    part.color *= FlashColour;
                }
            flashEnd = Time.time + FlashTime;
        }

        void Update()
        {
            if (flashing.Count > 0 && Time.time > flashEnd) StopFlash();
        }

        void StopFlash()
        {
            foreach ((SpriteRenderer part, Color colour) in flashing)
                if (part != null) part.color = colour;
            flashing.Clear();
        }
    }
}
