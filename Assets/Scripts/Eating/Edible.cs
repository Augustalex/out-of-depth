using LightSnack.Water;
using UnityEngine;
using UnityEngine.Events;

namespace LightSnack
{
    /// <summary>Something the player can eat. Most things are swallowed, but a can cracks open when bitten.</summary>
    public sealed class Edible : MonoBehaviour
    {
        const float Panic = 20f;

        public int pointValue = 1;
        public UnityEvent onEaten;

        bool isTaken;

        /// <summary>Asked before it is taken. Something that is too strong to eat returns true, and may bite back.</summary>
        public System.Func<bool> Resists { get; set; }

        /// <summary>It is between somebody's teeth.</summary>
        public event System.Action Taken;

        /// <summary>Too hard to swallow. It breaks between the teeth instead.</summary>
        public bool BreaksWhenBitten { get; set; }

        void Awake() => BreaksWhenBitten = TryGetComponent<ThingEatenAndSpawns>(out _);

        /// <summary>How long it is now. Can't be measured once it is taken.</summary>
        public float Length
        {
            get
            {
                float longest = 0.3f;
                foreach (Collider2D part in GetComponentsInChildren<Collider2D>())
                    longest = Mathf.Max(longest, part.bounds.size.x, part.bounds.size.y);
                return longest;
            }
        }

        /// <summary>Puts it in the mouth's power: it can't swim or drift any more. Returns false if it is already taken.</summary>
        public bool TryTake()
        {
            if (isTaken || Resists != null && Resists()) return false;
            Take();
            return true;
        }

        /// <summary>For mouths that nothing can resist.</summary>
        public void TakeByForce()
        {
            if (!isTaken) Take();
        }

        void Take()
        {
            isTaken = true;
            Taken?.Invoke();

            if (TryGetComponent(out FishAgent fish)) fish.enabled = false;
            if (TryGetComponent(out WaterBody drifting)) drifting.enabled = false;
            if (TryGetComponent(out Rigidbody2D body)) body.simulated = false;
            foreach (FlutterDriver fin in GetComponentsInChildren<FlutterDriver>())
            {
                fin.enabled = true;
                fin.SetSpeed(Panic);
            }
        }

        /// <summary>It is gone for good: swallowed, or broken.</summary>
        public void Finish()
        {
            onEaten?.Invoke();
            Destroy(gameObject);
        }
    }
}
