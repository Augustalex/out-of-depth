using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// The light that mesmerises. While it is held up, fish that see it stare, and after a while they follow. It makes
    /// the player hungry, and enemies see it from far away.
    /// </summary>
    public sealed class LeaderLight : MonoBehaviour
    {
        public const float Range = 16f;
        const float Brightness = 2.3f;
        const float HungerPerSecond = 0.011f;
        const int Rings = 3;
        static readonly Color Glow = new(1f, 0.86f, 0.5f, 0.5f);

        readonly LineRenderer[] rings = new LineRenderer[Rings];
        WaterLamp lamp;
        PlayerHunger hunger;
        PlayerController player;
        PlayerHealth health;
        bool isHeld;
        float power;

        public bool IsShining => power > 0.5f;
        /// <summary>From 0 to 1, for looks.</summary>
        public float Power => power;
        public Vector2 Place => lamp.Position;

        void Awake()
        {
            lamp = GetComponentInChildren<WaterLamp>(true);
            hunger = GetComponent<PlayerHunger>();
            player = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            for (int i = 0; i < Rings; i++) rings[i] = Splash.Ring(null, 56, Glow, 0.12f);
        }

        void OnDestroy()
        {
            foreach (LineRenderer ring in rings)
                if (ring != null) Destroy(ring.gameObject);
        }

        void OnDisable()
        {
            isHeld = false;
            power = 0f;
            Show();
        }

        public void SetHeld(bool held)
        {
            if (held && !isHeld && CanShine) Sounds.Play("charm", 0.4f, 0.8f);
            isHeld = held;
        }

        bool CanShine => !health.IsDead && !player.IsCaught && lamp.isActiveAndEnabled;

        void Update()
        {
            bool shines = isHeld && CanShine;
            power = Mathf.MoveTowards(power, shines ? 1f : 0f, Time.deltaTime / (shines ? 0.25f : 0.4f));
            Show();
            if (!IsShining || LevelMap.Current == null) return;

            // Free in a boss fight, where it is a shield.
            if (Bosses.Boss.Current is not { IsAwake: true }) hunger.Hunger -= HungerPerSecond * Time.deltaTime;
            Vector2 place = Place;
            // Those that are won over leave their shoal, but stay in the list.
            for (int i = 0; i < ColonyFish.All.Count; i++)
            {
                ColonyFish fish = ColonyFish.All[i];
                float distance = Vector2.Distance(fish.Position, place);
                if (distance > Range || !LevelMap.Current.CanSee(place, fish.Position, 0f)) continue;
                // Strongest close by.
                fish.Shine(Time.deltaTime * Mathf.Lerp(1.25f, 0.6f, distance / Range));
            }
        }

        void Show()
        {
            lamp.Boost = Mathf.Lerp(1f, Brightness, power) * (1f + 0.08f * power * Mathf.Sin(Time.time * 13f));
            for (int i = 0; i < Rings; i++)
            {
                if (rings[i] == null) continue;
                rings[i].enabled = power > 0.01f;
                if (!rings[i].enabled) continue;
                float t = Mathf.Repeat(Time.time * 0.45f + i / (float)Rings, 1f);
                Splash.SetRing(rings[i], Place, Mathf.Lerp(0.6f, Range * 0.8f, t), 0.05f, Time.time * 3f + i * 2f);
                Color colour = Glow;
                colour.a *= power * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.6f);
                rings[i].startColor = rings[i].endColor = colour;
            }
        }
    }
}
