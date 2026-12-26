using System.Collections;
using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>
    /// An old angler with a crown and a red light. It charges with an open mouth, swallows whoever is in the way, and its
    /// light takes followers away from the player. The player's own light protects them and wins them back.
    /// </summary>
    public sealed class Warden : Boss
    {
        const float Size = 3.3f;
        const float LightRange = 27f;
        const float TurningTime = 1.7f;
        const float ShelterRange = 11f;
        const float PathWidth = 9f;
        const int MostStolen = 3;
        const int MostSwallowed = 1;
        static readonly Color Red = new(1f, 0.2f, 0.13f);

        readonly Dictionary<ColonyFish, float> spell = new();
        readonly LineRenderer[] rings = new LineRenderer[3];
        readonly List<ColonyFish> guards = new();
        AnglerPuppet angler;
        SpriteRenderer crown;
        Vector2 place;
        Vector2 velocity;
        /// <summary>The way it is about to charge, or zero.</summary>
        Vector2 charge;
        float shine;
        float gulp;
        int calls;
        int swallowed;

        protected override string Title => "the warden";
        protected override float Health => 170f;
        protected override float Radius => 5f;
        /// <summary>The raiders are its own.</summary>
        protected override Side Side => Side.Raiders;
        protected override float Armour => 0.45f;
        protected override float WakeRange => 44f;
        protected override Color LairColour => new(0.75f, 0.62f, 1f);
        protected override string Music => "warden";

        protected override void Build()
        {
            place = Map.NearestOpen(Lair, 7f);
            transform.position = place;
            angler = AnglerPuppet.Create(transform, Size, new Color(0.72f, 0.62f, 0.85f), Red, 50);
            angler.Lamp.Configure(Red, 3f, 1f, 36f);
            Pictures.Add(angler.Body, "warden_scars", place, 1f, 54).transform.localPosition = Vector3.zero;
            crown = Pictures.Add(angler.Body, "warden_crown", place, 0.5f, 60);
            crown.transform.localPosition = new Vector3(0.35f, 1.95f);
            crown.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            angler.FacesRight = false;
            for (int i = 0; i < rings.Length; i++) rings[i] = Splash.Ring(transform, 64, Red, 0.2f);
            ShowRings();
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
            shine = 0f;
            calls = 0;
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
                if (Rage > 0.33f && calls == 0 || Rage > 0.66f && calls == 1)
                {
                    calls++;
                    yield return CallGuards();
                }
                yield return Circle(Mathf.Lerp(1.7f, 0.9f, Rage));
                if (turn % 3 == 1 && Colony.Followers.Count > 0) yield return RedLight();
                else
                {
                    int charges = Rage > 0.6f ? 3 : Rage > 0.25f ? 2 : 1;
                    for (int i = 0; i < charges; i++) yield return Charge(i > 0);
                    yield return Pant();
                }
            }
        }

        IEnumerator Circle(float time)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                Vector2 away = place - Leader;
                Vector2 around = Quaternion.Euler(0f, 0f, side * 40f) * away.normalized * 16f;
                SwimTo(Leader + around, 9f);
                Watch(Leader);
                yield return null;
            }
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

        IEnumerator Charge(bool isAgain)
        {
            Sounds.Play("growl", place, 1f, 0.5f);
            Vector2 aim = Leader - place;
            float warning = isAgain ? 0.45f : Mathf.Lerp(0.85f, 0.6f, Rage);
            for (float t = 0f; t < warning; t += Time.deltaTime)
            {
                if (t < warning - 0.15f) aim = Leader - place;
                charge = aim.normalized;
                Watch(place + aim);
                angler.Mouth = Mathf.Clamp01(t / warning * 1.3f);
                angler.Effort = 2.5f;
                velocity = Vector2.Lerp(velocity, -aim.normalized * 5f, 5f * Time.deltaTime);
                yield return null;
            }
            Sounds.Play("roar", place, 0.7f, 1.2f);
            Vector2 heading = aim.normalized;
            float distance = 0f;
            bool hasCrashed = false;
            swallowed = 0;
            while (distance < Mathf.Clamp(aim.magnitude + 9f, 16f, 40f) && !hasCrashed)
            {
                velocity = heading * Mathf.Lerp(34f, 44f, Rage);
                distance += velocity.magnitude * Time.deltaTime;
                Bite();
                hasCrashed = Map.Distance(place + heading * 5f) < 0.4f;
                yield return null;
            }
            charge = Vector2.zero;
            angler.Mouth = 0f;
            angler.Effort = 1f;
            if (hasCrashed)
            {
                velocity = -heading * 7f;
                Shake.Add(0.8f);
                Sounds.Play("crumble", place);
                Splash.Debris(place + heading * 6f, Stage.Current.Plan.Rock * 0.8f, 12, 10f, 1f);
                yield return Pant(3.2f);
            }
            else
            {
                Sounds.Play("snap", place, 0.9f, 0.7f);
            }
        }

        /// <summary>Whoever is in its mouth is swallowed, unless they are too tough.</summary>
        void Bite()
        {
            Vector2 mouth = angler.MouthPlace;
            const float reach = 3.4f;
            Vitals leader = Colony.LeaderVitals;
            if (Vector2.Distance(Leader, mouth) < reach + leader.Radius * 0.6f) leader.TakeHit(1f, Vitals, place);
            if (Time.time < gulp || swallowed >= MostSwallowed) return;
            for (int i = ColonyFish.All.Count - 1; i >= 0; i--)
            {
                ColonyFish fish = ColonyFish.All[i];
                if (fish.IsGone || fish.Vitals.Side != Side.Colony || Vector2.Distance(fish.Position, mouth) > reach) continue;
                if (fish.Species.Role == Role.Tank)
                {
                    fish.Vitals.TakeHit(8f, Vitals, place);
                    gulp = Time.time + 0.1f;
                    return;
                }
                Splash.Blood(mouth, 3f);
                Sounds.Play("Large_Gulp", mouth);
                gulp = Time.time + 0.14f;
                swallowed++;
                fish.Vanish();
                Destroy(fish.gameObject);
                return;
            }
        }

        IEnumerator Pant(float time = 2.3f)
        {
            IsExposed = true;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                SwimTo(place + Vector2.down * 1.2f, 1.5f);
                angler.Mouth = 0.3f + 0.12f * Mathf.Sin(t * 11f);
                angler.Effort = 0.4f;
                yield return null;
            }
            angler.Mouth = 0f;
            IsExposed = false;
        }

        /// <summary>Its own light, stronger than the player's but only if nobody shines back.</summary>
        IEnumerator RedLight()
        {
            Hud.Current.Say("your light can protect them!", 2.6f, new Color(1f, 0.84f, 0.5f));
            Sounds.Play("charm", place, 1f, 0.5f);
            float time = Mathf.Lerp(3.6f, 5f, Rage);
            spell.Clear();
            int stolen = 0;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                shine = Mathf.MoveTowards(shine, 1f, Time.deltaTime * 2.5f);
                SwimTo(Leader + (place - Leader).normalized * 18f, 5f);
                Watch(Leader);
                for (int i = Colony.Followers.Count - 1; i >= 0 && stolen < MostStolen; i--)
                {
                    ColonyFish fish = Colony.Followers[i];
                    float distance = Vector2.Distance(fish.Position, place);
                    if (distance > LightRange * shine || !Map.CanSee(place, fish.Position, 0f)) continue;
                    if (Colony.Light.IsShining && Vector2.Distance(fish.Position, Leader) < ShelterRange)
                    {
                        spell[fish] = 0f;
                        continue;
                    }
                    spell.TryGetValue(fish, out float felt);
                    felt += Time.deltaTime * (fish.Species.Role == Role.Tank ? 0.6f : 1f) * Mathf.Lerp(1.3f, 0.7f, distance / LightRange);
                    spell[fish] = felt;
                    if (felt > 0.3f) fish.Think("icon_swirl", 0.4f);
                    if (felt < TurningTime) continue;
                    fish.Betray();
                    stolen++;
                }
                yield return null;
            }
            shine = 0f;
        }

        IEnumerator CallGuards()
        {
            Sounds.Play("roar", place, 1f, 0.9f);
            Shake.Add(0.5f);
            angler.Mouth = 1f;
            string kind = calls == 1 ? "lancer" : "brute";
            for (int i = 0; i < 3; i++)
            {
                Vector2 from = Map.NearestOpen(Lair + new Vector2((i - 1) * 46f, 12f), 2f);
                guards.Add(ColonyFish.Spawn(kind, from, Life.Raiding, Lair, 30f, transform.parent));
                Splash.Ring(from, 4f, Red, 0.6f);
            }
            yield return new WaitForSeconds(0.9f);
            angler.Mouth = 0f;
        }

        protected override IEnumerator Die()
        {
            shine = 0f;
            foreach (LineRenderer ring in rings) ring.enabled = false;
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
            angler.Lamp.Brightness = IsAwake ? 1f + 1.6f * shine : 0.6f;
            ShowRings();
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
