using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>A thin place in the rock that an explosion opens.</summary>
    public sealed class CrackedWall : MonoBehaviour
    {
        static readonly List<CrackedWall> all = new();

        public static IReadOnlyList<CrackedWall> All => all;
        public Vector2 Place => transform.position;
        public float Radius { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static void Create(Transform parent, Vector2 place, float radius)
        {
            var wall = new GameObject("Cracked Wall").AddComponent<CrackedWall>();
            wall.transform.SetParent(parent, false);
            wall.transform.position = place;
            wall.Radius = radius;
            foreach (float side in new[] { -1f, 1f })
                Pictures.Add(wall.transform, "cracks", place + Vector2.right * (side * radius * 0.55f), radius * 0.36f, 103, "Glowing Plant")
                    .transform.rotation = Quaternion.Euler(0f, 0f, side * 50f);
        }

        /// <summary>How big the hole gets. The rock reaches further into a tunnel than it is drawn in the plan.</summary>
        public static float HoleFor(float radius) => radius * 1.25f + 2.5f;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public void Burst()
        {
            Stage.Current.Carve(Place, HoleFor(Radius));
            Color rock = Stage.Current.Plan.Rock * 0.8f;
            rock.a = 1f;
            Colonies.Splash.Debris(Place, rock, 22, 12f, Radius * 0.35f);
            Shake.Add(0.8f);
            Sounds.Play("crumble", Place);
            Sounds.Play("debris", Place, 0.8f, 0.8f);
            Destroy(gameObject);
        }
    }
}
