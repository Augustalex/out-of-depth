using System;
using System.Collections.Generic;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LightSnack.Colonies
{
    /// <summary>Something dead that meat eaters take bites of, until nothing is left. The player can swallow it.</summary>
    public sealed class Meat : MonoBehaviour
    {
        const int BitesPerPiece = 3;
        const float PieceKeepsFor = 120f;

        static readonly List<Meat> all = new();

        int bites = 1;
        int bitesLeft = 1;
        float nutrition;

        public static IReadOnlyList<Meat> All => all;
        public Vector2 Position => transform.position;
        /// <summary>How close to its middle somebody has to be to take a bite.</summary>
        public float Radius { get; private set; }
        /// <summary>From 1, whole, to 0.</summary>
        public float Part => bitesLeft / (float)bites;
        /// <summary>How much of the player's hunger it stills.</summary>
        public float Nutrition => nutrition * Part;

        /// <summary>Somebody took a bite, from this place.</summary>
        public event Action<Vector2> Bitten;
        /// <summary>That was the last of it.</summary>
        public event Action Finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public Meat SetUp(int forBites, float feeds, float radius)
        {
            bites = bitesLeft = Mathf.Max(1, forBites);
            nutrition = feeds;
            Radius = radius;
            // In somebody's mouth.
            GetComponent<Edible>().Taken += () => enabled = false;
            return this;
        }

        /// <summary>Leaves pieces of something big in the water.</summary>
        public static void Scatter(Vector2 place, int count, Transform parent)
        {
            List<Sprite> pictures = GameContent.Numbered<Sprite>("meat");
            for (int i = 0; i < count; i++)
            {
                GameObject piece = Pickup.MakeLoose(parent, pictures[i % pictures.Count].name, place + Random.insideUnitCircle * 2f, Random.Range(0.7f, 1f), 4);
                piece.GetComponent<Rigidbody2D>().linearVelocity = Random.insideUnitCircle * 6f + Vector2.up * 2f;
                piece.AddComponent<Edible>();
                var meat = piece.AddComponent<Meat>().SetUp(BitesPerPiece, 0.14f, 0.6f);
                Vector3 whole = piece.transform.localScale;
                meat.Bitten += _ => piece.transform.localScale = whole * Mathf.Lerp(0.5f, 1f, meat.Part);
                meat.Finished += () => Destroy(piece);
                Destroy(piece, PieceKeepsFor * Random.Range(0.8f, 1.2f));
            }
        }

        public static Meat Nearest(Vector2 place, float range)
        {
            Meat best = null;
            foreach (Meat meat in all)
            {
                float distance = Vector2.Distance(meat.Position, place);
                if (distance >= range || meat.bitesLeft <= 0 || LevelMap.Current != null && !LevelMap.Current.CanSee(place, meat.Position, 0f)) continue;
                best = meat;
                range = distance;
            }
            return best;
        }

        public void Bite(Vector2 from)
        {
            if (bitesLeft <= 0) return;
            bitesLeft--;
            Splash.Blood(Vector2.Lerp(Position, from, 0.3f), 1.5f);
            Bitten?.Invoke(from);
            if (bitesLeft <= 0) Finished?.Invoke();
        }
    }
}
