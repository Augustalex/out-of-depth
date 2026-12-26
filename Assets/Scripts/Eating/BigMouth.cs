using System.Collections.Generic;
using LightSnack.Simulation;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// How the big fish eats the player. It sucks it in, snaps shut, chews and swallows, and the lump glows on its
    /// way down the throat. The player is too spiny to keep down and gets spat out again, unless it was its last life.
    /// </summary>
    [RequireComponent(typeof(BigFishRig), typeof(BadFishController), typeof(FishAgent))]
    [DefaultExecutionOrder(50)] // After the rig has posed the head.
    public sealed class BigMouth : MonoBehaviour
    {
        enum Step { Empty, SuckIn, Chew, Swallow, ComeUp, SpitOut, Gasp, Digest }

        const string SortingLayer = "Characters";
        const int InMouthOrder = 12;
        const int InBodyOrder = 9;

        // Places in the drawing of the fish, in pixels from the top left.
        static readonly Vector2 Gape = RigPiece.FromPixel(452f, 297f);
        static readonly Vector2 Tongue = RigPiece.FromPixel(414f, 322f);
        static readonly Vector2 ShutMouth = RigPiece.FromPixel(404f, 296f);
        static readonly Vector2 Lips = RigPiece.FromPixel(462f, 318f);

        [SerializeField, Tooltip("Its solid head")] Collider2D headCollider;
        [SerializeField, Tooltip("How far from the front of the open mouth it can catch the player")] float reach = 3.4f;

        [Header("Timing (seconds)")]
        [SerializeField] float suckTime = 0.2f;
        [SerializeField] float chewTime = 0.62f;
        [SerializeField] float swallowTime = 0.5f;
        [SerializeField] float comeUpTime = 0.32f;
        [SerializeField] float spitTime = 0.12f;
        [SerializeField, Tooltip("How long the mouth stays open after spitting")] float gaspTime = 0.35f;
        [SerializeField] float digestTime = 1.5f;

        [Header("Throat (fraction of the body length)")]
        [SerializeField] float chokeDepth = 0.24f;
        [SerializeField] float bellyDepth = 0.5f;

        [SerializeField] float spitSpeed = 17f;
        [SerializeField, Tooltip("Size of the player in the throat")] float squeezed = 0.5f;

        readonly List<Collider2D> hits = new();
        readonly List<Collider2D> playerColliders = new();

        BigFishRig rig;
        BadFishController controller;
        FishAgent agent;
        PlayerCapture prey;
        PlayerSoundController sounds;
        Vector2 caughtAt;
        Step step;
        float stepTime;
        int bitesTaken;
        float passThroughUntil;

        public bool IsFull => step != Step.Empty;

        void Awake()
        {
            rig = GetComponent<BigFishRig>();
            controller = GetComponent<BadFishController>();
            agent = GetComponent<FishAgent>();
        }

        void OnDisable()
        {
            if (prey != null) prey.Release(Vector2.zero);
            Enter(Step.Empty);
            LetPlayerTouchAgain();
        }

        void FixedUpdate()
        {
            if (playerColliders.Count > 0 && !IsFull && Time.time > passThroughUntil) LetPlayerTouchAgain();
            if (IsFull || !agent.IsAttacking || Mathf.Abs(rig.HeadForward.x) < 0.6f) return;

            Physics2D.OverlapCircle(rig.PlaceInHead(Gape), reach, ContactFilter2D.noFilter, hits);
            foreach (Collider2D hit in hits)
            {
                if (hit.isTrigger || !hit.TryGetComponent(out PlayerCapture player)) continue;
                hit.attachedRigidbody.GetAttachedColliders(playerColliders);
                if (!player.TryCatch(SortingLayer))
                {
                    playerColliders.Clear();
                    return;
                }
                Catch(player);
                return;
            }
        }

        void Catch(PlayerCapture player)
        {
            prey = player;
            sounds = player.GetComponent<PlayerSoundController>();
            caughtAt = rig.Head.InverseTransformPoint(player.transform.position);
            foreach (Collider2D part in playerColliders) Physics2D.IgnoreCollision(part, headCollider, true);
            agent.BreakOff();
            Enter(Step.SuckIn);
            sounds.PlayGulpSound(EatingSounds.Large);
        }

        void LetPlayerTouchAgain()
        {
            foreach (Collider2D part in playerColliders)
                if (part != null && headCollider != null) Physics2D.IgnoreCollision(part, headCollider, false);
            playerColliders.Clear();
        }

        void Enter(Step next)
        {
            step = next;
            stepTime = 0f;
            controller.Grip = next switch
            {
                Step.Empty => null,
                Step.SuckIn or Step.SpitOut or Step.Gasp => 1f,
                _ => 0f,
            };
        }

        void LateUpdate()
        {
            if (!IsFull) return;
            stepTime += Time.deltaTime;
            switch (step)
            {
                case Step.SuckIn: SuckIn(stepTime / suckTime); break;
                case Step.Chew: Chew(stepTime / chewTime); break;
                case Step.Swallow: Swallow(stepTime / swallowTime); break;
                case Step.ComeUp: ComeUp(stepTime / comeUpTime); break;
                case Step.SpitOut: SpitOut(stepTime / spitTime); break;
                case Step.Gasp when stepTime >= gaspTime: Enter(Step.Empty); break;
                case Step.Digest: Digest(stepTime / digestTime); break;
            }
        }

        void SuckIn(float progress)
        {
            float t = Mathf.Clamp01(progress);
            Vector3 from = rig.Head.TransformPoint(caughtAt);
            HoldInMouth(Vector2.Lerp(from, rig.PlaceInHead(Tongue), t * t), Mathf.Sin(t * 3f) * 25f);
            if (progress < 1f) return;

            Enter(Step.Chew);
            bitesTaken = 0;
            Chew(0f);
        }

        void Chew(float progress)
        {
            const int Bites = 3;
            float bite = Mathf.Clamp01(progress) * Bites;
            if (Mathf.FloorToInt(bite) >= bitesTaken && bitesTaken < Bites)
            {
                bitesTaken++;
                sounds.PlayChewSound(EatingSounds.Large);
            }
            // Between bites the jaw gives a little, and the light of the bulb shows between the teeth.
            controller.Grip = bite < 1f || progress > 0.9f ? 0f : 0.42f * Mathf.Sin(bite % 1f * Mathf.PI);
            Vector2 shake = new(Mathf.Sin(stepTime * 31f) * 0.35f, Mathf.Sin(stepTime * 43f) * 0.3f);
            Vector2 place = Vector2.Lerp(rig.PlaceInHead(Tongue), rig.PlaceInHead(ShutMouth), Mathf.Clamp01(stepTime / 0.08f));
            HoldInMouth(place + shake, Mathf.Sin(stepTime * 37f) * 16f);
            if (progress < 1f) return;

            Enter(Step.Swallow);
            sounds.PlaySwallowSound(EatingSounds.Large);
        }

        void Swallow(float progress)
        {
            HoldInThroat(chokeDepth * Mathf.SmoothStep(0f, 1f, progress), 1f);
            if (progress < 1f) return;

            if (prey.WouldDie)
            {
                Enter(Step.Digest);
                return;
            }
            prey.Wound();
            Enter(Step.ComeUp);
        }

        void ComeUp(float progress)
        {
            HoldInThroat(chokeDepth * (1f - Mathf.Clamp01(progress * progress)), 0.6f);
            // Its jaw is slower than the player is coming.
            if (progress > 0.25f) controller.Grip = 1f;
            if (progress < 1f) return;

            rig.Lump = default;
            Enter(Step.SpitOut);
            sounds.PlaySpitSound(EatingSounds.Large);
        }

        void SpitOut(float progress)
        {
            float t = Mathf.Clamp01(progress);
            HoldInMouth(Vector2.Lerp(rig.PlaceInHead(ShutMouth), rig.PlaceInHead(Lips), t * t), 0f);
            if (progress < 1f) return;

            PlayerCapture player = prey;
            prey = null;
            Enter(Step.Gasp);
            passThroughUntil = Time.time + 0.7f;
            // Rests again, so the player gets away.
            agent.BreakOff();
            player.Release((Vector2)rig.HeadForward.normalized * spitSpeed);
        }

        void Digest(float progress)
        {
            float t = Mathf.Clamp01(progress);
            HoldInThroat(Mathf.Lerp(chokeDepth, bellyDepth, Mathf.SmoothStep(0f, 1f, t)), 1f - t);
            if (progress < 1f) return;

            rig.Lump = default;
            prey.Vanish();
            prey.Wound();
            prey = null;
            Enter(Step.Empty);
        }

        void HoldInMouth(Vector2 position, float wobble) => prey.Hold(position, wobble, 1f, InMouthOrder);

        void HoldInThroat(float depth, float glow)
        {
            // From the closed mouth to the neck, and on along the spine.
            Vector2 mouth = rig.PlaceInHead(ShutMouth);
            float inNeck = Mathf.Clamp01(depth / 0.07f);
            Vector2 position = Vector2.Lerp(mouth, rig.PlaceInBody(depth), inNeck);
            prey.Hold(position, rig.HeadForward.x < 0f ? 8f : -8f, Mathf.Lerp(1f, squeezed, inNeck),
                inNeck < 0.5f ? InMouthOrder : InBodyOrder);
            rig.Lump = new BigFishRig.ThroatLump { Depth = depth, Size = 0.34f * inNeck, Glow = glow * inNeck };
        }
    }
}
