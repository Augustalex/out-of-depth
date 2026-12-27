using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// The light that mesmerises. Fish that it reaches stare, and soon they follow. It runs on a battery that charges by
    /// itself while the light is off, and enemies see it from far away.
    /// </summary>
    public sealed class LeaderLight : MonoBehaviour
    {
        const float Brightness = 2.3f;
        const int Ripples = 3;
        /// <summary>Battery per second, for the shortest and the longest reach.</summary>
        const float LeastUse = 0.1f, MostUse = 0.26f;
        /// <summary>In a boss fight it is a shield, and has to last.</summary>
        const float UseInBossFight = 0.14f;
        const float ChargeTime = 45f;
        const float ChargeDelay = 1f;
        /// <summary>An empty battery needs this much before the light can be turned on again.</summary>
        const float LeastCharge = 0.06f;
        static readonly Color Glow = new(1f, 0.86f, 0.5f, 0.5f);

        readonly LineRenderer[] ripples = new LineRenderer[Ripples];
        Call call;
        WaterLamp lamp;
        PlayerController player;
        PlayerHealth health;
        UiBattery picture;
        float power;
        /// <summary>A short flash that calls nobody.</summary>
        float blink;
        float chargesAt;
        bool isSpent;

        public bool IsShining => call.IsOut;
        /// <summary>From 0 to 1.</summary>
        public float Battery { get; private set; } = 1f;
        public Vector2 Place => lamp.Position;
        public WaterLamp Lamp => lamp;

        /// <summary>Without its bulb only an empty line hangs from the fish.</summary>
        public bool HasBulb
        {
            set
            {
                lamp.enabled = value;
                lamp.Picture.enabled = value;
            }
        }

        void Awake()
        {
            lamp = GetComponentInChildren<WaterLamp>(true);
            player = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            picture = FindAnyObjectByType<UiBattery>(FindObjectsInactive.Include);
            call = new Call(new Color(Glow.r, Glow.g, Glow.b, 0.8f));
            for (int i = 0; i < Ripples; i++) ripples[i] = Splash.Ring(null, 56, Glow, 0.12f);
        }

        void OnDestroy()
        {
            call.Discard();
            foreach (LineRenderer ripple in ripples)
                if (ripple != null) Destroy(ripple.gameObject);
        }

        void OnDisable()
        {
            call.Press(0f, false);
            call.End();
            power = 0f;
            Show();
        }

        /// <summary>See <see cref="Call.Press"/>.</summary>
        public void Press(float amount, bool hasDepth) => call.Press(amount, hasDepth);

        public void Recharge() => Battery = 1f;

        /// <summary>Flashes once, as a greeting.</summary>
        public void Blink()
        {
            blink = 1f;
            Splash.Ring(Place, 5f, Glow, 0.9f, 0.25f);
            Sounds.Play("recognise", 0.3f, 0.8f);
        }

        /// <summary>Whether the light falls on a place now.</summary>
        public bool Covers(Vector2 place) => IsShining && Vector2.Distance(place, Place) <= call.Reach;

        bool CanShine => !isSpent && !health.IsDead && !player.IsCaught && lamp.isActiveAndEnabled;

        void Update()
        {
            if (!call.IsPressed && Battery > LeastCharge) isSpent = false;
            bool shines = call.IsPressed && CanShine;
            if (shines && !call.IsOut)
            {
                call.Begin(ClosestDistance());
                // Even a tap can be seen.
                power = 0.8f;
                Sounds.Play("charm", 0.4f, 0.8f);
            }
            else if (!shines && call.IsOut)
            {
                call.End();
            }

            if (shines) call.Grow(Time.deltaTime);
            UseBattery(shines);
            blink = Mathf.MoveTowards(blink, 0f, Time.deltaTime * 1.4f);
            power = Mathf.MoveTowards(power, shines ? 1f : 0f, Time.deltaTime / (shines ? 0.15f : 0.4f));
            Show();
            if (shines && LevelMap.Current != null) Charm();
        }

        void UseBattery(bool shines)
        {
            if (shines)
            {
                bool isShield = Bosses.Boss.Current is { IsAwake: true };
                Battery -= Mathf.Lerp(LeastUse, MostUse, call.Part) * (isShield ? UseInBossFight : 1f) * Time.deltaTime;
                chargesAt = Time.time + ChargeDelay;
                if (Battery <= 0f)
                {
                    isSpent = true;
                    Sounds.Play("refuse", 0.4f);
                }
            }
            else if (Time.time > chargesAt)
            {
                Battery += Time.deltaTime / ChargeTime;
            }
            Battery = Mathf.Clamp01(Battery);
            if (picture != null) picture.Show(Battery);
        }

        void Charm()
        {
            // Those that are won over leave their shoal, but stay in the list.
            for (int i = 0; i < ColonyFish.All.Count; i++)
            {
                ColonyFish fish = ColonyFish.All[i];
                if (fish.CanBeCalled && Covers(fish.Position) && LevelMap.Current.CanSee(Place, fish.Position, 0f)) fish.Shine();
            }
        }

        float ClosestDistance()
        {
            float closest = float.MaxValue;
            if (LevelMap.Current == null) return closest;
            foreach (ColonyFish fish in ColonyFish.All)
            {
                if (!fish.CanBeCalled) continue;
                float distance = Vector2.Distance(fish.Position, Place);
                if (distance < closest && LevelMap.Current.CanSee(Place, fish.Position, 0f)) closest = distance;
            }
            return closest;
        }

        void Show()
        {
            lamp.Boost = Mathf.Lerp(1f, Brightness, power) * (1f + 0.08f * power * Mathf.Sin(Time.time * 13f)) + 1.3f * blink;
            call.Show(Place, power);
            for (int i = 0; i < Ripples; i++)
            {
                if (ripples[i] == null) continue;
                ripples[i].enabled = power > 0.01f;
                if (!ripples[i].enabled) continue;
                float t = Mathf.Repeat(Time.time * 0.45f + i / (float)Ripples, 1f);
                Splash.SetRing(ripples[i], Place, Mathf.Lerp(0.6f, call.Reach, t), 0.05f, Time.time * 3f + i * 2f);
                Color colour = Glow;
                colour.a *= power * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.6f);
                ripples[i].startColor = ripples[i].endColor = colour;
            }
        }
    }
}
