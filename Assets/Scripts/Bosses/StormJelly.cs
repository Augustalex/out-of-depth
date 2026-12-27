using System.Collections;
using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>
    /// A jellyfish with a storm inside. It hangs over the player with its tentacles down, and lets the current through
    /// them after a flicker. It also sends out rings to dodge through, which leave it tired.
    /// </summary>
    public sealed class StormJelly : Boss
    {
        const float Size = 1.9f;
        const int Tentacles = 9;
        const int Joints = 13;
        const float TentacleLength = 15f;
        const float TouchRadius = 0.7f;
        static readonly Color Storm = new(0.55f, 0.75f, 1f);

        static readonly int Emission = Shader.PropertyToID("_Emission");

        sealed class Tentacle
        {
            public Vector2 Root;
            public LineRenderer Line;
            public Vector2[] Now = new Vector2[Joints];
            public Vector2[] Before = new Vector2[Joints];
            public float Phase;
        }

        readonly List<Jellyling> young = new();
        Tentacle[] tentacles;
        MaterialPropertyBlock glow;
        Transform bell;
        SpriteRenderer bellPicture;
        SpriteRenderer heart;
        WaterLamp lamp;
        Vector2 place;
        Vector2 velocity;
        float pulse;
        float charge;
        bool isLive;
        float spent;
        int broods;

        protected override string Title => "the storm";
        protected override float Health => 125f;
        protected override float Radius => 6.2f;
        /// <summary>Around its bell, since it hangs right below its name.</summary>
        protected override Vector2 StarsPlace => place + Vector2.up * 3.5f;
        protected override float Armour => 0.5f;
        protected override float WakeRange => 34f;
        /// <summary>It shines enough by itself.</summary>
        protected override Color LairColour => new(0.2f, 0.26f, 0.32f);

        protected override void Build()
        {
            place = Map.NearestOpen(Lair + Vector2.up * 8f, 8f);
            transform.position = place;
            glow = new MaterialPropertyBlock();
            bellPicture = Pictures.Add(transform, "jelly_bell", place, Size, 48);
            bellPicture.color = new Color(1f, 1f, 1f, 0.86f);
            bell = bellPicture.transform;
            heart = Pictures.Add(transform, "jelly_heart", place, Size * 0.62f, 47, "Glowing Plant");
            foreach (float side in new[] { -0.45f, 0f, 0.5f })
            {
                Transform frill = Pictures.Add(bell, "jelly_frill", place, 0.62f, 44, "Tall Plant").transform;
                frill.localPosition = new Vector3(side * 2.4f, -4.4f);
            }
            lamp = new GameObject("Light").AddComponent<WaterLamp>();
            lamp.transform.SetParent(transform, false);
            lamp.Configure(new Color(0.6f, 0.72f, 1f), 2.4f, 2.2f, 34f);

            tentacles = new Tentacle[Tentacles];
            for (int i = 0; i < Tentacles; i++)
            {
                float t = i / (Tentacles - 1f) * 2f - 1f;
                LineRenderer line = Splash.Ring(transform, Joints, Color.white, 0.75f);
                line.loop = false;
                line.sharedMaterial = GameContent.Get<Material>("Tentacle");
                line.sortingLayerName = "Characters";
                line.sortingOrder = 42 + i % 2;
                line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.35f);
                line.widthMultiplier = 0.75f;
                tentacles[i] = new Tentacle { Root = new Vector2(t * 3.5f, -2.1f - 0.25f * Mathf.Cos(t * 7f)), Line = line, Phase = i * 1.3f };
                for (int j = 0; j < Joints; j++) tentacles[i].Now[j] = tentacles[i].Before[j] = RootOf(tentacles[i]) + Vector2.down * j;
            }
            Vitals.Hurt += (_, _, _) => velocity += Random.insideUnitCircle * 0.8f;
        }

        /// <summary>Out from under the tentacles.</summary>
        public override Vector2 KeepClear(Vector2 at)
        {
            float across = at.x - place.x;
            const float room = 14f;
            return Mathf.Abs(across) >= room ? at : Map.NearestOpen(new Vector2(place.x + (across < 0f ? -room : room), at.y), 1.5f);
        }

        protected override void Calm()
        {
            isLive = false;
            charge = 0f;
            broods = 0;
            foreach (Jellyling one in young)
                if (one != null) Destroy(one.gameObject);
            young.Clear();
        }

        Vector2 RootOf(Tentacle tentacle) => bell.TransformPoint(tentacle.Root);

        // ---- The fight ----

        protected override IEnumerator Fight()
        {
            yield return new WaitForSeconds(1f);
            for (int turn = 0; ; turn++)
            {
                if (Rage > 0.3f && broods == 0 || Rage > 0.65f && broods == 1)
                {
                    broods++;
                    yield return Brood();
                }
                yield return Hover(Mathf.Lerp(2.4f, 1.3f, Rage));
                if (turn % 2 == 1) yield return Thunder();
                else yield return Shock();
            }
        }

        /// <summary>Hangs above the player, so that the tentacles reach.</summary>
        IEnumerator Hover(float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                SwimTo(Leader + new Vector2(Mathf.Sin(Time.time * 0.8f) * 4f, 12.5f), Mathf.Lerp(6f, 9f, Rage));
                yield return null;
            }
        }

        void SwimTo(Vector2 goal, float speed)
        {
            Vector2 offset = goal - place;
            // Pushes itself along in beats, like jellyfish do.
            float beat = 0.45f + 0.9f * Mathf.Max(0f, Mathf.Sin(pulse));
            velocity += Vector2.ClampMagnitude(offset * 1.4f, speed) * (beat * 2.2f * Time.deltaTime);
        }

        IEnumerator Shock()
        {
            // Flickers first, long enough to get out from under it.
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Lerp(0.95f, 0.65f, Rage))
            {
                charge = t * (Mathf.Repeat(Time.time * 14f, 1f) < 0.5f ? 1f : 0.35f);
                SwimTo(Leader + Vector2.up * 11.5f, 5f);
                yield return null;
            }
            isLive = true;
            Shake.Add(0.25f);
            for (float t = 0f; t < Mathf.Lerp(1.3f, 2f, Rage); t += Time.deltaTime)
            {
                if (Random.value < Time.deltaTime * 7f) Sounds.Play("zap", place, 0.45f, Random.Range(0.8f, 1.3f));
                charge = 1f + 0.6f * Random.value;
                SwimTo(Leader + Vector2.up * 11f, Mathf.Lerp(4f, 7f, Rage));
                yield return null;
            }
            isLive = false;
            charge = 0f;
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator Thunder()
        {
            LineRenderer ring = Splash.Ring(transform, 56, Storm, 0.4f);
            Sounds.Play("charge", place, 0.8f, 0.45f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.15f)
            {
                charge = t * 1.2f;
                velocity *= Mathf.Exp(-3f * Time.deltaTime);
                Splash.SetRing(ring, place, Mathf.Lerp(14f, 2f, t * t), 0.06f, Time.time * 24f);
                yield return null;
            }
            Destroy(ring.gameObject);
            int rings = Rage > 0.5f ? 3 : 2;
            for (int i = 0; i < rings; i++)
            {
                Sounds.Play("explosion", place, 0.6f, 1.5f);
                Sounds.Play("zap", place, 0.8f, 0.7f);
                Shake.Add(0.4f);
                charge = 1.8f;
                StartCoroutine(Shockwave(place, 36f, 19f, 1.6f, new Color(Storm.r, Storm.g, Storm.b, 0.95f)));
                yield return new WaitForSeconds(0.95f);
            }
            // The storm has to gather again.
            charge = 0f;
            IsExposed = true;
            spent = 1f;
            for (float t = 0f; t < 4.2f; t += Time.deltaTime)
            {
                SwimTo(Lair + Vector2.down * 6f, 2.5f);
                yield return null;
            }
            spent = 0f;
            IsExposed = false;
        }

        IEnumerator Brood()
        {
            Sounds.Play("bubble", place, 1f, 0.5f);
            for (int i = 0; i < 4 + broods; i++)
            {
                young.Add(Jellyling.Create(transform.parent, place + Random.insideUnitCircle * 4f + Vector2.down * 4f, Vitals));
                yield return new WaitForSeconds(0.18f);
            }
        }

        protected override IEnumerator Die()
        {
            isLive = false;
            Calm();
            spent = 1f;
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                charge = Random.value * (1f - t / 2.2f) * 2f;
                velocity = Vector2.down * 4f;
                if (Random.value < Time.deltaTime * 8f)
                {
                    Vector2 at = place + Random.insideUnitCircle * 7f;
                    Splash.Flash(at, Storm, 6f, 20f, 0.3f);
                    Sounds.Play("zap", at, 0.6f, Random.Range(0.6f, 1.4f));
                }
                yield return null;
            }
            Splash.Debris(place, new Color(0.45f, 0.55f, 0.82f), 26, 12f, 1.6f);
            Splash.Flash(place, Storm, 16f, 60f, 1.2f);
            Splash.Ring(place, 26f, Storm, 1.1f, 0.9f);
            Sounds.Play("explosion", place);
            Shake.Add(1f);
        }

        // ---- Moving and looks ----

        void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            velocity *= Mathf.Exp(-1.1f * deltaTime);
            // Keeps its distance from the rock, softly.
            float room = Map.Distance(place);
            if (room < 9.5f) velocity += Map.AwayFromRock(place) * ((9.5f - room) * 6f * deltaTime);
            if (!IsAwake) velocity += (Map.NearestOpen(Lair + Vector2.up * 8f, 8f) + Vector2.up * Mathf.Sin(Time.time * 0.6f) * 2f - place) * (0.5f * deltaTime);
            place += velocity * deltaTime;
            pulse += deltaTime * (2.2f + velocity.magnitude * 0.25f);
            transform.position = place;

            foreach (Tentacle tentacle in tentacles) Swing(tentacle, deltaTime);
            if (isLive) Electrocute();
        }

        void Swing(Tentacle tentacle, float deltaTime)
        {
            const float link = TentacleLength / (Joints - 1);
            for (int i = 1; i < Joints; i++)
            {
                Vector2 moved = (tentacle.Now[i] - tentacle.Before[i]) * 0.965f;
                tentacle.Before[i] = tentacle.Now[i];
                float wave = Mathf.Sin(Time.time * 1.4f + tentacle.Phase - i * 0.5f) * 5f;
                tentacle.Now[i] += moved + new Vector2(wave, -9f) * (deltaTime * deltaTime);
            }
            tentacle.Now[0] = RootOf(tentacle);
            for (int pass = 0; pass < 6; pass++)
            for (int i = 1; i < Joints; i++)
            {
                Vector2 between = tentacle.Now[i] - tentacle.Now[i - 1];
                float length = Mathf.Max(between.magnitude, 0.001f);
                Vector2 fix = between * ((length - link) / length);
                if (i == 1) tentacle.Now[1] -= fix;
                else
                {
                    tentacle.Now[i] -= fix * 0.5f;
                    tentacle.Now[i - 1] += fix * 0.5f;
                }
            }
        }

        void Electrocute()
        {
            for (int v = Vitals.Active.Count - 1; v >= 0; v--)
            {
                if (v >= Vitals.Active.Count) continue;
                Vitals other = Vitals.Active[v];
                if (other.IsDead || !Vitals.AreEnemies(Side.Monsters, other.Side)) continue;
                if (!Touches(other)) continue;
                // A steady current for the small, one jolt for the player.
                other.TakeHit(other == Colony.LeaderVitals ? 1f : 3.5f * Time.fixedDeltaTime, Vitals, place);
            }
        }

        bool Touches(Vitals other)
        {
            if (Mathf.Abs(other.Position.x - place.x) > 18f) return false;
            float reach = TouchRadius + other.Radius * 0.6f;
            foreach (Tentacle tentacle in tentacles)
                for (int i = 1; i < Joints; i++)
                    if ((tentacle.Now[i] - other.Position).sqrMagnitude < reach * reach) return true;
            return false;
        }

        void LateUpdate()
        {
            float squeeze = Mathf.Sin(pulse) * 0.09f;
            bell.localScale = new Vector3(Size * (1f - squeeze), Size * (1f + squeeze), 1f);
            bell.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-velocity.x * 1.6f, -16f, 16f));
            heart.transform.position = bell.TransformPoint(new Vector3(0f, -0.2f));
            heart.transform.rotation = bell.rotation;
            float light = Mathf.Lerp(1f, 0.25f, spent) + charge * 1.6f;
            heart.color = Color.Lerp(new Color(0.75f, 0.45f, 0.4f), Color.white, 1f - spent + charge * 0.5f);
            lamp.Brightness = light;
            bellPicture.color = Color.Lerp(new Color(0.62f, 0.62f, 0.72f, 0.86f), new Color(1f, 1f, 1f, 0.86f), 1f - spent * 0.7f);
            foreach (Tentacle tentacle in tentacles)
            {
                for (int i = 0; i < Joints; i++)
                {
                    Vector2 jitter = isLive && i > 0 ? Random.insideUnitCircle * 0.22f : Vector2.zero;
                    tentacle.Line.SetPosition(i, tentacle.Now[i] + jitter);
                }
                tentacle.Line.GetPropertyBlock(glow);
                glow.SetFloat(Emission, 0.12f + (isLive ? 2.6f : 0.9f) * charge);
                tentacle.Line.SetPropertyBlock(glow);
            }
        }
    }
}
