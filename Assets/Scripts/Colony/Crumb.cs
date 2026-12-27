using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>A bite of food that followers eat. It sinks slowly, and rots if nobody takes it.</summary>
    public sealed class Crumb : MonoBehaviour
    {
        const float SinkSpeed = 0.5f;
        const float Clearance = 1.1f;
        const float KeepsFor = 75f;
        const float EatingTime = 0.22f;

        static readonly List<Crumb> all = new();

        Vector2 velocity;
        float spin;
        float rotAt;
        ColonyFish eater;
        float eaten;
        Vector2 eatenFrom;
        Vector3 size;

        public Vector2 Position => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static void Scatter(Vector2 place, int count, Transform parent)
        {
            for (int i = 0; i < count; i++)
            {
                List<Sprite> pictures = GameContent.Numbered<Sprite>("crumb");
                SpriteRenderer drawn = Pictures.Add(parent, pictures[Random.Range(0, pictures.Count)], place, Random.Range(0.55f, 0.95f), 5);
                var crumb = drawn.gameObject.AddComponent<Crumb>();
                crumb.velocity = Random.insideUnitCircle * 4.5f + Vector2.up;
            }
        }

        public static Crumb Nearest(Vector2 place, float range)
        {
            Crumb best = null;
            float bestSq = range * range;
            foreach (Crumb crumb in all)
            {
                float distanceSq = (crumb.Position - place).sqrMagnitude;
                if (distanceSq >= bestSq || !LevelMap.Current.CanSee(place, crumb.Position, 0f)) continue;
                best = crumb;
                bestSq = distanceSq;
            }
            return best;
        }

        void OnEnable()
        {
            all.Add(this);
            spin = Random.Range(-60f, 60f);
            rotAt = Time.time + KeepsFor * Random.Range(0.85f, 1.1f);
        }

        void OnDisable() => all.Remove(this);

        /// <summary>It is sucked into somebody's mouth.</summary>
        public void Eat(ColonyFish by)
        {
            all.Remove(this);
            eater = by;
            eatenFrom = Position;
            size = transform.localScale;
            GetComponent<SpriteRenderer>().sortingOrder = 9;
            Splash.Morsels(Position, by, new Color(0.9f, 0.62f, 0.45f), 3);
        }

        void BeEaten()
        {
            eaten += Time.deltaTime / EatingTime;
            if (eaten >= 1f || eater == null)
            {
                Destroy(gameObject);
                return;
            }
            transform.position = Vector2.Lerp(eatenFrom, eater.MouthPlace, eaten * eaten);
            transform.localScale = size * Mathf.Lerp(1f, 0.3f, eaten * eaten);
        }

        void Update()
        {
            if (eater is not null)
            {
                BeEaten();
                return;
            }
            if (Time.time > rotAt)
            {
                Destroy(gameObject);
                return;
            }
            velocity = Vector2.Lerp(velocity, Vector2.down * SinkSpeed, 1f - Mathf.Exp(-2.2f * Time.deltaTime));
            Vector2 next = Position + velocity * Time.deltaTime;
            LevelMap map = LevelMap.Current;
            if (map == null) return;
            // Hovers a little above the ground, where a fish can get at it.
            float room = map.Distance(next);
            if (room < Clearance)
            {
                next += map.AwayFromRock(next) * Mathf.Min(Clearance - room, 3f * Time.deltaTime);
                velocity *= Mathf.Exp(-6f * Time.deltaTime);
            }
            transform.position = next;
            transform.Rotate(0f, 0f, spin * Time.deltaTime * velocity.magnitude);
        }
    }
}
