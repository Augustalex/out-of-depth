using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>A stone in front of the way out. It breaks when the guard falls.</summary>
    public sealed class Gate : MonoBehaviour
    {
        static readonly List<Gate> all = new();

        PathFinder.Block block;
        float radius;
        Color colour;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static void Create(Transform parent, Vector2 place, float radius)
        {
            var gate = new GameObject("Gate").AddComponent<Gate>();
            gate.transform.SetParent(parent, false);
            gate.transform.position = place;
            gate.radius = radius;
            gate.colour = Color.Lerp(Stage.Current.Plan.Rock, Color.black, 0.25f);
            gate.colour.a = 1f;
            SpriteRenderer stone = Pictures.Add(gate.transform, "boulder", place, radius / 2.6f, 96, "Rock", "Near");
            stone.color = gate.colour;
            Pictures.Add(gate.transform, "icon_skull", place, radius * 0.45f, 97, "Still Plant", "Near").color = new Color(0.8f, 0.76f, 0.62f);
            gate.gameObject.AddComponent<CircleCollider2D>().radius = radius;
            gate.block = PathFinder.Current.AddBlock(place, radius + 1.5f);
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static void OpenAll()
        {
            for (int i = all.Count - 1; i >= 0; i--) all[i].Open();
        }

        void Open()
        {
            PathFinder.Current.Remove(block);
            Splash.Debris(transform.position, colour, 26, 11f, radius * 0.35f);
            Splash.Ring(transform.position, radius * 2.5f, new Color(1f, 0.95f, 0.8f, 0.6f), 0.8f);
            Shake.Add(0.7f);
            Sounds.Play("crumble", transform.position);
            Destroy(gameObject);
        }
    }
}
