using System;
using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LightSnack
{
    public enum MouthState
    {
        Closed,
        Open,
        /// <summary>Food is being sucked in.</summary>
        Gulping,
        Chewing,
        /// <summary>A lump is going down the throat.</summary>
        Swallowing,
        /// <summary>Stays shut until the bones are spat out.</summary>
        FullOfBones,
        Spitting,
    }

    /// <summary>
    /// The player's mouth. Hold the button to open it and let go to bite. Food is sucked in, chewed and swallowed,
    /// and then the bones have to be spat out with a press before the mouth can open again.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMouth : MonoBehaviour
    {
        /// <summary>How close an enemy must be for the mouth to leave followers alone.</summary>
        const float FightRange = 9f;

        [SerializeField, Tooltip("Food inside this circle is caught by a bite")] CircleCollider2D mouthCollider;
        [SerializeField] PlayerMouthRig rig;
        [SerializeField] FishSquisher squisher;
        [SerializeField] PlayerSoundController sounds;

        [Header("Timing (seconds)")]
        [SerializeField] float gulpTime = 0.17f;
        [SerializeField] float chewTime = 0.21f;
        [SerializeField] float swallowTime = 0.38f;
        [SerializeField] float spitTime = 0.2f;

        [Header("Biting")]
        [SerializeField, Tooltip("Damage to an enemy that is too big to swallow")] float nipDamage = 1.5f;

        [Header("Chewing")]
        [SerializeField, Tooltip("Chews for each unit of the food's length")] float chewsPerLength = 0.9f;
        [SerializeField] int maxChews = 4;

        [Header("Spitting")]
        [SerializeField] float spitSpeed = 13f;
        [SerializeField, Tooltip("How hard spitting pushes the player back")] float recoil = 2.5f;

        // Bones fly out through the lips, so they don't touch the player at first.
        const float BoneGhostTime = 0.5f;

        readonly List<Collider2D> hits = new();
        readonly List<Bite> bites = new();
        readonly List<Bones> bones = new();
        readonly List<Collider2D> spatOut = new();
        readonly List<Collider2D> ownColliders = new();

        Rigidbody2D body;
        bool isHeld;
        float stateTime;
        int chews;
        int chewsDone;
        EatingSounds meal;
        float solidBonesTime;

        /// <summary>Raised for each thing swallowed, just before it is destroyed.</summary>
        public event Action<Edible> Ate;

        public MouthState State { get; private set; }
        public bool IsOpen => State == MouthState.Open;
        public Vector2 MouthPosition => mouthCollider.transform.TransformPoint(mouthCollider.offset);

        Vector2 Forward => ((Vector2)rig.Lips.TransformVector(Vector3.right)).normalized;

        float MouthRadius
        {
            get
            {
                Vector3 scale = mouthCollider.transform.lossyScale;
                return mouthCollider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            }
        }

        struct Bite
        {
            public Edible Food;
            public Mouthful Mouthful;
            public float Length;
        }

        struct Bones
        {
            public GameObject Template;
            public Vector3 Scale;
        }

        void Awake() => body = GetComponent<Rigidbody2D>();

        void OnDisable() => MakeSpatBonesSolid();

        /// <summary>Presses or lets go of the mouth button.</summary>
        public void SetHeld(bool held)
        {
            if (held == isHeld) return;
            isHeld = held;
            switch (State)
            {
                case MouthState.Closed when held:
                    Enter(MouthState.Open);
                    break;
                case MouthState.Open when !held:
                    BiteDown();
                    break;
                case MouthState.FullOfBones when held:
                    Spit();
                    break;
            }
        }

        /// <summary>Lets go of the button without biting.</summary>
        public void Relax()
        {
            isHeld = false;
            if (State == MouthState.Open) Enter(MouthState.Closed);
        }

        public bool HoldsBones => State == MouthState.FullOfBones;

        /// <summary>Spits out the bones it holds.</summary>
        public void SpitBones()
        {
            if (HoldsBones) Spit();
        }

        /// <summary>Coughs something up from the stomach. Returns where it leaves the lips, or null if the mouth is busy.</summary>
        public Vector2? Cough()
        {
            if (State is not (MouthState.Closed or MouthState.Open)) return null;
            Enter(MouthState.Spitting);
            squisher.TriggerSquish(FishSquisher.SquishActionType.Attack);
            // Stored items are small, regardless of the previous meal.
            sounds.PlaySpitSound(EatingSounds.Small);
            return (Vector2)rig.Lips.position + Forward * 0.6f;
        }

        /// <summary>
        /// Closes the mouth on whatever is in it. In a fight, followers crowd around the enemy, and nobody means to eat them then.
        /// </summary>
        void BiteDown()
        {
            Physics2D.OverlapCircle(MouthPosition, MouthRadius, ContactFilter2D.noFilter, hits);
            bool sparesFriends = EnemyWithin(FightRange) != null;
            float longest = 0f;
            foreach (Collider2D hit in hits)
            {
                var food = hit.GetComponentInParent<Edible>();
                if (food == null || sparesFriends && food.TryGetComponent(out Vitals eaten) && eaten.Side == Side.Colony) continue;
                float length = food.Length;
                if (!food.TryTake()) continue;
                if (food.BreaksWhenBitten)
                {
                    food.Finish();
                    continue;
                }
                // Use the species length when known so turning or puffing up doesn't change the sound.
                float size = food.TryGetComponent(out ColonyFish fish) ? fish.Species.Length : length;
                longest = Mathf.Max(longest, size);
                bites.Add(new Bite
                {
                    Food = food,
                    Length = length,
                    Mouthful = new Mouthful(food.transform, rig.Lips, PlayerMouthRig.SortingLayer, PlayerMouthRig.FoodOrder),
                });
            }
            if (bites.Count > 0)
            {
                // Keep the same size until the bones are gone, even after the food is destroyed.
                meal = EatingSounds.ForLength(longest);
                Enter(MouthState.Gulping);
                sounds.PlayGulpSound(meal);
                return;
            }
            Nip();
            Snap(MouthState.Closed);
            sounds.PlayMouthClose();
        }

        /// <summary>Hurts an enemy that is too big to swallow.</summary>
        void Nip()
        {
            Vitals nearest = EnemyWithin(MouthRadius + 0.6f);
            if (nearest == null) return;
            float taken = nearest.TakeHit(nipDamage * nearest.BiteBoost, GetComponent<Vitals>(), MouthPosition);
            body.linearVelocity -= Forward * recoil;
            if (taken <= 0f) return;
            Splash.Blood(MouthPosition, nearest.IsOpening ? 3f : 1.5f);
            Sounds.Play(nearest.IsOpening ? "hit_heavy" : "hit_2", MouthPosition, 0.6f, Random.Range(0.95f, 1.2f));
            Shake.Add(nearest.IsOpening ? 0.3f : 0.15f);
        }

        Vitals EnemyWithin(float reach)
        {
            if (Colony.Current == null || !TryGetComponent(out Vitals self)) return null;
            Vitals nearest = null;
            foreach (Vitals other in Vitals.Active)
            {
                if (other.IsDead || !Vitals.AreEnemies(self.Side, other.Side)) continue;
                float distance = other.Gap(MouthPosition);
                if (distance >= reach) continue;
                nearest = other;
                reach = distance;
            }
            return nearest;
        }

        void Snap(MouthState next)
        {
            Enter(next);
            squisher.TriggerSquish(FishSquisher.SquishActionType.Eat);
        }

        void Enter(MouthState next)
        {
            State = next;
            stateTime = 0f;
            rig.Target = next switch
            {
                MouthState.Open or MouthState.Gulping => 1f,
                MouthState.Spitting => 0.6f,
                _ => 0f,
            };
            rig.CheekTarget = next switch
            {
                MouthState.Chewing => 0.8f,
                MouthState.FullOfBones => 0.45f,
                _ => 0f,
            };
        }

        void Update()
        {
            if (spatOut.Count > 0 && Time.time > solidBonesTime) MakeSpatBonesSolid();
            stateTime += Time.deltaTime;
            switch (State)
            {
                case MouthState.Gulping when stateTime >= gulpTime:
                    StartChewing();
                    break;
                case MouthState.Chewing when stateTime >= chewTime * (chewsDone + 1):
                    Chew();
                    break;
                case MouthState.Swallowing:
                    rig.LumpPosition = stateTime / swallowTime;
                    if (stateTime >= swallowTime) FinishSwallowing();
                    break;
                case MouthState.FullOfBones when isHeld:
                    Spit();
                    break;
                case MouthState.Spitting when stateTime >= spitTime:
                    // Holding on after spitting opens up for the next bite.
                    Enter(isHeld ? MouthState.Open : MouthState.Closed);
                    break;
            }
        }

        // After the fish has moved and the jaw has been posed.
        void LateUpdate()
        {
            foreach (Bite bite in bites)
            {
                if (bite.Mouthful.IsGone) continue;
                float outside = 0.5f * bite.Length;
                if (State == MouthState.Gulping)
                {
                    bite.Mouthful.SuckIn(Mathf.Clamp01(stateTime / gulpTime), Depth(bite, 0f), 0.9f);
                }
                else if (State == MouthState.Chewing)
                {
                    // Slurped in a bit further with each chew.
                    float slurp = Mathf.SmoothStep(0f, 1f, stateTime / (chewTime * Mathf.Max(chews - 1, 1)));
                    float wiggle = Mathf.Sin(stateTime * 45f) * 9f * (1f - slurp) * Mathf.Min(1f, outside);
                    bite.Mouthful.Hold(Depth(bite, slurp), Mathf.Lerp(0.9f, 0.6f, slurp), wiggle);
                }
            }
        }

        /// <summary>Its tail sticks out at first, and it is all inside at the end.</summary>
        static Vector2 Depth(Bite bite, float slurp)
        {
            float half = 0.5f * bite.Length;
            return new Vector2(Mathf.Lerp(-0.25f * half, -Mathf.Min(half + 0.1f, 1.7f), slurp), 0.16f * slurp);
        }

        void StartChewing()
        {
            float longest = 0f;
            foreach (Bite bite in bites) longest = Mathf.Max(longest, bite.Length);
            chews = Mathf.Clamp(Mathf.CeilToInt(longest * chewsPerLength), 1, maxChews);
            chewsDone = 0;
            rig.LumpSize = Mathf.Clamp(0.45f + 0.2f * longest, 0.5f, 1.1f);
            Snap(MouthState.Chewing);
            sounds.PlayChewSound(meal);
            Bleed(1f);
        }

        void Chew()
        {
            chewsDone++;
            if (chewsDone >= chews)
            {
                StartSwallowing();
                return;
            }
            rig.PuffCheeks(9f);
            squisher.TriggerSquish(FishSquisher.SquishActionType.Eat);
            sounds.PlayChewSound(meal);
            Bleed(0.4f);
        }

        void Bleed(float amount)
        {
            foreach (Bite bite in bites)
                if (!bite.Mouthful.IsGone && bite.Food.TryGetComponent(out FishEaten fish))
                    fish.Bleed(rig.Lips.position, amount);
        }

        void StartSwallowing()
        {
            foreach (Bite bite in bites)
                if (!bite.Mouthful.IsGone) bite.Mouthful.Hide();
            Enter(MouthState.Swallowing);
            sounds.PlaySwallowSound(meal);
        }

        void FinishSwallowing()
        {
            rig.LumpPosition = -1f;
            foreach (Bite bite in bites)
            {
                if (bite.Mouthful.IsGone) continue;
                if (bite.Food.TryGetComponent(out FishEaten fish) && fish.BoneTemplate != null)
                    bones.Add(new Bones { Template = fish.BoneTemplate, Scale = fish.BoneScale });
                Ate?.Invoke(bite.Food);
                bite.Food.Finish();
            }
            bites.Clear();

            if (bones.Count == 0)
            {
                Enter(isHeld ? MouthState.Open : MouthState.Closed);
                return;
            }
            Enter(MouthState.FullOfBones);
            var sizes = new List<float>();
            foreach (Bones held in bones) sizes.Add(held.Scale.x);
            rig.ShowBones(sizes);
        }

        void Spit()
        {
            Enter(MouthState.Spitting);
            rig.HideBones();
            squisher.TriggerSquish(FishSquisher.SquishActionType.Attack);
            sounds.PlaySpitSound(meal);
            MakeSpatBonesSolid();
            body.GetAttachedColliders(ownColliders);
            foreach (Bones held in bones) Launch(held);
            bones.Clear();
            solidBonesTime = Time.time + BoneGhostTime;
            body.linearVelocity -= Forward * recoil;
        }

        void Launch(Bones held)
        {
            Vector2 forward = Forward;
            float length = held.Scale.x * 2f;
            GameObject thrown = GlobalItemSpawner.Spawn(held.Template, (Vector2)rig.Lips.position + forward * (length * 0.3f));
            if (thrown == null) return;

            // Tail first, the way they were sticking out.
            thrown.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-forward.y, -forward.x) * Mathf.Rad2Deg);
            thrown.transform.localScale = held.Scale;
            Vector2 aim = Quaternion.Euler(0f, 0f, Random.Range(-7f, 7f)) * forward;
            foreach (Rigidbody2D bone in thrown.GetComponentsInChildren<Rigidbody2D>())
            {
                bone.linearVelocity = body.linearVelocity + aim * (spitSpeed * Random.Range(0.85f, 1.1f)) + Random.insideUnitCircle;
                bone.angularVelocity = Random.Range(-160f, 160f);
                if (Colony.Current != null) bone.gameObject.AddComponent<ThrownBone>();
            }
            foreach (Collider2D bone in thrown.GetComponentsInChildren<Collider2D>())
            {
                spatOut.Add(bone);
                SetTouching(bone, false);
            }
        }

        void MakeSpatBonesSolid()
        {
            foreach (Collider2D bone in spatOut)
                if (bone != null) SetTouching(bone, true);
            spatOut.Clear();
        }

        void SetTouching(Collider2D bone, bool touches)
        {
            foreach (Collider2D own in ownColliders)
                if (own != null) Physics2D.IgnoreCollision(bone, own, !touches);
        }
    }
}
