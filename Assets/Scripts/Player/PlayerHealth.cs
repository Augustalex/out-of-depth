using System;
using System.Collections;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Lives, invulnerability after a hit, and death.</summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] int maxLives = 3;
        [SerializeField] float knockbackForce = 10f;
        [SerializeField, Tooltip("How long the light goes out after a hit (seconds)")] float disableDuration = 1f;
        [SerializeField, Tooltip("Extra invulnerability once the light is back (seconds)")] float hurtCooldown = 2f;

        [Header("References")]
        [SerializeField, Tooltip("The bulb")] GameObject objectToDisable;
        [SerializeField] UiLifeController uiLifeController;
        [SerializeField] GameObject endScreen;
        [SerializeField] MusicController musicController;

        float invulnerableUntil;

        public int Lives { get; private set; }
        public bool IsDead => Lives <= 0;
        public bool CanBeHurt => !IsDead && Time.time >= invulnerableUntil;
        public bool CanHeal => !IsDead && Lives < maxLives;
        /// <summary>Whether death shows the end screen. The deep has its own way of going on.</summary>
        public bool EndsGame { get; set; } = true;

        public event Action Died;

        void Awake() => Lives = maxLives;
        void Start() => uiLifeController.ShowLives(Lives);

        void OnCollisionEnter2D(Collision2D collision) => OnTouch(collision);
        void OnCollisionStay2D(Collision2D collision) => OnTouch(collision);

        void OnTouch(Collision2D collision)
        {
            var fish = collision.collider.GetComponentInParent<FishAgent>();
            if (fish == null || !fish.HurtsToTouch || !TryHurt()) return;

            Vector2 away = transform.position - collision.collider.bounds.center;
            GetComponent<PlayerController>().Knockback(away.normalized * knockbackForce);
        }

        /// <summary>Takes a life, unless the player is dead or was just hurt.</summary>
        public bool TryHurt()
        {
            if (!CanBeHurt) return false;

            Lives--;
            invulnerableUntil = Time.time + disableDuration + hurtCooldown;
            uiLifeController.ShowLives(Lives);
            GetComponent<PlayerSoundController>().PlayHurtSound();
            if (IsDead) Die();
            else StartCoroutine(BlinkLight());
            return true;
        }

        public void Heal()
        {
            if (!CanHeal) return;
            Lives++;
            uiLifeController.ShowLives(Lives);
        }

        /// <summary>Back to life, with all its lives.</summary>
        public void Revive()
        {
            Lives = maxLives;
            invulnerableUntil = Time.time + hurtCooldown;
            objectToDisable.SetActive(true);
            GetComponent<PlayerInputManager>().enabled = true;
            uiLifeController.ShowLives(Lives);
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
            StopAllCoroutines();
            objectToDisable.SetActive(false);
            GetComponent<PlayerInputManager>().enabled = false;
            if (EndsGame)
            {
                endScreen.SetActive(true);
                musicController.SwitchMode(MusicController.GameMode.Intro);
            }
            Died?.Invoke();
        }
    }
}
