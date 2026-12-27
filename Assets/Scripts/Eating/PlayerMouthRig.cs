using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Draws the player's mouth: a jaw that swings open, cheeks that bulge, a lump going down the throat, and bones or a
    /// pebble sticking out between the lips. The pieces come from Tools/player_mouth_art.py.
    /// </summary>
    public sealed class PlayerMouthRig : MonoBehaviour
    {
        // Everything in the mouth is drawn in front of its inside and behind the skull, jaw and closed body.
        public const string SortingLayer = "Characters";
        public const int FoodOrder = 7;

        // Below this the drawing with closed lips looks better than the jaw.
        const float LipsMeet = 0.22f;
        const float ShutJawAngle = 38f;
        const float ShutInsideHeight = 0.4f;
        const float PebblePlace = 0.02f, PebbleSize = 0.5f;

        static readonly int Cheek = Shader.PropertyToID("_BulgeA");
        static readonly int Lump = Shader.PropertyToID("_BulgeB");

        // Places in the drawing, in pixels from the bottom left.
        static readonly Vector2 CheekPlace = new(352f, 214f);
        static readonly Vector2 Throat = new(318f, 226f);
        static readonly Vector2 Belly = new(150f, 240f);

        [SerializeField] GameObject openBody;
        [SerializeField] GameObject closedBody;
        [SerializeField, Tooltip("At the lips, pointing out of the mouth")] Transform lips;
        [SerializeField] Transform jaw;
        [SerializeField, Tooltip("Squeezed towards the upper lip as the jaw closes")] Transform inside;
        [SerializeField, Tooltip("The closed body. They share a material that can bulge")] SpriteRenderer[] bulging;
        [SerializeField, Tooltip("Shown between the lips. There can be several mouthfuls of bones")] SpriteRenderer[] bones;

        [Header("Speed (seconds)")]
        [SerializeField] float openTime = 0.05f;
        [SerializeField] float snapTime = 0.022f;

        readonly List<float> boneSizes = new();
        Material skin;
        float openness;
        float speed;
        float cheek;
        float cheekSpeed;
        float bonesOut;
        SpriteRenderer pebble;

        /// <summary>0 is shut and 1 is wide open.</summary>
        public float Target { get; set; }
        public float Openness => openness;

        /// <summary>How full the cheeks are, from 0 to 1.</summary>
        public float CheekTarget { get; set; }

        /// <summary>Where a swallowed lump is, from the throat (0) to the belly (1). Negative hides it.</summary>
        public float LumpPosition { get; set; } = -1f;
        public float LumpSize { get; set; } = 1f;

        /// <summary>At the lips. Its x axis points out of the mouth and its unit is one world unit.</summary>
        public Transform Lips => lips;

        void Awake()
        {
            skin = new Material(bulging[0].sharedMaterial);
            foreach (SpriteRenderer part in bulging) part.sharedMaterial = skin;
            pebble = Instantiate(bones[0], bones[0].transform.parent);
            pebble.name = "Pebble";
            pebble.enabled = false;
            Pose();
        }

        void OnDestroy() => Destroy(skin);

        public void ShowBones(IReadOnlyList<float> sizes)
        {
            HideLoad();
            boneSizes.AddRange(sizes);
            bonesOut = 0f;
        }

        public void ShowPebble()
        {
            HideLoad();
            pebble.sprite = GameContent.Get<Sprite>("item_pebble");
            pebble.enabled = true;
            bonesOut = 0f;
        }

        public void HideLoad()
        {
            boneSizes.Clear();
            pebble.enabled = false;
        }

        /// <summary>Kicks the cheeks out, as when biting down on something.</summary>
        public void PuffCheeks(float strength) => cheekSpeed += strength;

        void Update()
        {
            float deltaTime = Time.deltaTime;
            float time = Target < openness ? snapTime : openTime;
            openness = Mathf.SmoothDamp(openness, Target, ref speed, time, Mathf.Infinity, deltaTime);

            // A springy cheek: it overshoots a little and settles.
            for (float left = Mathf.Min(deltaTime, 0.05f); left > 0f; left -= 0.005f)
            {
                float step = Mathf.Min(left, 0.005f);
                cheekSpeed += ((CheekTarget - cheek) * 420f - cheekSpeed * 20f) * step;
                cheek += cheekSpeed * step;
            }
            bonesOut = Mathf.MoveTowards(bonesOut, 1f, deltaTime / 0.18f);
            Pose();
        }

        void Pose()
        {
            bool isOpen = openness > LipsMeet;
            openBody.SetActive(isOpen);
            closedBody.SetActive(!isOpen);
            jaw.localRotation = Quaternion.Euler(0f, 0f, ShutJawAngle * (1f - openness));
            inside.localScale = new Vector3(1f, Mathf.Lerp(ShutInsideHeight, 1f, openness), 1f);

            skin.SetVector(Cheek, Bulge(CheekPlace, 135f, 0.42f * Mathf.Clamp(cheek, -0.3f, 1.5f)));
            float lump = LumpPosition < 0f ? 0f : Mathf.Sin(Mathf.Clamp01(LumpPosition * 0.85f + 0.12f) * Mathf.PI);
            skin.SetVector(Lump, Bulge(Vector2.Lerp(Throat, Belly, LumpPosition), 110f, 0.55f * lump * LumpSize));
            PoseBones();
        }

        void PoseBones()
        {
            // Half of it shows, and it rolls about.
            pebble.transform.localPosition = new Vector3(Mathf.Lerp(-0.6f, PebblePlace, Mathf.SmoothStep(0f, 1f, bonesOut)), 0f);
            pebble.transform.localRotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(Time.time * 4f));
            pebble.transform.localScale = Vector3.one * PebbleSize;
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].enabled = i < boneSizes.Count;
                if (!bones[i].enabled) continue;

                // Tail outwards, with more of it showing the bigger the fish was.
                float size = Mathf.Clamp(boneSizes[i], 0.3f, 0.7f);
                float length = bones[i].sprite.bounds.size.x * size;
                float showing = length * 0.42f * Mathf.SmoothStep(0f, 1f, bonesOut);
                float angle = (i == 0 ? 0f : i == 1 ? 17f : -15f) + 4f * Mathf.Sin(Time.time * 5f + i * 2f);
                Quaternion turn = Quaternion.Euler(0f, 0f, angle);
                Transform bone = bones[i].transform;
                bone.localRotation = turn;
                bone.localPosition = turn * new Vector3(showing - length * 0.5f, 0f);
                bone.localScale = new Vector3(-size, size, 1f);
            }
        }

        /// <summary>Packed for the shader: centre and radius in texture coordinates, and strength.</summary>
        static Vector4 Bulge(Vector2 pixel, float radius, float strength) =>
            new(pixel.x / 500f, pixel.y / 500f, radius / 500f, strength);
    }
}
