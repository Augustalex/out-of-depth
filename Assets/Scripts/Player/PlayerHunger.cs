using UnityEngine;
using UnityEngine.Serialization;

namespace LightSnack
{
    /// <summary>Gets hungrier over time. Starving costs a life.</summary>
    public sealed class PlayerHunger : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f), Tooltip("0 is starving and 1 is full")] float hunger = 0.8f;
        [SerializeField, Tooltip("Lost per second")] float drainRate = 0.01f;
        [SerializeField] float fishNutrition = 0.1f;
        [SerializeField, Tooltip("Where hunger restarts after losing a life")] float hungerAfterStarving = 0.2f;
        [SerializeField] Eater eater;
        [SerializeField] UiHungerController uiHungerController;
        [SerializeField, FormerlySerializedAs("playerHurt")] PlayerHealth playerHealth;

        public float Hunger
        {
            get => hunger;
            set
            {
                hunger = Mathf.Clamp01(value);
                uiHungerController.Show(hunger);
            }
        }

        void OnEnable() => eater.Ate += OnAte;
        void OnDisable() => eater.Ate -= OnAte;

        void Update()
        {
            if (playerHealth.IsDead) return;
            Hunger -= drainRate * Time.deltaTime;
            if (Hunger <= 0f && playerHealth.TryHurt()) Hunger = hungerAfterStarving;
        }

        void OnAte(Edible food)
        {
            if (food.CompareTag("Fish")) Hunger += fishNutrition;
        }
    }
}
