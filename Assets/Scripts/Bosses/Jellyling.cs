using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>A small jellyfish that drifts towards the player and goes off when it gets there.</summary>
    public sealed class Jellyling : MonoBehaviour
    {
        const float Fuse = 0.55f;
        const float Blast = 3.4f;
        const float Lifetime = 22f;

        Vitals vitals;
        Transform bell;
        Vector2 velocity;
        float age;
        float phase;
        float fuse;

        public static Jellyling Create(Transform parent, Vector2 place, Vitals mother)
        {
            var made = new GameObject("Jellyling").AddComponent<Jellyling>();
            made.transform.SetParent(parent, false);
            made.transform.position = LevelMap.Current.NearestOpen(place, 1f);
            made.vitals = made.gameObject.AddComponent<Vitals>().SetUp(Side.Monsters, 2.5f, 1.1f);
            made.vitals.Died += _ => made.Pop(false);
            made.phase = Random.value * 6f;
            made.velocity = (place - mother.Position).normalized * 5f;
            made.bell = Pictures.Add(made.transform, "jelly_bell", place, 0.26f, 49).transform;
            Transform heart = Pictures.Add(made.bell, "jelly_heart", place, 0.55f, 48, "Glowing Plant").transform;
            heart.localPosition = new Vector3(0f, -0.6f);
            Transform frill = Pictures.Add(made.bell, "jelly_frill", place, 0.7f, 47, "Plant").transform;
            frill.localPosition = new Vector3(0f, -4.4f);
            return made;
        }

        void Update()
        {
            age += Time.deltaTime;
            Vector2 place = transform.position;
            Vector2 leader = Colony.Current.LeaderPosition;
            phase += Time.deltaTime * 4f;
            float beat = Mathf.Max(0f, Mathf.Sin(phase));
            velocity = velocity * Mathf.Exp(-1.5f * Time.deltaTime) + (leader - place).normalized * (beat * 11f * Time.deltaTime);
            float room = LevelMap.Current.Distance(place);
            if (room < 1.6f) velocity += LevelMap.Current.AwayFromRock(place) * (12f * Time.deltaTime);
            place += velocity * Time.deltaTime;
            transform.position = place;
            float squeeze = Mathf.Sin(phase) * 0.12f;
            float swell = 1f + fuse / Fuse * 0.5f * (Mathf.Repeat(Time.time * 12f, 1f) < 0.5f ? 1f : 0.6f);
            bell.localScale = new Vector3(1f - squeeze, 1f + squeeze, 1f) * (0.26f * swell);
            bell.rotation = Quaternion.Euler(0f, 0f, -velocity.x * 3f);

            if (fuse > 0f || Vector2.Distance(leader, place) < 3f || age > Lifetime)
            {
                fuse += Time.deltaTime;
                if (fuse >= Fuse) Pop(true);
            }
        }

        void Pop(bool hurts)
        {
            Vector2 place = transform.position;
            var storm = new Color(0.55f, 0.75f, 1f, 0.9f);
            Splash.Flash(place, storm, 5f, 16f, 0.3f);
            Splash.Ring(place, hurts ? Blast : 1.8f, storm, 0.3f, 0.5f);
            Sounds.Play(hurts ? "zap" : "pop", place, 0.6f);
            enabled = false;
            Destroy(gameObject);
            if (!hurts) return;
            for (int i = Vitals.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Vitals.Active.Count) continue;
                Vitals other = Vitals.Active[i];
                if (other.Side == Side.Colony && Vector2.Distance(other.Position, place) < Blast + other.Radius * 0.5f) other.TakeHit(2.5f, vitals, place);
            }
        }
    }
}
