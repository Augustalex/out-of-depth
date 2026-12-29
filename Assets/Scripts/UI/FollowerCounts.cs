using System.Collections.Generic;
using LightSnack.Colonies;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>How many of each kind follow the player, in the top right corner. Shows who came, who left and who died.</summary>
    public sealed class FollowerCounts : MonoBehaviour
    {
        const float RowHeight = 56f, Top = -236f, IconX = -112f, CountX = -62f, ChangeX = -176f, CauseX = -232f;
        /// <summary>A change stays this long, and those that come during it are added to it (seconds).</summary>
        const float LossLasts = 3.2f, GainLasts = 1.4f;

        sealed class Row
        {
            public Role Role;
            public float Y;
            public Image Glow, Icon, Cause;
            public Lettering Count, Change;
            public int Shown;
            public int Changed;
            public float Age = 99f;
            public bool HasDied;
        }

        readonly List<Row> rows = new();
        bool isFresh = true;

        public static FollowerCounts Create(Transform parent)
        {
            var counts = new GameObject("Followers", typeof(RectTransform)).AddComponent<FollowerCounts>();
            counts.transform.SetParent(parent, false);
            MapView.Stretch((RectTransform)counts.transform);
            ((RectTransform)counts.transform).pivot = Vector2.one;
            counts.Add(Role.Tank, "icon_shield");
            counts.Add(Role.Fighter, "icon_bite");
            counts.Add(Role.Worker, "icon_leaf");
            counts.Add(Role.Family, "icon_heart");
            return counts;
        }

        void Add(Role role, string icon)
        {
            float y = Top - rows.Count * RowHeight;
            var corner = Vector2.one;
            rows.Add(new Row
            {
                Role = role, Y = y,
                Glow = Hud.AddImage(transform, "dot", corner, new Vector2(CountX, y), 62f, Color.clear),
                Icon = Hud.AddImage(transform, icon, corner, new Vector2(IconX, y), 42f, Hud.Chalk),
                Cause = Hud.AddImage(transform, "icon_skull", corner, new Vector2(CauseX, y), 44f, Hud.Coral),
                Count = Hud.AddText(transform, 26f, Hud.Chalk, corner, new Vector2(CountX, y)),
                Change = Hud.AddText(transform, 34f, Hud.Coral, corner, new Vector2(ChangeX, y)),
            });
        }

        /// <summary>Tiny fish are counted with the workers.</summary>
        static Role RowOf(Role role) => role == Role.Bait ? Role.Worker : role;

        public void OnDied(ColonyFish fish) => rows.Find(row => row.Role == RowOf(fish.Species.Role)).HasDied = true;

        /// <summary>What changes while nobody sees it, such as between levels, is no news.</summary>
        public void Skip() => isFresh = true;

        /// <summary>Call every frame that they can be seen.</summary>
        public void Show(Colony colony)
        {
            foreach (Row row in rows)
            {
                int number = colony.Count(row.Role) + (row.Role == Role.Worker ? colony.Count(Role.Bait) : 0);
                if (isFresh) Forget(row);
                else if (number != row.Shown) Note(row, number - row.Shown);
                row.Shown = number;
                row.Age += Time.deltaTime;
                Draw(row);
            }
            isFresh = false;
        }

        static void Forget(Row row)
        {
            row.Age = 99f;
            row.HasDied = false;
        }

        static void Note(Row row, int change)
        {
            bool goesOn = row.Age < Lasts(row) && change < 0 == row.Changed < 0;
            row.Changed = goesOn ? row.Changed + change : change;
            if (!goesOn && change > 0) row.HasDied = false;
            row.Change.Text = row.Changed.ToString("+0;-0");
            row.Age = 0f;
        }

        static float Lasts(Row row) => row.Changed < 0 ? LossLasts : GainLasts;

        static void Draw(Row row)
        {
            bool isLoss = row.Changed < 0;
            float left = Mathf.Clamp01(1f - row.Age / Lasts(row));
            // Big at once, and then back to normal.
            float shock = left > 0f ? Mathf.Exp(-row.Age * (isLoss ? 3.2f : 7f)) : 0f;
            Color normal = row.Role == Role.Family ? Hud.Gold : Hud.Chalk;
            normal.a = row.Shown > 0 ? 1f : row.Role == Role.Family ? 0f : 0.3f;
            Color news = isLoss ? Hud.Coral : Hud.Gold;
            Color colour = Color.Lerp(normal, news, Mathf.Clamp01(left * 2.5f));
            row.Icon.color = row.Count.color = colour;
            row.Count.Text = row.Shown.ToString();

            float shake = isLoss ? Mathf.Sin(row.Age * 46f) * 9f * shock : 0f;
            row.Icon.rectTransform.anchoredPosition = new Vector2(IconX + shake, row.Y);
            row.Count.rectTransform.anchoredPosition = new Vector2(CountX + shake, row.Y);
            row.Count.rectTransform.localScale = row.Icon.rectTransform.localScale = Vector3.one * (1f + (isLoss ? 0.7f : 0.25f) * shock);
            row.Glow.color = new Color(news.r, news.g, news.b, isLoss ? 0.5f * shock : 0f);
            row.Glow.rectTransform.localScale = Vector3.one * (1f + 1.6f * (1f - shock));

            row.Change.enabled = left > 0f;
            row.Cause.enabled = left > 0f && isLoss && row.HasDied;
            if (left <= 0f)
            {
                row.HasDied = false;
                return;
            }
            news.a = Mathf.Clamp01(left * 3f);
            row.Change.color = row.Cause.color = news;
            // Sinks as it fades.
            float drop = isLoss ? -14f * (1f - news.a) : 0f;
            float pop = 1f + 0.8f * shock;
            row.Change.rectTransform.anchoredPosition = new Vector2(ChangeX, row.Y + drop);
            row.Cause.rectTransform.anchoredPosition = new Vector2(CauseX, row.Y + drop);
            row.Change.rectTransform.localScale = row.Cause.rectTransform.localScale = Vector3.one * pop;
        }
    }
}
