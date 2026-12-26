using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Spawns debris and effects, removes the oldest beyond a limit, and reuses effects that fade out by themselves.
    /// </summary>
    public sealed class GlobalItemSpawner : MonoBehaviour
    {
        static GlobalItemSpawner instance;

        [SerializeField, Min(1)] int maxConcurrentItems = 100;

        readonly List<GameObject> liveItems = new();
        readonly Dictionary<GameObject, Stack<GameObject>> poolsByPrefab = new();
        readonly Dictionary<GameObject, Stack<GameObject>> poolsByItem = new();

        void Awake() => instance = this;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static GameObject Spawn(GameObject prefab, Vector3 position, float maxRotation = 0f, float scale = 1f) =>
            instance != null && prefab != null ? instance.SpawnItem(prefab, position, maxRotation, scale) : null;

        public static void Despawn(GameObject item)
        {
            if (instance != null) instance.DespawnItem(item);
            else Destroy(item);
        }

        GameObject SpawnItem(GameObject prefab, Vector3 position, float maxRotation, float scale)
        {
            while (liveItems.Count >= maxConcurrentItems) DespawnItem(liveItems[0]);

            Quaternion rotation = prefab.transform.rotation * Quaternion.Euler(0f, 0f, Random.Range(-maxRotation, maxRotation));
            Stack<GameObject> pool = PoolFor(prefab);
            GameObject item;
            if (pool is { Count: > 0 })
            {
                item = pool.Pop();
                item.transform.SetPositionAndRotation(position, rotation);
                item.SetActive(true);
            }
            else
            {
                item = Instantiate(prefab, position, rotation);
                if (pool != null) poolsByItem[item] = pool;
            }

            Vector3 size = prefab.transform.localScale;
            item.transform.localScale = new Vector3(size.x * scale, size.y * scale, size.z);
            liveItems.Add(item);
            return item;
        }

        void DespawnItem(GameObject item)
        {
            liveItems.Remove(item);
            // Items the player ate are already destroyed.
            if (item == null) return;

            if (poolsByItem.TryGetValue(item, out Stack<GameObject> pool))
            {
                item.SetActive(false);
                pool.Push(item);
            }
            else
            {
                Destroy(item);
            }
        }

        /// <summary>Only effects that fade away intact are reused. Other items can be eaten or broken apart.</summary>
        Stack<GameObject> PoolFor(GameObject prefab)
        {
            if (!poolsByPrefab.TryGetValue(prefab, out Stack<GameObject> pool))
            {
                pool = prefab.TryGetComponent<FadeOutOverTime>(out _) ? new Stack<GameObject>() : null;
                poolsByPrefab.Add(prefab, pool);
            }
            return pool;
        }
    }
}
