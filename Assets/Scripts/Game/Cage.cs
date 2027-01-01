using System;
using System.Collections;
using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Hangs from the roof with one of the family in it. The lock breaks after a few bites, and
    /// then it comes along.</summary>
    public sealed class Cage : MonoBehaviour
    {
        const int Bites = 3;
        const float SightRange = 17f;
        const float CallPause = 6f;

        static readonly List<Cage> all = new();

        /// <summary>While it is shut.</summary>
        AnglerPuppet prisoner;
        Transform bars;
        Transform padlock;
        LineRenderer chain;
        /// <summary>Where the chain hangs from the roof.</summary>
        Vector2 hook;
        float swing;
        float swingSpeed;
        float lit;
        /// <summary>A short flash of its light.</summary>
        float blink;
        float callsAt;
        int bitesLeft = Bites;
        int number;

        public static IReadOnlyList<Cage> All => all;
        public static bool IsAnyShut => all.Exists(cage => !cage.IsOpen);
        /// <summary>Who came out of it, or null.</summary>
        public ColonyFish Freed { get; private set; }
        public bool IsOpen => bitesLeft <= 0;
        public bool IsBitten => bitesLeft < Bites;
        public Color LightColour => Family.Get(number).Light;
        public Vector2 LockPlace => padlock.position;
        /// <summary>Calls with its light until the player comes.</summary>
        public bool IsCalling { get; set; }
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
            Family.Member member = Family.Get(number);
            prisoner = AnglerPuppet.Create(transform, member.Size, member.Tint, member.Light, 20);
            prisoner.Lamp.Configure(member.Light, 1.7f, 0.25f, 17f);
            prisoner.Lamp.Brightness = 0f;
            prisoner.Effort = 0.2f;
            float width = Mathf.Lerp(0.7f, 1.05f, member.Size);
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
            swingSpeed += (Colony.Current.LeaderPosition.x < transform.position.x ? 1f : -1f) * 70f * Mathf.Min(1f, 7f / Vector2.Distance(hook, transform.position));
            Sounds.Play(IsOpen ? "chain" : "cage", padlock.position, 0.9f);
            Splash.Debris(padlock.position, new Color(0.55f, 0.42f, 0.23f), IsOpen ? 10 : 3, 7f, 0.4f);
            Shake.Add(0.2f);
            if (IsOpen) StartCoroutine(Release());
        }

        IEnumerator Release()
        {
            Destroy(padlock.gameObject);
            Freed = Family.Join(number, prisoner.transform.position, transform.parent);
            Destroy(prisoner.gameObject);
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
            if (IsOpen) return;
            if (IsCalling && !HasSeenPlayer && Time.time > callsAt)
            {
                callsAt = Time.time + CallPause;
                Blink(0.5f);
            }
            blink = Mathf.MoveTowards(blink, 0f, Time.deltaTime * 1.4f);
            prisoner.Lamp.Brightness = lit * (0.9f + 0.1f * Mathf.Sin(Time.time * 9f + number)) + 1.6f * blink;
            // Now and then it looks at the lock.
            bool isHinting = HasSeenPlayer && Mathf.Repeat(Time.time, 3.4f) < 0.9f;
            prisoner.Look = (isHinting ? LockPlace : leader) - (Vector2)prisoner.transform.position;
            Sway(leader);
        }

        /// <summary>Flashes its light, for the player to see.</summary>
        public void Blink(float volume)
        {
            Flash();
            Sounds.Play("recognise", prisoner.BulbPlace, volume, 1f + number * 0.25f);
        }

        public void Flash()
        {
            blink = 1f;
            Splash.Ring(prisoner.BulbPlace, 5f, LightColour, 0.9f, 0.25f);
        }

        IEnumerator Recognise()
        {
            HasSeenPlayer = true;
            yield return new WaitForSeconds(0.4f);
            if (IsOpen) yield break;
            Sounds.Play("recognise", 0.4f, 1f + number * 0.25f);
            prisoner.Effort = 1.6f;
            for (float t = 0f; t < 1f && !IsOpen; t += Time.deltaTime / 0.8f)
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
            prisoner.transform.position = centre + (Vector2)(turn * new Vector3(Mathf.Sin(Time.time * (0.5f + eager * 4f) + number) * eager, -0.25f + Mathf.Sin(Time.time * 1.6f + number) * 0.15f));
            prisoner.FacesRight = leader.x > centre.x;
        }
    }
}
