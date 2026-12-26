using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Keeps scenery along the sea floor alive only near the camera. The layout is decided up front, so the world
    /// can be any length without costing more.
    /// </summary>
    public sealed class FloorStreamer
    {
        const float SpawnMargin = 60f;
        const float DespawnMargin = 90f;

        struct Placement
        {
            public GameObject Prefab;
            public float X;
            public GameObject Instance;
        }

        readonly List<Placement> placements = new();
        readonly Transform parent;
        readonly Vector3 origin;
        readonly Action<GameObject> onSpawned;

        /// <param name="onSpawned">Optional adjustment of each new object.</param>
        public FloorStreamer(Transform parent, float floorY, float z, Action<GameObject> onSpawned = null)
        {
            this.parent = parent;
            this.onSpawned = onSpawned;
            origin = new Vector3(0f, floorY, z);
        }

        public int Count => placements.Count;

        /// <summary>Placements must be added from left to right.</summary>
        public void Add(GameObject prefab, float x) => placements.Add(new Placement { Prefab = prefab, X = x });

        public void Update(Rect view)
        {
            for (int i = FirstAtOrAfter(view.xMin - DespawnMargin * 2f); i < placements.Count; i++)
            {
                Placement placement = placements[i];
                if (placement.X > view.xMax + DespawnMargin * 2f) break;

                bool isSpawned = placement.Instance is not null;
                float distance = Mathf.Max(view.xMin - placement.X, placement.X - view.xMax);
                if (!isSpawned && distance < SpawnMargin) placement.Instance = Spawn(placement);
                else if (isSpawned && distance > DespawnMargin) placement.Instance = Despawn(placement);
                else continue;
                placements[i] = placement;
            }
        }

        GameObject Spawn(in Placement placement)
        {
            GameObject instance = UnityEngine.Object.Instantiate(placement.Prefab,
                origin + Vector3.right * placement.X, Quaternion.identity, parent);
            onSpawned?.Invoke(instance);
            return instance;
        }

        static GameObject Despawn(in Placement placement)
        {
            if (placement.Instance != null) UnityEngine.Object.Destroy(placement.Instance);
            return null;
        }

        int FirstAtOrAfter(float x)
        {
            int low = 0;
            int high = placements.Count;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (placements[middle].X < x) low = middle + 1;
                else high = middle;
            }
            return low;
        }
    }
}
