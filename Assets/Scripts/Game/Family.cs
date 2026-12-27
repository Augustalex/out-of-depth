using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// The three that the player is looking for, one in each level. Those that have been freed come along from level to
    /// level for as long as they live and nobody bites them.
    /// </summary>
    public static class Family
    {
        public readonly struct Member
        {
            public readonly string Species;
            public readonly float Size;
            public readonly Color Tint;
            public readonly Color Light;

            public Member(string species, float size, Color tint, Color light)
            {
                Species = species;
                Size = size;
                Tint = tint;
                Light = light;
            }
        }

        public const string SavedAs = "deep.family";

        static readonly Member[] members =
        {
            new("elder", 0.72f, new Color(1f, 0.78f, 0.72f), new Color(1f, 0.72f, 0.5f)),
            new("sibling", 0.52f, new Color(0.8f, 0.9f, 1f), new Color(0.7f, 0.9f, 1f)),
            new("little", 0.4f, new Color(1f, 0.92f, 0.7f), new Color(1f, 0.93f, 0.6f)),
        };

        /// <summary>One bit for each that swims with the player.</summary>
        static int along;

        public static int Count => members.Length;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => along = 0;

        public static Member Get(int number) => members[number];

        public static bool IsAlong(int number) => (along & 1 << number) != 0;

        public static int NumberAlong
        {
            get
            {
                int count = 0;
                for (int i = 0; i < members.Length; i++)
                    if (IsAlong(i)) count++;
                return count;
            }
        }

        static int NumberOf(ColonyFish fish) => System.Array.FindIndex(members, member => member.Species == fish.Species.Name);

        // ---- Between levels ----

        /// <summary>Who is with the player at the start of a level. Without a saved answer, it is everyone from the levels before.</summary>
        public static void Recall(int level)
        {
            along = 0;
            if (level == 0) return;
            int before = 0;
            for (int i = 0; i < level; i++) before |= 1 << (members.Length - 1 - i);
            along = PlayerPrefs.GetInt(SavedAs, before);
        }

        public static void Save() => PlayerPrefs.SetInt(SavedAs, along);

        public static void Forget()
        {
            along = 0;
            PlayerPrefs.DeleteKey(SavedAs);
        }

        /// <summary>Looks around for those who are alive and friends, at the end of a level.</summary>
        public static void Gather()
        {
            along = 0;
            foreach (ColonyFish fish in ColonyFish.All)
                if (fish.IsFamily && !fish.IsGone && !fish.IsAngry) along |= 1 << NumberOf(fish);
        }

        /// <summary>Puts those who came along next to the player.</summary>
        public static void Arrive(Vector2 place, Transform parent)
        {
            for (int i = 0; i < members.Length; i++)
                if (IsAlong(i)) Join(i, LevelMap.Current.NearestOpen(place + new Vector2(-2.5f - i * 1.5f, 1f - i), 1.2f), parent);
        }

        public static ColonyFish Join(int number, Vector2 place, Transform parent)
        {
            ColonyFish fish = ColonyFish.Spawn(members[number].Species, place, Life.Wild, place, 6f, parent);
            fish.Follow();
            return fish;
        }

        // ---- Quarrels ----

        /// <summary>The player bit one of them, and nobody in the family takes that well.</summary>
        public static void TurnAgainstPlayer()
        {
            bool isNew = false;
            foreach (ColonyFish fish in ColonyFish.All)
            {
                if (!fish.IsFamily || fish.IsGone || fish.IsAngry) continue;
                fish.TurnAgainstPlayer();
                isNew = true;
            }
            if (isNew) Hud.Current.Say("you bit your own family!", 3.5f, Hud.Coral);
        }

        /// <summary>After a good sleep it is forgotten.</summary>
        public static void MakePeace()
        {
            for (int i = ColonyFish.All.Count - 1; i >= 0; i--)
            {
                ColonyFish fish = ColonyFish.All[i];
                if (fish.IsAngry && !fish.IsGone) fish.Follow();
            }
        }
    }
}
