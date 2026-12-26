using System;
using System.Collections.Generic;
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

        sealed class Lesson
        {
            public string Name;
            public Func<bool> IsUseful;
            public Func<string> Text;
            public Func<bool> IsDone;
            /// <summary>Seconds that it stays when there is nothing to do about it.</summary>
            public float Lasts = 60f;
            public bool IsLearnt;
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
        bool hasDodged, hasEaten, hasSpat, hasUsedMap, hasSettled, hasThrown;

        public static void Forget()
        {
            foreach (string name in new[] { "swim", "light", "eat", "bones", "sprint", "dodge", "farm", "home", "hungry", "item", "map", "witness", "guard", "crack", "hide" })
                PlayerPrefs.DeleteKey(SavedAs + name);
        }

        public void Begin(Colony ofPlayer)
        {
            colony = ofPlayer;
            player = colony.Player;
            stomach = player.GetComponent<Stomach>();
            mouth = player.GetComponent<PlayerMouth>();
            mouth.Ate += food => hasEaten |= food.TryGetComponent(out ColonyFish _);
            int held = 0;
            stomach.Changed += () =>
            {
                hasThrown |= stomach.Items.Count < held;
                held = stomach.Items.Count;
            };
            var controls = player.GetComponent<DeepControls>();
            controls.Map += () => hasUsedMap = true;
            controls.Work += () => hasSettled |= SiteInUse();
            nextAt = Time.time + 2f;

            Add("swim", () => true, () => $"{Key("move")}: swim", () => swum > 12f);
            Add("light", () => WildNearby(17f), () => $"hold {Key("shine")}: they follow the light", () => colony.Followers.Count > 0);
            Add("eat", () => colony.Followers.Count > 1 || Hunger < 0.6f, () => $"hold {Key("mouth")} to open wide. let go to bite", () => hasEaten);
            Add("bones", () => mouth.HoldsBones, () => $"{Key("mouth")}: spit out the bones", () => hasSpat);
            Add("witness", () => colony.Reputation.Fear > 0.08f, () => "they saw you eat. next time, do it when no one is looking", () => false, 6f);
            Add("sprint", () => swum > 60f, () => $"hold {Key("sprint")}: swim faster", () => sprinted > 0.8f);
            Add("farm", () => Near<Farm>() && colony.Count(Role.Worker) > 0, () => "followers can grow food here. bite open what is ripe", () => hasSettled, 9f);
            Add("home", () => Near<Nest>(), () => "two fish in a home will raise more. you can rest there too", () => false, 7f);
            Add("hungry", () => SomeoneIsHungry(), () => "hungry followers leave, or worse. give them plants or canned food", () => false, 7f);
            Add("item", () => stomach.Items.Count > 0, () => $"{Key("spit")}: spit it at someone. {Key("browse")}: pick another", () => hasThrown, 14f);
            Add("dodge", () => EnemyNearby(20f), () => $"{Key("dodge")}: dodge", () => hasDodged, 14f);
            Add("map", () => swum > 160f, () => $"{Key("map")}, or zoom out: the map", () => hasUsedMap, 14f);
            Add("crack", () => CrackNearby(), () => "this wall is cracked. something explosive would do", () => false, 6f);
            Add("guard", () => Near<Site>() && colony.Count(Role.Fighter) + colony.Count(Role.Tank) > 1 && SiteInUse(), () => "raiders will come here. leave some guards", () => false, 7f);
        }

        void Add(string name, Func<bool> isUseful, Func<string> text, Func<bool> isDone, float lasts = 60f) => lessons.Add(new Lesson
        {
            Name = name, IsUseful = isUseful, Text = text, IsDone = isDone, Lasts = lasts, IsLearnt = PlayerPrefs.GetInt(SavedAs + name, 0) > 0,
        });

        static string Key(string action) => DeepControls.Key(action);
        float Hunger => player.GetComponent<PlayerHunger>().Hunger;

        bool WildNearby(float range)
        {
            foreach (ColonyFish fish in ColonyFish.All)
                if (fish.State == Life.Wild && Vector2.Distance(fish.Position, colony.LeaderPosition) < range) return true;
            return false;
        }

        bool EnemyNearby(float range) => Vitals.FindFoe(colony.LeaderVitals, colony.LeaderPosition, range) != null;

        bool Near<T>() where T : Site
        {
            foreach (Site site in Site.All)
                if (site is T && Vector2.Distance(site.Middle, colony.LeaderPosition) < Site.Reach) return true;
            return false;
        }

        static bool SiteInUse()
        {
            foreach (Site site in Site.All)
                if (site.IsInUse) return true;
            return false;
        }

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

        bool heldBones;

        void Update()
        {
            if (colony == null || LevelMap.Current == null || Hud.Current.IsQuiet)
            {
                Hud.Current?.ShowHint(null);
                return;
            }
            swum += colony.LeaderVelocity.magnitude * Time.deltaTime;
            if (player.IsSprinting) sprinted += Time.deltaTime;
            hasDodged |= player.IsDodging;
            hasSpat |= heldBones && !mouth.HoldsBones;
            heldBones = mouth.HoldsBones;

            if (current == null)
            {
                if (Time.time < nextAt) return;
                current = lessons.Find(lesson => !lesson.IsLearnt && !lesson.IsDone() && lesson.IsUseful());
                shownFor = 0f;
                return;
            }
            shownFor += Time.deltaTime;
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
