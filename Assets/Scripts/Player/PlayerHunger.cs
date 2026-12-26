using LightSnack.Colonies;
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
        [SerializeField, FormerlySerializedAs("eater")] PlayerMouth mouth;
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

        /// <summary>Changes how fast it gets hungry. The deep is a longer journey than the arena.</summary>
        public float Appetite { get; set; } = 1f;

        PlayerCapture capture;

        void Awake() => capture = GetComponent<PlayerCapture>();

        void OnEnable() => mouth.Ate += OnAte;
        void OnDisable() => mouth.Ate -= OnAte;

        void Update()
        {
            if (playerHealth.IsDead || capture.IsCaught) return;
            Hunger -= drainRate * Appetite * Time.deltaTime;
            if (Hunger <= 0f && playerHealth.TryHurt()) Hunger = hungerAfterStarving;
        }

        void OnAte(Edible food)
        {
            if (food.TryGetComponent(out ColonyFish fish)) Hunger += fish.Species.Nutrition * (fish.IsBaby ? 0.5f : 1f);
            else if (food.CompareTag("Fish")) Hunger += fishNutrition;
        }
    }
}
