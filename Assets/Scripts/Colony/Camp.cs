using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>
    /// The raiders' home, marked by a pole of skulls. More of them keep coming, and now and then they go out to raid,
    /// until the pole is torn down. After that the place belongs to the player.
    /// </summary>
    public sealed class Camp : MonoBehaviour
    {
        const float RespawnTime = 13f;
        const float RaidTime = 125f;
        const float PoleHealth = 34f;

        static readonly List<Camp> all = new();

        readonly List<ColonyFish> raiders = new();
        string species;
        int strength;
        Vitals pole;
        Transform drawing;
        float shake;
        float nextRaider;
        float nextRaid;
        bool wasSeen;

        public static IReadOnlyList<Camp> All => all;
        public Vector2 Middle { get; private set; }
        public Vitals Pole => pole;
        /// <summary>The player has been here.</summary>
        public bool IsKnown => wasSeen;

        public static event System.Action<Camp> Conquered;
        public static event System.Action<Camp, Nest> RaidStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            all.Clear();
            Conquered = null;
            RaidStarted = null;
        }

        public static Camp Create(Transform parent, Vector2 place, string species, int strength)
        {
            var camp = new GameObject("Camp").AddComponent<Camp>();
            camp.transform.SetParent(parent, false);
            camp.species = species;
            camp.strength = strength;
            camp.Raise(place);
            return camp;
        }

        void Raise(Vector2 place)
        {
            Vector2 ground = LevelMap.Current.FloorBelow(place);
            transform.position = ground + Vector2.up * 3f;
            Middle = LevelMap.Current.NearestOpen(ground + Vector2.up * 5f, 2f);
            drawing = Pictures.Add(transform, "totem", ground + Vector2.up * 3.2f, 0.95f, 98).transform;
            pole = gameObject.AddComponent<Vitals>().SetUp(Side.Raiders, PoleHealth, 1.4f);
            pole.Stealth = 2.4f;
            pole.Hurt += (_, _, _) =>
            {
                shake = 1f;
                Splash.Debris(pole.Position + Random.insideUnitCircle, new Color(0.86f, 0.85f, 0.7f), 1, 4f, 0.5f);
            };
            pole.Died += _ => Fall();
            var lamp = new GameObject("Light").AddComponent<WaterLamp>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3(0f, 3.6f);
            lamp.Configure(new Color(1f, 0.32f, 0.2f), 1.1f, 0.5f, 20f);

            for (int i = 0; i < strength; i++) AddRaider();
            nextRaid = Time.time + RaidTime * Random.Range(0.7f, 1f);
            all.Add(this);
        }

        void OnDestroy() => all.Remove(this);

        void AddRaider() =>
            raiders.Add(ColonyFish.Spawn(species, Middle + Random.insideUnitCircle * 8f, Life.Raiding, Middle, 11f, transform.parent));

        void Update()
        {
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
            drawing.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 50f) * 5f * shake + Mathf.Sin(Time.time * 0.8f) * 1.5f);
            float distance = Vector2.Distance(Colony.Current.LeaderPosition, Middle);
            if (distance < 26f) wasSeen = true;

            raiders.RemoveAll(fish => fish == null || fish.IsGone);
            if (raiders.Count < strength && Time.time > nextRaider)
            {
                // Not while someone watches the place, and slower under siege.
                nextRaider = Time.time + RespawnTime * (distance < 30f ? 1.5f : 1f);
                AddRaider();
                Splash.Ring(Middle, 3f, new Color(1f, 0.3f, 0.2f, 0.4f));
            }
            if (Time.time > nextRaid) Raid();
        }

        void Raid()
        {
            nextRaid = Time.time + RaidTime * Random.Range(0.8f, 1.3f);
            var targets = new List<Nest>();
            foreach (Site site in Site.All)
                if (site is Nest { IsInUse: true } nest && PathFinder.Current.DistanceTo(site.Goal, Middle) < PathFinder.Unreachable) targets.Add(nest);
            if (targets.Count == 0) return;

            Nest target = targets[Random.Range(0, targets.Count)];
            int party = Mathf.Min(raiders.Count, Random.Range(2, 4));
            for (int i = 0; i < party; i++) raiders[i].SendToRaid(target);
            if (party > 0) RaidStarted?.Invoke(this, target);
        }

        void Fall()
        {
            Vector2 ground = LevelMap.Current.FloorBelow(Middle);
            Splash.Debris(ground + Vector2.up * 3f, new Color(0.86f, 0.85f, 0.7f), 14, 9f, 1.2f);
            Splash.Ring(Middle, 14f, new Color(1f, 0.85f, 0.5f, 0.8f), 1f, 0.5f);
            Shake.Add(0.7f);
            Sounds.Play("crumble", Middle);
            Sounds.Play("conquered", 0.7f);
            // Without the pole they lose heart.
            foreach (ColonyFish raider in raiders)
                if (raider != null && !raider.IsGone) raider.Vitals.TakeHit(raider.Vitals.MaxHealth * 0.55f, null, Middle);
            Crumb.Scatter(Middle, 8, transform.parent);
            Nest.Create(transform.parent, Middle, "pot", 6).IsConquered = true;
            Conquered?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
