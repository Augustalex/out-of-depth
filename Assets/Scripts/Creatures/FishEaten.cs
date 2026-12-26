using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>What a fish leaves behind when it is eaten: blood while it is chewed, and bones to spit out.</summary>
    [RequireComponent(typeof(Edible), typeof(FishData))]
    public sealed class FishEaten : MonoBehaviour
    {
        [SerializeField] List<GameObject> bloodTemplates = new();
        [SerializeField] GameObject fishBoneTemplate;
        [SerializeField, Range(0f, 360f)] float maxRandomRotationAngle = 360f;
        [SerializeField, Range(0.5f, 1f)] float minScale = 0.8f;
        [SerializeField, Range(1f, 2f)] float maxScale = 1.2f;
        [SerializeField, Min(0)] int minBloodCount = 3;
        [SerializeField, Min(0)] int maxBloodCount = 11;

        public GameObject BoneTemplate => fishBoneTemplate;
        public Vector3 BoneScale => GetComponent<FishData>().InitialScale;

        /// <param name="amount">1 for a first bite, less for the chews after it.</param>
        public void Bleed(Vector2 position, float amount)
        {
            if (bloodTemplates.Count == 0) return;
            int count = Mathf.RoundToInt(Random.Range(minBloodCount, maxBloodCount + 1) * amount);
            for (int i = 0; i < count; i++)
            {
                GameObject template = bloodTemplates[Random.Range(0, bloodTemplates.Count)];
                GlobalItemSpawner.Spawn(template, position, maxRandomRotationAngle, Random.Range(minScale, maxScale));
            }
        }
    }
}
