using System;
using System.Collections;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>
    /// Guards the way out. It sleeps until the player comes near, fights in turns of warning, attack and rest, and gives
    /// up the fight when the player is gone.
    /// </summary>
    public abstract class Boss : MonoBehaviour
    {
        const float GiveUpRange = 75f;
        const float ViewSize = 21f;

        /// <summary>So many openings may pass unused before the player is told what they are for.</summary>
        const int MostMissed = 2;

        Coroutine fight;
        WaterLamp lairLight;
        int missed;
        bool isOpeningUsed;

        public static Boss Current { get; private set; }
        public Vitals Vitals { get; private set; }
        public bool IsAwake => fight != null;
        /// <summary>Open to attacks. Otherwise it takes much less damage.</summary>
        public bool IsExposed
        {
            get => Vitals.IsOpening;
            protected set
            {
                if (value && !IsExposed && !Vitals.IsDead)
                {
                    Splash.Ring(transform.position, Radius * 2.6f, new Color(1f, 0.84f, 0.5f, 0.9f), 0.55f, 0.5f);
                    Sounds.Play("exposed", transform.position, 0.7f, 1.7f);
                    isOpeningUsed = false;
                }
                else if (!value && IsExposed && !isOpeningUsed) missed++;
                Vitals.IsOpening = value;
            }
        }

        /// <summary>Followers keep away from it now, instead of going for it.</summary>
        public virtual bool IsDangerous => !IsExposed;
        /// <summary>What to press now, for a player who has tried and not found out. Otherwise the fight speaks for itself.</summary>
        protected virtual string Help => "";
        /// <summary>The middle of the stars that circle above it while it is open to attacks.</summary>
        protected virtual Vector2 StarsPlace => (Vector2)transform.position + Vector2.up * (Radius * 1.25f);
        /// <summary>Its health is marked in so many parts.</summary>
        protected virtual int Stages => 1;

        /// <summary>Nothing gets through at all.</summary>
        protected bool IsUntouchable
        {
            get => !Vitals.CanBeSeen;
            set => Vitals.CanBeSeen = !value;
        }

        protected Vector2 Lair { get; private set; }
        protected static Colony Colony => Colony.Current;
        protected static Vector2 Leader => Colony.Current.LeaderPosition;
        protected static LevelMap Map => LevelMap.Current;
        /// <summary>From 0, unhurt, to 1, almost dead.</summary>
        protected float Rage => 1f - Vitals.Part;

        protected abstract string Title { get; }
        protected abstract float Health { get; }
        protected abstract float Radius { get; }
        protected virtual Side Side => Side.Monsters;
        protected virtual float Armour => 0.35f;
        /// <summary>See <see cref="Vitals.BiteBoost"/>.</summary>
        protected virtual float BiteBoost => 2.5f;
        protected virtual float WakeRange => 30f;
        protected virtual Color LairColour => new(0.75f, 0.85f, 1f);
        protected virtual string Music => "boss";

        public static event Action<Boss> Defeated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            Current = null;
            Defeated = null;
        }

        public static Boss Create(Transform parent, Vector2 place, string kind)
        {
            var made = new GameObject("Boss " + kind);
            made.transform.SetParent(parent, false);
            made.transform.position = place;
            Boss boss = kind switch
            {
                "crab" => made.AddComponent<PotCrab>(),
                "jelly" => made.AddComponent<StormJelly>(),
                "warden" => made.AddComponent<Warden>(),
                _ => throw new ArgumentException($"There is no boss called {kind}"),
            };
            boss.SetUp(place);
            return boss;
        }

        void SetUp(Vector2 place)
        {
            Current = this;
            Lair = place;
            Vitals = gameObject.AddComponent<Vitals>().SetUp(Side, Health, Radius);
            Vitals.BiteBoost = BiteBoost;
            Vitals.Armour = (damage, by) =>
            {
                if (IsUntouchable) Sounds.Play("tick", transform.position, 0.5f, 0.5f);
                return !IsAwake || IsUntouchable ? 0f : Soften(damage, by);
            };
            Vitals.IsGuarded = true;
            Vitals.Died += _ => StartCoroutine(Fall());
            Vitals.Hurt += (_, _, _) =>
            {
                if (!IsExposed) return;
                isOpeningUsed = true;
                missed = 0;
            };
            LightLair(parent: transform.parent);
            Build();
        }

        /// <summary>How much of the damage gets through.</summary>
        protected virtual float Soften(float damage, Vitals by) => IsExposed ? damage : damage * Armour;

        /// <summary>So that something this big can be seen in the dark.</summary>
        void LightLair(Transform parent)
        {
            lairLight = new GameObject("Lair Light").AddComponent<WaterLamp>();
            lairLight.transform.SetParent(parent, false);
            // Seeps in from a gap in the roof.
            Vector2 middle = Map.NearestOpen(Lair + new Vector2(-5f, 6f), 3f);
            lairLight.transform.position = Map.RoofAbove(middle) is { } roof ? roof + Vector2.down * 5f : middle + Vector2.up * 25f;
            lairLight.Configure(LairColour, 26f, 6f, 95f);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        protected abstract void Build();
        protected abstract IEnumerator Fight();
        /// <summary>Back to how it was before the fight.</summary>
        protected abstract void Calm();
        /// <summary>Falls apart, in its own way.</summary>
        protected abstract IEnumerator Die();

        protected virtual void Update()
        {
            if (Vitals.IsDead || Colony == null) return;
            Vitals.IsGuarded = !IsAwake || IsDangerous;
            if (IsAwake) Hud.Current.AdviseOnBoss(!IsExposed ? Help : missed >= MostMissed ? $"{Controls.Name("mouth")}: bite" : "");
            if (IsExposed) ShowStars();
            float distance = Vector2.Distance(Leader, transform.position);
            var health = Colony.Player.GetComponent<PlayerHealth>();
            if (!IsAwake && !health.IsDead && distance < WakeRange && Map.CanSee(Leader, transform.position, 0f)) Wake();
            else if (IsAwake && (distance > GiveUpRange || health.IsDead)) Sleep();
        }

        /// <summary>The same as above a dizzy fish: it can't fight back.</summary>
        void ShowStars()
        {
            const int count = 5;
            for (int i = 0; i < count; i++)
            {
                float angle = Time.time * 3.5f + i * 2f * Mathf.PI / count;
                Vector2 star = StarsPlace + new Vector2(Mathf.Cos(angle) * 5.5f, Mathf.Sin(angle) * 1.5f);
                Hud.Current.Mark("icon_star", star, 40f - 12f * Mathf.Sin(angle), new Color(1f, 0.84f, 0.5f));
            }
        }

        void Wake()
        {
            Hud.Current.ShowBoss(Vitals, Title, Stages);
            Score.Current.Play(Music, 0.8f, fromStart: true);
            Colony.Player.GetComponent<PlayerInputManager>().Camera.AtLeast = ViewSize;
            Sounds.Play("roar", transform.position);
            Shake.Add(0.6f);
            fight = StartCoroutine(Fight());
        }

        void Sleep()
        {
            StopAllCoroutines();
            fight = null;
            IsExposed = IsUntouchable = false;
            Vitals.Heal(float.MaxValue);
            LetGo();
            Calm();
        }

        void LetGo()
        {
            Hud.Current.ShowBoss(null, "");
            Colony.Player.GetComponent<PlayerInputManager>().Camera.AtLeast = 0f;
        }

        IEnumerator Fall()
        {
            if (fight != null) StopCoroutine(fight);
            IsExposed = false;
            LetGo();
            Score.Current.Play("", 0.6f);
            Colony.Player.GetComponent<PlayerHealth>().Protect(6f);
            Sounds.Play("roar", transform.position, 1f, 0.75f);
            Sounds.Play("deep_boom", 0.8f);
            Shake.Add(1f);
            // The moment the last hit lands.
            GameSpeed.Slowness = 0.25f;
            for (float t = 0f; t < 0.55f; t += GameSpeed.RealDeltaTime) yield return null;
            GameSpeed.Slowness = 1f;
            yield return Die();
            Meat.Scatter(transform.position, 12, transform.parent);
            Sounds.Play("conquered", 0.9f);
            Gate.OpenAll();
            Defeated?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>Where a follower that would rather live waits, instead of the given place.</summary>
        public virtual Vector2 KeepClear(Vector2 place)
        {
            Vector2 offset = place - Vitals.Position;
            float room = Radius + 11f;
            return offset.magnitude >= room ? place : Map.NearestOpen(Vitals.Position + offset.normalized * room, 1.5f);
        }

        // ---- Tools for attacks ----

        const int MostStruck = 3;
        readonly System.Collections.Generic.HashSet<Vitals> struck = new();
        readonly System.Collections.Generic.List<Vitals> reached = new();
        int followersStruck;

        /// <summary>A new blow. It hits nobody twice, and only so many followers, however many there are in the way.</summary>
        protected void Swing()
        {
            struck.Clear();
            followersStruck = 0;
        }

        /// <summary>
        /// Hurts everyone on the player's side near a place. The player gets a wound, and others take the damage.
        /// Tanks take the hit for those behind them.
        /// </summary>
        protected int Strike(Vector2 place, float radius, float damage)
        {
            reached.Clear();
            foreach (Vitals other in Vitals.Active)
                if (!other.IsDead && Vitals.AreEnemies(Side, other.Side) && !struck.Contains(other)
                    && Vector2.Distance(other.Position, place) <= radius + other.Radius) reached.Add(other);
            reached.Sort((a, b) => a.Stealth.CompareTo(b.Stealth));
            int count = 0;
            foreach (Vitals other in reached)
            {
                if (other == null || other.IsDead) continue;
                bool isLeader = other == Colony.LeaderVitals;
                if (!isLeader && followersStruck >= MostStruck) continue;
                if (other.TakeHit(damage, Vitals, place) <= 0f) continue;
                struck.Add(other);
                if (!isLeader) followersStruck++;
                count++;
            }
            return count;
        }

        /// <summary>A ring that hurts whoever its edge passes, unless they dodge through it or stand behind rock.</summary>
        protected IEnumerator Shockwave(Vector2 centre, float reach, float speed, float damage, Color colour, bool followsFloor = false)
        {
            LineRenderer ring = Splash.Ring(transform.parent, 72, colour, 0.9f);
            var alreadyHit = new System.Collections.Generic.HashSet<Vitals>();
            for (float radius = 2f; radius < reach; radius += speed * Time.deltaTime)
            {
                float left = 1f - radius / reach;
                Splash.SetRing(ring, centre, radius, 0.03f, Time.time * 20f);
                Color faded = colour;
                faded.a *= Mathf.Clamp01(left * 2.5f);
                ring.startColor = ring.endColor = faded;
                for (int i = Vitals.Active.Count - 1; i >= 0; i--)
                {
                    if (i >= Vitals.Active.Count) continue;
                    Vitals other = Vitals.Active[i];
                    if (other.IsDead || alreadyHit.Contains(other) || !Vitals.AreEnemies(Side, other.Side)) continue;
                    if (Mathf.Abs(Vector2.Distance(other.Position, centre) - radius) > 0.7f + other.Radius * 0.5f) continue;
                    if (!Map.CanSee(centre, other.Position, 0f)) continue;
                    alreadyHit.Add(other);
                    // Followers can't dodge, so it is weaker on them.
                    other.TakeHit(damage * 0.5f, Vitals, centre);
                }
                yield return null;
            }
            Destroy(ring.gameObject);
        }
    }
}
