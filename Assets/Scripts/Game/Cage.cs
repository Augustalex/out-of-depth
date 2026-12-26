using System;
using System.Collections;
using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Hangs from the roof with one of the family in it. The lock breaks after a few bites.</summary>
    public sealed class Cage : MonoBehaviour
    {
        const int Bites = 3;
        const float SightRange = 17f;

        static readonly (float size, Color tint, Color light)[] Family =
        {
            (0.72f, new Color(1f, 0.78f, 0.72f), new Color(1f, 0.72f, 0.5f)),
            (0.42f, new Color(0.8f, 0.9f, 1f), new Color(0.7f, 0.9f, 1f)),
            (0.34f, new Color(1f, 0.92f, 0.7f), new Color(1f, 0.93f, 0.6f)),
        };

        static readonly List<Cage> all = new();

        Transform bars;
        Transform padlock;
        LineRenderer chain;
        Vector2 hook;
        float swing;
        float swingSpeed;
        float lit;
        int bitesLeft = Bites;
        Vector2 velocity;
        int number;

        public static IReadOnlyList<Cage> All => all;
        public AnglerPuppet Prisoner { get; private set; }
        public bool IsOpen => bitesLeft <= 0;
        /// <summary>Has recognised the player.</summary>
        public bool HasSeenPlayer { get; private set; }

        public static event Action<Cage> Opened;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            all.Clear();
            Opened = null;
        }

        public static void Create(Transform parent, Vector2 place, int number)
        {
            var cage = new GameObject("Cage").AddComponent<Cage>();
            cage.transform.SetParent(parent, false);
            cage.number = number;
            cage.Build(place);
        }

        void Build(Vector2 place)
        {
            hook = LevelMap.Current.RoofAbove(place) ?? place + Vector2.up * 8f;
            transform.position = place;
            (float size, Color tint, Color light) = Family[number % Family.Length];
            Prisoner = AnglerPuppet.Create(transform, size, tint, light, 20);
            Prisoner.Lamp.Configure(light, 1.7f, 0.25f, 17f);
            Prisoner.Lamp.Brightness = 0f;
            Prisoner.Effort = 0.2f;
            float width = Mathf.Lerp(0.75f, 1.05f, size);
            bars = Pictures.Add(transform, "cage", place, width, 60).transform;
            padlock = Pictures.Add(transform, "lock", place, 0.8f, 62).transform;
            chain = Splash.Ring(transform, 2, new Color(0.3f, 0.28f, 0.32f), 0.28f);
            chain.loop = false;
            chain.sharedMaterial = GameContent.Get<Material>("Cord");
            chain.sortingLayerName = "Characters";
            chain.sortingOrder = 58;

            var body = padlock.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            var reach = padlock.gameObject.AddComponent<CircleCollider2D>();
            reach.radius = 1.3f;
            reach.isTrigger = true;
            var bite = padlock.gameObject.AddComponent<Edible>();
            bite.Resists = () =>
            {
                Bite();
                return true;
            };
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Bite()
        {
            if (IsOpen) return;
            bitesLeft--;
            swingSpeed += (Colony.Current.LeaderPosition.x < transform.position.x ? 1f : -1f) * 70f;
            Sounds.Play(IsOpen ? "chain" : "cage", padlock.position, 0.9f);
            Splash.Debris(padlock.position, new Color(0.55f, 0.42f, 0.23f), IsOpen ? 10 : 3, 7f, 0.4f);
            Shake.Add(0.2f);
            if (IsOpen) StartCoroutine(Release());
        }

        IEnumerator Release()
        {
            Destroy(padlock.gameObject);
            Prisoner.transform.SetParent(transform.parent, true);
            Splash.Ring(transform.position, 7f, new Color(1f, 0.85f, 0.6f, 0.7f), 0.9f);
            Sounds.Play("joined", 0.8f, 0.8f + number * 0.2f);
            Opened?.Invoke(this);
            // The empty cage falls behind them.
            chain.enabled = false;
            Vector2 speed = Vector2.zero;
            while (LevelMap.Current.Distance(bars.position) > 2f)
            {
                speed = Vector2.Lerp(speed, Vector2.down * 7f, 1.5f * Time.deltaTime);
                bars.position += (Vector3)speed * Time.deltaTime;
                bars.Rotate(0f, 0f, 14f * Time.deltaTime);
                yield return null;
            }
            Sounds.Play("crumble", bars.position, 0.4f, 1.4f);
        }

        void Update()
        {
            Vector2 leader = Colony.Current.LeaderPosition;
            if (!HasSeenPlayer && Vector2.Distance(leader, transform.position) < SightRange && LevelMap.Current.CanSee(leader, transform.position, 0f))
                StartCoroutine(Recognise());
            Prisoner.Lamp.Brightness = lit * (0.9f + 0.1f * Mathf.Sin(Time.time * 9f + number));
            Prisoner.Look = leader - (Vector2)Prisoner.transform.position;
            if (!IsOpen) Sway(leader);
            else FollowPlayer(leader);
        }

        IEnumerator Recognise()
        {
            HasSeenPlayer = true;
            // One light after the other in the dark.
            yield return new WaitForSeconds(0.4f + number * 0.7f);
            Sounds.Play("recognise", 0.4f, 1f + number * 0.25f);
            Prisoner.Effort = 1.6f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                lit = t;
                yield return null;
            }
            lit = 1f;
        }

        void Sway(Vector2 leader)
        {
            swingSpeed += (-swing * 9f - swingSpeed * 0.6f + Mathf.Sin(Time.time * 0.7f + number) * 3f) * Time.deltaTime;
            swing += swingSpeed * Time.deltaTime;
            Quaternion turn = Quaternion.Euler(0f, 0f, swing);
            Vector2 centre = hook + (Vector2)(turn * (transform.position - (Vector3)hook));
            bars.SetPositionAndRotation(centre, turn);
            if (padlock != null) padlock.SetPositionAndRotation(centre + (Vector2)(turn * new Vector3(0f, -2.3f * bars.localScale.x)), turn);
            Vector2 top = centre + (Vector2)(turn * new Vector3(0f, 2.75f * bars.localScale.x));
            chain.SetPosition(0, hook);
            chain.SetPosition(1, top);
            float eager = HasSeenPlayer ? 0.45f : 0.12f;
            Prisoner.transform.position = centre + (Vector2)(turn * new Vector3(Mathf.Sin(Time.time * (0.5f + eager * 4f) + number) * eager, -0.25f + Mathf.Sin(Time.time * 1.6f + number) * 0.15f));
            Prisoner.FacesRight = leader.x > centre.x;
        }

        void FollowPlayer(Vector2 leader)
        {
            Colony colony = Colony.Current;
            Vector2 place = Prisoner.transform.position;
            Vector2 goal = leader - colony.Heading * (3.6f + number * 1.7f) + Vector2.up * (number - 1f) * 1.8f;
            Vector2 offset = goal - place;
            velocity = Vector2.Lerp(velocity, Vector2.ClampMagnitude(offset * 1.8f, 12f), 1f - Mathf.Exp(-4f * Time.deltaTime));
            Prisoner.transform.position = place + velocity * Time.deltaTime;
            float ahead = velocity.magnitude > 1f ? velocity.x : leader.x - place.x;
            if (Mathf.Abs(ahead) > 0.3f) Prisoner.FacesRight = ahead > 0f;
            Prisoner.Pitch = Mathf.Clamp(velocity.y * 3f, -25f, 25f);
            Prisoner.Effort = 0.5f + velocity.magnitude * 0.2f;
        }
    }
}
