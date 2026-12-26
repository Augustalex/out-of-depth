using UnityEngine;
using UnityEngine.Rendering;

namespace LightSnack
{
    /// <summary>What happens to the player while it is in something else's mouth.</summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerHealth))]
    public sealed class PlayerCapture : MonoBehaviour
    {
        readonly PausedBodies physics = new();

        PlayerController controller;
        PlayerHealth health;
        Rigidbody2D body;
        SortingGroup sorting;

        public bool IsCaught { get; private set; }
        /// <summary>Whether being swallowed kills it.</summary>
        public bool WouldDie => health.WouldDieOf(PlayerHealth.DeepWound);

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            body = GetComponent<Rigidbody2D>();
            sorting = gameObject.AddComponent<SortingGroup>();
            sorting.enabled = false;
        }

        /// <summary>Takes over the player. Fails if it is dead, just got hurt, or is already in a mouth.</summary>
        public bool TryCatch(string sortingLayer)
        {
            if (IsCaught || !body.simulated || !health.CanBeHurt) return false;
            IsCaught = true;
            controller.CloseMouth();
            physics.Pause(this);
            sorting.sortingLayerName = sortingLayer;
            sorting.enabled = true;
            return true;
        }

        public void Hold(Vector2 position, float angle, float size, int sortingOrder)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            transform.localScale = new Vector3(size, size, 1f);
            sorting.sortingOrder = sortingOrder;
        }

        public void Wound() => health.TryHurt(PlayerHealth.DeepWound);

        public void Release(Vector2 velocity)
        {
            if (!IsCaught) return;
            IsCaught = false;
            sorting.enabled = false;
            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.identity;
            physics.Resume();
            controller.Knockback(velocity);
        }

        /// <summary>Swallowed for good.</summary>
        public void Vanish()
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        }
    }
}
