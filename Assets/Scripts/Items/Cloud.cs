using System.Collections.Generic;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack.Items
{
    public enum CloudKind
    {
        /// <summary>Poisons everyone but the player, who has eaten worse.</summary>
        Stink,
        /// <summary>Hides the player and its followers.</summary>
        Ink,
    }

    /// <summary>A cloud that spreads in the water, stays a while and thins out.</summary>
    public sealed class Cloud : MonoBehaviour
    {
        const int Puffs = 16;
        const float SpreadTime = 0.9f;
        const float ThinTime = 2.5f;

        static readonly List<Cloud> all = new();

        readonly SpriteRenderer[] puffs = new SpriteRenderer[Puffs];
        readonly Vector4[] shapes = new Vector4[Puffs];
        CloudKind kind;
        float damage;
        float age;
        float lifetime;
        float nextHarm;
        float radius;

        float Density => Mathf.Clamp01(age / SpreadTime) * Mathf.Clamp01((lifetime - age) / ThinTime);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static void Create(Vector2 place, CloudKind kind, float damage)
        {
            var cloud = new GameObject("Cloud").AddComponent<Cloud>();
            cloud.transform.position = place;
            cloud.kind = kind;
            cloud.damage = damage;
            cloud.lifetime = kind == CloudKind.Ink ? 11f : 9f;
            cloud.radius = kind == CloudKind.Ink ? 7.5f : 6f;
            Sounds.Play(kind == CloudKind.Ink ? "bubble" : "hiss", place, 0.9f, kind == CloudKind.Ink ? 0.5f : 0.9f);
            for (int i = 0; i < Puffs; i++)
            {
                float angle = i * 2.4f, reach = Mathf.Sqrt((i + 0.5f) / Puffs) * 0.75f;
                cloud.shapes[i] = new Vector4(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach, Random.Range(0.32f, 0.55f), Random.Range(0f, 6f));
                // Ink covers everything, and the stink floats behind and in front.
                cloud.puffs[i] = Pictures.Add(cloud.transform, "puff", place, 1f, kind == CloudKind.Ink ? 60 + i : 30 + i, "Water Sprite");
            }
        }

        public static bool IsInInk(Vector2 place)
        {
            foreach (Cloud cloud in all)
                if (cloud.kind == CloudKind.Ink && cloud.Density > 0.3f && Vector2.Distance(cloud.transform.position, place) < cloud.radius)
                    return true;
            return false;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }
            float spread = 1f - Mathf.Exp(-age * 3f);
            Color colour = kind == CloudKind.Ink ? new Color(0.13f, 0.1f, 0.2f, 0.8f) : new Color(0.62f, 0.72f, 0.25f, 0.34f);
            for (int i = 0; i < Puffs; i++)
            {
                Vector4 shape = shapes[i];
                var drift = new Vector2(Mathf.Sin(Time.time * 0.7f + shape.w), Mathf.Cos(Time.time * 0.55f + shape.w * 2f)) * 0.35f;
                puffs[i].transform.localPosition = new Vector2(shape.x, shape.y) * (radius * spread) + drift;
                puffs[i].transform.localScale = Vector3.one * (shape.z * radius * spread * (1f + 0.06f * Mathf.Sin(Time.time * 1.6f + shape.w)));
                puffs[i].transform.rotation = Quaternion.Euler(0f, 0f, shape.w * 60f + age * 12f);
                Color shade = colour * (0.8f + 0.2f * Mathf.Sin(shape.w * 3f));
                shade.a = colour.a * Density;
                puffs[i].color = shade;
            }
            if (kind == CloudKind.Stink && Time.time > nextHarm) Harm();
        }

        void Harm()
        {
            nextHarm = Time.time + 0.6f;
            for (int i = Vitals.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Vitals.Active.Count) continue;
                Vitals other = Vitals.Active[i];
                if (other == Colony.Current.LeaderVitals || Vector2.Distance(other.Position, transform.position) > radius + other.Radius * 0.5f) continue;
                other.TakeHit(damage * 0.6f * (other.Side == Side.Colony ? 0.25f : 1f), null, transform.position);
            }
        }
    }
}
