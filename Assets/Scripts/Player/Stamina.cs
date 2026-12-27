using System;
using UnityEngine;

namespace LightSnack
{
    /// <summary>What sprinting, dashing and dodging are paid with. It comes back after a moment of rest.</summary>
    public sealed class Stamina : MonoBehaviour
    {
        /// <summary>As parts of a full bar.</summary>
        public const float DashCost = 0.34f, DodgeCost = 0.24f;
        /// <summary>For each second of sprinting: a full bar lasts almost seven.</summary>
        const float SprintCost = 0.15f;
        const float RecoverySpeed = 0.28f;
        /// <summary>It starts to come back so long after it was last used (seconds).</summary>
        const float RestTime = 0.6f;
        /// <summary>When it was all used up, sprinting has to wait for this much.</summary>
        const float EnoughToSprint = 0.35f;
        const float RefusalInterval = 0.45f;

        float restedAt;
        float nextRefusal;

        /// <summary>From 0 to 1.</summary>
        public float Amount { get; private set; } = 1f;
        /// <summary>It was all used up, and hasn't come back enough yet.</summary>
        public bool IsExhausted { get; private set; }

        /// <summary>There wasn't enough of it.</summary>
        public event Action Refused;

        /// <summary>Pays for something at once, or returns false when there is too little left.</summary>
        public bool TrySpend(float cost)
        {
            if (Amount < cost)
            {
                Refuse();
                return false;
            }
            Use(cost);
            return true;
        }

        /// <summary>Call every frame that it sprints.</summary>
        public void Sprint(float time)
        {
            Use(SprintCost * time);
            if (Amount > 0f) return;
            IsExhausted = true;
            Refuse();
        }

        public void Refill()
        {
            Amount = 1f;
            IsExhausted = false;
        }

        void Use(float amount)
        {
            Amount = Mathf.Max(0f, Amount - amount);
            restedAt = Time.time + RestTime;
        }

        void Refuse()
        {
            if (Time.time < nextRefusal) return;
            nextRefusal = Time.time + RefusalInterval;
            Sounds.Play("refuse", 0.4f, 0.8f);
            Refused?.Invoke();
        }

        void Update()
        {
            if (Time.time < restedAt) return;
            Amount = Mathf.MoveTowards(Amount, 1f, RecoverySpeed * Time.deltaTime);
            if (Amount >= EnoughToSprint) IsExhausted = false;
        }
    }
}
