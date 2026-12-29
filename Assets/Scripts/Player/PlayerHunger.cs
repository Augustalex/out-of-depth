using LightSnack.Colonies;
using UnityEngine;
using UnityEngine.Serialization;

namespace LightSnack
{
    /// <summary>
    /// How well fed the player is, which is also its health. Moving is what makes it hungry, and wounds take from it too.
    /// </summary>
    public sealed class PlayerHunger : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f), Tooltip("0 is dead and 1 is full")] float hunger = 0.8f;
        [SerializeField, Tooltip("Lost per second of swimming at its normal speed")] float swimCost = 0.002f;
        [SerializeField, Tooltip("Lost per second of sprinting")] float sprintCost = 0.009f;
        [SerializeField] float fishNutrition = 0.1f;
        [SerializeField, FormerlySerializedAs("eater")] PlayerMouth mouth;
        [SerializeField] UiHungerController uiHungerController;
        [SerializeField, FormerlySerializedAs("playerHurt")] PlayerHealth playerHealth;

        /// <summary>For each time.</summary>
        public const float DashCost = 0.014f, DodgeCost = 0.01f;
        /// <summary>Nobody dies of a dash.</summary>
        const float LastStrength = 0.01f;

        PlayerCapture capture;
        PlayerController player;

        /// <summary>For scenes that swim by themselves: moving costs nothing.</summary>
        public bool IsCarried { get; set; }

        public float Hunger
        {
            get => hunger;
            set
            {
                hunger = Mathf.Clamp01(value);
                uiHungerController.Show(hunger);
            }
        }

        void Awake()
        {
            capture = GetComponent<PlayerCapture>();
            player = GetComponent<PlayerController>();
        }

        void OnEnable() => mouth.Ate += OnAte;
        void OnDisable() => mouth.Ate -= OnAte;

        void Update()
        {
            if (playerHealth.IsDead || capture.IsCaught) return;
            // Rest is free.
            if (!IsCarried && player.IsSwimming && !player.IsDashing && !player.IsDodging)
                Hunger -= (player.IsSprinting ? sprintCost : swimCost * player.MoveInput.magnitude) * Time.deltaTime;
            if (Hunger <= 0f) playerHealth.Starve();
        }

        /// <summary>Takes the strength for something quick.</summary>
        public void Exert(float cost)
        {
            if (!IsCarried) Hunger = Mathf.Max(Hunger - cost, Mathf.Min(Hunger, LastStrength));
        }

        void OnAte(Edible food)
        {
            if (food.TryGetComponent(out Meat meat)) Hunger += meat.Nutrition;
            else if (food.TryGetComponent(out ColonyFish fish)) Hunger += fish.Species.Nutrition;
            else if (food.CompareTag("Fish")) Hunger += fishNutrition;
        }
    }
}
