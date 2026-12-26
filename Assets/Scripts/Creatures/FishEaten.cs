using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Leaves blood and bones behind when the fish is eaten.</summary>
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

        void OnEnable() => GetComponent<Edible>().onEaten.AddListener(OnEaten);
        void OnDisable() => GetComponent<Edible>().onEaten.RemoveListener(OnEaten);

        void OnEaten()
        {
            if (bloodTemplates.Count > 0)
            {
                int count = Random.Range(minBloodCount, maxBloodCount + 1);
                for (int i = 0; i < count; i++)
                {
                    GameObject template = bloodTemplates[Random.Range(0, bloodTemplates.Count)];
                    GlobalItemSpawner.Spawn(template, transform.position, maxRandomRotationAngle,
                        Random.Range(minScale, maxScale));
                }
            }

            if (fishBoneTemplate == null) return;
            GameObject bones = GlobalItemSpawner.Spawn(fishBoneTemplate, transform.position, maxRandomRotationAngle);
            if (bones != null) bones.transform.localScale = GetComponent<FishData>().InitialScale;
        }
    }
}
