using LightSnack.Colonies;
using UnityEngine;
using UnityEngine.Serialization;

namespace LightSnack
{
    /// <summary>How well fed the player is, which is also its health. It sinks slowly, and faster when something bites.</summary>
    public sealed class PlayerHunger : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f), Tooltip("0 is dead and 1 is full")] float hunger = 0.8f;
        [SerializeField, Tooltip("Lost per second")] float drainRate = 0.0016f;
        [SerializeField] float fishNutrition = 0.1f;
        [SerializeField, FormerlySerializedAs("eater")] PlayerMouth mouth;
        [SerializeField] UiHungerController uiHungerController;
        [SerializeField, FormerlySerializedAs("playerHurt")] PlayerHealth playerHealth;

        PlayerCapture capture;

        public float Hunger
        {
            get => hunger;
            set
            {
                hunger = Mathf.Clamp01(value);
                uiHungerController.Show(hunger);
            }
        }

        void Awake() => capture = GetComponent<PlayerCapture>();

        void OnEnable() => mouth.Ate += OnAte;
        void OnDisable() => mouth.Ate -= OnAte;

        void Update()
        {
            if (playerHealth.IsDead || capture.IsCaught) return;
            Hunger -= drainRate * Time.deltaTime;
            if (Hunger <= 0f) playerHealth.Starve();
        }

        void OnAte(Edible food)
        {
            if (food.TryGetComponent(out Meat meat)) Hunger += meat.Nutrition;
            else if (food.TryGetComponent(out ColonyFish fish)) Hunger += fish.Species.Nutrition;
            else if (food.CompareTag("Fish")) Hunger += fishNutrition;
        }
    }
}
