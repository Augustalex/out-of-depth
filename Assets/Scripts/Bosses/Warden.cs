using System.Collections;
using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>
    /// An old angler with a crown and a red light. It charges until it bites the player or hits rock, and when it hits rock
    /// it is dizzy for a while. Its light takes followers away, unless the player shines back until its bulb bursts, which
    /// makes it dizzy too. Each third of its health ends with a tantrum, and then it is faster.
    /// </summary>
    public sealed class Warden : Boss
    {
        const float Size = 3.3f;
        const float LightRange = 27f;
        const float TurningTime = 1.7f;
        const float PathWidth = 9f;
        const int MostStolen = 3;
        const int MostSwallowed = 1;
        const int LastStage = 2;
        /// <summary>From where it charges.</summary>
        const float ChargeRange = 15f;
        const float LongestCharge = 34f;
        /// <summary>How long the player's light has to reach its bulb (seconds).</summary>
        const float BurstTime = 1.3f;
        const float DizzyTime = 5f;
        /// <summary>When it charged without hitting anything.</summary>
        const float TiredTime = 3.5f;

        static readonly Color Red = new(1f, 0.2f, 0.13f);

        readonly Dictionary<ColonyFish, float> spell = new();
        readonly LineRenderer[] rings = new LineRenderer[3];
        readonly List<ColonyFish> guards = new();
        /// <summary>What it has swallowed comes out again when it crashes.</summary>
        readonly List<string> swallowed = new();
        AnglerPuppet angler;
        SpriteRenderer crown;
        LineRenderer lane;
        LineRenderer target;
        Vector2 place;
        Vector2 velocity;
        /// <summary>The way it is about to charge, or zero.</summary>
        Vector2 charge;
        float laneWidth;
        float shine;
        float burn;
        float gulp;
        bool isFurious;
        int stage;

        protected override string Title => "the warden";
        protected override string Advice => shine > 0f ? $"hold {Controls.Name("shine")}: shine back until its bulb bursts"
            : isFurious ? "get away!" : "dodge its charge, and it hits the rock";
        protected override float Health => 160f;
        protected override int Stages => LastStage + 1;
        protected override float Radius => 5f;
        /// <summary>The raiders are its own.</summary>
        protected override Side Side => Side.Raiders;
        protected override float BiteBoost => 3f;
        protected override float WakeRange => 44f;
        protected override Color LairColour => new(0.75f, 0.62f, 1f);
        protected override string Music => "warden";
        /// <summary>Otherwise followers bite it all the time.</summary>
        public override bool IsDangerous => !IsExposed && (charge != Vector2.zero || shine > 0f || isFurious);
        /// <summary>It doesn't lose more health than this before its tantrum.</summary>
        float StageEnd => Vitals.MaxHealth * (LastStage - stage) / (LastStage + 1);
        bool HasEndedStage => stage < LastStage && Vitals.Health <= StageEnd + 0.01f;

        protected override float Soften(float damage, Vitals by)
        {
            bool isLeader = by == Colony.LeaderVitals;
            damage *= IsExposed ? isLeader ? 1f : 0.5f : isLeader ? 0.6f : 0.25f;
            return Mathf.Min(damage, Vitals.Health - StageEnd);
        }

        protected override void Build()
        {
            place = Map.NearestOpen(Lair, 7f);
            transform.position = place;
            angler = AnglerPuppet.Create(transform, Size, new Color(0.72f, 0.62f, 0.85f), Red, 50);
            angler.Lamp.Configure(Red, 3f, 1f, 36f);
            Pictures.Add(angler.Body, "warden_scars", place, 1f, 54).transform.localPosition = Vector3.zero;
            crown = Pictures.Add(angler.Body, "warden_crown", place, 0.45f, 60);
            crown.transform.localPosition = new Vector3(0.15f, 1.46f);
            crown.transform.localRotation = Quaternion.Euler(0f, 0f, 17f);
            Vitals.Shape = DistanceToSkin;
            Vitals.Hurt += (_, by, _) => angler.Flinch(by == Colony.LeaderVitals ? 2.6f : 0.5f);
            angler.FacesRight = false;
            for (int i = 0; i < rings.Length; i++) rings[i] = Splash.Ring(transform, 64, Red, 0.2f);
            lane = Splash.Ring(transform, 2, Red, 5f);
            lane.loop = false;
            target = Splash.Ring(transform, 40, Red, 0.35f);
            ShowRings();
            ShowLane();
        }

        /// <summary>It is much longer than it is tall.</summary>
        float DistanceToSkin(Vector2 from)
        {
            Vector2 tail = angler.Body.TransformPoint(new Vector3(-1.5f, -0.25f)), nose = angler.Body.TransformPoint(new Vector3(1.05f, 0.15f));
            Vector2 length = nose - tail;
            float along = Mathf.Clamp01(Vector2.Dot(from - tail, length) / length.sqrMagnitude);
            return Vector2.Distance(from, tail + length * along) - 0.95f * Size;
        }

        /// <summary>Everyone darts out of the way when it is about to charge.</summary>
        public override Vector2 KeepClear(Vector2 where)
        {
            where = base.KeepClear(where);
            if (charge == Vector2.zero) return where;
            Vector2 offset = where - place;
            Vector2 aside = new(-charge.y, charge.x);
            float across = Vector2.Dot(offset, aside);
            if (Vector2.Dot(offset, charge) < -4f || Mathf.Abs(across) > PathWidth) return where;
            return Map.NearestOpen(where + aside * ((across < 0f ? -PathWidth : PathWidth) - across), 1.5f);
        }

        protected override void Calm()
        {
            charge = Vector2.zero;
            shine = burn = 0f;
            stage = 0;
            isFurious = false;
            swallowed.Clear();
            spell.Clear();
            angler.Mouth = 0f;
            foreach (ColonyFish guard in guards)
                if (guard != null && !guard.IsGone) Destroy(guard.gameObject);
            guards.Clear();
        }

        // ---- The fight ----

        protected override IEnumerator Fight()
        {
            angler.Mouth = 0.8f;
            yield return new WaitForSeconds(1.3f);
            angler.Mouth = 0f;
            for (int turn = 0; ; turn++)
            {
                if (HasEndedStage) yield return Tantrum();
                yield return Stalk(Mathf.Lerp(1.5f, 0.8f, stage / 2f));
                yield return turn % 3 == 1 ? RedLight() : Charge();
            }
        }

        /// <summary>Swims to where rock is close behind the player, so that a charge that misses ends well for them.</summary>
        IEnumerator Stalk(float least)
        {
            Vector2 goal = BestStart();
            for (float t = 0f; t < 3f && (t < least || Vector2.Distance(place, goal) > 4f); t += Time.deltaTime)
            {
                goal = Vector2.Lerp(goal, BestStart(), 1f - Mathf.Exp(-2f * Time.deltaTime));
                SwimTo(goal, 13f);
                Watch(Leader);
                yield return null;
            }
        }

        Vector2 BestStart()
        {
            Vector2 best = Leader + (place - Leader).normalized * ChargeRange;
            float least = float.MaxValue;
            for (int i = 0; i < 10; i++)
            {
                // Not too steep, since it can't tilt that far.
                float angle = (i % 5 - 2) * 18f + (i < 5 ? 0f : 180f);
                Vector2 way = new(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Vector2 start = Leader - way * ChargeRange;
                if (!Map.IsOpen(start, 6f) || !Map.CanSee(start, Leader, 1f)) continue;
                float cost = FreeWay(Leader, way, 50f) + Vector2.Distance(place, start) * 0.6f;
                if (cost >= least) continue;
                least = cost;
                best = start;
            }
            return best;
        }

        /// <summary>How far it is to the rock.</summary>
        static float FreeWay(Vector2 from, Vector2 way, float most)
        {
            float length = 0f;
            while (length < most && Map.Distance(from + way * length) > 0.5f) length += 0.5f;
            return length;
        }

        void SwimTo(Vector2 goal, float speed) =>
            velocity = Vector2.Lerp(velocity, Vector2.ClampMagnitude((goal - place) * 1.6f, speed), 1f - Mathf.Exp(-3.5f * Time.deltaTime));

        void Watch(Vector2 at)
        {
            Vector2 aim = at - place;
            if (Mathf.Abs(aim.x) > 1.5f) angler.FacesRight = aim.x > 0f;
            angler.Look = aim;
            angler.Pitch = Mathf.LerpAngle(angler.Pitch, Mathf.Clamp(Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg, -38f, 38f), 6f * Time.deltaTime);
        }

        IEnumerator Charge()
        {
            Sounds.Play("growl", place, 1f, 0.5f);
            Vector2 aim = Leader - place;
            float warning = Mathf.Lerp(0.95f, 0.65f, stage / 2f);
            for (float t = 0f; t < warning; t += Time.deltaTime)
            {
                if (t < warning - 0.2f) aim = Leader - place;
                charge = aim.normalized;
                laneWidth = t / warning;
                Watch(place + aim);
                angler.Mouth = Mathf.Clamp01(t / warning * 1.3f);
                angler.Effort = 2.5f;
                velocity = Vector2.Lerp(velocity, -charge * 5f, 5f * Time.deltaTime);
                yield return null;
            }
            Sounds.Play("roar", place, 0.7f, 1.2f);
            bool hasCrashed = false, hasBitten = false;
            int before = swallowed.Count;
            for (float distance = 0f; distance < LongestCharge && !hasCrashed && !hasBitten; distance += velocity.magnitude * Time.deltaTime)
            {
                velocity = charge * Mathf.Lerp(34f, 44f, stage / 2f);
                laneWidth = Mathf.MoveTowards(laneWidth, 0f, Time.deltaTime * 3f);
                hasBitten = Bite(swallowed.Count - before);
                hasCrashed = Map.Distance(place + charge * 5f) < 0.4f || Map.Distance(place) < 3.2f;
                yield return null;
            }
            Vector2 heading = charge;
            charge = Vector2.zero;
            laneWidth = 0f;
            angler.Effort = 1f;
            if (hasBitten)
            {
                Sounds.Play("snap", place, 0.9f, 0.7f);
                yield return Chew();
                yield break;
            }
            if (hasCrashed)
            {
                velocity = -heading * 9f;
                Shake.Add(0.9f);
                angler.Flinch(4f);
                Sounds.Play("crumble", place);
                Sounds.Play("deep_boom", place, 0.8f);
                Vector2 wall = place + heading * 6f;
                Splash.Debris(wall, Stage.Current.Plan.Rock * 0.8f, 16, 11f, 1.1f);
                Splash.Ring(wall, 12f, new Color(1f, 0.9f, 0.7f, 0.8f), 0.45f, 0.7f);
                CoughUp();
            }
            yield return Dizzy(hasCrashed ? DizzyTime : TiredTime);
        }

        /// <summary>Pleased with itself.</summary>
        IEnumerator Chew()
        {
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                SwimTo(place, 2f);
                angler.Mouth = 0.35f + 0.3f * Mathf.Sin(t * 14f);
                yield return null;
            }
            angler.Mouth = 0f;
        }

        void CoughUp()
        {
            foreach (string species in swallowed)
            {
                Vector2 lips = angler.MouthPlace;
                ColonyFish.Spawn(species, lips, Life.Wild, lips, 6f, transform.parent).Follow();
                Splash.Ring(lips, 4f, new Color(1f, 0.84f, 0.5f, 0.8f), 0.4f);
            }
            if (swallowed.Count > 0) Sounds.Play("spit_item", place, 0.9f, 0.7f);
            swallowed.Clear();
        }

        /// <summary>Whoever is in its mouth is swallowed, unless they are too tough.</summary>
        /// <returns>Whether that was the player, who is too tough to swallow.</returns>
        bool Bite(int swallowedNow)
        {
            Vector2 mouth = angler.MouthPlace;
            const float reach = 3.4f;
            Vitals leader = Colony.LeaderVitals;
            if (Vector2.Distance(Leader, mouth) < reach + leader.Radius * 0.6f)
            {
                var hunger = Colony.Player.GetComponent<PlayerHunger>();
                float before = hunger.Hunger;
                leader.TakeHit(1f, Vitals, place);
                if (hunger.Hunger < before) return true;
            }
            if (Time.time < gulp || swallowedNow >= MostSwallowed) return false;
            for (int i = ColonyFish.All.Count - 1; i >= 0; i--)
            {
                ColonyFish fish = ColonyFish.All[i];
                if (fish.IsGone || fish.Vitals.Side != Side.Colony || Vector2.Distance(fish.Position, mouth) > reach) continue;
                if (!fish.Species.IsMouthful)
                {
                    fish.Vitals.TakeHit(8f, Vitals, place);
                    gulp = Time.time + 0.1f;
                    return false;
                }
                Splash.Blood(mouth, 3f);
                Sounds.Play(EatingSounds.Large.Gulp, mouth);
                gulp = Time.time + 0.14f;
                swallowed.Add(fish.Species.Name);
                fish.Vanish();
                Destroy(fish.gameObject);
                return false;
            }
            return false;
        }

        /// <summary>Can't do anything, and everyone can bite it.</summary>
        IEnumerator Dizzy(float time)
        {
            IsExposed = true;
            angler.Effort = 0.3f;
            for (float t = 0f; t < time && !HasEndedStage; t += Time.deltaTime)
            {
                velocity = Vector2.Lerp(velocity, Vector2.down * 0.8f, 1f - Mathf.Exp(-3f * Time.deltaTime));
                angler.Mouth = 0.42f + 0.08f * Mathf.Sin(t * 5f);
                angler.Look = new Vector2(Mathf.Cos(t * 7f), Mathf.Sin(t * 7f));
                angler.Pitch = Mathf.LerpAngle(angler.Pitch, -14f + 6f * Mathf.Sin(t * 2.6f), 4f * Time.deltaTime);
                yield return null;
            }
            angler.Mouth = 0f;
            angler.Effort = 1f;
            IsExposed = false;
        }

        /// <summary>Its own light takes followers that the player doesn't shine on. Shining on its bulb bursts it.</summary>
        IEnumerator RedLight()
        {
            Sounds.Play("red_light", place, 1f, 0.5f);
            spell.Clear();
            burn = 0f;
            int stolen = 0;
            for (float t = 0f; t < 6f && burn < 1f; t += Time.deltaTime)
            {
                shine = Mathf.Clamp(shine + Time.deltaTime * 2.5f, 0.01f, 1f);
                SwimTo(Leader + (place - Leader).normalized * 14f, 7f);
                Watch(Leader);
                bool isLit = Colony.Light.Covers(angler.BulbPlace);
                burn = Mathf.Max(0f, burn + Time.deltaTime * (isLit ? 1f / BurstTime : -0.4f));
                if (isLit) angler.Flinch(Random.Range(-1f, 1f) * burn);
                for (int i = Colony.Followers.Count - 1; i >= 0 && stolen < MostStolen; i--)
                    if (Tempt(Colony.Followers[i])) stolen++;
                yield return null;
            }
            shine = 0f;
            if (burn < 1f) yield break;

            burn = 0f;
            Vector2 bulb = angler.BulbPlace;
            Splash.Flash(bulb, new Color(1f, 0.6f, 0.4f), 12f, 34f, 0.5f);
            Splash.Ring(bulb, 16f, new Color(1f, 0.7f, 0.4f, 0.9f), 0.5f, 0.8f);
            Splash.Debris(bulb, Red, 10, 9f, 0.4f);
            Sounds.Play("zap", bulb, 0.9f, 0.6f);
            Sounds.Play("explosion", bulb, 0.6f, 1.4f);
            Shake.Add(0.6f);
            yield return Dizzy(DizzyTime);
        }

        /// <returns>Whether it changed sides.</returns>
        bool Tempt(ColonyFish fish)
        {
            // They know what it did to them.
            if (fish.IsFamily) return false;
            float distance = Vector2.Distance(fish.Position, place);
            if (distance > LightRange * shine || !Map.CanSee(place, fish.Position, 0f)) return false;
            if (Colony.Light.Covers(fish.Position))
            {
                spell[fish] = 0f;
                return false;
            }
            spell.TryGetValue(fish, out float felt);
            felt += Time.deltaTime * (fish.Species.Role == Role.Tank ? 0.6f : 1f) * Mathf.Lerp(1.1f, 0.6f, distance / LightRange);
            spell[fish] = felt;
            if (felt > 0.3f) fish.Think("icon_swirl", 0.4f);
            if (felt < TurningTime) return false;
            fish.Betray();
            return true;
        }

        /// <summary>Throws everyone off, calls for help, and is faster from now on.</summary>
        IEnumerator Tantrum()
        {
            stage++;
            isFurious = true;
            IsUntouchable = true;
            Sounds.Play("roar", place, 1f, 0.9f);
            Sounds.Play("deep_boom", place, 0.8f);
            Shake.Add(0.8f);
            Splash.Ring(place, 20f, Red, 0.6f, 1.2f);
            Splash.Debris(crown.transform.position, new Color(0.95f, 0.75f, 0.25f), 10, 9f, 0.5f);
            Vector2 away = Leader - place;
            if (away.magnitude < 16f) Colony.Player.Knockback(away.normalized * 26f);
            string kind = stage == 1 ? "lancer" : "brute";
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 from = Map.NearestOpen(Lair + new Vector2(side * 46f, 12f), 2f);
                guards.Add(ColonyFish.Spawn(kind, from, Life.Raiding, Lair, 30f, transform.parent));
                Splash.Ring(from, 4f, Red, 0.6f);
            }
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                angler.Mouth = 1f;
                angler.Effort = 3f;
                angler.Flinch(Random.Range(-1.2f, 1.2f));
                velocity = Vector2.Lerp(velocity, Vector2.up * 2f, 4f * Time.deltaTime);
                yield return null;
            }
            angler.Mouth = 0f;
            angler.Effort = 1f;
            IsUntouchable = false;
            isFurious = false;
        }

        protected override IEnumerator Die()
        {
            shine = 0f;
            foreach (LineRenderer ring in rings) ring.enabled = false;
            lane.enabled = target.enabled = false;
            // The crown goes first.
            crown.transform.SetParent(transform.parent, true);
            Vector2 crownSpeed = new(angler.FacesRight ? -4f : 4f, 7f);
            float spin = 160f;
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                angler.Mouth = 0.5f + 0.5f * Mathf.Sin(t * 9f) * (1f - t / 3.2f);
                angler.Effort = 2f * (1f - t / 3.2f);
                angler.Lamp.Brightness = Random.value < t / 3.2f ? 0.1f : 1f;
                angler.Pitch = Mathf.Lerp(0f, -50f, t / 3.2f);
                velocity = Vector2.down * (1.5f + t);
                crownSpeed = Vector2.Lerp(crownSpeed, Vector2.down * 4f, 1.6f * Time.deltaTime);
                Vector2 next = (Vector2)crown.transform.position + crownSpeed * Time.deltaTime;
                if (Map.Distance(next) > 0.7f)
                {
                    crown.transform.position = next;
                    crown.transform.Rotate(0f, 0f, spin * Time.deltaTime);
                }
                if (Random.value < Time.deltaTime * 5f)
                {
                    Splash.Blood(place + Random.insideUnitCircle * 5f, 4f);
                    Sounds.Play("hit_heavy", place, 0.6f, 0.8f);
                }
                yield return null;
            }
            angler.Lamp.Brightness = 0f;
            for (int i = 0; i < 8; i++) Splash.Blood(place + Random.insideUnitCircle * 6f, 6f);
            Splash.Debris(place, new Color(0.38f, 0.3f, 0.45f), 24, 10f, 1.5f);
            Splash.Ring(place, 28f, new Color(1f, 0.85f, 0.6f, 0.8f), 1.4f, 0.8f);
            Shake.Add(1f);
            foreach (ColonyFish guard in guards)
                if (guard != null && !guard.IsGone) guard.Vitals.TakeHit(1000f, null, place);
        }

        // ---- Moving and looks ----

        void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            if (!IsAwake && !Vitals.IsDead)
            {
                // Rocks in its sleep.
                velocity = (Map.NearestOpen(Lair, 7f) + Vector2.up * Mathf.Sin(Time.time * 0.5f) - place) * 0.6f;
                angler.Effort = 0.3f;
                angler.Pitch = 0f;
            }
            Vector2 next = place + velocity * deltaTime;
            float room = Map.Distance(next);
            if (room < 5.5f) next += Map.AwayFromRock(next) * Mathf.Min(5.5f - room, 16f * deltaTime);
            place = next;
            transform.position = place;
        }

        void LateUpdate()
        {
            if (Vitals.IsDead) return;
            // The bulb flickers for as long as it is dizzy.
            float brightness = !IsAwake ? 0.6f : IsExposed ? 0.9f + 0.4f * Mathf.PerlinNoise1D(Time.time * 9f) : 1f + 1.6f * shine + 4f * burn * Random.value;
            angler.Lamp.Brightness = brightness;
            angler.BulbPicture.color = Color.Lerp(IsExposed ? Red * 0.6f + Color.black * 0.4f : Red, Color.white, burn);
            ShowRings();
            ShowLane();
            if (IsExposed) ShowStars();
        }

        /// <summary>Around the crown, while it is dizzy.</summary>
        void ShowStars()
        {
            const int count = 5;
            Vector2 middle = angler.Body.TransformPoint(new Vector3(0.2f, 1.75f));
            for (int i = 0; i < count; i++)
            {
                float angle = Time.time * 3.5f + i * 2f * Mathf.PI / count;
                Vector2 star = middle + new Vector2(Mathf.Cos(angle) * 5.5f, Mathf.Sin(angle) * 1.5f);
                Hud.Current.Mark("icon_star", star, 40f - 12f * Mathf.Sin(angle), new Color(1f, 0.84f, 0.5f));
            }
        }

        /// <summary>Where it is about to charge, and where that ends.</summary>
        void ShowLane()
        {
            lane.enabled = target.enabled = laneWidth > 0.01f && charge != Vector2.zero;
            if (!lane.enabled) return;
            Vector2 end = place + charge * FreeWay(place, charge, LongestCharge);
            lane.SetPosition(0, angler.MouthPlace);
            lane.SetPosition(1, end);
            lane.widthMultiplier = 7f * laneWidth;
            Color faded = Red;
            faded.a = 0.22f * laneWidth;
            lane.startColor = faded;
            lane.endColor = faded;
            Splash.SetRing(target, end, Mathf.Lerp(7f, 3f, laneWidth), 0.05f, Time.time * 20f);
            faded.a = 0.8f * laneWidth;
            target.startColor = target.endColor = faded;
        }

        void ShowRings()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i].enabled = shine > 0.01f;
                if (!rings[i].enabled) continue;
                float t = Mathf.Repeat(Time.time * 0.55f + i / (float)rings.Length, 1f);
                Splash.SetRing(rings[i], angler.BulbPlace, LightRange * t, 0.04f, -Time.time * 4f);
                Color faded = Red;
                faded.a = 0.8f * shine * Mathf.Sin(t * Mathf.PI);
                rings[i].startColor = rings[i].endColor = faded;
            }
        }
    }
}
