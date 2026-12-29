using System;
using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Teaches one thing at a time, when it is useful, and only until the player has done it once. What has been learnt
    /// is remembered between games.
    /// </summary>
    public sealed class Hints : MonoBehaviour
    {
        const string SavedAs = "deep.learnt.";
        const float Pause = 1.2f;
        static readonly string[] names =
        {
            "swim", "call", "eat", "bones", "spit", "pebbles", "witness", "bad", "home", "sprint", "dash", "berries", "stay", "hungry", "battery", "item", "dodge", "map", "crack", "browse", "dead",
        };

        sealed class Lesson
        {
            public string Name;
            public Func<bool> IsUseful;
            public Func<string> Text;
            /// <summary>What is pressed for it, which touch screens point out.</summary>
            public string Act;
            public Func<bool> IsDone;
            /// <summary>Seconds that it stays when there is nothing to do about it.</summary>
            public float Lasts = 60f;
            public bool IsLearnt;
            /// <summary>Nobody gets through a fight without it.</summary>
            public bool IsForFights => Name is "spit" or "dodge";
        }

        readonly List<Lesson> lessons = new();
        Colony colony;
        Stomach stomach;
        PlayerController player;
        PlayerMouth mouth;
        Lesson current;
        float shownFor;
        float nextAt;
        float swum;
        float sprinted;
        bool hasDodged, hasEaten, hasSpat, hasUsedMap, hasDashed, hasThrown, hasBrowsed;

        /// <summary>What the player is being taught to press right now, or null.</summary>
        public static string Teaching { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Teaching = null;

        public static void Forget()
        {
            foreach (string name in names)
                PlayerPrefs.DeleteKey(SavedAs + name);
        }

        public void Begin(Colony ofPlayer)
        {
            colony = ofPlayer;
            player = colony.Player;
            stomach = player.GetComponent<Stomach>();
            mouth = player.GetComponent<PlayerMouth>();
            mouth.Ate += food => hasEaten |= food.TryGetComponent(out ColonyFish _);
            stomach.Spat += () => hasThrown = true;
            stomach.Browsed += () => hasBrowsed |= stomach.Kinds > 1;
            var controls = player.GetComponent<DeepControls>();
            controls.Map += () => hasUsedMap = true;
            nextAt = Time.time + 2f;

            Add("swim", () => true, () => Touch($"drag on the {(TouchLayout.IsLeftHanded ? "right" : "left")} side: swim") ?? $"{Key("move")}: swim", () => swum > 12f, act: "move");
            Add("call", () => WildNearby(17f), () => Growing("shine", "the closest fish follows", "all around"), () => colony.Followers.Count > 2, act: "shine");
            Add("eat", () => colony.Followers.Count > 1 || Hunger < 0.6f, () => $"only fish keep you alive and well. hold {Key("mouth")}, then let go to bite", () => hasEaten, act: "mouth");
            Add("spit", () => mouth.IsLoaded, () => Touch(TouchLayout.ActOf("water") == "spit" ? "touch the water: spit the bones there" : "hold the teeth, drag to aim, let go to spit") ?? $"hold {Key("mouth")}, aim with the {Key("aim")}, let go to spit", () => hasSpat, act: "mouth");
            Add("item", () => stomach.Selected != null, () => Touch($"{(TouchLayout.ActOf("water") == "spit" ? "touch the water: spit" : "touch the weapon: spit")} {stomach.Selected?.Title}. or drag from the weapon to aim") ?? $"aim with the {Key("aim")}. {Key("spit")}: spit {stomach.Selected?.Title}. hold: harder", () => hasThrown, 16f, "spit");
            Add("browse", () => stomach.Kinds > 1, () => Touch("you have more than one weapon. touch the small one to take it") ?? $"{Key("browse")}: pick another weapon", () => hasBrowsed, 14f, "browse");
            Add("dead", () => MeatNearby(12f), () => "the dead are food for you, and for your meat eaters", () => false, 7f);
            Add("witness", () => colony.Morality.Fear > 0.08f, () => "good fish saw you hurt one of them. your morality sinks, unless nobody looks", () => false, 7f);
            Add("bad", () => colony.Morality.IsBad, () => "bad fish follow your light now. kill one near good fish to redeem yourself", () => !colony.Morality.IsBad, 10f);
            Add("home", () => ReefNearby(20f), () => "good fish live here. more come when some have left", () => false, 6f);
            Add("sprint", () => swum > 60f, () => Touch(TouchLayout.ActOf("push") == "sprint" ? "push the stick far out: swim faster. it makes you hungry sooner" : null) ?? $"hold {Key("sprint")}: swim faster. it makes you hungry sooner", () => sprinted > 0.8f, act: "move");
            Add("dash", () => swum > 130f, () => Touch(TouchLayout.ActOf("flick") == "dash" ? "flick the stick: a quick dash" : null) ?? $"tap {Key("sprint")}: a quick dash", () => hasDashed, 14f, "move");
            Add("berries", () => BerryPatch.Nearest(colony.LeaderPosition, 14f) != null && colony.Followers.Count > 0, () => "berries feed your followers, until they are gone. just stay near", () => false, 7f);
            Add("stay", () => swum > 90f && colony.Followers.Count > 2, () => Growing("stay", "the closest one stays here", "everyone"), () => SomeoneIs(Life.Staying), 14f, "stay");
            Add("hungry", () => SomeoneIsHungry(), () => "hungry followers leave, or worse. most eat berries, but strikers want meat", () => false, 7f);
            Add("battery", () => colony.Light.Battery < 0.25f, () => "the light charges by itself while it is off", () => false, 6f);
            Add("dodge", () => EnemyNearby(20f), () => Touch("the darting fish: dodge") ?? $"{Key("dodge")}: dodge", () => hasDodged, 14f, "dodge");
            Add("map", () => swum > 160f, () => Touch("touch the map, or pinch: see where you have been") ?? $"{Key("map")}, or zoom out: the map", () => hasUsedMap, 14f, "map");
            Add("crack", () => CrackNearby(), () => "this wall is cracked. something explosive would do", () => false, 6f);
        }

        void Add(string name, Func<bool> isUseful, Func<string> text, Func<bool> isDone, float lasts = 60f, string act = null) => lessons.Add(new Lesson
        {
            Name = name, IsUseful = isUseful, Text = text, IsDone = isDone, Lasts = lasts, Act = act, IsLearnt = PlayerPrefs.GetInt(SavedAs + name, 0) > 0,
        });

        static string Key(string act) => Controls.Name(act);
        /// <summary>The text for touch screens, or null on all others.</summary>
        static string Touch(string text) => Controls.UsesTouch ? text : null;
        float Hunger => player.GetComponent<PlayerHunger>().Hunger;

        bool WildNearby(float range)
        {
            foreach (ColonyFish fish in ColonyFish.All)
                if (fish.State == Life.Wild && Vector2.Distance(fish.Position, colony.LeaderPosition) < range) return true;
            return false;
        }

        bool EnemyNearby(float range) => Vitals.FindFoe(colony.LeaderVitals, colony.LeaderPosition, range) != null;

        bool ReefNearby(float range)
        {
            foreach (Reef reef in Reef.All)
                if (Vector2.Distance(reef.Middle, colony.LeaderPosition) < range) return true;
            return false;
        }

        bool MeatNearby(float range) => Meat.Nearest(colony.LeaderPosition, range) != null;

        static bool SomeoneIs(Life life)
        {
            foreach (ColonyFish fish in ColonyFish.All)
                if (fish.State == life) return true;
            return false;
        }

        /// <summary>For the calls that reach further the longer or deeper they are pressed.</summary>
        static string Growing(string action, string little, string much) => Controls.UsesGamepad && action == "shine"
            ? $"squeeze {Key(action)} a little: {little}. all the way: {much}"
            : $"tap {Key(action)}: {little}. hold: {much}";

        bool CrackNearby()
        {
            foreach (CrackedWall wall in CrackedWall.All)
                if (Vector2.Distance(wall.Place, colony.LeaderPosition) < wall.Radius + 8f) return true;
            return false;
        }

        bool SomeoneIsHungry()
        {
            foreach (ColonyFish fish in colony.Followers)
                if (fish.IsHungry) return true;
            return false;
        }

        bool wasLoaded;

        void OnDestroy() => Teaching = null;

        void Update()
        {
            Teaching = null;
            if (colony == null || LevelMap.Current == null || Hud.Current.IsQuiet || !Settings.HasHints || DeepGame.Current.IsWithFamily)
            {
                Hud.Current?.ShowHint(null);
                return;
            }
            swum += colony.LeaderVelocity.magnitude * Time.deltaTime;
            if (player.IsSprinting) sprinted += Time.deltaTime;
            hasDodged |= player.IsDodging;
            hasDashed |= player.IsDashing;
            hasSpat |= wasLoaded && !mouth.IsLoaded;
            wasLoaded = mouth.IsLoaded;

            // Can't wait: nothing can be eaten before the player knows this.
            Lesson spit = lessons.Find(lesson => lesson.Name == "spit");
            if (mouth.IsLoaded && !spit.IsLearnt && !hasSpat && current != spit)
            {
                current = spit;
                shownFor = 0f;
            }
            // Everything else has to wait while there is a boss to look at.
            bool isFighting = Boss.Current is { IsAwake: true };
            if (isFighting && current != null && !current.IsForFights)
            {
                Hud.Current.ShowHint(null);
                return;
            }
            if (current == null)
            {
                if (Time.time < nextAt) return;
                current = lessons.Find(lesson => (lesson.IsForFights || !isFighting) && !lesson.IsLearnt && !lesson.IsDone() && lesson.IsUseful());
                shownFor = 0f;
                return;
            }
            shownFor += Time.deltaTime;
            Teaching = current.Act;
            Hud.Current.ShowHint(current.Text());
            if (!current.IsDone() && shownFor < current.Lasts) return;
            current.IsLearnt = true;
            PlayerPrefs.SetInt(SavedAs + current.Name, 1);
            current = null;
            nextAt = Time.time + Pause;
            Hud.Current.ShowHint(null);
        }
    }
}
