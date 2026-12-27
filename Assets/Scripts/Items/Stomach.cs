using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>
    /// The weapons that the player carries, one kind of them ready. Hold the button to aim and let go to spit. Holding on
    /// longer spits harder.
    /// </summary>
    [RequireComponent(typeof(PlayerMouth), typeof(PlayerController))]
    public sealed class Stomach : MonoBehaviour
    {
        /// <summary>Even a tap spits this hard.</summary>
        const float LeastPower = 0.45f;
        const float AimTime = 0.6f;
        /// <summary>Waits this long for a mouth that is busy (seconds).</summary>
        const float Patience = 0.7f;
        const float NeedleSpread = 11f;

        readonly Dictionary<ItemKind, int> counts = new();
        /// <summary>How many times each pebble can still hit someone, the most worn first.</summary>
        readonly List<int> pebbles = new();
        PlayerMouth mouth;
        PlayerController player;
        PlayerAim aim;
        Rigidbody2D body;
        bool isAiming;
        float aimedFor;
        float spitUntil;
        float spitPower;

        public static Stomach Current { get; private set; }

        /// <summary>The kind that is ready, or null when there is nothing.</summary>
        public ItemKind Selected { get; private set; }
        /// <summary>How many kinds it holds.</summary>
        public int Kinds
        {
            get
            {
                int kinds = 0;
                foreach (int count in counts.Values)
                    if (count > 0) kinds++;
                return kinds;
            }
        }

        /// <summary>The button is held, or something is on its way out.</summary>
        public bool IsAiming => isAiming || Time.time < spitUntil;
        /// <summary>How hard it would spit now, from 0 to 1.</summary>
        float Power => Mathf.Lerp(LeastPower, 1f, Mathf.Clamp01(aimedFor / AimTime));

        /// <summary>Got or lost something.</summary>
        public event Action Changed;
        /// <summary>The player picked another kind, or tried to.</summary>
        public event Action Browsed;
        public event Action Spat;
        /// <summary>There was nothing to spit.</summary>
        public event Action Refused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        void Awake()
        {
            Current = this;
            mouth = GetComponent<PlayerMouth>();
            player = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
        }

        void Start() => aim = GetComponent<PlayerAim>();

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public int Count(ItemKind kind) => counts.TryGetValue(kind, out int count) ? count : 0;

        /// <summary>How many times the next pebble can still hit someone.</summary>
        public int PebbleLives => pebbles.Count > 0 ? pebbles[0] : 0;

        /// <param name="lives">For pebbles: see <see cref="Pickup.Lives"/>.</param>
        public void Add(ItemKind kind, int lives = Pickup.PebbleLives)
        {
            if (Count(kind) >= kind.Most) return;
            counts[kind] = Count(kind) + 1;
            if (kind.IsPebble)
            {
                pebbles.Add(lives);
                pebbles.Sort();
            }
            Selected ??= kind;
            Sounds.Play("bubble", 0.45f, kind.IsPebble ? 1.1f : 0.8f);
            Changed?.Invoke();
        }

        // ---- Picking one ----

        /// <summary>The next kind that it holds, or the one before.</summary>
        public void Browse(int step)
        {
            if (Selected == null)
            {
                Refused?.Invoke();
                return;
            }
            Selected = Next(step);
            Sounds.Play("tick", 0.7f, 1.1f);
            Browsed?.Invoke();
        }

        /// <summary>What it would pick next, or null when there is only one kind.</summary>
        public ItemKind Following => Kinds > 1 ? Next(1) : null;

        ItemKind Next(int step)
        {
            int count = ItemKind.All.Count;
            for (int i = 1; i <= count; i++)
            {
                ItemKind kind = ItemKind.All[((Selected.Number - 1 + step * i) % count + count) % count];
                if (Count(kind) > 0) return kind;
            }
            return null;
        }

        /// <param name="number">See <see cref="ItemKind.Number"/>.</param>
        public void Pick(int number)
        {
            ItemKind kind = ItemKind.All[number - 1];
            if (Count(kind) == 0) return;
            Selected = kind;
            Sounds.Play("tick", 0.7f, 1.1f);
            Browsed?.Invoke();
        }

        // ---- Spitting ----

        /// <summary>Call every frame with whether the button is held.</summary>
        public void Hold(bool isHeld)
        {
            if (isHeld && !isAiming)
            {
                isAiming = true;
                aimedFor = 0f;
            }
            else if (!isHeld && isAiming)
            {
                isAiming = false;
                spitPower = Power;
                spitUntil = Time.time + Patience;
            }
        }

        /// <summary>Lets go without spitting.</summary>
        public void Relax()
        {
            isAiming = false;
            spitUntil = 0f;
        }

        void Update()
        {
            if (isAiming) aimedFor += Time.deltaTime;
            mouth.Bracing = isAiming && (Selected != null || mouth.IsLoaded) ? Power : 0f;
            if (player.IsCaught) Relax();
            if (Time.time < spitUntil && TrySpit(spitPower)) spitUntil = 0f;
        }

        void LateUpdate()
        {
            // The stick shows where it points even before the button is pressed.
            if (!(isAiming || aim.IsStickOut) || Selected == null || !mouth.CanSpit || aim.IsTurning) return;
            Shot shot = Shot.For(Selected, Power);
            Vector2 lips = mouth.LipsPlace;
            SpitAim.Draw(lips, LaunchVelocity(Selected, lips, shot, out _), shot, Mathf.InverseLerp(LeastPower, 1f, Power));
        }

        /// <returns>False if the mouth is busy.</returns>
        bool TrySpit(float power)
        {
            if (!mouth.CanSpit || Selected != null && aim.IsTurning) return false;
            if (Selected == null)
            {
                if (mouth.IsLoaded)
                {
                    mouth.SpitBones(power);
                    return true;
                }
                Sounds.Play("refuse", 0.5f);
                Refused?.Invoke();
                return true;
            }

            // Bones that are in the way come along.
            if (mouth.IsLoaded) mouth.SpitBones(power * 0.5f);
            else mouth.Cough();
            ItemKind kind = Selected;
            counts[kind]--;
            if (counts[kind] == 0) Selected = Next(1);
            Launch(kind, Shot.For(kind, power));
            Changed?.Invoke();
            Spat?.Invoke();
            return true;
        }

        void Launch(ItemKind kind, Shot shot)
        {
            Vector2 lips = mouth.LipsPlace;
            Vector2 velocity = LaunchVelocity(kind, lips, shot, out Vector2 way);
            LineOfFire.Fire(lips, SpitAim.EndOf(lips, velocity, shot));
            if (kind.IsPebble)
            {
                Pickup.Spit(DeepGame.Content, lips, pebbles[0], shot, velocity, body);
                pebbles.RemoveAt(0);
            }
            else
            {
                for (int i = 0; i < kind.Count; i++)
                {
                    float spread = (i - (kind.Count - 1) * 0.5f) * NeedleSpread;
                    Projectile.Launch(kind, lips, Quaternion.Euler(0f, 0f, spread) * velocity);
                }
                Sounds.Play("spit_item", 0.5f);
            }
            body.linearVelocity -= way * 3f;
        }

        Vector2 LaunchVelocity(ItemKind kind, Vector2 lips, Shot shot, out Vector2 way)
        {
            Vector2 carried = body.linearVelocity * MouthLoad.CarriedSpeed;
            way = SpitAim.Direction(player, lips, shot, carried, kind.IsPebble);
            return way * shot.Speed + carried;
        }
    }
}
