using System;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>
    /// What the others think of the player, from what they have seen it do. Good fish turn away from someone bad, and bad
    /// fish respect nobody else. Everyone starts anew in a new level.
    /// </summary>
    public sealed class Morality
    {
        const float WitnessRange = 15f;
        const float CountInterval = 0.15f;
        /// <summary>Where it becomes good or bad, and where it stops being so.</summary>
        public const float Edge = 0.35f;
        const float WayBack = 0.2f;

        /// <summary>For a worker eaten in front of one other. More witnesses make it worse.</summary>
        const float EatenBait = 0.02f, EatenGood = 0.14f, WorstMeal = 0.34f;
        const float HurtGood = 0.05f;
        /// <summary>Bad fish like to see that.</summary>
        const float GoodInFrontOfBad = 0.04f;
        const float KilledBad = 0.03f, KilledBadSeen = 0.07f, Atonement = 0.2f;
        const float HurtBad = 0.008f;
        /// <summary>For the bad: eating one of their own.</summary>
        const float KilledBadAsBad = 0.07f;
        /// <summary>For each mouthful that a follower eats.</summary>
        const float FedGood = 0.003f, FedBad = 0.008f;
        /// <summary>Hits that come so close together are one attack (seconds).</summary>
        const float AttackTime = 0.8f;

        readonly Colony colony;
        float nextCount;
        float nextAttack;

        public Morality(Colony colony) => this.colony = colony;

        /// <summary>From -1, a monster, to 1, a saint.</summary>
        public float Value { get; private set; }
        public bool IsBad { get; private set; }
        public bool IsGood { get; private set; }
        /// <summary>0 for the neutral and the good, and 1 for a monster.</summary>
        public float Fear => Mathf.Max(0f, -Value);

        /// <summary>How many can see the player right now.</summary>
        public int Witnesses { get; private set; }

        /// <summary>Something changed it, by how much, and what that was.</summary>
        public event Action<float, string> Changed;
        /// <summary>It became good, bad or neutral.</summary>
        public event Action Turned;
        /// <summary>It made up for some of what it did.</summary>
        public event Action Redeemed;
        /// <summary>Raised with the number of good fish that saw one of them get eaten.</summary>
        public event Action<int> Seen;
        /// <summary>Raised when a good fish got eaten and nobody saw it.</summary>
        public event Action Unseen;

        /// <summary>Neutral again.</summary>
        public void Forget()
        {
            Value = 0f;
            IsBad = IsGood = false;
            nextAttack = 0f;
        }

        /// <summary>Whether the light can win this kind over.</summary>
        public bool CanWin(Species species) => species.Role == Role.Family || (species.IsBad ? IsBad : !IsBad);

        /// <summary>Whether this kind won't follow someone like the player any longer.</summary>
        public bool IsShunnedBy(Species species) => species.Role != Role.Family && (species.IsBad ? IsGood : IsBad);

        public void Change(float amount, string why)
        {
            float before = Value;
            Value = Mathf.Clamp(Value + amount, -1f, 1f);
            bool wasBad = IsBad, wasGood = IsGood;
            IsBad = Value <= (IsBad ? -WayBack : -Edge);
            IsGood = Value >= (IsGood ? WayBack : Edge);
            if (!Mathf.Approximately(before, Value)) Changed?.Invoke(amount, why);
            if (wasBad != IsBad || wasGood != IsGood) Turned?.Invoke();
        }

        public void Update()
        {
            if (Time.time < nextCount) return;
            nextCount = Time.time + CountInterval;
            Witnesses = Count(isBad: false) + Count(isBad: true);
        }

        int Count(bool isBad, ColonyFish except = null)
        {
            int count = 0;
            foreach (ColonyFish fish in ColonyFish.All)
                if (fish != except && fish.Species.IsBad == isBad && Sees(fish)) count++;
            return count;
        }

        bool Sees(ColonyFish fish) =>
            fish.Species.Role is not (Role.Bait or Role.Family) && !fish.IsGone
            && Vector2.Distance(fish.Position, colony.LeaderPosition) < WitnessRange
            && LevelMap.Current.CanSee(fish.Position, colony.LeaderPosition);

        // ---- Deeds ----

        /// <summary>The player bit or shot somebody, who is still alive.</summary>
        public void OnHurt(ColonyFish victim)
        {
            if (Time.time < nextAttack || victim.IsFamily || victim.State == Life.Turned) return;
            nextAttack = Time.time + AttackTime;
            if (victim.Species.IsBad)
            {
                if (!IsBad) Change(HurtBad, "fought a bad fish");
                return;
            }
            float change = 0f;
            if (Count(isBad: false, victim) > 0) change -= HurtGood * victim.Species.Standing;
            if (Count(isBad: true) > 0) change -= GoodInFrontOfBad;
            if (change < 0f) Change(change, "hurt a good fish");
        }

        public void OnEaten(ColonyFish victim)
        {
            // Dead already, and that has been counted.
            if (!victim.IsDead) OnKilled(victim, isEaten: true);
        }

        /// <summary>The player killed or ate somebody.</summary>
        public void OnKilled(ColonyFish victim, bool isEaten = false)
        {
            // The family has its own way to be angry, and nobody blames the player for stopping someone who has turned.
            if (victim.IsFamily || victim.State == Life.Turned) return;
            int good = Count(isBad: false, victim), bad = Count(isBad: true, victim);
            string deed = isEaten ? "ate" : "killed";
            if (victim.Species.IsBad)
            {
                if (good == 0) Change(IsBad ? -KilledBadAsBad : KilledBad, $"{deed} a bad fish");
                else if (Value < 0f)
                {
                    Redeemed?.Invoke();
                    Change(Atonement, "redeemed");
                }
                else Change(KilledBadSeen, "protected the good");
                return;
            }

            // Shocked fish may flee and leave, which changes the list.
            for (int i = ColonyFish.All.Count - 1; i >= 0; i--)
            {
                ColonyFish fish = ColonyFish.All[i];
                if (fish != victim && !fish.Species.IsBad && Sees(fish)) fish.Witness(victim.Species.Standing);
            }
            // Tiny fish are eaten all the time.
            float change = victim.Species.Role == Role.Bait ? good > 0 ? -EatenBait : 0f
                : -Mathf.Min(WorstMeal, victim.Species.Standing * EatenGood * Mathf.Sqrt(good));
            if (bad > 0 && victim.Species.Role != Role.Bait) change -= GoodInFrontOfBad;
            if (change < 0f) Change(change, $"{deed} a good fish");
            if (victim.Species.Role == Role.Bait) return;
            if (good > 0) Seen?.Invoke(good);
            else Unseen?.Invoke();
        }

        /// <summary>One of the followers had a mouthful.</summary>
        public void OnFed(ColonyFish fish)
        {
            if (fish.IsFamily) return;
            if (fish.Species.IsBad) Change(-FedBad, "fed the bad ones");
            else Change(FedGood, "fed your crew");
        }
    }
}
