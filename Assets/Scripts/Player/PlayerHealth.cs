using System;
using System.Collections;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Wounds, invulnerability after a hit, and death. A wound takes from what the player has eaten, so that eating is
    /// the way to heal.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerHunger))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        /// <summary>What the worst wounds take: about a third of a full stomach.</summary>
        public const float DeepWound = 0.34f;

        [SerializeField] float knockbackForce = 10f;
        [SerializeField, Tooltip("How long the light goes out after a hit (seconds)")] float disableDuration = 1f;
        [SerializeField, Tooltip("Extra invulnerability once the light is back (seconds)")] float hurtCooldown = 2f;
        [SerializeField, Range(0f, 1f), Tooltip("How well fed it at least is when it comes back to life")] float fedWhenRevived = 0.8f;

        [Header("References")]
        [SerializeField, Tooltip("The bulb")] GameObject objectToDisable;
        [SerializeField] GameObject endScreen;
        [SerializeField] MusicController musicController;

        PlayerHunger hunger;
        float invulnerableUntil;

        public bool IsDead { get; private set; }
        public bool CanBeHurt => !IsDead && Time.time >= invulnerableUntil;
        /// <summary>Whether death shows the end screen. The deep has its own way of going on.</summary>
        public bool EndsGame { get; set; } = true;

        public event Action Died;
        /// <summary>Lost a part of its health to something.</summary>
        public event Action Hurt;

        void Awake() => hunger = GetComponent<PlayerHunger>();

        void OnCollisionEnter2D(Collision2D collision) => OnTouch(collision);
        void OnCollisionStay2D(Collision2D collision) => OnTouch(collision);

        void OnTouch(Collision2D collision)
        {
            var fish = collision.collider.GetComponentInParent<FishAgent>();
            if (fish == null || !fish.HurtsToTouch || !TryHurt(DeepWound)) return;

            Vector2 away = transform.position - collision.collider.bounds.center;
            GetComponent<PlayerController>().Knockback(away.normalized * knockbackForce);
        }

        public bool WouldDieOf(float wound) => hunger.Hunger <= wound;

        /// <summary>Takes a part of the health, from 0 to 1, unless the player is dead or was just hurt.</summary>
        public bool TryHurt(float wound)
        {
            if (!CanBeHurt) return false;

            hunger.Hunger -= wound;
            invulnerableUntil = Time.time + disableDuration + hurtCooldown;
            GetComponent<PlayerSoundController>().PlayHurtSound();
            Sounds.Play("hurt", 1f, UnityEngine.Random.Range(0.92f, 1.06f));
            Shake.Add(Mathf.Lerp(0.65f, 0.9f, wound / DeepWound));
            Hurt?.Invoke();
            if (hunger.Hunger <= 0f) Die();
            else StartCoroutine(BlinkLight());
            return true;
        }

        public void Starve()
        {
            if (IsDead) return;
            GetComponent<PlayerSoundController>().PlayHurtSound();
            Die();
        }

        /// <summary>Back to life, and fed.</summary>
        public void Revive()
        {
            IsDead = false;
            GetComponent<Stamina>().Refill();
            hunger.Hunger = Mathf.Max(hunger.Hunger, fedWhenRevived);
            invulnerableUntil = Time.time + hurtCooldown;
            objectToDisable.SetActive(true);
        }

        /// <summary>Nothing hurts for this long.</summary>
        public void Protect(float seconds) => invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);

        IEnumerator BlinkLight()
        {
            objectToDisable.SetActive(false);
            yield return new WaitForSeconds(disableDuration);
            objectToDisable.SetActive(true);
        }

        void Die()
        {
            IsDead = true;
            StopAllCoroutines();
            objectToDisable.SetActive(false);
            if (EndsGame)
            {
                endScreen.SetActive(true);
                musicController.SwitchMode(MusicController.GameMode.Intro);
            }
            Died?.Invoke();
        }
    }
}
