using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Lets the player take part in fights: enemies see it as one of the colony, and their bites take from its health.</summary>
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerController))]
    public sealed class PlayerVitals : MonoBehaviour
    {
        const float Knock = 13f;
        /// <summary>As a part of full health.</summary>
        const float WorstBite = 0.28f;

        PlayerHealth health;
        PlayerController player;
        PlayerHiding hiding;
        Vitals vitals;

        /// <summary>Hidden from enemies, in seaweed or ink.</summary>
        public bool IsHidden { get; private set; }

        void Awake()
        {
            health = GetComponent<PlayerHealth>();
            player = GetComponent<PlayerController>();
            hiding = GetComponent<PlayerHiding>();
            vitals = gameObject.AddComponent<Vitals>().SetUp(Side.Colony, 1f, 1.7f);
            vitals.Armour = TakeBite;
        }

        float TakeBite(float damage, Vitals by)
        {
            if (player.IsCaught || damage < 0.35f || !health.TryHurt(Mathf.Clamp(0.14f + 0.06f * damage, 0.15f, WorstBite))) return 0f;
            Vector2 from = by != null ? by.Position : (Vector2)transform.position + Vector2.down;
            player.Knockback(((Vector2)transform.position - from).normalized * Knock);
            Splash.Blood(transform.position, 2f);
            Shake.Add(0.5f);
            // The rest is up to the player's own health.
            return 0f;
        }

        void FixedUpdate()
        {
            IsHidden = hiding.IsHidden && !player.IsSprinting && !player.IsDashing || Cloud.IsInInk(transform.position);
            vitals.CanBeSeen = !IsHidden && !player.IsCaught && !health.IsDead;
        }
    }
}
