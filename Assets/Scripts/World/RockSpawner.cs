using UnityEngine;

namespace LightSnack
{
    /// <summary>Scatters rocks along the sea floor in three depth layers.</summary>
    public sealed class RockSpawner : MonoBehaviour
    {
        [SerializeField] BoxCollider2D seaFloorCollider;
        [SerializeField] Transform rockParentTransform;

        [Header("Environment layer")]
        [SerializeField] GameObject[] environmentRockPrefabs;
        [SerializeField, Min(0.1f)] float environmentMinDistance = 1f;
        [SerializeField, Min(0.1f)] float environmentMaxDistance = 5f;
        [SerializeField] float environmentZ;

        [Header("Foreground layer")]
        [SerializeField] GameObject[] foregroundRockPrefabs;
        [SerializeField, Min(0.1f)] float foregroundMinDistance = 0.8f;
        [SerializeField, Min(0.1f)] float foregroundMaxDistance = 4f;
        [SerializeField] float foregroundZ = -1f;

        [Header("Background layer")]
        [SerializeField] GameObject[] backgroundRockPrefabs;
        [SerializeField, Min(0.1f)] float backgroundMinDistance = 1.2f;
        [SerializeField, Min(0.1f)] float backgroundMaxDistance = 6f;
        [SerializeField] float backgroundZ = 1f;

        FloorStreamer[] layers;

        void Start() => layers = new[]
        {
            CreateLayer(environmentRockPrefabs, environmentMinDistance, environmentMaxDistance, environmentZ),
            CreateLayer(foregroundRockPrefabs, foregroundMinDistance, foregroundMaxDistance, foregroundZ),
            CreateLayer(backgroundRockPrefabs, backgroundMinDistance, backgroundMaxDistance, backgroundZ),
        };

        void Update()
        {
            foreach (FloorStreamer layer in layers) layer.Update(CameraView.Area);
        }

        FloorStreamer CreateLayer(GameObject[] prefabs, float minDistance, float maxDistance, float z)
        {
            Bounds floor = seaFloorCollider.bounds;
            var layer = new FloorStreamer(rockParentTransform, floor.max.y, z, StandOnFloor);
            if (prefabs.Length == 0) return layer;
            for (float x = floor.min.x; x < floor.max.x; x += Random.Range(minDistance, maxDistance))
                layer.Add(prefabs[Random.Range(0, prefabs.Length)], x);
            return layer;
        }

        /// <summary>Rock sprites have different pivots, so lift each one until its bottom edge meets the floor.</summary>
        static void StandOnFloor(GameObject rock)
        {
            var sprite = rock.GetComponentInChildren<SpriteRenderer>();
            float bottom = sprite.bounds.min.y;
            rock.transform.position += Vector3.up * (rock.transform.position.y - bottom);
        }
    }
}
