using UnityEngine;
using UnityEngine.Serialization;

namespace LightSnack
{
    /// <summary>Snus gives a speed boost.</summary>
    public sealed class SnusEffectReceiver : MonoBehaviour
    {
        [SerializeField] PlayerController playerController;
        [SerializeField, FormerlySerializedAs("eater")] PlayerMouth mouth;

        void OnEnable() => mouth.Ate += OnAte;
        void OnDisable() => mouth.Ate -= OnAte;

        void OnAte(Edible food)
        {
            if (food.CompareTag("Dosa")) playerController.Boost();
        }
    }
}
