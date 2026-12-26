using UnityEngine;
using UnityEngine.Events;

namespace LightSnack
{
    public sealed class Edible : MonoBehaviour
    {
        public int pointValue = 1;
        public UnityEvent onEaten;

        bool isEaten;

        /// <summary>Eats this object. Returns false if it was already eaten this frame.</summary>
        public bool TryEat()
        {
            if (isEaten) return false;
            isEaten = true;
            onEaten.Invoke();
            Destroy(gameObject);
            return true;
        }
    }
}
