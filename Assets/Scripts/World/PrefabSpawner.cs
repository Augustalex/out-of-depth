using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Keeps an area populated, spawning only where the player can't see it happen.</summary>
    public sealed class PrefabSpawner : MonoBehaviour
    {
        const int SpawnAttempts = 20;
        const float OffscreenMargin = 3f;

        [SerializeField] List<GameObject> prefabsToSpawn = new();
        [SerializeField, Min(0)] int maxSpawnedItems = 10;
        [SerializeField, Min(0f)] float minRespawnTime = 1f;
        [SerializeField, Min(0f)] float maxRespawnTime = 3f;
        [SerializeField] CircleCollider2D spawnAreaCollider;

        readonly List<GameObject> spawned = new();
        float nextSpawnTime;

        void Start()
        {
            CameraView.Refresh();
            for (int i = 0; i < maxSpawnedItems; i++) TrySpawn();
        }

        void Update()
        {
            int removed = spawned.RemoveAll(static item => item == null);
            if (removed > 0) ScheduleSpawn();
            if (spawned.Count >= maxSpawnedItems || Time.time < nextSpawnTime) return;

            TrySpawn();
            ScheduleSpawn();
        }

        void ScheduleSpawn() => nextSpawnTime = Time.time + Random.Range(minRespawnTime, maxRespawnTime);

        void TrySpawn()
        {
            Vector2 center = spawnAreaCollider.transform.TransformPoint(spawnAreaCollider.offset);
            Vector3 scale = spawnAreaCollider.transform.lossyScale;
            float radius = spawnAreaCollider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            for (int i = 0; i < SpawnAttempts; i++)
            {
                Vector2 position = center + Random.insideUnitCircle * radius;
                if (CameraView.Contains(position, OffscreenMargin)) continue;

                GameObject prefab = prefabsToSpawn[Random.Range(0, prefabsToSpawn.Count)];
                spawned.Add(Instantiate(prefab, position, Quaternion.identity));
                return;
            }
        }
    }
}
