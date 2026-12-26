using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Spawns other things when eaten, such as a snus can spilling its contents.</summary>
    [RequireComponent(typeof(Edible))]
    public sealed class ThingEatenAndSpawns : MonoBehaviour
    {
        [SerializeField] List<GameObject> toSpawn = new();
        [SerializeField, Range(0f, 360f)] float maxRandomRotationAngle = 360f;

        void OnEnable() => GetComponent<Edible>().onEaten.AddListener(OnEaten);
        void OnDisable() => GetComponent<Edible>().onEaten.RemoveListener(OnEaten);

        void OnEaten()
        {
            foreach (GameObject template in toSpawn)
                GlobalItemSpawner.Spawn(template, transform.position, maxRandomRotationAngle);
        }
    }
}
