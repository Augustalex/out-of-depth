using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>The far end of the tunnel out of a level: light from what is beyond, and a slow current that carries specks towards it.</summary>
    public sealed class WayOut : MonoBehaviour
    {
        const int Specks = 26;
        /// <summary>So far before the end the current can be seen.</summary>
        const float Reach = 34f;
        const float Flow = 3.2f;

        readonly Transform[] specks = new Transform[Specks];
        readonly float[] sides = new float[Specks];
        int goal;

        /// <param name="end">Further into the tunnel than the player gets by itself.</param>
        public static void Create(Transform parent, Vector2 end, Color light)
        {
            var way = new GameObject("Way Out").AddComponent<WayOut>();
            way.transform.SetParent(parent, false);
            way.transform.position = end;
            way.gameObject.AddComponent<WaterLamp>().Configure(light, 5f, 2.5f, 62f);
            way.goal = PathFinder.Current.AddGoal(end);
            for (int i = 0; i < Specks; i++)
            {
                SpriteRenderer speck = Pictures.Add(way.transform, "dot", end, Random.Range(0.05f, 0.11f), 30);
                speck.color = new Color(0.9f, 0.96f, 1f, Random.Range(0.35f, 0.8f));
                way.specks[i] = speck.transform;
                way.sides[i] = Random.Range(-1f, 1f);
                way.Return(i);
            }
        }

        /// <summary>Back to somewhere at the start of the current.</summary>
        void Return(int i)
        {
            Vector2 end = transform.position;
            Vector2 start = LevelMap.Current.NearestOpen(end + (Vector2)(Quaternion.Euler(0f, 0f, sides[i] * 12f) * -Along) * Random.Range(4f, Reach), 1.2f);
            specks[i].position = start;
        }

        /// <summary>Which way the tunnel runs at its end.</summary>
        Vector2 Along => ((Vector2)transform.position - DeepGame.Current.Exit).normalized;

        void Update()
        {
            if (!CameraView.Contains(transform.position, Reach + 10f)) return;
            for (int i = 0; i < Specks; i++)
            {
                Vector2 place = specks[i].position;
                Vector2 way = PathFinder.Current.WayTo(goal, place);
                Vector2 side = new Vector2(-way.y, way.x) * (Mathf.Sin(Time.time * 0.8f + i * 1.7f) * 0.5f);
                specks[i].position = place + (way + side) * (Flow * (0.7f + 0.3f * sides[i]) * Time.deltaTime);
                if (way == Vector2.zero || Vector2.Distance(place, transform.position) < 3f) Return(i);
            }
        }
    }
}
