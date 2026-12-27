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
        /// <summary>Stays shut until what it holds is spat out.</summary>
        Loaded,
        /// <summary>The button is held to spit harder.</summary>
        Aiming,
        Spitting,
    }

    /// <summary>
    /// The player's mouth. Hold the button to open it and let go to bite. Food is sucked in, chewed and swallowed, and
    /// its bones are left between the lips. Loose bones can be picked up in the same way. With bones in the mouth, holding
    /// the button aims and letting go spits, and nothing else can be eaten until they are gone. Weapons take no such room:
    /// see <see cref="Stomach"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMouth : MonoBehaviour
    {
        /// <summary>How close an enemy must be for the mouth to leave followers alone.</summary>
        const float FightRange = 9f;
        /// <summary>How far beyond the lips loose bones and the dead are drawn in.</summary>
        const float Suction = 2f;
        const float SipTime = 0.16f, SipOpening = 0.55f;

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
        [SerializeField, Tooltip("Damage to an enemy that is too big to swallow")] float nipDamage = 2.5f;
        [SerializeField, Tooltip("How long it stays shut after a bite, so that quick taps are no attack (seconds)")] float restAfterBite = 0.55f;
        [SerializeField, Tooltip("The same after a meal or a spit")] float restAfterMeal = 0.25f;

        [Header("Chewing")]
        [SerializeField, Tooltip("Chews for each unit of the food's length")] float chewsPerLength = 0.9f;
        [SerializeField] int maxChews = 4;

        [Header("Spitting")]
        [SerializeField, Tooltip("Holding on this long spits as hard as it can (seconds)")] float aimTime = 0.7f;
        [SerializeField, Tooltip("How hard spitting pushes the player back")] float recoil = 2.5f;

        readonly List<Collider2D> hits = new();
        readonly List<Bite> bites = new();
        readonly MouthLoad load = new();

        Rigidbody2D body;
        PlayerController player;
        bool isHeld;
        float stateTime;
        int chews;
        int chewsDone;
        EatingSounds meal = EatingSounds.Small;
        bool isFullPower;
        float sipUntil;
        float restedAt;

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

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            player = GetComponent<PlayerController>();
        }

        /// <summary>Presses or lets go of the mouth button.</summary>
        public void SetHeld(bool held)
        {
            if (held == isHeld) return;
            isHeld = held;
            switch (State)
            {
                // Held on to too early, it opens as soon as it can.
                case MouthState.Closed when held && IsRested:
                    Enter(MouthState.Open);
                    break;
                case MouthState.Open when !held:
                    BiteDown();
                    break;
                case MouthState.Loaded when held:
                    Enter(MouthState.Aiming);
                    break;
                case MouthState.Aiming when !held:
                    Spit(Power);
                    break;
            }
        }

        bool IsRested => Time.time >= restedAt;

        /// <summary>Lets go of the button without biting or spitting.</summary>
        public void Relax()
        {
            isHeld = false;
            if (State == MouthState.Open) Enter(MouthState.Closed);
            else if (State == MouthState.Aiming) Enter(MouthState.Loaded);
        }

        /// <summary>Has bones in it, ready to be spat out.</summary>
        public bool IsLoaded => State is MouthState.Loaded or MouthState.Aiming;
        /// <summary>Not in the middle of a meal.</summary>
        public bool CanSpit => State is MouthState.Closed or MouthState.Open || IsLoaded;
        /// <summary>Where things leave it.</summary>
        public Vector2 LipsPlace => (Vector2)rig.Lips.position + Forward * 0.6f;
        /// <summary>Where nobody can see what it keeps.</summary>
        public Vector2 Throat => (Vector2)rig.Lips.position - Forward * 1.1f;
        /// <summary>Set to fill the cheeks, for spitting a weapon. From 0 to 1.</summary>
        public float Bracing { get; set; }

        /// <summary>Opens a little for a moment, to slurp something in.</summary>
        public void Sip() => sipUntil = Time.time + SipTime;

        /// <summary>How hard it would spit now, from 0 to 1. Quick at first.</summary>
        public float Power
        {
            get
            {
                if (State != MouthState.Aiming) return 0f;
                float left = 1f - Mathf.Clamp01(stateTime / aimTime);
                return 1f - left * left;
            }
        }

        /// <summary>Spits out its bones without waiting for the button.</summary>
        public void SpitBones(float power)
        {
            if (IsLoaded) Spit(power);
        }

        /// <summary>Opens up for a weapon on its way out.</summary>
        public void Cough()
        {
            Enter(MouthState.Spitting);
            squisher.TriggerSquish(FishSquisher.SquishActionType.Attack);
            // Weapons are small, regardless of the previous meal.
            sounds.PlaySpitSound(EatingSounds.Small);
        }

        /// <summary>
        /// Closes the mouth on whatever is in it. In a fight, followers crowd around the enemy, and nobody means to eat them then.
        /// </summary>
        void BiteDown()
        {
            Physics2D.OverlapCircle(MouthPosition, MouthRadius, ContactFilter2D.noFilter, hits);
            bool sparesFriends = EnemyWithin(FightRange) != null;
            bool sparesFamily = HasOtherFood();
            float longest = 0f;
            bool hasBroken = false;
            foreach (Collider2D hit in hits)
            {
                var food = hit.GetComponentInParent<Edible>();
                if (food == null || sparesFriends && food.TryGetComponent(out Vitals eaten) && eaten.Side == Side.Colony) continue;
                if (sparesFamily && IsFamily(food)) continue;
                float length = food.Length;
                if (!food.TryTake()) continue;
                if (food.BreaksWhenBitten)
                {
                    food.Finish();
                    hasBroken = true;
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
            if (!hasBroken && !Nip() && load.TryTake(MouthPosition, MouthRadius, rig.Lips))
            {
                meal = EatingSounds.Small;
                Enter(MouthState.Gulping);
                sounds.PlayGulpSound(meal);
                return;
            }
            Snap(MouthState.Closed);
            restedAt = Time.time + (hasBroken ? restAfterMeal : restAfterBite);
            sounds.PlayMouthClose();
        }

        /// <summary>Nobody means to bite the family when there is something else in the mouth.</summary>
        bool HasOtherFood()
        {
            foreach (Collider2D hit in hits)
                if (hit.GetComponentInParent<Edible>() is { } food && !IsFamily(food)) return true;
            return false;
        }

        static bool IsFamily(Edible food) => food.TryGetComponent(out ColonyFish fish) && fish.IsFamily && !fish.IsDead && !fish.IsAngry;

        /// <summary>Hurts an enemy that is too big to swallow. Returns whether there was one.</summary>
        bool Nip()
        {
            Vitals nearest = EnemyWithin(MouthRadius + 0.6f);
            if (nearest == null) return false;
            float taken = nearest.TakeHit(nipDamage * nearest.BiteBoost, GetComponent<Vitals>(), MouthPosition);
            body.linearVelocity -= Forward * recoil;
            if (taken <= 0f) return true;
            Splash.Blood(MouthPosition, nearest.IsOpening ? 3f : 1.5f);
            Sounds.Play(nearest.IsOpening ? "hit_heavy" : "hit_2", MouthPosition, 0.6f, Random.Range(0.95f, 1.2f));
            Shake.Add(nearest.IsOpening ? 0.3f : 0.15f);
            return true;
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

        /// <summary>Done with something. Holding on to the button opens up again after a moment.</summary>
        void Close()
        {
            Enter(MouthState.Closed);
            restedAt = Time.time + restAfterMeal;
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
                MouthState.Loaded or MouthState.Aiming => 0.45f,
                _ => 0f,
            };
        }

        void Update()
        {
            stateTime += Time.deltaTime;
            switch (State)
            {
                case MouthState.Gulping when stateTime >= gulpTime:
                    if (bites.Count > 0) StartChewing();
                    else HoldLoad();
                    break;
                case MouthState.Chewing when stateTime >= chewTime * (chewsDone + 1):
                    Chew();
                    break;
                case MouthState.Swallowing:
                    rig.LumpPosition = stateTime / swallowTime;
                    if (stateTime >= swallowTime) FinishSwallowing();
                    break;
                case MouthState.Loaded or MouthState.Aiming when load.IsEmpty:
                    rig.HideLoad();
                    Enter(MouthState.Closed);
                    break;
                case MouthState.Loaded when isHeld:
                    Enter(MouthState.Aiming);
                    break;
                case MouthState.Aiming:
                    Aim();
                    break;
                case MouthState.Spitting when stateTime >= spitTime:
                    Close();
                    break;
                case MouthState.Closed when isHeld && IsRested:
                    Enter(MouthState.Open);
                    break;
                case MouthState.Closed:
                    rig.Target = Time.time < sipUntil ? SipOpening : 0f;
                    rig.CheekTarget = Bracing > 0f ? Mathf.Lerp(0.3f, 1.05f, Bracing) : 0f;
                    break;
            }
        }

        void FixedUpdate()
        {
            if (!IsOpen) return;
            MouthLoad.Attract(MouthPosition, body.linearVelocity, MouthRadius + Suction);
            Carcass.Attract(MouthPosition, MouthRadius + Suction * 0.5f);
        }

        // After the fish has moved and the jaw has been posed.
        void LateUpdate()
        {
            if (State == MouthState.Gulping) load.SuckIn(Mathf.Clamp01(stateTime / gulpTime));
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
                if (bite.Food.TryGetComponent(out FishEaten fish)) load.AddBonesOf(fish);
                Ate?.Invoke(bite.Food);
                bite.Food.Finish();
            }
            bites.Clear();

            if (load.IsEmpty)
            {
                Close();
                return;
            }
            Enter(MouthState.Loaded);
            load.Show(rig);
        }

        /// <summary>Closes the lips around what was picked up.</summary>
        void HoldLoad()
        {
            load.Tuck(rig);
            Snap(MouthState.Loaded);
            rig.PuffCheeks(7f);
            Sounds.Play("tick", 0.5f, 0.9f);
        }

        /// <summary>Fills its cheeks, and shows where it would hit.</summary>
        void Aim()
        {
            float power = Power;
            // Trembles once it can't get any fuller.
            rig.CheekTarget = Mathf.Lerp(0.5f, 1.15f, power) + (power >= 1f ? 0.12f * Mathf.Sin(Time.time * 50f) : 0f);
            if (power >= 1f && !isFullPower) Sounds.Play("tick", 0.45f, 1.5f);
            isFullPower = power >= 1f;
            Shot shot = Shot.Bones(power);
            Vector2 carried = body.linearVelocity * MouthLoad.CarriedSpeed;
            Vector2 aim = SpitAim.Direction(player, rig.Lips.position, shot, carried, true);
            SpitAim.Draw(rig.Lips.position, aim * shot.Speed + carried, shot, power);
        }

        void Spit(float power)
        {
            isFullPower = false;
            Shot shot = Shot.Bones(power);
            Vector2 lips = rig.Lips.position;
            Vector2 aim = SpitAim.Direction(player, lips, shot, body.linearVelocity * MouthLoad.CarriedSpeed, true);
            LineOfFire.Fire(lips, SpitAim.EndOf(lips, aim * shot.Speed + body.linearVelocity * MouthLoad.CarriedSpeed, shot));
            load.Launch(shot, lips, aim, body);
            load.Show(rig);
            Enter(MouthState.Spitting);
            squisher.TriggerSquish(FishSquisher.SquishActionType.Attack);
            sounds.PlaySpitSound(meal);
            body.linearVelocity -= aim * (recoil * Mathf.Lerp(0.6f, 1.6f, power));
            if (power > 0.8f) Shake.Add(0.1f);
        }
    }
}
