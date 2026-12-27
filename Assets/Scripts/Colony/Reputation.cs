using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>
    /// Whether the player is feared. Eating a fish that others see spreads fear; eating one in secret doesn't. The
    /// more it is feared, the earlier fish flee and the longer they take to charm. Fear fades slowly.
    /// </summary>
    public sealed class Reputation
    {
        const float WitnessRange = 15f;
        const float FadePerSecond = 1f / 260f;
        /// <summary>Fear from one worker eaten in front of one other.</summary>
        const float FearPerWitness = 0.13f;
        const float CountInterval = 0.15f;

        readonly Colony colony;
        float nextCount;

        public Reputation(Colony colony) => this.colony = colony;

        /// <summary>0 is trusted and 1 is a monster.</summary>
        public float Fear { get; private set; }

        /// <summary>How many can see the player right now.</summary>
        public int Witnesses { get; private set; }

        /// <summary>Raised with the number of fish that saw somebody get eaten.</summary>
        public event System.Action<int> Seen;
        /// <summary>Raised when somebody got eaten and nobody saw it.</summary>
        public event System.Action Unseen;

        public void Forget() => Fear = 0f;

        public void Soothe(float amount) => Fear = Mathf.Max(0f, Fear - amount);

        public void Update(float deltaTime)
        {
            Fear = Mathf.Max(0f, Fear - FadePerSecond * deltaTime);
            if (Time.time < nextCount) return;
            nextCount = Time.time + CountInterval;
            Witnesses = 0;
            foreach (ColonyFish fish in ColonyFish.All)
                if (Sees(fish)) Witnesses++;
        }

        bool Sees(ColonyFish fish) =>
            fish.Species.Side == Side.Wild && fish.Species.Role is not (Role.Bait or Role.Family) && !fish.IsGone
            && Vector2.Distance(fish.Position, colony.LeaderPosition) < WitnessRange
            && LevelMap.Current.CanSee(fish.Position, colony.LeaderPosition);

        public void OnEaten(ColonyFish victim)
        {
            // Dead already, and that was somebody else's fault.
            if (!victim.IsDead) OnKilled(victim);
        }

        /// <summary>The player killed or ate somebody.</summary>
        public void OnKilled(ColonyFish victim)
        {
            // Nobody misses a raider, and the family has its own way to be angry.
            if (victim.Species.Side != Side.Wild || victim.IsFamily) return;

            int witnesses = 0;
            // Shocked fish may flee and leave, which changes the list.
            for (int i = ColonyFish.All.Count - 1; i >= 0; i--)
            {
                ColonyFish fish = ColonyFish.All[i];
                if (fish == victim || !Sees(fish)) continue;
                witnesses++;
                fish.Witness(victim.Species.Standing);
            }
            if (witnesses == 0)
            {
                if (victim.Species.Role != Role.Bait) Unseen?.Invoke();
                return;
            }
            Fear = Mathf.Min(1f, Fear + victim.Species.Standing * FearPerWitness * Mathf.Sqrt(witnesses));
            if (victim.Species.Role != Role.Bait) Seen?.Invoke(witnesses);
        }
    }
}
