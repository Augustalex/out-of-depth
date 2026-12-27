using System.Collections;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>
    /// A crab that lives in a cooking pot. It walks along the floor, strikes with its claws, jumps, and hides in the pot
    /// while the roof comes down. Its claws get stuck when they miss, and that is when to attack.
    /// </summary>
    public sealed class PotCrab : Boss
    {
        const float Size = 2.1f;
        const float Height = 6.4f;
        const float UpperLeg = 2.7f * Size;
        const float LowerLeg = 2.8f * Size;
        const float UpperArm = 2.8f * Size;
        const float LowerArm = 2.6f * Size;
        const float ArmReach = 17f;

        sealed class Leg
        {
            public Transform Upper, Lower;
            public Vector2 Hip;
            public float Spread;
            public Vector2 Foot, From, To;
            public float Step = 1f;
        }

        sealed class Arm
        {
            public Transform Upper, Lower, Claw, Finger;
            public float Side;
            public Vector2 Hand;
            public Vector2 Speed;
            public Vector2 Goal;
            public float Quickness = 6f;
            public float Gape = 0.3f;
            public bool IsBusy;
        }

        Leg[] legs;
        Arm[] arms;
        Transform body;
        Transform pot;
        Transform[] eyes;
        float x;
        float lift;
        float crouch;
        float hide;
        float shiver;
        float speed;
        float hurtShake;
        int potsHidden;

        protected override Color LairColour => new(1.6f, 1.38f, 1f);
        protected override string Title => "the pot crab";
        protected override float Health => 130f;
        protected override string Advice => hide > 0.5f ? "nothing gets through the pot. mind the stones" : "its claws are hard. wait until it has struck and is out of breath";
        protected override float Radius => 4.6f;
        protected override float WakeRange => 32f;

        protected override void Build()
        {
            x = Lair.x;
            pot = Part("item_pot", 1f, 40);
            var potPicture = pot.GetComponent<SpriteRenderer>();
            pot.localScale = Vector3.one * (13f / potPicture.sprite.bounds.size.x);
            body = Part("crab_body", Size, 50);
            eyes = new[] { Part("crab_eye", Size * 0.95f, 53), Part("crab_eye", Size * 0.95f, 53) };

            legs = new Leg[6];
            for (int i = 0; i < legs.Length; i++)
            {
                float side = i < 3 ? -1f : 1f;
                int row = i % 3;
                legs[i] = new Leg
                {
                    Hip = new Vector2(side * (2.2f + row * 1.1f), -1.6f), Spread = side * (6.2f + row * 3.6f),
                    Upper = Part("crab_limb", Size * 0.9f, 46 + row), Lower = Part("crab_leg", Size * 0.95f, 45 + row),
                };
                legs[i].Foot = legs[i].To = FootPlace(legs[i], 0f);
            }
            arms = new Arm[2];
            for (int i = 0; i < 2; i++)
            {
                arms[i] = new Arm
                {
                    Side = i == 0 ? -1f : 1f, Upper = Part("crab_limb", Size * 0.95f, 55), Lower = Part("crab_limb", Size * 0.88f, 56),
                    Claw = Part("crab_claw", Size * 0.92f, 58), Finger = Part("crab_finger", Size * 0.85f, 57),
                };
                arms[i].Hand = arms[i].Goal = Middle + new Vector2(arms[i].Side * 9f, 2f);
            }
            Vitals.Hurt += (_, _, _) => hurtShake = 1f;
            transform.position = Middle;
            Pose();
        }

        Transform Part(string picture, float size, int order)
        {
            SpriteRenderer drawn = Pictures.Add(transform, picture, transform.position, size, order);
            return drawn.transform;
        }

        float Floor(float at) => Map.FloorBelow(new Vector2(at, Lair.y + 12f)).y;
        Vector2 Middle => new(x, Floor(x) + Height - crouch + lift);

        Vector2 FootPlace(Leg leg, float ahead)
        {
            float at = Mathf.Clamp(x + leg.Spread + ahead, Lair.x - 48f, Lair.x + 48f);
            return new Vector2(at, Floor(at));
        }

        protected override void Calm()
        {
            potsHidden = 0;
            hide = crouch = lift = shiver = speed = 0f;
            x = Lair.x;
            foreach (Arm arm in arms) arm.IsBusy = false;
        }

        // ---- The fight ----

        protected override IEnumerator Fight()
        {
            yield return new WaitForSeconds(1.2f);
            while (true)
            {
                if (Rage > 0.34f && potsHidden == 0 || Rage > 0.68f && potsHidden == 1)
                {
                    potsHidden++;
                    yield return HideInPot();
                    continue;
                }
                yield return Stalk(Random.Range(0.8f, 1.5f) * Mathf.Lerp(1f, 0.6f, Rage));
                float across = Mathf.Abs(Leader.x - x);
                if (across > 20f || Rage > 0.3f && Random.value < 0.3f) yield return Jump();
                else yield return Claws();
            }
        }

        /// <summary>Sideways after the player, as crabs do.</summary>
        IEnumerator Stalk(float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float away = Leader.x - x;
                float wanted = Mathf.Abs(away) < 8f ? 0f : Mathf.Sign(away) * Mathf.Lerp(6f, 9.5f, Rage);
                speed = Mathf.MoveTowards(speed, wanted, 22f * Time.deltaTime);
                Walk();
                yield return null;
            }
        }

        void Walk()
        {
            float next = x + speed * Time.deltaTime;
            // Not into the walls or up a slope.
            if (Map.IsOpen(new Vector2(next + Mathf.Sign(speed) * 7f, Floor(next) + 7f), 1f)) x = next;
            else speed = 0f;
        }

        IEnumerator Claws()
        {
            Arm arm = Leader.x < x ? arms[0] : arms[1];
            int strikes = Rage > 0.5f ? 2 : 1;
            speed = 0f;
            for (int i = 0; i < strikes; i++)
            {
                yield return ClawStrike(arm, i == strikes - 1);
                arm = arm == arms[0] ? arms[1] : arms[0];
            }
        }

        IEnumerator ClawStrike(Arm arm, bool isLast)
        {
            arm.IsBusy = true;
            Sounds.Play("growl", Middle, 0.9f, 0.6f);
            // Draws back and opens, long enough to see it coming.
            float warning = Mathf.Lerp(0.8f, 0.55f, Rage);
            Vector2 aim = Leader - Middle;
            for (float t = 0f; t < warning; t += Time.deltaTime)
            {
                // Stops aiming just before.
                if (t < warning - 0.18f) aim = Leader - Middle;
                Vector2 back = -aim.normalized * 4f + new Vector2(arm.Side * 5f, 7f);
                arm.Goal = Middle + back + Random.insideUnitCircle * (0.35f * t / warning);
                arm.Quickness = 9f;
                arm.Gape = Mathf.Lerp(0.3f, 1.2f, t / warning);
                yield return null;
            }

            Vector2 target = Middle + Vector2.ClampMagnitude(aim * 1.15f, ArmReach);
            Vector2 from = arm.Hand;
            Sounds.Play("claw", Middle, 0.25f, 0.5f);
            const float strikeTime = 0.15f;
            Swing();
            bool hasHit = false, isStuck = false;
            for (float t = 0f; t < 1f && !isStuck; t += Time.deltaTime / strikeTime)
            {
                Vector2 next = Vector2.Lerp(from, target, t * t);
                isStuck = Map.Distance(next) < 0.3f && t > 0.4f;
                arm.Hand = arm.Goal = next;
                if (!hasHit) hasHit = Strike(next, 2.3f, 4f) > 0;
                yield return null;
            }
            arm.Gape = 0f;
            Sounds.Play(isStuck ? "crumble" : "snap", arm.Hand, 0.8f);
            if (isStuck)
            {
                Shake.Add(0.45f);
                Splash.Debris(arm.Hand, Stage.Current.Plan.Rock * 0.8f, 7, 8f, 0.8f);
            }

            // Stuck in the ground, or just out of breath.
            float rest = !isLast ? 0.2f : isStuck ? 2.8f : 2.1f;
            IsExposed = isLast;
            for (float t = 0f; t < rest; t += Time.deltaTime)
            {
                if (isStuck) arm.Goal = arm.Hand + Random.insideUnitCircle * 0.12f;
                crouch = Mathf.Lerp(crouch, isLast ? 1.6f : 0f, 6f * Time.deltaTime);
                yield return null;
            }
            IsExposed = false;
            crouch = 0f;
            arm.Quickness = 6f;
            arm.Gape = 0.3f;
            arm.IsBusy = false;
        }

        IEnumerator Jump()
        {
            speed = 0f;
            Sounds.Play("growl", Middle, 1f, 0.5f);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                crouch = Mathf.Lerp(0f, 3.4f, t / 0.7f);
                shiver = 0.12f;
                yield return null;
            }
            shiver = 0f;
            float from = x, to = Mathf.Clamp(Leader.x, Lair.x - 34f, Lair.x + 34f);
            Swing();
            float height = Mathf.Min(13f, Map.RoofAbove(Middle) is { } roof ? roof.y - Middle.y - 8f : 13f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.85f)
            {
                crouch = 0f;
                x = Mathf.Lerp(from, to, t);
                lift = Mathf.Max(0f, height) * 4f * t * (1f - t);
                if (t > 0.5f) Strike(Middle, 3.6f, 4f);
                yield return null;
            }
            lift = 0f;
            Shake.Add(0.8f);
            Sounds.Play("deep_boom", Middle);
            Vector2 ground = new(x, Floor(x) + 1f);
            Splash.Debris(ground, Stage.Current.Plan.Rock * 0.8f, 12, 9f, 1f);
            StartCoroutine(Shockwave(ground, 19f, 26f, 3f, new Color(0.95f, 0.8f, 0.6f, 0.8f)));
            IsExposed = true;
            crouch = 2.6f;
            yield return new WaitForSeconds(2f);
            crouch = 0f;
            IsExposed = false;
        }

        IEnumerator HideInPot()
        {
            speed = 0f;
            Sounds.Play("shelter", Middle);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                hide = t;
                yield return null;
            }
            hide = 1f;
            IsUntouchable = true;
            int stones = 7 + potsHidden * 3;
            for (int i = 0; i < stones; i++)
            {
                shiver = 0.35f;
                Shake.Add(0.22f);
                Sounds.Play("deep_boom", Middle, 0.5f, 1.4f);
                float at = i % 2 == 0 ? Leader.x : x + Random.Range(-36f, 36f);
                FallingStone.Drop(transform.parent, new Vector2(at, Leader.y), Vitals, i);
                yield return new WaitForSeconds(0.16f);
                shiver = 0f;
                yield return new WaitForSeconds(0.36f);
            }
            IsUntouchable = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                hide = 1f - t;
                yield return null;
            }
            hide = 0f;
            // Dizzy.
            IsExposed = true;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                crouch = 1.8f + Mathf.Sin(t * 9f) * 0.3f;
                yield return null;
            }
            crouch = 0f;
            IsExposed = false;
        }

        protected override IEnumerator Die()
        {
            foreach (Arm arm in arms) arm.IsBusy = false;
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                crouch = Mathf.Lerp(0f, 5.4f, t / 1.8f);
                shiver = 0.3f * (1f - t / 1.8f);
                if (Random.value < Time.deltaTime * 6f)
                {
                    Splash.Blood(Middle + Random.insideUnitCircle * 5f, 4f);
                    Sounds.Play("hit_heavy", Middle, 0.6f);
                }
                yield return null;
            }
            Splash.Debris(Middle, new Color(0.71f, 0.33f, 0.24f), 22, 12f, 1.6f);
            Splash.Ring(Middle, 20f, new Color(1f, 0.8f, 0.6f, 0.8f), 0.9f, 0.8f);
            Shake.Add(1f);
            // The pot stays.
            Pictures.Add(transform.parent, "item_pot", Map.FloorBelow(Middle) + Vector2.up * 1.5f, 1.15f, 99).transform.rotation = Quaternion.Euler(0f, 0f, 24f);
        }

        // ---- Looks ----

        void LateUpdate()
        {
            hurtShake = Mathf.MoveTowards(hurtShake, 0f, Time.deltaTime * 5f);
            transform.position = Middle;
            MoveLegs();
            Pose();
        }

        void MoveLegs()
        {
            bool isJumping = lift > 0.2f;
            for (int i = 0; i < legs.Length; i++)
            {
                Leg leg = legs[i];
                Vector2 wanted = FootPlace(leg, speed * 0.22f);
                if (isJumping)
                {
                    leg.Foot = Vector2.Lerp(leg.Foot, Middle + new Vector2(leg.Spread * 0.7f, -Height * 0.9f), 10f * Time.deltaTime);
                    leg.To = leg.Foot;
                    leg.Step = 1f;
                    continue;
                }
                if (leg.Step >= 1f)
                {
                    leg.Foot = leg.To;
                    // The leg next to it has to stand.
                    Leg other = legs[(i + 1) % 6];
                    if (Vector2.Distance(wanted, leg.To) > 2.6f && other.Step >= 1f)
                    {
                        (leg.From, leg.To, leg.Step) = (leg.Foot, wanted, 0f);
                    }
                    continue;
                }
                leg.Step = Mathf.Min(1f, leg.Step + Time.deltaTime / 0.17f);
                leg.Foot = Vector2.Lerp(leg.From, leg.To, leg.Step) + Vector2.up * (Mathf.Sin(leg.Step * Mathf.PI) * 2.2f);
                if (leg.Step >= 1f && IsAwake) Sounds.Play("tick", leg.Foot, 0.35f, Random.Range(0.4f, 0.6f));
            }
        }

        void Pose()
        {
            Vector2 middle = Middle + Random.insideUnitCircle * (shiver + hurtShake * 0.15f);
            float bob = Mathf.Sin(Time.time * 2.2f) * 0.25f;
            float tilt = -speed * 0.9f + Mathf.Sin(Time.time * 1.3f) * 1.5f;
            Vector2 sunk = middle + Vector2.up * (bob - hide * 2.2f);
            float shown = 1f - hide;
            body.position = sunk;
            body.rotation = Quaternion.Euler(0f, 0f, tilt);
            bool facesRight = Colony == null || Leader.x > x;
            body.localScale = new Vector3(facesRight ? Size : -Size, Size, 1f) * Mathf.Lerp(1f, 0.6f, hide);
            pot.position = middle + new Vector2(0f, 3.1f - hide * 3.6f + bob * 0.6f);
            pot.rotation = Quaternion.Euler(0f, 0f, tilt * 0.8f + (facesRight ? 9f : -9f) * shown);

            for (int i = 0; i < 2; i++)
            {
                float look = facesRight ? 1f : -1f;
                Vector2 stalk = new(look * (1.05f + i * 1.25f) * Size, (1.5f - i * 0.28f) * Size);
                eyes[i].position = sunk + stalk * Mathf.Lerp(1f, 0.3f, hide) + Vector2.up * (Mathf.Sin(Time.time * 3f + i) * 0.12f);
                eyes[i].localScale = new Vector3(look, 1f, 1f) * (Size * 0.95f * (shown > 0.5f ? 1f : 0f));
            }
            foreach (Leg leg in legs)
            {
                Vector2 hip = sunk + leg.Hip * Mathf.Lerp(1f, 0.4f, hide);
                Reach(hip, Vector2.Lerp(leg.Foot, hip + new Vector2(leg.Spread * 0.1f, -1f), hide), UpperLeg, LowerLeg, Mathf.Sign(leg.Spread), out Vector2 knee, out Vector2 foot);
                Lay(leg.Upper, hip, knee, UpperLeg, Size * 0.9f * shown);
                Lay(leg.Lower, knee, foot, LowerLeg, Size * 0.95f * shown);
            }
            foreach (Arm arm in arms) PoseArm(arm, sunk, shown);
        }

        void PoseArm(Arm arm, Vector2 middle, float shown)
        {
            if (!arm.IsBusy)
            {
                // Held up in front, like a boxer.
                float sway = Time.time * 1.7f + arm.Side;
                arm.Goal = middle + new Vector2(arm.Side * (9.5f + Mathf.Sin(sway) * 0.6f), 2.2f + Mathf.Cos(sway * 1.3f) * 0.8f);
                arm.Gape = 0.35f + 0.25f * Mathf.Sin(sway * 2f);
            }
            arm.Hand = Vector2.Lerp(arm.Hand, arm.Goal, 1f - Mathf.Exp(-arm.Quickness * Time.deltaTime));
            Vector2 shoulder = middle + new Vector2(arm.Side * 4.2f, 0.2f) * Mathf.Lerp(1f, 0.3f, 1f - shown);
            Vector2 hand = Vector2.Lerp(shoulder, arm.Hand, shown);
            Reach(shoulder, hand, UpperArm, LowerArm, -arm.Side, out Vector2 elbow, out Vector2 wrist);
            // It can't really reach that far, but nobody will notice in the middle of a strike.
            wrist = hand;
            Lay(arm.Upper, shoulder, elbow, UpperArm, Size * 0.95f * shown);
            Lay(arm.Lower, elbow, wrist, LowerArm, Size * 0.88f * shown);
            Vector2 along = wrist - elbow;
            float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            float mirror = along.x < 0f ? -1f : 1f;
            float clawSize = Size * 0.92f * shown;
            arm.Claw.SetPositionAndRotation(wrist + along.normalized * (1.6f * clawSize), Quaternion.Euler(0f, 0f, angle));
            arm.Claw.localScale = new Vector3(clawSize, clawSize * mirror, 1f);
            // The finger hinges at the lower edge of the palm.
            Vector2 hinge = arm.Claw.TransformPoint(new Vector3(0.5f, -0.45f));
            Quaternion turn = Quaternion.Euler(0f, 0f, angle - mirror * 34f * arm.Gape);
            arm.Finger.rotation = turn;
            arm.Finger.localScale = new Vector3(clawSize * 0.95f, clawSize * 0.95f * mirror, 1f);
            arm.Finger.position = hinge + (Vector2)(turn * new Vector3(1.1f, -0.1f * mirror) * clawSize);
        }

        /// <summary>Bends a limb of two pieces so that it ends at the target.</summary>
        static void Reach(Vector2 from, Vector2 target, float upper, float lower, float bendSide, out Vector2 joint, out Vector2 end)
        {
            Vector2 offset = target - from;
            float distance = Mathf.Clamp(offset.magnitude, Mathf.Abs(upper - lower) + 0.1f, upper + lower - 0.05f);
            Vector2 along = offset.normalized;
            float near = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float out_ = Mathf.Sqrt(Mathf.Max(0f, upper * upper - near * near));
            var across = new Vector2(-along.y, along.x);
            // Knees and elbows point up.
            if (across.y < 0f) across = -across;
            joint = from + along * near + across * out_;
            end = from + along * distance;
        }

        static void Lay(Transform piece, Vector2 from, Vector2 to, float length, float thickness)
        {
            Vector2 along = to - from;
            piece.SetPositionAndRotation((from + to) * 0.5f, Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg));
            // Three units long as drawn, and overlapping a little at the joints.
            piece.localScale = new Vector3((along.magnitude + 0.9f) / 3f * (thickness > 0.05f ? 1f : 0f), thickness, 1f);
        }
    }
}
