using UnityEngine;

namespace LightSnack
{
    /// <summary>Scatters clusters of objects, such as seaweed, along the sea floor.</summary>
    public sealed class ClusteredObjectSpawner : MonoBehaviour
    {
        [SerializeField] BoxCollider2D seaFloorCollider;
        [SerializeField] Transform spawnParent;
        [SerializeField] GameObject[] interactablePrefabs;

        [Header("Within a cluster")]
        [SerializeField, Min(1)] int minClusterSize = 2;
        [SerializeField, Min(1)] int maxClusterSize = 5;
        [SerializeField, Min(0.01f)] float minClusterGap = 0.5f;
        [SerializeField, Min(0.01f)] float maxClusterGap = 1.5f;

        [Header("Between clusters")]
        [SerializeField, Min(0.01f)] float minMargin = 3f;
        [SerializeField, Min(0.01f)] float maxMargin = 6f;

        [SerializeField] float spawnZ;

        FloorStreamer streamer;

        void Start()
        {
            Bounds floor = seaFloorCollider.bounds;
            streamer = new FloorStreamer(spawnParent, floor.max.y, spawnZ);
            for (float x = floor.min.x; x < floor.max.x; x += Random.Range(minMargin, maxMargin))
            {
                int count = Random.Range(minClusterSize, maxClusterSize + 1);
                for (int i = 0; i < count && x < floor.max.x; i++)
                {
                    if (i > 0) x += Random.Range(minClusterGap, maxClusterGap);
                    streamer.Add(interactablePrefabs[Random.Range(0, interactablePrefabs.Length)], x);
                }
            }
        }

        void Update() => streamer.Update(CameraView.Area);
    }
}
