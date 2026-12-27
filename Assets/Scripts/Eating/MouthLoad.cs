using System.Collections.Generic;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack
{
    /// <summary>The bones between the player's lips: of what it ate, and loose ones that it picked up.</summary>
    public sealed class MouthLoad
    {
        /// <summary>How much of the player's own speed goes into what it spits.</summary>
        public const float CarriedSpeed = 0.4f;
        const int MostBones = 8;
        const float SuctionSpeed = 8f;

        readonly List<Skeleton> skeletons = new();
        readonly List<Held> bones = new();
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

        /// <summary>What it held may have gone with the level it came from.</summary>
        public bool IsEmpty
        {
            get
            {
                bones.RemoveAll(held => held.Thing == null);
                return skeletons.Count + bones.Count == 0;
            }
        }

        public void AddBonesOf(FishEaten fish)
        {
            if (fish.BoneTemplate != null) skeletons.Add(new Skeleton { Template = fish.BoneTemplate, Scale = fish.BoneScale });
        }

        static bool IsWithin(Spittable thing, Vector2 mouth, float reach) =>
            (thing.Position - mouth).sqrMagnitude < reach * reach && !thing.IsFlying;

        /// <summary>Draws loose bones towards the open mouth. Call every physics step.</summary>
        public static void Attract(Vector2 mouth, Vector2 mouthVelocity, float reach)
        {
            foreach (Spittable thing in Spittable.Loose)
            {
                if (!IsWithin(thing, mouth, reach)) continue;
                Vector2 pull = Vector2.ClampMagnitude((mouth - thing.Position) * 10f, SuctionSpeed) + mouthVelocity;
                thing.Body.linearVelocity = Vector2.Lerp(thing.Body.linearVelocity, pull, 0.25f);
            }
        }

        /// <summary>Takes the closest loose bones, as many as there is room for. Returns false if there was nothing.</summary>
        public bool TryTake(Vector2 mouth, float reach, Transform lips)
        {
            near.Clear();
            foreach (Spittable thing in Spittable.Loose)
                if (IsWithin(thing, mouth, reach)) near.Add(thing);
            near.Sort((a, b) => (a.Position - mouth).sqrMagnitude.CompareTo((b.Position - mouth).sqrMagnitude));
            foreach (Spittable thing in near)
            {
                if (bones.Count >= MostBones) break;
                thing.Body.simulated = false;
                bones.Add(new Held(thing, lips));
            }
            return near.Count > 0;
        }

        /// <param name="progress">From where they lay (0) into the mouth (1).</param>
        public void SuckIn(float progress)
        {
            foreach (Held held in bones)
                if (held.Thing != null) held.Mouthful.SuckIn(progress, new Vector2(-0.5f, 0f), 0.8f);
        }

        /// <summary>Hides what was sucked in, for the mouth to show in its own way.</summary>
        public void Tuck(PlayerMouthRig rig)
        {
            foreach (Held held in bones)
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
            var sizes = new List<float>();
            foreach (Skeleton skeleton in skeletons) sizes.Add(skeleton.Scale.x);
            if (bones.Count > 0) sizes.Add(0.45f);
            rig.ShowBones(sizes);
        }

        /// <summary>Spits out everything.</summary>
        public void Launch(Shot shot, Vector2 lips, Vector2 aim, Rigidbody2D by)
        {
            foreach (Skeleton skeleton in skeletons) Launch(skeleton, lips, aim, shot, by);
            foreach (Held bone in bones) Launch(bone, lips + aim * 0.3f, Stray(aim, shot, by), shot, by);
            skeletons.Clear();
            bones.Clear();
        }

        static Vector2 Stray(Vector2 aim, Shot shot, Rigidbody2D by) =>
            by.linearVelocity * CarriedSpeed + (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-shot.Spread, shot.Spread)) * aim) * (shot.Speed * Random.Range(0.85f, 1.1f));

        static void Launch(Held held, Vector2 from, Vector2 velocity, Shot shot, Rigidbody2D by)
        {
            if (held.Thing == null) return;
            held.Mouthful.LetGo(from);
            held.Thing.Body.simulated = true;
            held.Thing.Body.position = from;
            Thrown.Launch(held.Thing.gameObject, shot, velocity, by, false);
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
