using System.Collections.Generic;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack
{
    /// <summary>What the player holds in its mouth to spit out: bones of what it ate, and loose bones and pebbles that it picked up.</summary>
    public sealed class MouthLoad
    {
        const int MostPebbles = 3;
        const int MostBones = 8;
        const float SuctionSpeed = 8f;

        readonly List<Skeleton> skeletons = new();
        readonly List<Held> bones = new();
        readonly List<Held> pebbles = new();
        readonly List<Spittable> near = new();

        struct Skeleton
        {
            public GameObject Template;
            public Vector3 Scale;
        }

        readonly struct Held
        {
            public readonly Spittable Thing;
            public readonly Mouthful Mouthful;

            public Held(Spittable thing, Transform lips)
            {
                Thing = thing;
                Mouthful = new Mouthful(thing.transform, lips, PlayerMouthRig.SortingLayer, PlayerMouthRig.FoodOrder);
            }
        }

        public int Pebbles => pebbles.Count;
        /// <summary>Bones all go at once and first. Then the pebbles, one by one.</summary>
        public bool IsPebbleNext => skeletons.Count + bones.Count == 0;

        /// <summary>What it held may have gone with the level it came from.</summary>
        public bool IsEmpty
        {
            get
            {
                bones.RemoveAll(held => held.Thing == null);
                pebbles.RemoveAll(held => held.Thing == null);
                return skeletons.Count + bones.Count + pebbles.Count == 0;
            }
        }

        public void AddBonesOf(FishEaten fish)
        {
            if (fish.BoneTemplate != null) skeletons.Add(new Skeleton { Template = fish.BoneTemplate, Scale = fish.BoneScale });
        }

        /// <summary>Whether something loose is close enough to be picked up.</summary>
        public static bool IsAnythingAt(Vector2 mouth, float reach)
        {
            foreach (Spittable thing in Spittable.Loose)
                if (IsWithin(thing, mouth, reach)) return true;
            return false;
        }

        static bool IsWithin(Spittable thing, Vector2 mouth, float reach) =>
            (thing.Position - mouth).sqrMagnitude < reach * reach && !thing.IsFlying;

        /// <summary>Draws loose things towards the open mouth. Call every physics step.</summary>
        public static void Attract(Vector2 mouth, Vector2 mouthVelocity, float reach)
        {
            foreach (Spittable thing in Spittable.Loose)
            {
                if (!IsWithin(thing, mouth, reach)) continue;
                Vector2 pull = Vector2.ClampMagnitude((mouth - thing.Position) * 10f, SuctionSpeed) + mouthVelocity;
                thing.Body.linearVelocity = Vector2.Lerp(thing.Body.linearVelocity, pull, 0.25f);
            }
        }

        /// <summary>Takes the closest loose things, as many as there is room for. Returns false if there was nothing.</summary>
        public bool TryTake(Vector2 mouth, float reach, Transform lips)
        {
            near.Clear();
            foreach (Spittable thing in Spittable.Loose)
                if (IsWithin(thing, mouth, reach)) near.Add(thing);
            near.Sort((a, b) => (a.Position - mouth).sqrMagnitude.CompareTo((b.Position - mouth).sqrMagnitude));
            foreach (Spittable thing in near)
            {
                List<Held> kind = thing.IsPebble ? pebbles : bones;
                if (kind.Count >= (thing.IsPebble ? MostPebbles : MostBones)) continue;
                thing.Body.simulated = false;
                kind.Add(new Held(thing, lips));
            }
            return near.Count > 0;
        }

        /// <param name="progress">From where they lay (0) into the mouth (1).</param>
        public void SuckIn(float progress)
        {
            foreach (List<Held> kind in new[] { bones, pebbles })
            foreach (Held held in kind)
                if (held.Thing != null) held.Mouthful.SuckIn(progress, new Vector2(-0.5f, 0f), 0.8f);
        }

        /// <summary>Hides what was sucked in, for the mouth to show in its own way.</summary>
        public void Tuck(PlayerMouthRig rig)
        {
            foreach (List<Held> kind in new[] { bones, pebbles })
            foreach (Held held in kind)
                if (held.Thing != null) held.Mouthful.Hide();
            Show(rig);
        }

        public void Show(PlayerMouthRig rig)
        {
            if (IsEmpty)
            {
                rig.HideLoad();
                return;
            }
            if (IsPebbleNext)
            {
                rig.ShowPebble();
                return;
            }
            var sizes = new List<float>();
            foreach (Skeleton skeleton in skeletons) sizes.Add(skeleton.Scale.x);
            if (bones.Count > 0) sizes.Add(0.45f);
            rig.ShowBones(sizes);
        }

        /// <summary>Spits out all the bones, or one pebble.</summary>
        public void Launch(Shot shot, Vector2 lips, Vector2 aim, Rigidbody2D by)
        {
            if (IsPebbleNext)
            {
                Launch(pebbles[^1], lips, aim * shot.Speed + by.linearVelocity * 0.4f, shot, by);
                pebbles.RemoveAt(pebbles.Count - 1);
                return;
            }
            foreach (Skeleton skeleton in skeletons) Launch(skeleton, lips, aim, shot, by);
            foreach (Held bone in bones) Launch(bone, lips + aim * 0.3f, Stray(aim, shot, by), shot, by);
            skeletons.Clear();
            bones.Clear();
        }

        static Vector2 Stray(Vector2 aim, Shot shot, Rigidbody2D by) =>
            by.linearVelocity * 0.6f + (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-shot.Spread, shot.Spread)) * aim) * (shot.Speed * Random.Range(0.85f, 1.1f));

        static void Launch(Held held, Vector2 from, Vector2 velocity, Shot shot, Rigidbody2D by)
        {
            if (held.Thing == null) return;
            held.Mouthful.LetGo(from);
            held.Thing.Body.simulated = true;
            held.Thing.Body.position = from;
            Thrown.Launch(held.Thing.gameObject, shot, velocity, by, held.Thing.IsPebble);
        }

        static void Launch(Skeleton skeleton, Vector2 lips, Vector2 aim, Shot shot, Rigidbody2D by)
        {
            float length = skeleton.Scale.x * 2f;
            GameObject thrown = GlobalItemSpawner.Spawn(skeleton.Template, lips + aim * (length * 0.3f));
            if (thrown == null) return;
            // Tail first, the way they were sticking out.
            thrown.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-aim.y, -aim.x) * Mathf.Rad2Deg);
            thrown.transform.localScale = skeleton.Scale;
            Spittable.AddTo(thrown);
            foreach (Rigidbody2D bone in thrown.GetComponentsInChildren<Rigidbody2D>())
                Thrown.Launch(bone.gameObject, shot, Stray(aim, shot, by), by, false);
        }
    }
}
