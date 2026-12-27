using System.Collections.Generic;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>
    /// Something that was spat out. While it is fast it hurts the first one it hits, stuns wild fish that live through it, and passes
    /// friends and the one who spat it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Thrown : MonoBehaviour
    {
        const float Reach = 0.35f;
        const float StunTime = 2.6f;
        /// <summary>Slower than this it only bumps into things.</summary>
        public const float LeastSpeed = 5f;

        readonly List<Collider2D> own = new();
        readonly List<Collider2D> parts = new();
        Rigidbody2D body;
        Shot shot;
        float damping, gravity;
        /// <summary>How it flew before the latest step, since bumping into someone stops it.</summary>
        Vector2 flight;
        bool isPebble;

        public static void Launch(GameObject thing, Shot shot, Vector2 velocity, Rigidbody2D by, bool isPebble)
        {
            if (!thing.TryGetComponent(out Thrown thrown)) thrown = thing.AddComponent<Thrown>();
            thrown.enabled = true;
            thrown.Fly(shot, velocity, by, isPebble);
        }

        void Fly(Shot fired, Vector2 velocity, Rigidbody2D by, bool ofStone)
        {
            body = GetComponent<Rigidbody2D>();
            shot = fired;
            isPebble = ofStone;
            damping = body.linearDamping;
            gravity = body.gravityScale;
            body.linearDamping = shot.Damping;
            body.gravityScale = shot.Gravity;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.excludeLayers = LayerMask.GetMask("Followers", "Props");
            body.linearVelocity = flight = velocity;
            body.angularVelocity = Random.Range(-160f, 160f);
            // Down to its fins and its lamp.
            by.GetComponentsInChildren(own);
            body.GetAttachedColliders(parts);
            PassOwner(true);
        }

        void OnDisable()
        {
            if (body == null) return;
            body.linearDamping = damping;
            body.gravityScale = gravity;
            body.excludeLayers = 0;
            PassOwner(false);
        }

        void PassOwner(bool passes)
        {
            foreach (Collider2D part in parts)
            foreach (Collider2D other in own)
                if (part != null && other != null) Physics2D.IgnoreCollision(part, other, passes);
        }

        void FixedUpdate()
        {
            flight = body.linearVelocity;
            if (flight.magnitude < LeastSpeed) enabled = false;
            else if (Colony.Current != null && FindHit(body.position, Reach) is { } target) Strike(target);
        }

        /// <summary>Whoever would be hit at a place, or null.</summary>
        public static Vitals FindHit(Vector2 place, float reach = Reach)
        {
            foreach (Vitals other in Vitals.Active)
                if (CanHit(other) && other.Gap(place) < reach)
                    return other;
            return null;
        }

        /// <summary>Enemies, and wild fish.</summary>
        public static bool CanHit(Vitals other) =>
            !other.IsDead && other.CanBeSeen && (Vitals.AreEnemies(Side.Colony, other.Side) || other.Side == Side.Wild && other.TryGetComponent(out ColonyFish _));

        void Strike(Vitals target)
        {
            Vector2 velocity = flight;
            bool isWild = target.Side == Side.Wild;
            target.TakeHit(shot.Damage, Colony.Current.LeaderVitals, body.position - velocity);
            if (isWild && !target.IsDead) target.GetComponent<ColonyFish>().Stun(StunTime, velocity * (isPebble ? 0.25f : 0.05f));

            float strength = Mathf.InverseLerp(LeastSpeed, 30f, velocity.magnitude);
            if (isPebble)
            {
                Sounds.Play("hit_2", body.position, 0.5f + 0.4f * strength, Random.Range(0.85f, 1f));
                Splash.Ring(body.position, 1.2f + strength, new Color(1f, 0.95f, 0.8f, 0.7f), 0.25f, 0.16f);
                Shake.Add(0.12f * strength);
            }
            else
            {
                Sounds.Play("hit_1", body.position, 0.7f, Random.Range(0.95f, 1.15f));
            }
            enabled = false;
            if (TryGetComponent(out Pickup pebble) && !pebble.Wear()) return;
            // Bounces off and falls to the ground, to be picked up again.
            body.linearVelocity = (Vector2)Vector3.Reflect(velocity, (target.Position - body.position).normalized) * 0.2f + Vector2.up * 1.5f;
        }

        void OnCollisionEnter2D(Collision2D hit)
        {
            if (!enabled) return;
            if (Colony.Current != null && hit.rigidbody != null && hit.rigidbody.TryGetComponent(out Vitals target) && CanHit(target))
            {
                Strike(target);
                return;
            }
            if (!isPebble) return;
            Sounds.Play("tick", body.position, Mathf.Clamp01(hit.relativeVelocity.magnitude / 25f), Random.Range(0.6f, 0.75f));
        }
    }
}
