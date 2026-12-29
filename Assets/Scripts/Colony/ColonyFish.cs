using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Items;
using LightSnack.Levels;
using LightSnack.Simulation;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LightSnack.Colonies
{
    public enum Life
    {
        Wild,
        Following,
        /// <summary>Told to wait here. Fighters keep watch.</summary>
        Staying,
        /// <summary>Too hungry to stay. Goes looking for food.</summary>
        Leaving,
        /// <summary>So hungry that it attacks its own.</summary>
        Turned,
        /// <summary>A bad fish that keeps to its own place, and attacks everyone but the bad.</summary>
        Raiding,
        /// <summary>A good fighter that goes after a player who has become bad.</summary>
        Hunting,
    }

    /// <summary>
    /// The mind of a fish in the deep: whether it is wild, follows the player, stays behind, or fights. It decides a few times
    /// a second, and <see cref="FishSimulationSystem"/> does the swimming.
    /// </summary>
    [RequireComponent(typeof(FishAgent), typeof(Rigidbody2D))]
    public sealed class ColonyFish : MonoBehaviour
    {
        const float ShutMouthBerth = 2.3f, OpenMouthBerth = 3.3f;
        const float ThinkInterval = 0.2f;
        const float FarAway = 110f;
        const float Hungry = 0.35f;
        /// <summary>When a boss is open to attacks.</summary>
        const float RushSpeed = 13f;
        /// <summary>How far from the player followers go to attack a boss.</summary>
        const float BossRange = 45f;
        const float LungeTime = 0.2f;
        const float RaiderSight = 14f;
        const float RaiderLeash = 36f;
        /// <summary>How long the light's spell lasts after it has passed. A calm fish is won over before that.</summary>
        const float SpellTime = 1.5f;
        const float Mouthful = 0.2f;
        const float ChewTime = 0.65f;
        const float MeatRange = 26f;
        /// <summary>How much longer hungry meat eaters look for a fight.</summary>
        const float Bloodthirst = 1.7f;
        /// <summary>Family this badly hurt keeps out of fights.</summary>
        const float Weak = 0.35f;
        /// <summary>How long it jumps when a shot comes its way.</summary>
        const float DuckTime = 0.16f;
        /// <summary>How long a bad fish is angry with somebody it respected.</summary>
        const float GrudgeTime = 9f;
        /// <summary>How long bad followers go for somebody that the player has hurt.</summary>
        const float MobTime = 9f;
        /// <summary>What a meal does for a while.</summary>
        const float WellFedTime = 25f, WellFedDamage = 1.5f, WellFedSpeed = 1.2f;
        /// <summary>From here good fish flee from the bad, and those who can puff up do so.</summary>
        const float DreadRange = 13f, BraceRange = 12f;
        static readonly Color Grief = new(0.86f, 0.42f, 0.34f);

        static readonly List<ColonyFish> all = new();

        FishAgent agent;
        Rigidbody2D body;
        static readonly List<Collider2D> touching = new();
        Edible edible;
        FishSquisher squisher;
        BlowFishController puffer;
        BlowFishAgent bracing;
        FishVisualController look;

        float nextThink;
        float lastThink;
        Vector2 scare;
        float scaredUntil;
        float stunnedUntil;
        float spellEnds;
        float nextMouthful;
        BerryPatch.Berry meal;
        float stateSince;
        float nextComplaint;
        float stubbornness = 1f;

        Vitals foe;
        float foeSeenUntil;
        float nextBite;
        float biteLands;
        Vitals lastHurtBy;
        int circling = 1;
        bool isStolen;
        int shotsDucked;
        float grudgeEnds;
        Vitals prey;
        float preyUntil;
        float wellFedUntil;
        float leavesAt;
        bool servesBoss;
        bool hasNodded;

        public static IReadOnlyList<ColonyFish> All => all;

        public Species Species { get; private set; }
        public Vitals Vitals { get; private set; }
        public Life State { get; private set; }
        public Vector2 Position => body.position;
        public Vector2 Home { get; set; }
        public float HomeRadius { get; set; } = 8f;
        /// <summary>Its place among the followers with the same role.</summary>
        public int Slot { get; internal set; }
        /// <summary>1 is full and 0 is starving.</summary>
        public float Food { get; private set; } = 1f;
        public bool IsHungry => State == Life.Following && Food < Hungry;
        /// <summary>How far the light has won it over, from 0 to 1.</summary>
        public float Charm { get; private set; }
        /// <summary>In somebody's mouth, or dead.</summary>
        public bool IsGone { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsFamily => Species.Role == Role.Family;
        /// <summary>One of the family that the player has bitten.</summary>
        public bool IsAngry => IsFamily && State == Life.Turned;
        /// <summary>About to bite.</summary>
        public bool IsLunging => biteLands > 0f;
        /// <summary>Where it wants to bite, or the player.</summary>
        public Vector2 Interest => foe != null && !foe.IsDead ? foe.Position : Colony.LeaderPosition;
        public bool FacesRight => look != null ? look.FacesRight : body.linearVelocity.x >= 0f;
        /// <summary>At its lips.</summary>
        public Vector2 MouthPlace =>
            Position + (Vector2)transform.TransformVector(FacesRight ? Vector3.right : Vector3.left).normalized * (Species.Radius * 0.85f);
        /// <summary>Whether the light can make it follow.</summary>
        public bool CanBeCalled => !IsGone && State switch
        {
            Life.Wild => Colony.Morality.CanWin(Species),
            Life.Raiding => IsRespectful && Colony.Morality.CanWin(Species),
            Life.Leaving or Life.Turned or Life.Staying => !Colony.Morality.IsShunnedBy(Species),
            _ => false,
        };
        /// <summary>A bad fish that leaves a bad player alone.</summary>
        bool IsRespectful => Species.IsBad && Colony != null && Colony.Morality.IsBad && !servesBoss && Time.time >= grudgeEnds;
        /// <summary>Has just eaten. Bites harder and swims faster.</summary>
        public bool IsWellFed => Time.time < wellFedUntil;
        float Speed => Species.Speed * (IsWellFed ? WellFedSpeed : 1f);
        /// <summary>The icon that it is thinking of, or null.</summary>
        public string Thought => Time.time < thoughtEnd ? thought : null;

        string thought;
        float thoughtEnd;

        static Colony Colony => Colony.Current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static ColonyFish Spawn(string species, Vector2 place, Life life, Vector2 home, float homeRadius, Transform parent)
        {
            Species kind = Species.Get(species);
            place = LevelMap.Current.NearestOpen(place, Mathf.Min(kind.Radius, 1.4f) + 0.3f);
            GameObject made = Instantiate(GameContent.Get<GameObject>(kind.Prefab), place, Quaternion.identity, parent);
            var fish = made.AddComponent<ColonyFish>();
            fish.Begin(kind);
            if (fish.IsFamily) made.AddComponent<FamilyLook>().Dress(fish);
            fish.Home = home;
            fish.HomeRadius = homeRadius;
            fish.Enter(life);
            return fish;
        }

        void Begin(Species species)
        {
            Species = species;
            agent = GetComponent<FishAgent>();
            body = GetComponent<Rigidbody2D>();
            squisher = GetComponentInChildren<FishSquisher>(true);
            puffer = GetComponent<BlowFishController>();
            bracing = GetComponent<BlowFishAgent>();
            look = GetComponentInChildren<FishVisualController>(true);
            Food = Random.Range(0.75f, 1f);
            Vitals = gameObject.AddComponent<Vitals>().SetUp(species.Side, species.Health, species.Radius);
            Vitals.Hurt += OnHurt;
            Vitals.Died += _ => Die();

            edible = TryGetComponent(out Edible found) ? found : gameObject.AddComponent<Edible>();
            edible.Resists = ResistsBite;
            edible.Taken += OnTaken;
            if (puffer != null) agent.WatchFor(CreatureKind.Raider | CreatureKind.Monster, 8f);
            TellKind();
            all.Add(this);
            nextThink = Time.time + Random.value * ThinkInterval;
            lastThink = Time.time;
            circling = Random.value < 0.5f ? 1 : -1;
        }

        void OnDestroy()
        {
            all.Remove(this);
            Choose(null);
            if (Colony != null) Colony.Leave(this, false);
        }

        // ---- What happens to it ----

        void Enter(Life life)
        {
            State = life;
            stateSince = Time.time;
            Charm = 0f;
            spellEnds = 0f;
            Choose(null);
            foe = null;
            Vitals.Side = life switch
            {
                Life.Following or Life.Staying => Side.Colony,
                Life.Raiding => IsRespectful ? Side.Wild : Side.Raiders,
                Life.Hunting => Side.Avengers,
                Life.Turned => isStolen ? Side.Raiders : Side.Monsters,
                _ => Side.Wild,
            };
            // Nobody helps the player to hurt the family.
            Vitals.CanBeSeen = !IsAngry;
            Vitals.Stealth = Species.Role switch { Role.Tank => 0.55f, Role.Bait => 1.6f, Role.Worker => 1.25f, Role.Family => 1.5f, _ => 1f };
            TellKind();
        }

        void TellKind()
        {
            CreatureKind kind = Vitals.Side switch
            {
                Side.Colony => CreatureKind.Follower,
                Side.Raiders or Side.Avengers => CreatureKind.Raider,
                Side.Monsters => CreatureKind.Monster,
                _ => CreatureKind.Fish,
            };
            agent.TakeOrders(kind, CreatureKind.Fish | CreatureKind.Follower | CreatureKind.Raider,
                Species.Radius * 1.25f + (State == Life.Following ? 0.35f : 0.8f));
        }

        public void Think(string icon, float seconds = 2.2f)
        {
            thought = icon;
            thoughtEnd = Time.time + seconds;
        }

        /// <summary>The player's light falls on it.</summary>
        public void Shine()
        {
            if (!CanBeCalled) return;
            // Friends come at once.
            if (State == Life.Staying) TryFollow();
            else spellEnds = Time.time + SpellTime;
        }

        bool IsUnderSpell => Time.time < spellEnds;

        void FeelSpell()
        {
            if (!IsUnderSpell)
            {
                Charm = Mathf.Max(0f, Charm - Time.deltaTime * 0.35f);
                return;
            }
            float time = Species.CharmTime * stubbornness;
            // Some take longer to forgive.
            if (!Species.IsBad) time *= Colony.Morality.IsGood ? 0.7f : 1f + 2.5f * Colony.Morality.Fear;
            if (State == Life.Turned) time *= 2f;
            Charm = Mathf.Min(1f, Charm + Time.deltaTime / time);
            if (Charm >= 1f) TryFollow();
        }

        void TryFollow()
        {
            if (Colony.Followers.Count >= Colony.MostFollowers && !IsFamily) return;
            Follow();
        }

        /// <summary>Joins the player, from wherever it is.</summary>
        public void Follow()
        {
            leavesAt = 0f;
            prey = null;
            // Someone who left out of hunger comes back a little fed.
            Food = Mathf.Max(Food, 0.45f);
            stubbornness = 1f;
            Enter(Life.Following);
            Colony.Join(this);
            Think("icon_heart", 1.4f);
            Squish(FishSquisher.SquishActionType.Dash);
        }

        /// <summary>Waits here until the light calls it back.</summary>
        public void Stay()
        {
            if (State != Life.Following) return;
            Colony.Leave(this, false);
            Home = LevelMap.Current.NearestOpen(Position, Species.Radius + 0.5f);
            HomeRadius = 2.2f;
            Enter(Life.Staying);
            Think(IsGuard ? "icon_shield" : "icon_sleep");
            Sounds.Play("tick", Position, 0.35f, 0.8f);
        }

        bool IsGuard => Species.Role is Role.Fighter or Role.Tank || IsFamily && Vitals.Part > Weak;

        /// <summary>Saw somebody get eaten by the player.</summary>
        public void Witness(float standing)
        {
            Think("icon_shock", 1.6f);
            scare = Colony.LeaderPosition;
            Charm = spellEnds = 0f;
            if (State == Life.Wild)
            {
                scaredUntil = Time.time + Random.Range(2f, 3.5f);
            }
            else if (State == Life.Following && Random.value < standing * (0.12f + 0.5f * Colony.Morality.Fear))
            {
                GiveUp();
            }
        }

        /// <summary>Something shot past it. Only the wild ones mind.</summary>
        public void Startle(Vector2 from)
        {
            if (State != Life.Wild || IsGone || IsStunned || IsUnderSpell) return;
            scare = from;
            scaredUntil = Time.time + Random.Range(0.8f, 1.5f);
            nextThink = 0f;
        }

        /// <summary>Under somebody else's spell. The player's light can win it back.</summary>
        public void Betray()
        {
            Colony.Leave(this, false);
            Food = Mathf.Max(Food, 0.3f);
            isStolen = true;
            Enter(Life.Turned);
            isStolen = false;
            Think("icon_swirl", 3f);
            Sounds.Play("lost", Position, 0.5f);
        }

        /// <summary>The player has bitten the family.</summary>
        public void TurnAgainstPlayer()
        {
            if (IsGone || IsAngry) return;
            Colony.Leave(this, false);
            Home = Position;
            Enter(Life.Turned);
            Think("icon_angry", 4f);
            Sounds.Play("growl", Position, 0.7f, 1.2f);
        }

        /// <summary>One of a boss's own, who respects nobody else.</summary>
        public void ServeBoss()
        {
            servesBoss = true;
            Enter(Life.Raiding);
        }

        /// <summary>The player has hurt somebody, so there is something to share.</summary>
        internal void SetUpon(Vitals victim)
        {
            prey = victim;
            preyUntil = Time.time + MobTime;
            Think("icon_bite", 1.2f);
            nextThink = 0f;
        }

        /// <summary>The leader is gone. Goes back to a life of its own.</summary>
        public void Disband()
        {
            Colony.Leave(this, false);
            BecomeWild();
            Think("icon_shock", 2f);
        }

        /// <summary>Moves it at once, for when nobody can see.</summary>
        public void BringTo(Vector2 place)
        {
            gameObject.SetActive(false);
            transform.position = place;
            body.position = place;
            body.linearVelocity = Vector2.zero;
            gameObject.SetActive(true);
        }

        /// <summary>Food also heals, by the same part.</summary>
        public void Feed(float amount, bool isMouthful = false)
        {
            Food = Mathf.Min(1f, Food + amount);
            if (amount > 0f) Vitals.Heal(amount * Vitals.MaxHealth);
            if (!isMouthful) Think("icon_heart", 1f);
            Squish(FishSquisher.SquishActionType.Eat);
            if (amount <= 0f || State != Life.Following) return;
            if (!IsWellFed) Think("icon_star", 1.5f);
            wellFedUntil = Time.time + WellFedTime;
            Colony.Morality.OnFed(this);
        }

        /// <summary>Puts it to sleep between levels and in scenes, or wakes it.</summary>
        public void Pause(bool paused)
        {
            enabled = !paused;
            if (paused) agent.Go(new Errand { Kind = ErrandKind.Halt });
        }

        bool ResistsBite()
        {
            if (puffer != null && puffer.IsPuffed)
            {
                Colony.LeaderVitals.TakeHit(1f, Vitals, Position);
                return true;
            }
            if (IsFamily) Family.TurnAgainstPlayer();
            if (Vitals.Part <= Species.SwallowBelow) return false;
            Vitals.TakeHit(2f, Colony.LeaderVitals, Colony.LeaderPosition);
            Sounds.Play("hit_2", Position);
            return true;
        }

        void OnTaken()
        {
            IsGone = true;
            enabled = false;
            Choose(null);
            Vitals.enabled = false;
            Colony.Leave(this, false);
        }

        /// <summary>Swallowed whole by something big.</summary>
        public void Vanish()
        {
            if (IsGone) return;
            if (IsMine) Mourn();
            edible.TakeByForce();
        }

        void OnHurt(float damage, Vitals by, Vector2 from)
        {
            lastHurtBy = by;
            Squish(FishSquisher.SquishActionType.Attack);
            Splash.Blood(Position, damage);
            Vector2 away = (Position - from).normalized;
            body.linearVelocity += away * Mathf.Min(damage * 3f, 9f) / Mathf.Max(1f, Species.Radius);
            if (by != null && Colony != null && by == Colony.LeaderVitals && !Vitals.IsDead) OnHurtByPlayer();
            if (by != null && !by.IsDead && Vitals.AreEnemies(by.Side, Vitals.Side))
            {
                foe = by;
                foeSeenUntil = Time.time + 4f;
            }
            if (State == Life.Wild)
            {
                scare = from;
                scaredUntil = Time.time + 3f;
            }
        }

        void OnHurtByPlayer()
        {
            Colony.Morality.OnHurt(this);
            if (!Species.IsBad) return;
            // Bad fish have no friends, only somebody they respect.
            grudgeEnds = Time.time + GrudgeTime;
            if (IsMine)
            {
                Colony.Leave(this, false);
                Home = Position;
                HomeRadius = 10f;
                Enter(Life.Raiding);
                Think("icon_angry", 2f);
            }
            else if (State == Life.Raiding)
            {
                TakeSide();
            }
            Colony.SetUpon(this);
        }

        public bool IsStunned => Time.time < stunnedUntil;

        /// <summary>Something hard hit it in the head. It floats about for a while and is easy to catch.</summary>
        public void Stun(float time, Vector2 push)
        {
            stunnedUntil = Time.time + time;
            scaredUntil = 0f;
            nextThink = 0f;
            body.linearVelocity += push;
            Squish(FishSquisher.SquishActionType.Attack);
        }

        void Die()
        {
            if (IsGone) return;
            IsGone = IsDead = true;
            enabled = false;
            Splash.Blood(Position, 4f);
            Sounds.Play("hit_heavy", Position, 0.7f);
            if (IsMine) Mourn();
            if (lastHurtBy != null && lastHurtBy == Colony.LeaderVitals) Colony.Morality.OnKilled(this);
            Choose(null);
            Colony.Leave(this, false);
            agent.enabled = false;
            Vitals.Side = Side.Wild;
            edible.Resists = null;
            if (puffer != null) puffer.SetPuffed(false);
            Carcass.Make(this);
        }

        bool IsMine => State is Life.Following or Life.Staying;

        /// <summary>The player should notice, wherever it was.</summary>
        void Mourn()
        {
            float near = Mathf.InverseLerp(45f, 12f, Vector2.Distance(Position, Colony.LeaderPosition));
            // Small ones have high voices.
            Sounds.Play("friend_dies", Mathf.Lerp(0.5f, 0.95f, near), Mathf.Clamp(1.35f - 0.28f * Species.Radius, 0.75f, 1.25f));
            Splash.Ring(Position, 4.5f, Grief, 0.8f, 0.3f);
            Splash.Flash(Position, Grief, 3f, 18f, 0.7f);
            Shake.Add(0.3f * near);
            Colony.Mourn(this);
        }

        /// <summary>Its body stays, but nobody counts on it any more.</summary>
        internal void LeaveTheLiving()
        {
            all.Remove(this);
            Vitals.enabled = false;
        }

        void Squish(FishSquisher.SquishActionType action)
        {
            if (squisher != null && squisher.gameObject.activeInHierarchy) squisher.TriggerSquish(action);
        }

        // ---- What it does ----

        void Update()
        {
            if (IsGone || Colony == null || LevelMap.Current == null) return;
            if (biteLands > 0f && Time.time >= biteLands) LandBite();
            if (State is Life.Wild or Life.Leaving or Life.Turned or Life.Raiding) FeelSpell();
            if (IsMine && ClearLineOfFire() || Time.time < nextThink) return;

            float passed = Time.time - lastThink;
            lastThink = Time.time;
            SlipPastFriends(Vitals.Side == Side.Colony);
            bool isFar = Vector2.Distance(Position, Colony.LeaderPosition) > FarAway;
            nextThink = Time.time + (isFar && State == Life.Wild ? 1f : ThinkInterval);
            switch (State)
            {
                case Life.Wild: LiveWild(); break;
                case Life.Following: FollowLeader(passed); break;
                case Life.Staying: if (!WalkOut() && !Feast()) KeepWatch(); break;
                case Life.Leaving: Wander(); if (Time.time > stateSince + 14f) BecomeWild(); break;
                case Life.Turned: Turn(); break;
                case Life.Raiding: Raid(passed); break;
                case Life.Hunting: Hunt(); break;
            }
        }

        /// <summary>Moves aside when the player wants to shoot right through it. Returns whether it has to.</summary>
        bool ClearLineOfFire()
        {
            if (!LineOfFire.IsBlockedBy(Position, Species.Radius, circling, out Vector2 goal)) return false;
            GoTo(goal, Speed * 1.9f, 0f);
            if (!LineOfFire.IsShotFlying || shotsDucked == LineOfFire.Shots) return true;
            shotsDucked = LineOfFire.Shots;
            agent.Dash(goal - Position, DuckTime);
            Squish(FishSquisher.SquishActionType.Dash);
            return true;
        }

        /// <summary>
        /// Followers don't bump into their leader or each other, or they would get stuck on their way to something.
        /// Their steering keeps them apart.
        /// </summary>
        void SlipPastFriends(bool slips)
        {
            gameObject.layer = slips ? Colony.FollowerLayer : 0;
            // Turning a collider off and on makes physics forget, so this asks each time.
            body.GetAttachedColliders(touching);
            foreach (Collider2D own in touching)
            foreach (Collider2D other in Colony.LeaderColliders)
                if (own.isActiveAndEnabled && other != null && other.isActiveAndEnabled && Physics2D.GetIgnoreCollision(own, other) != slips)
                    Physics2D.IgnoreCollision(own, other, slips);
        }

        void LiveWild()
        {
            if (IsStunned)
            {
                agent.Go(new Errand { Kind = ErrandKind.Halt });
                return;
            }
            Colony colony = Colony;
            Vector2 leader = colony.LeaderPosition;
            if (IsUnderSpell)
            {
                Stare();
                return;
            }
            float distance = Vector2.Distance(Position, leader);
            bool isNear = distance < 16f && !colony.Player.IsCaught && LevelMap.Current.CanSee(Position, leader);
            if (colony.Morality.IsBad && isNear && DefendItself(distance)) return;
            if (Time.time < scaredUntil)
            {
                FleeFrom(scare);
                return;
            }
            if (NearestMonster(9f) is { } monster)
            {
                scare = monster.Position;
                scaredUntil = Time.time + 1.2f;
                return;
            }

            float fear = colony.Morality.Fear;
            if (isNear && colony.Player.IsMouthOpen && fear < 0.3f && distance < 9f && Species.Role is Role.Bait or Role.Worker)
            {
                // Something glows in there.
                GoTo(colony.Player.MouthPosition, Speed * 0.6f, 0.1f);
                return;
            }
            bool isBraced = colony.Morality.IsBad && puffer != null;
            if (isNear && !isBraced && distance < (colony.Morality.IsBad ? DreadRange : 2.6f + 11f * fear) + (colony.Player.IsSprinting ? 1.5f : 0f))
            {
                scare = leader;
                scaredUntil = Time.time + 0.6f + fear;
                return;
            }
            // Those who came from far away hurry home.
            Wander(Vector2.Distance(Position, Home) > HomeRadius + 6f ? Speed * 0.6f : 1.3f);
        }

        /// <summary>Can't look away from the light.</summary>
        void Stare()
        {
            Vector2 leader = Colony.LeaderPosition;
            GoTo(leader + (Position - leader).normalized * 4.5f, Speed * 0.45f, 0.5f);
        }

        /// <summary>Good fish that don't just flee from a bad player. Fighters attack, and others puff up and stay where they are.</summary>
        bool DefendItself(float distance)
        {
            if (Species.Role == Role.Fighter)
            {
                Enter(Life.Hunting);
                Think("icon_angry", 1.6f);
                Sounds.Play("growl", Position, 0.5f, Random.Range(1.2f, 1.5f));
                return true;
            }
            if (puffer == null || distance > BraceRange) return false;
            if (!puffer.IsPuffed) Think("icon_shock", 1.2f);
            bracing.Brace();
            agent.Go(new Errand { Kind = ErrandKind.Halt });
            return true;
        }

        /// <summary>A good fighter after a bad player, for as long as the player is bad.</summary>
        void Hunt()
        {
            if (!Colony.Morality.IsBad) Enter(Life.Wild);
            else Prowl();
        }

        /// <summary>Those who can't stand the player any more leave one by one. Returns whether it did.</summary>
        bool WalkOut()
        {
            if (!Colony.Morality.IsShunnedBy(Species))
            {
                leavesAt = 0f;
                return false;
            }
            if (leavesAt == 0f) leavesAt = Time.time + Random.Range(0.8f, 6f);
            if (Time.time < leavesAt) return false;
            GiveUp("icon_shock");
            return true;
        }

        void FollowLeader(float passed)
        {
            Colony colony = Colony;
            if (WalkOut()) return;
            Food -= passed / Species.Stamina;
            if (Food <= 0f && Starve(passed)) return;
            if (Food < Hungry && Time.time > nextComplaint) Complain();
            if (IsFamily && foe == null) Vitals.Heal(passed * 0.4f);
            if (prey != null && !prey.IsDead && Time.time < preyUntil && Vector2.Distance(prey.Position, colony.LeaderPosition) < 24f)
            {
                Attack(prey);
                return;
            }
            prey = null;
            if (Feast()) return;
            // Bad fish never pass by a corpse.
            float content = Species.IsBad ? IsWellFed ? 0.9f : 1f : 0.7f;
            if ((Food < content || Vitals.Part < content) && SeekFood()) return;

            Vector2 leader = colony.LeaderPosition;
            if (colony.Target != null && Vector2.Distance(leader, colony.Target.Position) < 26f && Species.Role != Role.Bait)
            {
                Attack(colony.Target);
                return;
            }
            Boss boss = Boss.Current is { IsAwake: true } awake ? awake : null;
            bool canReachBoss = boss != null && !boss.IsDangerous && Vector2.Distance(leader, boss.Vitals.Position) < BossRange
                && LevelMap.Current.CanSee(Position, boss.Vitals.Position, 0f);
            // Everyone but the tiniest joins in while it can't fight back.
            if (canReachBoss && boss.IsExposed && Species.Role != Role.Bait && (IsGuard || !IsFamily))
            {
                Attack(boss.Vitals);
                return;
            }
            if (IsGuard)
            {
                // The hungry go looking for something to kill.
                float eager = Species.EatsOnlyMeat && Food < 0.6f ? Bloodthirst : 1f;
                if (Vector2.Distance(Position, leader) < 22f * eager && Fight(leader, 12f * eager, 17f * eager)) return;
                if (canReachBoss)
                {
                    Attack(boss.Vitals);
                    return;
                }
            }

            Vector2 place = colony.PlaceFor(this);
            if (Species.Role != Role.Tank && boss != null && (boss.IsDangerous || !IsGuard))
            {
                // Quickly away when it gets up again.
                Vector2 away = boss.KeepClear(Position);
                if (Vector2.Distance(Position, away) > 1f)
                {
                    GoTo(away, RushSpeed, 0f);
                    return;
                }
                place = boss.KeepClear(place);
            }
            float distance = Vector2.Distance(Position, place);
            float slow = Species.Role == Role.Tank && Food < Hungry ? Mathf.Lerp(0.4f, 1f, Food / Hungry) : 1f;
            float speed = Mathf.Clamp(distance * 1.7f, 0.8f, Mathf.Max(colony.LeaderVelocity.magnitude + 3f, Speed * 1.3f)) * slow;
            if (distance < 30f && LevelMap.Current.CanSee(Position, place, 0.6f)) GoTo(place, speed, 0.35f);
            else FollowPath(colony.LeaderGoal, Mathf.Max(speed, Speed * 1.5f) * slow);
        }

        /// <summary>Stays near its place. Fighters go for enemies that come close, and others keep away from them.</summary>
        void KeepWatch()
        {
            if (IsGuard && Fight(Home, 14f, 19f)) return;
            Vitals enemy = IsGuard ? null : Vitals.FindFoe(Vitals, Position, 8f);
            if (enemy != null) FleeFrom(enemy.Position);
            else Wander(0.8f);
        }

        void Choose(BerryPatch.Berry berry)
        {
            if (meal != null) meal.Eaters--;
            meal = berry;
            if (meal != null) meal.Eaters++;
        }

        /// <summary>Eats berries where the player is, until it is full and well.</summary>
        bool Feast()
        {
            if (Species.EatsOnlyMeat) return false;
            float enough = meal != null ? 0.99f : 0.88f;
            if (Colony.Berries is not { } patch || Food > enough && Vitals.Part > enough
                || Vector2.Distance(Position, patch.Middle) > 40f || Vitals.FindFoe(Vitals, Position, 9f) != null)
            {
                if (meal != null && Food > 0.9f) Think("icon_heart", 1.5f);
                Choose(null);
                return false;
            }
            if (meal is not { IsRipe: true }) Choose(patch.Serve(Position));
            if (meal is not { } berry) return false;

            // Around the berry, not all in one spot.
            float angle = Slot * 2.4f;
            Vector2 place = berry.Place + new Vector2(Mathf.Cos(angle), Mathf.Abs(Mathf.Sin(angle)) * 0.6f) * (Species.Radius * 0.9f);
            float distance = Vector2.Distance(Position, place);
            if (distance > 8f && !LevelMap.Current.CanSee(Position, place, 0.4f)) FollowPath(patch.Goal, Speed * 1.3f);
            else GoTo(place, Mathf.Clamp(distance * 3f, 0.6f, Speed * 1.3f), 0.2f);
            if (distance > Species.Radius + 1f || Time.time < nextMouthful) return true;

            nextMouthful = Time.time + ChewTime * Random.Range(0.8f, 1.3f);
            patch.Bite(berry, this);
            Feed(Mouthful, isMouthful: true);
            Sounds.Play(EatingSounds.ForLength(Species.Length).Gulp, Position, 0.25f);
            return true;
        }

        void Turn()
        {
            if (IsFamily)
            {
                Avenge();
                return;
            }
            if (Time.time > stateSince + 45f || SeekFood() && Food > 0.4f)
            {
                BecomeWild();
                return;
            }
            if (Time.time > nextComplaint) Complain();
            if (!Fight(Position, 22f, 60f)) FollowPath(Colony.LeaderGoal, Speed);
        }

        /// <summary>Doesn't rest until the player makes peace with its light.</summary>
        void Avenge()
        {
            if (Time.time > nextComplaint) Complain();
            Vitals leader = Colony.LeaderVitals;
            if (!leader.CanBeSeen) Wander(3f);
            else if (Vector2.Distance(Position, leader.Position) < 24f && LevelMap.Current.CanSee(Position, leader.Position)) Attack(leader);
            else FollowPath(Colony.LeaderGoal, Speed);
        }

        void Raid(float passed)
        {
            if (foe == null) Vitals.Heal(passed * 0.15f);
            TakeSide();
            if (IsRespectful)
            {
                if (IsUnderSpell)
                {
                    Stare();
                    return;
                }
                if (!hasNodded && Vector2.Distance(Position, Colony.LeaderPosition) < 11f)
                {
                    // Lets the player by.
                    hasNodded = true;
                    Think("icon_eye", 1.8f);
                }
            }
            Prowl();
        }

        /// <summary>Whether it is an enemy depends on what it thinks of the player.</summary>
        void TakeSide()
        {
            Side side = IsRespectful ? Side.Wild : Side.Raiders;
            if (Vitals.Side == side) return;
            Vitals.Side = side;
            foe = null;
            TellKind();
        }

        /// <summary>Attacks those who come close to its home.</summary>
        void Prowl()
        {
            Colony colony = Colony;
            float sight = RaiderSight * (colony.Light.IsShining ? 1.6f : 1f);
            if (Fight(Home, sight, RaiderLeash)) return;
            if (Time.time < foeSeenUntil && Vector2.Distance(Position, Home) < RaiderLeash)
            {
                // It went around a corner.
                FollowPath(colony.LeaderGoal, Speed);
                return;
            }
            Wander(Vector2.Distance(Position, Home) > HomeRadius + 6f ? Speed * 0.7f : 1.5f);
        }

        // ---- Fighting ----

        /// <summary>Goes for the best enemy in sight. Returns false when there is none worth it.</summary>
        bool Fight(Vector2 around, float range, float leash)
        {
            if (foe == null || foe.IsDead || !foe.CanBeSeen || foe.IsGuarded && Vitals.Side == Side.Colony || !Vitals.AreEnemies(foe.Side, Vitals.Side) || Time.time > foeSeenUntil
                || Vector2.Distance(foe.Position, around) > leash)
            {
                bool wasFighting = foe != null;
                foe = Vitals.FindFoe(Vitals, Position, range, Colony.LeaderVitals);
                if (foe != null && Vector2.Distance(foe.Position, around) > leash) foe = null;
                if (foe == null) return false;
                if (!wasFighting && State is Life.Raiding or Life.Hunting)
                {
                    Think("icon_angry", 1.2f);
                    Sounds.Play("growl", Position, 0.45f, Random.Range(0.9f, 1.4f));
                }
                foeSeenUntil = Time.time + 2.5f;
            }
            else if (foe == Colony.LeaderVitals && Vitals.FindFoe(Vitals, Position, range, foe) is { } other
                && Vector2.Distance(other.Position, around) <= leash)
            {
                // First those who guard the leader.
                foe = other;
            }
            if (LevelMap.Current.CanSee(Position, foe.Position)) foeSeenUntil = Time.time + 2.5f;
            Attack(foe);
            return true;
        }

        void Attack(Vitals target)
        {
            Vector2 offset = target.Position - Position;
            float distance = offset.magnitude;
            float reach = Species.Radius + target.Radius;
            float gap = target.Gap(Position) - Species.Radius;
            if (gap < 2.2f && Time.time >= nextBite && biteLands <= 0f && LevelMap.Current.CanSee(Position, target.Position, 0f))
            {
                foe = target;
                nextBite = Time.time + Species.BiteTime * Random.Range(0.85f, 1.25f);
                biteLands = Time.time + LungeTime * 0.7f;
                agent.Dash(offset, LungeTime);
                Squish(FishSquisher.SquishActionType.Dash);
                return;
            }

            if (!LevelMap.Current.CanSee(Position, target.Position, 0.5f) && target == Colony.LeaderVitals)
            {
                FollowPath(Colony.LeaderGoal, Speed);
                return;
            }

            // Tanks put themselves in between. Others circle around while they get ready to bite again.
            Vector2 towards = distance > 0.1f ? offset / distance : Vector2.right;
            Vector2 side = new Vector2(-towards.y, towards.x) * circling;
            bool isTank = Species.Role == Role.Tank && State == Life.Following;
            Vector2 from = isTank ? (Colony.LeaderPosition - target.Position).normalized : -(towards - side * 0.55f).normalized;
            float keep = reach + (Time.time > nextBite - 0.25f ? 0.4f : 1.9f);
            GoTo(target.Position + from * keep, target.IsOpening ? RushSpeed : Speed * 1.15f, 0.2f);
        }

        void LandBite()
        {
            biteLands = 0f;
            float damage = Mathf.Max(Species.Damage, 0.4f) * (IsWellFed ? WellFedDamage : 1f);
            if (foe == null || foe.IsDead) return;
            if (foe.Gap(Position) > Species.Radius + 1.1f) return;
            float taken = foe.TakeHit(damage, Vitals, Position);
            Squish(FishSquisher.SquishActionType.Attack);
            Sounds.Play(taken > 0f ? "hit_1" : "tick", Position, 0.5f, Random.Range(0.85f, 1.25f));
        }

        Vitals NearestMonster(float range)
        {
            foreach (Vitals other in Vitals.Active)
                if (other.Side == Side.Monsters && !other.IsDead && Vector2.Distance(other.Position, Position) < range + other.Radius)
                    return other;
            return null;
        }

        // ---- Hunger ----

        void Complain()
        {
            nextComplaint = Time.time + Random.Range(7f, 13f) * (0.5f + Food);
            Think(State == Life.Turned ? "icon_angry" : Species.EatsOnlyMeat ? "icon_meat" : "icon_hungry", 3f);
            if (Vector2.Distance(Position, Colony.LeaderPosition) < 18f)
                Sounds.Play("complain", Position, 0.35f, Random.Range(0.8f, 1.35f) / Mathf.Max(0.8f, Species.Radius * 0.8f));
        }

        /// <summary>Returns true when it stops following.</summary>
        bool Starve(float passed)
        {
            Food = 0f;
            switch (Species.Role)
            {
                case Role.Tank:
                    // Too loyal to leave.
                    Vitals.TakeHit(passed * 0.45f, null, Position + Vector2.down);
                    return IsGone;
                case Role.Fighter:
                    Colony.Leave(this, true);
                    Enter(Life.Turned);
                    Think("icon_bite", 3f);
                    Sounds.Play("growl", Position, 0.8f, 0.8f);
                    return true;
                default:
                    GiveUp();
                    return true;
            }
        }

        void GiveUp(string icon = "icon_hungry")
        {
            Colony.Leave(this, true);
            stubbornness = 2f;
            Vector2 away = (Position - Colony.LeaderPosition).normalized;
            Home = LevelMap.Current.NearestOpen(Position + away * 45f, 2f);
            HomeRadius = 10f;
            Enter(Life.Leaving);
            Think(icon, 3f);
        }

        void BecomeWild()
        {
            Home = Position;
            HomeRadius = 10f;
            Food = Mathf.Max(Food, 0.4f);
            Enter(Species.IsBad ? Life.Raiding : Life.Wild);
        }

        bool SeekFood()
        {
            if (Species.EatsOnlyMeat) return SeekMeat();
            Crumb crumb = Crumb.Nearest(Position, 20f);
            if (crumb == null) return IsFamily && SeekMeat();
            if (Vector2.Distance(Position, crumb.Position) < Species.Radius + 0.9f)
            {
                crumb.Eat(this);
                Feed(Species.Role == Role.Bait ? 0.8f : 0.5f);
                Sounds.Play(EatingSounds.ForLength(Species.Length).Gulp, Position, 0.4f);
            }
            else
            {
                GoTo(crumb.Position, Speed * 1.2f, 0.1f);
            }
            return true;
        }

        /// <summary>Tears bites from the dead, whoever they were, once nobody is left to fight.</summary>
        bool SeekMeat()
        {
            Meat meat = Meat.Nearest(Position, MeatRange);
            if (meat == null || Vector2.Distance(meat.Position, Colony.LeaderPosition) > MeatRange * 1.4f || Vitals.FindFoe(Vitals, Position, 9f) != null) return false;
            // From above, since it often lies on the ground.
            float angle = 0.6f + Slot * 2.4f;
            Vector2 place = meat.Position + new Vector2(Mathf.Cos(angle), Mathf.Abs(Mathf.Sin(angle))) * (Species.Radius * 0.7f + meat.Radius * 0.4f);
            float distance = Vector2.Distance(Position, place);
            if (Vector2.Distance(Position, meat.Position) > Species.Radius + meat.Radius + 0.5f)
            {
                GoTo(place, Mathf.Clamp(distance * 3f, 1f, Speed * 1.4f), 0.2f);
                return true;
            }
            GoTo(place, Mathf.Clamp(distance * 2f, 0.4f, 3f), 0.2f);
            if (Time.time < nextMouthful) return true;

            nextMouthful = Time.time + ChewTime * Random.Range(0.9f, 1.4f);
            agent.Dash(meat.Position - Position, 0.08f);
            meat.Bite(Position);
            Feed(Mouthful, isMouthful: true);
            Sounds.Play(EatingSounds.ForLength(Species.Length).Chew(Random.Range(0, 3)), Position, 0.45f);
            return true;
        }

        // ---- Swimming ----

        /// <summary>
        /// Followers keep clear of the player, so that it doesn't bite them by mistake. More so while its mouth is open,
        /// and less while they eat.
        /// </summary>
        float Berth
        {
            get
            {
                if (State != Life.Following) return 0f;
                if (Colony.Player.IsMouthOpen) return OpenMouthBerth + Species.Radius * 0.6f;
                return meal != null ? 0f : ShutMouthBerth + Species.Radius * 0.6f;
            }
        }

        void Swim(Errand errand)
        {
            errand.Berth = Berth;
            agent.Go(errand);
        }

        void Wander(float speed = 1.3f) =>
            Swim(new Errand { Kind = ErrandKind.Wander, Target = Home, Radius = HomeRadius, Speed = speed });

        void GoTo(Vector2 place, float speed, float arrive) =>
            Swim(new Errand { Kind = ErrandKind.Go, Target = place, Speed = speed, Radius = arrive });

        void FollowPath(int goal, float speed) => Swim(new Errand { Kind = ErrandKind.Path, Goal = goal, Speed = speed });

        void FleeFrom(Vector2 threat)
        {
            Vector2 away = (Position - threat).normalized;
            Vector2 goal = Position + away * 6f;
            // Along the wall when its back is against it.
            if (!LevelMap.Current.IsOpen(Position + away * 2.5f, 0.5f))
            {
                Vector2 along = new(-away.y, away.x);
                if (!LevelMap.Current.IsOpen(Position + along * 3f, 0.5f)) along = -along;
                goal = Position + along * 6f;
            }
            GoTo(goal, Speed * 1.45f, 0f);
        }
    }
}
