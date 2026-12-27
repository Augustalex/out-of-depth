using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Levels;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightSnack.Colonies
{
    /// <summary>
    /// What a fish becomes when it is killed: its eyes turn to crosses, it rolls over and sinks to the ground, and lies
    /// there as food until somebody has eaten it down to the bones.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Carcass : MonoBehaviour
    {
        const int PropsLayer = 6;
        const int MostAtOnce = 26;
        const float KeepsFor = 170f;
        /// <summary>Everything but red fades first.</summary>
        static readonly Color Pale = new(0.74f, 0.76f, 0.72f);
        /// <summary>Where the eye is on those that have it painted on, from the middle of the picture.</summary>
        static readonly Vector2 PaintedEye = new(0.69f, 0.08f);

        static readonly List<Carcass> all = new();

        ColonyFish fish;
        Meat meat;
        Rigidbody2D body;
        SpriteRenderer skin;
        readonly List<SpriteRenderer> drawn = new();
        float rest;
        float bonesAt;
        int holes;
        int bites;

        public Meat Meat => meat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        internal static void Make(ColonyFish fish)
        {
            var carcass = fish.gameObject.AddComponent<Carcass>();
            carcass.fish = fish;
            Species species = fish.Species;
            carcass.bites = species.BitesOfMeat;
            carcass.meat = fish.gameObject.AddComponent<Meat>().SetUp(carcass.bites, species.Nutrition, species.Radius);
            carcass.meat.Bitten += carcass.LoseABite;
            carcass.meat.Finished += carcass.LeaveBones;
            all.Add(carcass);
            if (all.Count > MostAtOnce) all[0].LeaveBones();
        }

        void OnDestroy() => all.Remove(this);

        // One frame later, when nobody is going through the lists of the living any more.
        void Start()
        {
            fish.LeaveTheLiving();
            bonesAt = Time.time + KeepsFor * Random.Range(0.85f, 1.15f);
            rest = 180f + Random.Range(-14f, 14f);

            body = GetComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.None;
            body.gravityScale = 0.13f;
            body.linearDamping = 1.5f;
            body.angularDamping = 1.2f;
            body.linearVelocity = Vector2.ClampMagnitude(body.linearVelocity, 5f);
            foreach (Collider2D part in GetComponentsInChildren<Collider2D>(true))
            {
                part.gameObject.layer = PropsLayer;
                part.excludeLayers = LayerMask.GetMask("Followers");
            }

            foreach (FlutterDriver fin in GetComponentsInChildren<FlutterDriver>(true)) fin.enabled = false;
            foreach (PupilController pupil in GetComponentsInChildren<PupilController>(true))
            {
                pupil.enabled = false;
                foreach (SpriteRenderer part in pupil.GetComponentsInChildren<SpriteRenderer>(true)) part.enabled = false;
            }
            foreach (SpriteMask mask in GetComponentsInChildren<SpriteMask>(true)) mask.enabled = false;

            Draw();
        }

        void Draw()
        {
            // Its own group, so that its wounds don't cut holes in others.
            if (!TryGetComponent(out SortingGroup group)) group = gameObject.AddComponent<SortingGroup>();
            group.sortingLayerName = "Characters";
            group.sortingOrder = 6;

            var puppet = GetComponentInChildren<AnglerPuppet>();
            if (puppet != null) puppet.Die();
            var eyes = new List<SpriteRenderer>();
            foreach (SpriteRenderer part in GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!part.enabled) continue;
                drawn.Add(part);
                part.color *= Pale;
                if (part.name == "Eye") eyes.Add(part);
                else if (part.name == "Body" && skin == null) skin = part;
            }
            if (puppet != null)
            {
                skin = puppet.Skin;
            }
            else if (eyes.Count > 0)
            {
                foreach (SpriteRenderer eye in eyes) CrossOut(eye);
            }
            else if (skin != null)
            {
                Cross(skin, PaintedEye, 0.34f);
            }
        }

        /// <summary>Draws a cross over an eye.</summary>
        public static void CrossOut(SpriteRenderer eye)
        {
            Bounds seen = Seen(eye.sprite);
            Cross(eye, seen.center, Mathf.Max(seen.size.x, seen.size.y) * 1.45f);
        }

        static void Cross(SpriteRenderer on, Vector2 place, float size)
        {
            SpriteRenderer cross = Pictures.Add(on.transform, "dead_eye", Vector2.zero, 1f, on.sortingOrder + 4, layer: on.sortingLayerName);
            cross.transform.localPosition = place;
            cross.transform.localRotation = Quaternion.identity;
            cross.transform.localScale = Vector3.one * (size / cross.sprite.bounds.size.x);
        }

        /// <summary>The part of a picture that isn't empty.</summary>
        static Bounds Seen(Sprite picture)
        {
            Vector2[] corners = picture.vertices;
            var seen = new Bounds(corners[0], Vector3.zero);
            foreach (Vector2 corner in corners) seen.Encapsulate(corner);
            return seen;
        }

        // ---- Being eaten ----

        void LoseABite(Vector2 from)
        {
            if (skin == null) return;
            Bounds seen = Seen(skin.sprite);
            if (holes == 0) ShowSkeleton(seen);
            // From the end that the first one bit, and on through the body.
            float along = (holes + 0.5f) / bites;
            float side = holes % 2 == 0 ? 1f : -1f;
            var place = new Vector2(Mathf.Lerp(seen.min.x, seen.max.x, along) + Random.Range(-0.1f, 0.1f), seen.center.y + side * seen.extents.y * 0.55f);
            Hole(place, seen.size.y * 0.8f);
            Hole(place + new Vector2(seen.size.x * 0.14f, -side * seen.extents.y * 0.75f), seen.size.y * 0.62f);
            holes++;
            body.linearVelocity += (body.position - from).normalized * 0.8f;
            body.angularVelocity += Random.Range(-50f, 50f);
        }

        void Hole(Vector2 place, float size)
        {
            var hole = new GameObject("Hole").AddComponent<SpriteMask>();
            hole.sprite = GameContent.Get<Sprite>("bite_mark");
            hole.transform.SetParent(skin.transform, false);
            hole.transform.localPosition = place;
            hole.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            hole.transform.localScale = Vector3.one * (size / hole.sprite.bounds.size.x * 1.25f);
        }

        /// <summary>It was there all the time, but only the bites show it.</summary>
        void ShowSkeleton(Bounds seen)
        {
            foreach (SpriteRenderer part in drawn)
                if (part != null) part.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            SpriteRenderer bones = Pictures.Add(skin.transform, "fish_bone_1", Vector2.zero, 1f, skin.sortingOrder - 6);
            Bounds shape = Seen(bones.sprite);
            float size = Mathf.Min(seen.size.x * 0.94f / shape.size.x, seen.size.y * 1.05f / shape.size.y);
            bones.transform.localRotation = Quaternion.identity;
            bones.transform.localScale = Vector3.one * size;
            bones.transform.localPosition = seen.center - shape.center * size;
        }

        void LeaveBones()
        {
            Splash.Bones(fish);
            all.Remove(this);
            Destroy(gameObject);
        }

        // ---- Sinking ----

        void FixedUpdate()
        {
            if (body == null || !body.simulated || LevelMap.Current == null) return;
            if (Time.time > bonesAt)
            {
                LeaveBones();
                return;
            }
            // Rolls over slowly, swaying like a leaf. On the ground it lies still.
            bool isDown = LevelMap.Current.Distance(body.position) < fish.Species.Radius * 0.5f + 0.4f;
            float wanted = Mathf.DeltaAngle(body.rotation, rest) * (isDown ? 0.5f : 1.5f);
            if (!isDown) wanted += Mathf.Sin(Time.time * 1.7f + rest) * 24f;
            body.angularVelocity = Mathf.Lerp(body.angularVelocity, Mathf.Clamp(wanted, -150f, 150f), isDown ? 0.05f : 0.08f);
            if (!isDown) body.linearVelocity += new Vector2(Mathf.Cos(Time.time * 1.7f + rest) * 1.1f * Time.fixedDeltaTime, 0f);
        }

        /// <summary>Draws the dead towards an open mouth. Call every physics step.</summary>
        public static void Attract(Vector2 mouth, float reach)
        {
            foreach (Carcass carcass in all)
            {
                if (carcass.body == null || !carcass.body.simulated) continue;
                Vector2 offset = mouth - carcass.body.position;
                if (offset.magnitude > reach + carcass.fish.Species.Radius) continue;
                carcass.body.linearVelocity = Vector2.Lerp(carcass.body.linearVelocity, Vector2.ClampMagnitude(offset * 5f, 6f), 0.12f);
            }
        }
    }
}
