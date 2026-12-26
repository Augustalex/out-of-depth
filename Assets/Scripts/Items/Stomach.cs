using System;
using System.Collections.Generic;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>Keeps swallowed items, one of them ready to be spat out.</summary>
    [RequireComponent(typeof(PlayerMouth), typeof(PlayerController))]
    public sealed class Stomach : MonoBehaviour
    {
        public const int Room = 8;
        const float AimRange = 20f;
        const float AimHelp = 0.8f;

        readonly List<ItemKind> items = new();
        PlayerMouth mouth;
        PlayerController player;
        Rigidbody2D body;

        public static Stomach Current { get; private set; }

        public IReadOnlyList<ItemKind> Items => items;
        /// <summary>The number of the item that is ready.</summary>
        public int Selected { get; private set; }
        public bool IsFull => items.Count >= Room;

        public event Action Changed;
        /// <summary>Tried to swallow more than fits.</summary>
        public event Action Refused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        void Awake()
        {
            Current = this;
            mouth = GetComponent<PlayerMouth>();
            player = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            mouth.Ate += OnAte;
        }

        void OnDestroy()
        {
            mouth.Ate -= OnAte;
            if (Current == this) Current = null;
        }

        void OnAte(Edible food)
        {
            if (food.TryGetComponent(out Pickup pickup)) Add(pickup.Kind);
        }

        public void Add(ItemKind kind)
        {
            if (IsFull) return;
            // Next to others of its kind.
            int place = items.FindLastIndex(item => item == kind) + 1;
            if (place == 0) place = items.Count;
            items.Insert(place, kind);
            if (place <= Selected && items.Count > 1) Selected++;
            Sounds.Play("bubble", 0.6f, 0.8f);
            Changed?.Invoke();
        }

        public void Empty()
        {
            items.Clear();
            Selected = 0;
            Changed?.Invoke();
        }

        public void Refuse()
        {
            Sounds.Play("refuse", 0.5f);
            Refused?.Invoke();
        }

        /// <summary>Picks the next kind of item, or the one before.</summary>
        public void Browse(int step)
        {
            if (items.Count == 0) return;
            ItemKind before = items[Selected];
            for (int i = 0; i < items.Count; i++)
            {
                Selected = (Selected + step + items.Count) % items.Count;
                if (items[Selected] != before) break;
            }
            Sounds.Play("tick", 0.7f);
            Changed?.Invoke();
        }

        /// <summary>Spits out the item that is ready. Bones have to go first.</summary>
        public void Spit()
        {
            if (player.IsCaught) return;
            if (mouth.HoldsBones)
            {
                mouth.SpitBones();
                return;
            }
            if (items.Count == 0)
            {
                Refuse();
                return;
            }
            if (mouth.Cough() is not { } lips) return;

            ItemKind kind = items[Selected];
            items.RemoveAt(Selected);
            Selected = Mathf.Clamp(Selected, 0, Mathf.Max(items.Count - 1, 0));
            Vector2 aim = Aim(lips);
            for (int i = 0; i < kind.Count; i++)
            {
                float spread = (i - (kind.Count - 1) * 0.5f) * 11f;
                Projectile.Launch(kind, lips, (Vector2)(Quaternion.Euler(0f, 0f, spread) * aim) * kind.Speed + body.linearVelocity * 0.4f);
            }
            body.linearVelocity -= aim * 3f;
            Sounds.Play("spit_item", 0.5f);
            Changed?.Invoke();
        }

        /// <summary>Where it faces or swims, helped along towards an enemy in that direction.</summary>
        Vector2 Aim(Vector2 from)
        {
            Vector2 aim = player.Facing;
            Vector2 input = player.MoveInput;
            if (input.sqrMagnitude > 0.1f && Vector2.Dot(input.normalized, aim) > 0.2f) aim = input.normalized;

            Vitals target = Vitals.FindFoe(Colony.Current.LeaderVitals, from, AimRange, foe =>
            {
                float off = Vector2.Angle(aim, foe.Position - from) * Mathf.Deg2Rad;
                return off > AimHelp ? 1000f : 1f + off * 2f;
            });
            return target == null ? aim : (target.Position - from).normalized;
        }
    }
}
