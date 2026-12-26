using LightSnack.Simulation;
using LightSnack.Water;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Draws the big fish as one bending body. The head leads, the spine follows its path, a swimming wave runs
    /// down to the tail, and turning around happens in depth, so its face passes the viewer.
    /// </summary>
    public sealed class BigFishRig : MonoBehaviour
    {
        const int JointCount = 17;
        const int SampleCount = 32;

        // Places in the original drawing, in units from its centre.
        static readonly Vector2 HeadPivot = new(1.52f, -0.10f);
        static readonly Vector2 Neck = new(1.30f, 0.12f);
        static readonly Vector2 JawHinge = RigPiece.FromPixel(369f, 311f);
        static readonly Vector2 EyeCentre = RigPiece.FromPixel(409f, 254f);
        static readonly Vector2 FinRoot = new(0.62f, -0.06f);
        static readonly Vector2 DrawnFinRoot = RigPiece.FromPixel(301f, 251f);
        const float BodyLength = 3.80f;
        // Further than this in one physics step means the fish was put somewhere else, not that it swam there.
        const float LongestStep = 2f;

        static readonly int Centres = Shader.PropertyToID("_SpineCentres");
        static readonly int Ups = Shader.PropertyToID("_SpineUps");
        static readonly int LumpInThroat = Shader.PropertyToID("_Lump");
        static readonly int Glow = Shader.PropertyToID("_Glow");
        static readonly int LookAt = Shader.PropertyToID("_Look");
        static readonly int Squint = Shader.PropertyToID("_Squint");

        [Header("Pieces")]
        [SerializeField] RigPiece skull;
        [SerializeField] RigPiece jaw;
        [SerializeField] RigPiece mouth;
        [SerializeField] RigPiece gill;
        [SerializeField] RigPiece trunk;
        [SerializeField] RigPiece fin;
        [SerializeField] Material skin;
        [SerializeField] Material bentSkin;
        [SerializeField] Material eyeGlow;
        [SerializeField] string sortingLayer = "Characters";

        [Header("Swimming")]
        [SerializeField, Tooltip("Tail beats per second at rest")] float restingBeat = 0.35f;
        [SerializeField, Tooltip("Extra beats per second for each unit per second of speed")] float beatPerSpeed = 0.13f;
        [SerializeField, Tooltip("How far the tail swings, compared to the body length")] float tailSwing = 0.062f;
        [SerializeField] float maxPitch = 38f;

        [Header("Mouth and eyes")]
        [SerializeField, Tooltip("Degrees the jaw turns up to close")] float closedJawAngle = 53f;
        [SerializeField] float eyeSize = 0.13f;
        [SerializeField] Color eyeLight = new(1f, 0.30f, 0.06f);
        [SerializeField] float eyeLightStrength = 1.6f;
        [SerializeField] float eyeLightRange = 16f;

        [Header("Collision")]
        [SerializeField] CapsuleCollider2D headCollider;

        readonly Vector4[] centres = new Vector4[SampleCount];
        readonly Vector4[] ups = new Vector4[SampleCount];
        readonly Transform[] fins = new Transform[2];
        readonly Transform[] gills = new Transform[2];
        readonly MeshRenderer[] eyes = new MeshRenderer[2];
        readonly WaterLamp[] eyeLamps = new WaterLamp[2];

        FishAgent agent;
        Rigidbody2D body;
        Spine spine;
        BodySegments segments;
        Transform head;
        Transform jawJoint;
        MeshRenderer trunkRenderer;
        MaterialPropertyBlock trunkProperties;
        MaterialPropertyBlock eyeProperties;
        Vector3 headForward = Vector3.right;
        float scale;
        float pitch;
        float beatPhase;
        float swing;
        float jawOpenness;
        float jawSpeed;
        float glow = 1f;

        /// <summary>Something swallowed, showing as a glowing lump in the body.</summary>
        public struct ThroatLump
        {
            /// <summary>From the neck (0) to the tail (1).</summary>
            public float Depth;
            /// <summary>How much wider it makes the body.</summary>
            public float Size;
            public float Glow;
        }

        public ThroatLump Lump { get; set; }

        /// <summary>0 is shut and 1 is wide open.</summary>
        public float JawTarget { get; set; }

        public bool FacesRight => headForward.x >= 0f;
        public Vector3 HeadForward => headForward;
        public Transform Head => head;
        public Spine Backbone => spine;
        public float EyeBrightness => glow;

        void Awake()
        {
            agent = GetComponent<FishAgent>();
            body = GetComponent<Rigidbody2D>();
        }

        void Start()
        {
            scale = transform.lossyScale.x;
            spine = new Spine(JointCount, BodyLength * scale);
            Build();
            segments = new BodySegments(this, headCollider, scale);
            headForward = ForwardFrom(agent.Yaw, 0f);
            spine.Reset(NeckPosition(body.position), headForward);
            segments.Place(spine);
            Pose(1f);
        }

        void OnDestroy() => segments?.Destroy();

        void Build()
        {
            int layer = SortingLayer.NameToID(sortingLayer);
            trunkRenderer = trunk.Create("Trunk", transform, Vector2.zero, bentSkin, layer, 10);
            trunkProperties = new MaterialPropertyBlock();
            trunkRenderer.GetPropertyBlock(trunkProperties);

            head = new GameObject("Head").transform;
            head.SetParent(transform, false);
            jawJoint = new GameObject("Jaw Joint").transform;
            jawJoint.SetParent(head, false);
            jawJoint.localPosition = JawHinge - HeadPivot;
            mouth.Create("Mouth", jawJoint, JawHinge, skin, layer, 11);
            skull.Create("Skull", head, HeadPivot, skin, layer, 13);
            jaw.Create("Jaw", jawJoint, JawHinge, skin, layer, 14);

            Mesh quad = QuadMesh();
            eyeProperties = new MaterialPropertyBlock();
            for (int side = 0; side < 2; side++)
            {
                fins[side] = fin.Create("Fin", transform, DrawnFinRoot, skin, layer, 15).transform;
                gills[side] = gill.Create("Gill", head, HeadPivot, skin, layer, 16).transform;

                var eye = new GameObject("Eye", typeof(MeshFilter), typeof(MeshRenderer));
                eye.transform.SetParent(transform, false);
                eye.GetComponent<MeshFilter>().sharedMesh = quad;
                eyes[side] = eye.GetComponent<MeshRenderer>();
                eyes[side].sharedMaterial = eyeGlow;
                eyes[side].sortingLayerID = layer;
                eyes[side].sortingOrder = 20;
                eyeLamps[side] = eye.AddComponent<WaterLamp>();
                eyeLamps[side].Configure(eyeLight, eyeLightStrength, eyeSize * scale, eyeLightRange);
            }
        }

        void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            Vector2 velocity = body.linearVelocity;
            float speed = velocity.magnitude;

            Vector2 aim = agent.Phase is HuntPhase.WindUp ? agent.Wanted : velocity;
            float wantedPitch = aim.sqrMagnitude > 0.01f
                ? Mathf.Atan2(aim.y, Mathf.Abs(aim.x) + 0.5f) * Mathf.Rad2Deg * Mathf.Clamp01(aim.magnitude / 1.5f)
                : 0f;
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(wantedPitch, -maxPitch, maxPitch), 1f - Mathf.Exp(-4f * deltaTime));

            beatPhase += 2f * Mathf.PI * (restingBeat + beatPerSpeed * speed) * deltaTime;
            swing = Mathf.Lerp(swing, Mathf.Lerp(0.45f, 1f, speed / 6f), 1f - Mathf.Exp(-3f * deltaTime));

            // The head sways against the tail, like in any swimming fish.
            headForward = ForwardFrom(agent.Yaw, pitch + Mathf.Sin(beatPhase + 1.2f) * 2.5f * swing);
            float3 neck = NeckPosition(body.position);
            if (math.distance(neck, spine.Joints[0]) > LongestStep)
            {
                // Sweeping the solid body across the gap would bat away everything in between.
                spine.Reset(neck, headForward);
                segments.Place(spine);
            }
            else
            {
                spine.Follow(neck, headForward, maxBend: 0.5f, stiffness: 16f, deltaTime);
                segments.Move(spine, Wave, headForward, pitch);
            }
            WaterSimulation.AddWake(body.position, velocity, 0.45f * scale);

            float closing = JawTarget < jawOpenness ? 0.05f : 0.16f;
            jawOpenness = Mathf.SmoothDamp(jawOpenness, JawTarget, ref jawSpeed, closing, Mathf.Infinity, deltaTime);
        }

        void LateUpdate()
        {
            UpdateGlow();
            Pose(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
        }

        void UpdateGlow()
        {
            float target = agent.Phase switch
            {
                HuntPhase.Stalk => 1.7f,
                HuntPhase.WindUp => 3.2f + 0.7f * Mathf.Sin(Time.time * 22f),
                HuntPhase.Lunge => 3.6f,
                _ => 1f,
            };
            glow = Mathf.Lerp(glow, target, 1f - Mathf.Exp(-7f * Time.deltaTime));
        }

        void Pose(float stepFraction)
        {
            Vector3 up = UpFrom(headForward);
            head.rotation = Quaternion.LookRotation(Vector3.Cross(headForward, up), up);
            float breathing = 0.03f * Mathf.Sin(Time.time * 1.6f);
            jawJoint.localRotation = Quaternion.Euler(0f, 0f, closedJawAngle * (1f - Mathf.Clamp01(jawOpenness + breathing)));

            PoseTrunk(stepFraction);
            PoseSides(stepFraction);
        }

        void PoseTrunk(float stepFraction)
        {
            float spacing = spine.Length / (SampleCount - 1);
            for (int i = 0; i < SampleCount; i++)
            {
                float distance = spacing * i;
                float3 straight = spine.Sample(distance, stepFraction);
                float3 behind = spine.Sample(math.min(distance + 0.02f * spine.Length, spine.Length), stepFraction);
                float3 before = spine.Sample(math.max(distance - 0.02f * spine.Length, 0f), stepFraction);
                centres[i] = (Vector3)straight + UpFrom(((Vector3)(before - behind)).normalized) * Wave(distance);
            }
            for (int i = 0; i < SampleCount; i++)
            {
                Vector3 forward = centres[Mathf.Max(i - 1, 0)] - centres[Mathf.Min(i + 1, SampleCount - 1)];
                ups[i] = UpFrom(forward.normalized);
            }
            trunkProperties.SetVectorArray(Centres, centres);
            trunkProperties.SetVectorArray(Ups, ups);
            trunkProperties.SetVector(LumpInThroat, new Vector4(Lump.Depth, Lump.Size, Lump.Glow, 0f));
            trunkRenderer.SetPropertyBlock(trunkProperties);
        }

        /// <summary>Where a place in the drawing of the head is now.</summary>
        public Vector2 PlaceInHead(Vector2 drawn) => head.TransformPoint(drawn - HeadPivot);

        /// <summary>The middle of the body, from the neck (0) to the tail (1), as it was last drawn.</summary>
        public Vector2 PlaceInBody(float fraction)
        {
            float sample = Mathf.Clamp01(fraction) * (SampleCount - 1);
            int i = Mathf.Min((int)sample, SampleCount - 2);
            return Vector2.Lerp(centres[i], centres[i + 1], sample - i);
        }

        void PoseSides(float stepFraction)
        {
            int finSample = Mathf.RoundToInt((Neck.x - FinRoot.x) / BodyLength * (SampleCount - 1));
            Vector3 finUp = ups[finSample];
            Vector3 finForward = ((Vector3)(centres[finSample - 1] - centres[finSample + 1])).normalized;
            Vector3 finAcross = Vector3.Cross(finForward, finUp);
            float flap = Mathf.Sin(beatPhase * 1.3f) * 16f * swing;

            for (int side = 0; side < 2; side++)
            {
                float outward = side == 0 ? -1f : 1f;
                fins[side].SetPositionAndRotation(
                    (Vector3)centres[finSample] + (finUp * (FinRoot.y - Neck.y) + finAcross * (outward * 0.15f)) * scale,
                    Quaternion.LookRotation(finAcross, finUp) * Quaternion.Euler(0f, outward * 28f, flap - 6f));
                gills[side].localPosition = new Vector3(0f, 0f, outward * 0.33f);
                gills[side].localRotation = Quaternion.Euler(0f, outward * 5f * Mathf.Sin(Time.time * 1.6f), 0f);
                PoseEye(side, outward);
            }
        }

        void PoseEye(int side, float outward)
        {
            Vector2 place = EyeCentre - HeadPivot;
            Vector3 position = head.TransformPoint(new Vector3(place.x, place.y, outward * 0.25f));
            // An eye shows on the near side of the head, and both show when the fish looks at the viewer.
            float facing = -(head.forward.z * outward) - 0.55f * headForward.z;
            float visible = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.15f, 0.35f, facing));
            eyes[side].enabled = visible > 0.01f;
            eyeLamps[side].Brightness = glow * visible;
            if (!eyes[side].enabled) return;

            Transform eye = eyes[side].transform;
            eye.position = position;
            float mirror = headForward.x >= 0f ? 1f : -1f;
            eye.rotation = Quaternion.Euler(0f, 0f, pitch * mirror);
            eye.localScale = new Vector3(mirror, 1f, 1f) * (eyeSize * 10f);
            Vector2 look = agent.Wanted.normalized * 0.35f;
            eyeProperties.SetFloat(Glow, glow * visible);
            eyeProperties.SetFloat(Squint, agent.Phase is HuntPhase.Prowl or HuntPhase.Recover ? 0.30f : 0.12f);
            eyeProperties.SetVector(LookAt, new Vector4(look.x * mirror, look.y, 0f, 0f));
            eyes[side].SetPropertyBlock(eyeProperties);
        }

        /// <summary>The swimming wave: it runs backwards and grows towards the tail.</summary>
        float Wave(float distance)
        {
            float t = distance / spine.Length;
            float reach = Mathf.Lerp(0f, 1f, Mathf.Clamp01(t * 4f)) * (0.12f + 0.88f * t * t);
            return Mathf.Sin(beatPhase - t * 2f * Mathf.PI * 0.95f) * reach * tailSwing * swing * spine.Length;
        }

        float3 NeckPosition(Vector2 headPosition)
        {
            Vector2 offset = (Neck - HeadPivot) * scale;
            return new Vector3(headPosition.x, headPosition.y, 0f) + headForward * offset.x + UpFrom(headForward) * offset.y;
        }

        static Vector3 ForwardFrom(float yaw, float pitchDegrees)
        {
            math.sincos(math.radians(pitchDegrees), out float rise, out float level);
            return new Vector3(Mathf.Cos(yaw) * level, rise, -Mathf.Sin(yaw) * level);
        }

        static Vector3 UpFrom(Vector3 forward) => (Vector3.up - forward * forward.y).normalized;

        static Mesh QuadMesh() => new()
        {
            name = "Eye",
            vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 1f), new Vector3(1f, 1f), new Vector3(1f, -1f) },
            uv = new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
    }
}
