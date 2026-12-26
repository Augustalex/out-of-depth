using System.Collections.Generic;
using LightSnack.Bosses;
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
        /// <summary>Lives in a home.</summary>
        Nesting,
        /// <summary>Too hungry to stay. Goes looking for food.</summary>
        Leaving,
        /// <summary>So hungry that it attacks its own.</summary>
        Turned,
        /// <summary>An enemy, at home or on its way to a raid.</summary>
        Raiding,
    }

    /// <summary>
    /// The mind of a fish in the deep: whether it is wild, follows the player, stays behind, or fights. It decides a few times
    /// a second, and <see cref="FishSimulationSystem"/> does the swimming.
    /// </summary>
    [RequireComponent(typeof(FishAgent), typeof(Rigidbody2D))]
    public sealed class ColonyFish : MonoBehaviour
    {
        const float ThinkInterval = 0.2f;
        const float FarAway = 110f;
        const float Hungry = 0.35f;
        /// <summary>When a boss is open to attacks.</summary>
        const float RushSpeed = 13f;
        const float LungeTime = 0.2f;
        const float GrowTime = 50f;
        const float RaiderSight = 14f;
        const float RaiderLeash = 36f;
        /// <summary>How long the light's spell lasts after it has passed. A calm fish is won over before that.</summary>
        const float SpellTime = 1.5f;
        const float Mouthful = 0.2f;
        const float ChewTime = 0.65f;

        static readonly List<ColonyFish> all = new();

        FishAgent agent;
        Rigidbody2D body;
        static readonly List<Collider2D> touching = new();
        Edible edible;
        FishSquisher squisher;
        BlowFishController puffer;
        Vector3 fullScale;
        float grown = 1f;

        float nextThink;
        float lastThink;
        Vector2 scare;
        float scaredUntil;
        float spellEnds;
        float nextMouthful;
        Pasture.Plant meal;
        float stateSince;
        float nextComplaint;
        float stubbornness = 1f;

        Vitals foe;
        float foeSeenUntil;
        float nextBite;
        float biteLands;
        int circling = 1;
        bool isStolen;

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
        public bool IsBaby => grown < 0.95f;
        /// <summary>Whether the light can make it follow.</summary>
        public bool CanBeCalled => !IsGone && State is Life.Wild or Life.Leaving or Life.Turned or Life.Staying or Life.Nesting;
        /// <summary>The home it lives in, or null.</summary>
        public Nest Post { get; private set; }
        /// <summary>For raiders on their way to something of the player's.</summary>
        public Nest RaidTarget { get; private set; }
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
            fullScale = transform.localScale;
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
            Unsettle();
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
                Life.Following or Life.Staying or Life.Nesting => Side.Colony,
                Life.Raiding => Side.Raiders,
                Life.Turned => isStolen ? Side.Raiders : Side.Monsters,
                _ => Side.Wild,
            };
            Vitals.Stealth = Species.Role switch { Role.Tank => 0.55f, Role.Bait => 1.6f, Role.Worker => 1.25f, _ => 1f };
            TellKind();
        }

        void TellKind()
        {
            CreatureKind kind = Vitals.Side switch
            {
                Side.Colony => CreatureKind.Follower,
                Side.Raiders => CreatureKind.Raider,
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
            if (State is Life.Staying or Life.Nesting) TryFollow();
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
            float time = Species.CharmTime * stubbornness * (1f + 2.5f * Colony.Reputation.Fear);
            if (State == Life.Turned) time *= 2f;
            Charm = Mathf.Min(1f, Charm + Time.deltaTime / time);
            if (Charm >= 1f) TryFollow();
        }

        void TryFollow()
        {
            if (Colony.Followers.Count < Colony.MostFollowers) Follow();
        }

        /// <summary>Joins the player, from wherever it is.</summary>
        public void Follow()
        {
            Unsettle();
            // Someone who left out of hunger comes back a little fed.
            Food = Mathf.Max(Food, 0.45f);
            stubbornness = 1f;
            Enter(Life.Following);
            Colony.Join(this);
            Think("icon_heart", 1.4f);
            Squish(FishSquisher.SquishActionType.Dash);
        }

        /// <summary>Waits here until the light calls it back, or moves into the home that the player is at.</summary>
        public void Stay()
        {
            if (State != Life.Following) return;
            Nest home = Site.Nearest<Nest>(Colony.LeaderPosition, Site.Reach);
            if (home != null && home.TakeIn(this)) return;
            Colony.Leave(this, false);
            Home = LevelMap.Current.NearestOpen(Position, Species.Radius + 0.5f);
            HomeRadius = 2.2f;
            Enter(Life.Staying);
            Think(IsGuard ? "icon_shield" : "icon_sleep");
            Sounds.Play("tick", Position, 0.35f, 0.8f);
        }

        internal void MoveInto(Nest nest)
        {
            Colony.Leave(this, false);
            Unsettle();
            Post = nest;
            Home = nest.Middle;
            HomeRadius = 4f;
            Enter(Life.Nesting);
            Think("icon_home");
            Sounds.Play("joined", Position, 0.4f, 0.8f);
        }

        bool IsGuard => Species.Role is Role.Fighter or Role.Tank;

        void Unsettle()
        {
            if (Post != null) Post.Forget(this);
            Post = null;
        }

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
            else if (State == Life.Following && Random.value < standing * (0.12f + 0.5f * Colony.Reputation.Fear))
            {
                GiveUp();
            }
        }

        /// <summary>Under somebody else's spell. The player's light can win it back.</summary>
        public void Betray()
        {
            Colony.Leave(this, false);
            Unsettle();
            Food = Mathf.Max(Food, 0.3f);
            isStolen = true;
            Enter(Life.Turned);
            isStolen = false;
            Think("icon_swirl", 3f);
            Sounds.Play("lost", Position, 0.5f);
        }

        /// <summary>The leader is gone. Goes back to a life of its own.</summary>
        public void Disband()
        {
            Colony.Leave(this, false);
            Unsettle();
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

        public void SendToRaid(Nest target)
        {
            RaidTarget = target;
            Think("icon_angry", 3f);
        }

        public void BeBorn()
        {
            grown = 0.35f;
            transform.localScale = fullScale * grown;
        }

        /// <summary>Food also heals, by the same part.</summary>
        public void Feed(float amount, bool isMouthful = false)
        {
            Food = Mathf.Min(1f, Food + amount);
            if (amount > 0f) Vitals.Heal(amount * Vitals.MaxHealth);
            if (!isMouthful) Think("icon_heart", 1f);
            Squish(FishSquisher.SquishActionType.Eat);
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
            Unsettle();
            Colony.Leave(this, false);
        }

        /// <summary>Swallowed whole by something big.</summary>
        public void Vanish()
        {
            if (IsGone) return;
            edible.TakeByForce();
        }

        void OnHurt(float damage, Vitals by, Vector2 from)
        {
            Squish(FishSquisher.SquishActionType.Attack);
            Splash.Blood(Position, damage);
            Vector2 away = (Position - from).normalized;
            body.linearVelocity += away * Mathf.Min(damage * 3f, 9f) / Mathf.Max(1f, Species.Radius);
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

        void Die()
        {
            if (IsGone) return;
            IsGone = true;
            Splash.Blood(Position, 4f);
            Splash.Bones(this);
            Sounds.Play("hit_heavy", Position, 0.7f);
            if (Species.Side == Side.Raiders) Crumb.Scatter(Position, Species.Role == Role.Tank ? 6 : 3, transform.parent);
            Unsettle();
            Colony.Leave(this, false);
            Destroy(gameObject);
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
            if (grown < 1f)
            {
                grown = Mathf.Min(1f, grown + Time.deltaTime / GrowTime);
                transform.localScale = fullScale * grown;
            }
            if (State is Life.Wild or Life.Leaving or Life.Turned) FeelSpell();
            if (Time.time < nextThink) return;

            float passed = Time.time - lastThink;
            lastThink = Time.time;
            SlipPastFriends(Vitals.Side == Side.Colony);
            bool isFar = Vector2.Distance(Position, Colony.LeaderPosition) > FarAway;
            nextThink = Time.time + (isFar && State == Life.Wild ? 1f : ThinkInterval);
            switch (State)
            {
                case Life.Wild: LiveWild(); break;
                case Life.Following: FollowLeader(passed); break;
                case Life.Staying: if (!Feast()) KeepWatch(); break;
                case Life.Nesting: Vitals.Heal(passed * 0.1f); KeepWatch(); break;
                case Life.Leaving: Wander(); if (Time.time > stateSince + 14f) BecomeWild(); break;
                case Life.Turned: Turn(); break;
                case Life.Raiding: Raid(passed); break;
            }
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
            Colony colony = Colony;
            Vector2 leader = colony.LeaderPosition;
            if (IsUnderSpell)
            {
                // Can't look away.
                GoTo(leader + (Position - leader).normalized * 4.5f, Species.Speed * 0.45f, 0.5f);
                return;
            }
            if (Time.time < scaredUntil)
            {
                FleeFrom(scare);
                return;
            }
            float distance = Vector2.Distance(Position, leader);
            if (NearestMonster(9f) is { } monster)
            {
                scare = monster.Position;
                scaredUntil = Time.time + 1.2f;
                return;
            }

            float fear = colony.Reputation.Fear;
            bool isNear = distance < 16f && !colony.Player.IsCaught && LevelMap.Current.CanSee(Position, leader);
            if (isNear && colony.Player.IsMouthOpen && fear < 0.3f && distance < 9f && Species.Role is Role.Bait or Role.Worker)
            {
                // Something glows in there.
                GoTo(colony.Player.MouthPosition, Species.Speed * 0.6f, 0.1f);
                return;
            }
            if (isNear && distance < 2.6f + 11f * fear + (colony.Player.IsSprinting ? 1.5f : 0f))
            {
                scare = leader;
                scaredUntil = Time.time + 0.6f + fear;
                return;
            }
            Wander();
        }

        void FollowLeader(float passed)
        {
            Colony colony = Colony;
            Food -= passed / Species.Stamina;
            if (Food <= 0f && Starve(passed)) return;
            if (Food < Hungry && Time.time > nextComplaint) Complain();
            if (Feast()) return;
            if ((Food < 0.7f || Vitals.Part < 0.7f) && SeekFood()) return;

            Vector2 leader = colony.LeaderPosition;
            if (IsGuard)
            {
                if (colony.Target != null && Vector2.Distance(leader, colony.Target.Position) < 26f)
                {
                    Attack(colony.Target);
                    return;
                }
                if (Vector2.Distance(Position, leader) < 22f && Fight(leader, 12f, 17f)) return;
                if (Boss.Current is { IsExposed: true } boss && Vector2.Distance(leader, boss.Vitals.Position) < 30f
                    && LevelMap.Current.CanSee(Position, boss.Vitals.Position, 0f))
                {
                    Attack(boss.Vitals);
                    return;
                }
            }
            else if (colony.Target != null && Vector2.Distance(leader, colony.Target.Position) < 26f && Species.Role == Role.Worker)
            {
                Attack(colony.Target);
                return;
            }

            Vector2 place = colony.PlaceFor(this);
            if (Species.Role != Role.Tank && Boss.Current is { IsAwake: true, IsExposed: false } threat)
            {
                // Quickly away when it gets up again.
                Vector2 away = threat.KeepClear(Position);
                if (Vector2.Distance(Position, away) > 1f)
                {
                    GoTo(away, RushSpeed, 0f);
                    return;
                }
                place = threat.KeepClear(place);
            }
            float distance = Vector2.Distance(Position, place);
            float slow = Species.Role == Role.Tank && Food < Hungry ? Mathf.Lerp(0.4f, 1f, Food / Hungry) : 1f;
            float speed = Mathf.Clamp(distance * 1.7f, 0.8f, Mathf.Max(colony.LeaderVelocity.magnitude + 3f, Species.Speed * 1.3f)) * slow;
            if (distance < 30f && LevelMap.Current.CanSee(Position, place, 0.6f)) GoTo(place, speed, 0.35f);
            else FollowPath(colony.LeaderGoal, Mathf.Max(speed, Species.Speed * 1.5f) * slow);
        }

        /// <summary>Stays near its place. Fighters go for enemies that come close, and others keep away from them.</summary>
        void KeepWatch()
        {
            if (IsGuard && Fight(Home, 14f, 19f)) return;
            Vitals enemy = IsGuard ? null : Vitals.FindFoe(Vitals, Position, 8f);
            if (enemy != null) FleeFrom(enemy.Position);
            else Wander(State == Life.Staying ? 0.8f : 1.2f);
        }

        void Choose(Pasture.Plant plant)
        {
            if (meal != null) meal.Eaters--;
            meal = plant;
            if (meal != null) meal.Eaters++;
        }

        /// <summary>Eats where the player allows it, until it is full and well.</summary>
        bool Feast()
        {
            float enough = meal != null ? 0.99f : 0.92f;
            if (Pasture.Open is not { } pasture || Food > enough && Vitals.Part > enough
                || Vector2.Distance(Position, pasture.Middle) > 40f || Vitals.FindFoe(Vitals, Position, 9f) != null)
            {
                if (meal != null && Food > 0.9f) Think("icon_heart", 1.5f);
                Choose(null);
                return false;
            }
            if (meal is not { HasFood: true }) Choose(pasture.Serve(Position));
            if (meal is not { } plant) return false;

            // Around the plant, not all in one spot.
            float angle = Slot * 2.4f;
            Vector2 place = plant.Top + new Vector2(Mathf.Cos(angle), Mathf.Abs(Mathf.Sin(angle))) * (Species.Radius * 0.8f);
            float distance = Vector2.Distance(Position, place);
            if (distance > 8f && !LevelMap.Current.CanSee(Position, place, 0.4f)) FollowPath(pasture.Goal, Species.Speed * 1.3f);
            else GoTo(place, Mathf.Clamp(distance * 3f, 0.6f, Species.Speed * 1.3f), 0.2f);
            if (distance > Species.Radius + 1f || Time.time < nextMouthful) return true;

            nextMouthful = Time.time + ChewTime * Random.Range(0.8f, 1.3f);
            pasture.Bite(plant);
            Feed(Mouthful, isMouthful: true);
            Sounds.Play("Small_Gulp", Position, 0.25f, Random.Range(0.9f, 1.3f));
            return true;
        }

        void Turn()
        {
            if (Time.time > stateSince + 45f || SeekFood() && Food > 0.4f)
            {
                BecomeWild();
                return;
            }
            if (Time.time > nextComplaint) Complain();
            if (!Fight(Position, 22f, 60f)) FollowPath(Colony.LeaderGoal, Species.Speed);
        }

        void Raid(float passed)
        {
            Colony colony = Colony;
            if (foe == null) Vitals.Heal(passed * 0.15f);
            float sight = RaiderSight * (colony.Light.IsShining ? 1.6f : 1f);
            if (RaidTarget != null)
            {
                if (!RaidTarget.IsInUse)
                {
                    RaidTarget = null;
                    return;
                }
                if (Fight(Position, sight, 100f)) return;
                if (Vector2.Distance(Position, RaidTarget.Middle) > 7f)
                {
                    FollowPath(RaidTarget.Goal, Species.Speed * 0.9f);
                    return;
                }
                RaidTarget.Ransack(passed);
                Wander();
                return;
            }

            if (Fight(Home, sight, RaiderLeash)) return;
            if (Time.time < foeSeenUntil && Vector2.Distance(Position, Home) < RaiderLeash)
            {
                // It went around a corner.
                FollowPath(colony.LeaderGoal, Species.Speed);
                return;
            }
            Wander(Vector2.Distance(Position, Home) > HomeRadius + 6f ? Species.Speed * 0.7f : 1.5f);
        }

        // ---- Fighting ----

        /// <summary>Goes for the best enemy in sight. Returns false when there is none worth it.</summary>
        bool Fight(Vector2 around, float range, float leash)
        {
            if (foe == null || foe.IsDead || !foe.CanBeSeen || foe.IsGuarded && Vitals.Side == Side.Colony || !Vitals.AreEnemies(foe.Side, Vitals.Side) || Time.time > foeSeenUntil
                || Vector2.Distance(foe.Position, around) > leash)
            {
                bool wasFighting = foe != null;
                foe = Vitals.FindFoe(Vitals, Position, range);
                if (foe != null && Vector2.Distance(foe.Position, around) > leash) foe = null;
                if (foe == null) return false;
                if (!wasFighting && Species.Side == Side.Raiders)
                {
                    Think("icon_angry", 1.2f);
                    Sounds.Play("growl", Position, 0.45f, Random.Range(0.9f, 1.4f));
                }
                foeSeenUntil = Time.time + 2.5f;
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
            float gap = distance - reach;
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
                FollowPath(Colony.LeaderGoal, Species.Speed);
                return;
            }

            // Tanks put themselves in between. Others circle around while they get ready to bite again.
            Vector2 towards = distance > 0.1f ? offset / distance : Vector2.right;
            Vector2 side = new Vector2(-towards.y, towards.x) * circling;
            bool isTank = Species.Role == Role.Tank && State == Life.Following;
            Vector2 from = isTank ? (Colony.LeaderPosition - target.Position).normalized : -(towards - side * 0.55f).normalized;
            float keep = reach + (Time.time > nextBite - 0.25f ? 0.4f : 1.9f);
            GoTo(target.Position + from * keep, target.IsOpening ? RushSpeed : Species.Speed * 1.15f, 0.2f);
        }

        void LandBite()
        {
            biteLands = 0f;
            float damage = Mathf.Max(Species.Damage, 0.4f) * (IsBaby ? 0.4f : 1f);
            if (foe == null || foe.IsDead) return;
            if (Vector2.Distance(foe.Position, Position) > Species.Radius + foe.Radius + 1.1f) return;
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
            Think(State == Life.Turned ? "icon_angry" : "icon_hungry", 3f);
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

        void GiveUp()
        {
            Colony.Leave(this, true);
            stubbornness = 2f;
            Vector2 away = (Position - Colony.LeaderPosition).normalized;
            Home = LevelMap.Current.NearestOpen(Position + away * 45f, 2f);
            HomeRadius = 10f;
            Enter(Life.Leaving);
            Think("icon_hungry", 3f);
        }

        void BecomeWild()
        {
            Home = Position;
            HomeRadius = 10f;
            Food = Mathf.Max(Food, 0.4f);
            Enter(Life.Wild);
        }

        bool SeekFood()
        {
            Crumb crumb = Crumb.Nearest(Position, 20f);
            if (crumb == null) return false;
            if (Vector2.Distance(Position, crumb.Position) < Species.Radius + 0.9f)
            {
                crumb.Eat();
                Feed(Species.Role == Role.Bait ? 0.8f : 0.5f);
                Sounds.Play("Small_Gulp", Position, 0.4f, Random.Range(0.9f, 1.2f));
            }
            else
            {
                GoTo(crumb.Position, Species.Speed * 1.2f, 0.1f);
            }
            return true;
        }

        // ---- Swimming ----

        void Wander(float speed = 1.3f)
        {
            // Too far off to get there by swimming about.
            if (Vector2.Distance(Position, Home) > HomeRadius * 1.5f + 6f && Post != null) FollowPath(Post.Goal, Mathf.Max(speed, 3.5f));
            else agent.Go(new Errand { Kind = ErrandKind.Wander, Target = Home, Radius = HomeRadius, Speed = speed });
        }

        void GoTo(Vector2 place, float speed, float arrive) =>
            agent.Go(new Errand { Kind = ErrandKind.Go, Target = place, Speed = speed, Radius = arrive });

        void FollowPath(int goal, float speed) => agent.Go(new Errand { Kind = ErrandKind.Path, Goal = goal, Speed = speed });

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
            GoTo(goal, Species.Speed * 1.45f, 0f);
        }
    }
}
