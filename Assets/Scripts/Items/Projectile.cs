using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>An item on its way out of the stomach and into somebody's face.</summary>
    public sealed class Projectile : MonoBehaviour
    {
        const float Drag = 0.9f;
        const float Lifetime = 2.6f;
        const float BlastRadius = 7.5f;

        readonly List<Vitals> alreadyHit = new();
        ItemKind kind;
        Vector2 velocity;
        float age;

        public static void Launch(ItemKind kind, Vector2 from, Vector2 velocity)
        {
            SpriteRenderer drawn = Pictures.Add(null, kind.Picture, from, kind.Size, 35);
            var projectile = drawn.gameObject.AddComponent<Projectile>();
            projectile.kind = kind;
            projectile.velocity = velocity;
        }

        /// <summary>An enemy of the player at a place, or null.</summary>
        public static Vitals FindHit(Vector2 place, float radius)
        {
            foreach (Vitals other in Vitals.Active)
                if (!other.IsDead && Vitals.AreEnemies(Side.Colony, other.Side)
                    && Vector2.Distance(other.Position, place) < other.Radius + radius)
                    return other;
            return null;
        }

        void FixedUpdate()
        {
            age += Time.fixedDeltaTime;
            if (LevelMap.Current is not { } map)
            {
                Destroy(gameObject);
                return;
            }

            // In small steps, so that nothing fast slips through.
            int steps = Mathf.CeilToInt(velocity.magnitude * Time.fixedDeltaTime / 0.3f);
            for (int i = 0; i < steps; i++)
            {
                Vector2 next = (Vector2)transform.position + velocity * (Time.fixedDeltaTime / steps);
                if (map.Distance(next) < 0.25f)
                {
                    HitRock(map, next);
                    if (this == null || velocity == Vector2.zero) break;
                    continue;
                }
                transform.position = next;
                Vitals hit = Find(next);
                if (hit != null && !Strike(hit)) return;
            }

            velocity *= Mathf.Exp(-Drag * Time.fixedDeltaTime);
            velocity += Vector2.down * ((kind.Fuse > 0f ? 5f : 1.5f) * Time.fixedDeltaTime);
            if (kind.Pierces) transform.right = velocity;
            else transform.Rotate(0f, 0f, -velocity.x * 25f * Time.fixedDeltaTime);

            if (kind.Fuse > 0f && age >= kind.Fuse) GoOff();
            else if (age >= Lifetime) Destroy(gameObject);
        }

        Vitals Find(Vector2 place)
        {
            foreach (Vitals other in Vitals.Active)
                if (!other.IsDead && !alreadyHit.Contains(other) && Vitals.AreEnemies(Side.Colony, other.Side)
                    && Vector2.Distance(other.Position, place) < other.Radius + 0.3f)
                    return other;
            return null;
        }

        /// <returns>Whether it goes on.</returns>
        bool Strike(Vitals target)
        {
            if (kind.Fuse > 0f)
            {
                GoOff();
                return false;
            }
            alreadyHit.Add(target);
            target.TakeHit(kind.Damage, Colony.Current.LeaderVitals, (Vector2)transform.position - velocity);
            Sounds.Play("hit_2", transform.position);
            if (kind.Pierces) return true;
            Splash.Debris(transform.position, new Color(0.5f, 0.55f, 0.52f), 4, 5f, 0.4f);
            Destroy(gameObject);
            return false;
        }

        void HitRock(LevelMap map, Vector2 place)
        {
            Vector2 normal = map.AwayFromRock(place);
            if (kind.Pierces)
            {
                // Stays stuck for a while.
                velocity = Vector2.zero;
                enabled = false;
                Destroy(gameObject, 3f);
                return;
            }
            velocity = Vector2.Reflect(velocity, normal) * 0.4f + normal * 0.5f;
            Sounds.Play("tick", place, 0.6f, 0.7f);
        }

        void GoOff()
        {
            Vector2 place = transform.position;
            switch (kind.Name)
            {
                case "bomb": Explode(place, kind.Damage); break;
                case "stink": Cloud.Create(place, CloudKind.Stink, kind.Damage); break;
                default: Cloud.Create(place, CloudKind.Ink, 0f); break;
            }
            Destroy(gameObject);
        }

        public static void Explode(Vector2 place, float damage)
        {
            Splash.Flash(place, new Color(1f, 0.72f, 0.38f), 14f, 40f, 0.55f);
            Splash.Ring(place, BlastRadius * 1.15f, new Color(1f, 0.9f, 0.7f, 0.9f), 0.45f, 0.9f);
            Splash.Ring(place, BlastRadius * 0.7f, new Color(1f, 0.6f, 0.3f, 0.8f), 0.3f, 1.4f);
            Splash.Debris(place, new Color(0.35f, 0.38f, 0.4f), 10, 13f, 0.7f);
            Sounds.Play("explosion", place);
            Shake.Add(0.65f);

            // Whoever dies leaves the list.
            for (int i = Vitals.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Vitals.Active.Count) continue;
                Vitals other = Vitals.Active[i];
                float distance = Vector2.Distance(other.Position, place) - other.Radius;
                if (distance > BlastRadius) continue;
                float strength = Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(distance / BlastRadius));
                bool isFriend = other.Side == Side.Colony;
                // The player gets away with it unless it is really close.
                if (other == Colony.Current.LeaderVitals && distance > 1.6f) continue;
                other.TakeHit(damage * strength * (isFriend ? 0.3f : 1f), Colony.Current.LeaderVitals, place);
            }
            for (int i = CrackedWall.All.Count - 1; i >= 0; i--)
                if (Vector2.Distance(CrackedWall.All[i].Place, place) < BlastRadius + CrackedWall.All[i].Radius) CrackedWall.All[i].Burst();
        }
    }
}
