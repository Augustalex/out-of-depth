using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>
    /// An angler like the player, put together from the same drawings, for those who aren't the player: the Warden and
    /// the family.
    /// </summary>
    public sealed class AnglerPuppet : MonoBehaviour
    {
        const float ShutJawAngle = 38f;
        /// <summary>Where it changes between the drawings. Not the same both ways, so that it never flickers.</summary>
        const float LipsPart = 0.24f, LipsMeet = 0.14f;
        /// <summary>The mouth's lining is squeezed along its slope as the jaw shuts (degrees).</summary>
        const float InsideSlope = 31f;
        const float LineSlope = 53.6f;
        const float TurnTime = 0.35f;

        Transform pivot;
        Transform closed;
        Transform open;
        Transform jaw;
        Transform inside;
        Transform bulb;
        Transform[] fins;
        Transform[] pupils;
        SpriteRenderer lids;
        SpriteRenderer shutEye;
        LineRenderer cord;
        float openness;
        bool isOpen;
        float squash;
        float squashSpeed;
        float turn = 1f;
        float beat;
        float size;
        Vector2 bulbPlace;
        Vector2 bulbSpeed;

        /// <summary>0 is shut and 1 is wide open.</summary>
        public float Mouth { get; set; }
        public bool FacesRight { get; set; } = true;
        /// <summary>Degrees, up being positive whichever way it faces.</summary>
        public float Pitch { get; set; }
        /// <summary>How fast the fins go.</summary>
        public float Effort { get; set; } = 1f;
        public Vector2 Look { get; set; }
        public WaterLamp Lamp { get; private set; }
        public SpriteRenderer BulbPicture { get; private set; }
        /// <summary>The picture of its body with the mouth shut.</summary>
        public SpriteRenderer Skin { get; private set; }
        /// <summary>Follows the head, for crowns and scars.</summary>
        public Transform Body => pivot;
        public Vector2 MouthPlace => pivot.TransformPoint(new Vector3(1.9f, -0.2f));
        public Vector2 BulbPlace => bulb.position;

        public static AnglerPuppet Create(Transform parent, float size, Color tint, Color light, int order)
        {
            var puppet = new GameObject("Angler").AddComponent<AnglerPuppet>();
            puppet.transform.SetParent(parent, false);
            puppet.transform.localScale = Vector3.one * size;
            puppet.size = size;
            puppet.Build(tint, light, order);
            return puppet;
        }

        void Build(Color tint, Color light, int order)
        {
            pivot = Group("Pivot", transform);
            closed = Group("Closed", pivot);
            open = Group("Open", pivot);
            Color soft = Color.Lerp(tint, Color.white, 0.35f);

            fins = new[]
            {
                Part("angler_fin_back", pivot, new Vector2(-1.84f, -0.31f), 1, soft).transform,
                Part("angler_fin_bottom", pivot, new Vector2(-0.75f, -0.67f), 3, soft).transform,
                Part("angler_fin_top", pivot, new Vector2(-0.44f, 0.67f), 0, soft).transform,
            };
            SpriteRenderer line = Part("angler_line", pivot, new Vector2(1.449f, 1.989f), 1, tint);
            line.transform.localScale = new Vector3(0.471f, 0.5f, 1f);
            line.transform.localRotation = Quaternion.Euler(0f, 0f, LineSlope);

            pupils = new Transform[2];
            Skin = Part("angler_body_2", closed, Vector2.zero, 2, tint);
            Part("angler_pattern_mouth_closed", closed, Vector2.zero, 3, tint);
            Part("angler_teeth_2", closed, Vector2.zero, 12, Color.white);
            pupils[0] = Eye(closed);
            lids = Part("angler_eye_3_lids", closed, Vector2.zero, 9, soft);

            inside = Group("Inside", open);
            inside.localPosition = new Vector3(-0.47f, -0.86f);
            inside.localRotation = Quaternion.Euler(0f, 0f, InsideSlope);
            Part("inside", inside, new Vector2(0.846f, 0.495f), 0, Color.white).transform.localRotation = Quaternion.Euler(0f, 0f, -InsideSlope);
            Part("skull", open, Vector2.zero, 2, tint);
            Part("angler_pattern_mouth_open", open, new Vector2(-0.055f, 0.023f), 3, tint);
            Part("teeth_upper", open, Vector2.zero, 12, Color.white);
            pupils[1] = Eye(open);
            jaw = Group("Jaw", open);
            jaw.localPosition = new Vector3(-0.47f, -0.86f);
            Part("jaw", jaw, new Vector2(0.47f, 0.86f), 4, tint);
            Part("teeth_lower", jaw, new Vector2(0.47f, 0.86f), 5, Color.white);

            BulbPicture = Pictures.Add(transform, "angler_bulb", transform.position, 1f, order + 20, "Bulb");
            BulbPicture.transform.localScale = Vector3.one * 2.4f * 0.2f * 5f * 0.42f;
            BulbPicture.color = light;
            bulb = BulbPicture.transform;
            Lamp = new GameObject("Lamp").AddComponent<WaterLamp>();
            Lamp.transform.SetParent(bulb, false);
            Lamp.Configure(light, 2f, 0.3f * size, 22f);
            cord = Splash.Ring(transform, 6, tint * 0.6f, 0.07f * size);
            cord.loop = false;
            cord.sharedMaterial = GameContent.Get<Material>("Cord");
            cord.startColor = cord.endColor = new Color(tint.r * 0.35f, tint.g * 0.35f, tint.b * 0.35f, 1f);
            cord.sortingLayerName = "Characters";
            cord.sortingOrder = order + 1;
            bulbPlace = transform.position + new Vector3(2.6f, 2f) * size;

            Transform Eye(Transform side)
            {
                SpriteRenderer eye = Part("angler_eye_3", side, Vector2.zero, 6, Color.white);
                if (side == closed) shutEye = eye;
                return Part("angler_pupil", side, new Vector2(0f, 0.486f), 7, Color.white).transform;
            }

            SpriteRenderer Part(string picture, Transform under, Vector2 place, int above, Color colour)
            {
                SpriteRenderer drawn = Pictures.Add(under, picture, Vector2.zero, 1f, order + above);
                drawn.transform.localPosition = place;
                drawn.color = colour;
                return drawn;
            }
        }

        static Transform Group(string name, Transform under)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(under, false);
            return group;
        }

        /// <summary>Squashes it for a moment, as when something hits it.</summary>
        public void Flinch(float strength) => squashSpeed += strength;

        /// <summary>Its mouth shuts, its light goes out and its eyes turn to crosses.</summary>
        public void Die()
        {
            Mouth = openness = Pitch = Effort = 0f;
            isOpen = false;
            open.gameObject.SetActive(false);
            closed.gameObject.SetActive(true);
            pupils[0].gameObject.SetActive(false);
            SetLids(false);
            Lamp.enabled = false;
            BulbPicture.color *= 0.35f;
            Carcass.CrossOut(shutEye);
        }

        void Settle(float deltaTime)
        {
            for (float left = Mathf.Min(deltaTime, 0.05f); left > 0f; left -= 0.005f)
            {
                float step = Mathf.Min(left, 0.005f);
                squashSpeed += (-squash * 500f - squashSpeed * 16f) * step;
                squash = Mathf.Clamp(squash + squashSpeed * step, -0.2f, 0.2f);
            }
        }

        public void SetLids(bool shown) => lids.enabled = shown;

        void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            openness = Mathf.MoveTowards(openness, Mouth, deltaTime * 7f);
            isOpen = openness > (isOpen ? LipsMeet : LipsPart);
            open.gameObject.SetActive(isOpen);
            closed.gameObject.SetActive(!isOpen);
            jaw.localRotation = Quaternion.Euler(0f, 0f, ShutJawAngle * (1f - openness));
            inside.localScale = new Vector3(1f, Mathf.Lerp(0.4f, 1f, openness), 1f);

            turn = Mathf.MoveTowards(turn, FacesRight ? 1f : -1f, 2f / TurnTime * deltaTime);
            float width = Mathf.Sin(turn * Mathf.PI * 0.5f);
            if (Mathf.Abs(width) < 0.08f) width = width < 0f ? -0.08f : 0.08f;
            beat += deltaTime * (2f + 5f * Effort);
            float breath = 0.025f * Mathf.Sin(Time.time * 2f);
            Settle(deltaTime);
            pivot.localScale = new Vector3(width * (1f + breath + squash), 1f - breath - squash, 1f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, Pitch * Mathf.Sign(width));
            for (int i = 0; i < fins.Length; i++)
                fins[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(beat - i * 0.8f) * (6f + 8f * Effort));

            Vector2 look = Look.sqrMagnitude > 0.01f ? Look.normalized : Vector2.zero;
            look.x *= Mathf.Sign(width);
            foreach (Transform pupil in pupils)
                pupil.localPosition = Vector3.Lerp(pupil.localPosition, new Vector3(look.x * 0.16f, 0.486f + look.y * 0.16f), 8f * deltaTime);
            Dangle(deltaTime);
        }

        /// <summary>The bulb hangs from the tip of its line and swings when the fish moves.</summary>
        void Dangle(float deltaTime)
        {
            Vector2 tip = pivot.TransformPoint(new Vector3(2.08f, 2.798f));
            float shown = Mathf.Abs(transform.lossyScale.y);
            float length = 1.15f * shown;
            for (float left = Mathf.Min(deltaTime, 0.05f); left > 0f; left -= 0.01f)
            {
                float step = Mathf.Min(left, 0.01f);
                Vector2 rest = tip + new Vector2(0.55f * Mathf.Sign(pivot.localScale.x), -0.75f) * length;
                bulbSpeed += ((rest - bulbPlace) * 60f - bulbSpeed * 5f) * step;
                bulbPlace += bulbSpeed * step;
            }
            Vector2 offset = bulbPlace - tip;
            if (offset.magnitude > length * 1.6f) bulbPlace = tip + offset.normalized * (length * 1.6f);
            bulb.position = bulbPlace;
            bulb.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(offset.x, -offset.y) * Mathf.Rad2Deg);
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                cord.SetPosition(i, Vector2.Lerp(tip, bulbPlace, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 0.12f * shown));
            }
        }
    }
}
