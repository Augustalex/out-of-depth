using UnityEngine;

namespace LightSnack
{
    /// <summary>Snus gives a speed boost.</summary>
    public sealed class SnusEffectReceiver : MonoBehaviour
    {
        [SerializeField] PlayerController playerController;
        [SerializeField] Eater eater;

        void OnEnable() => eater.Ate += OnAte;
        void OnDisable() => eater.Ate -= OnAte;

        void OnAte(Edible food)
        {
            if (food.CompareTag("Dosa")) playerController.Boost();
        }
    }
}
