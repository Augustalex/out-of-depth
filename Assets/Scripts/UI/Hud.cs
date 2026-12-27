using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// Everything drawn on top of the water: who is watching, who follows, what is in the stomach, thoughts, prompts,
    /// messages and the health of bosses.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Color Chalk = new(0.914f, 0.847f, 0.827f);
        static readonly Color Coral = new(0.86f, 0.42f, 0.34f);
        static readonly Color Gold = new(1f, 0.84f, 0.5f);
        static readonly Color Cool = new(0.55f, 0.85f, 1f);

        readonly List<Image> marks = new();
        readonly List<Image> slots = new();
        readonly List<Image> slotItems = new();
        const float BossBarWidth = 710f;
        const float PickUpHintRange = 5f;

        readonly Queue<(string text, Color colour)> messages = new();
        readonly Dictionary<Role, (Image icon, Lettering count)> counts = new();

        int marksUsed;
        RectTransform area;
        RectTransform bar;
        CanvasGroup barGroup;
        Image eye;
        Image fearRing;
        Lettering message;
        Lettering prompt;
        Lettering itemName;
        Lettering hint;
        string hintText;
        string goal;
        bool showsThoughts;
        float hintAge;
        Lettering bossName;
        Image bossBar;
        Image bossLoss;
        readonly Image[] bossNotches = new Image[2];
        Image bossBack;
        Lettering bossAdvice;
        float bossPart;
        float bossLossPart;
        float bossLossWaits;
        Image shade;
        float messageAge = 99f;
        float messageTime;
        float itemNameUntil;
        float eyeShock;
        string promptText;
        Vector2 promptPlace;

        public static Hud Current { get; private set; }
        /// <summary>The guard of the exit, once the fight is on.</summary>
        public Vitals Boss { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        public static Hud Create()
        {
            var canvas = new GameObject("Hud", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var hud = canvas.gameObject.AddComponent<Hud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            Current = this;
            area = (RectTransform)transform;
            MapView.Create(transform);
            var layer = new GameObject("Marks", typeof(RectTransform));
            layer.transform.SetParent(transform, false);
            MapView.Stretch((RectTransform)layer.transform);
            markLayer = layer.transform;

            bar = new GameObject("Bar", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(transform, false);
            MapView.Stretch(bar);
            barGroup = bar.gameObject.AddComponent<CanvasGroup>();

            fearRing = AddImage(bar, "slot", new Vector2(1f, 1f), new Vector2(-78f, -78f), 118f, Coral);
            fearRing.type = Image.Type.Filled;
            fearRing.fillMethod = Image.FillMethod.Radial360;
            fearRing.fillOrigin = (int)Image.Origin360.Bottom;
            fearRing.fillAmount = 0f;
            eye = AddImage(bar, "icon_eye", new Vector2(1f, 1f), new Vector2(-78f, -78f), 82f, Chalk);
            AddCount(Role.Tank, "icon_shield", 0);
            AddCount(Role.Fighter, "icon_bite", 1);
            AddCount(Role.Worker, "icon_leaf", 2);

            for (int i = 0; i < Stomach.Room; i++)
            {
                float x = 200f + (i - (Stomach.Room - 1) * 0.5f) * 74f;
                slots.Add(AddImage(bar, "slot", new Vector2(0.5f, 0f), new Vector2(x, 62f), 70f, Chalk));
                slotItems.Add(AddImage(bar, "slot", new Vector2(0.5f, 0f), new Vector2(x, 62f), 48f, Color.white));
            }
            itemName = AddText(bar, 20f, Chalk, new Vector2(0.5f, 0f), new Vector2(200f, 122f));
            message = AddText(transform, 34f, Chalk, new Vector2(0.5f, 1f), new Vector2(0f, -190f));
            hint = AddText(transform, 27f, Chalk, new Vector2(0.5f, 0f), new Vector2(0f, 206f));
            prompt = AddText(transform, 22f, Chalk, new Vector2(0f, 0f), Vector2.zero);
            bossBack = AddImage(transform, "dot", new Vector2(0.5f, 1f), new Vector2(0f, -72f), 10f, new Color(0.05f, 0.08f, 0.1f, 0.75f));
            bossBack.sprite = null;
            bossBack.rectTransform.sizeDelta = new Vector2(716f, 20f);
            bossLoss = AddImage(transform, "dot", new Vector2(0.5f, 1f), new Vector2(0f, -72f), 10f, Chalk);
            bossBar = AddImage(transform, "dot", new Vector2(0.5f, 1f), new Vector2(0f, -72f), 10f, Coral);
            bossBar.sprite = bossLoss.sprite = null;
            // Shrinks from the right, so that the marks stay in place.
            foreach (Image bar in new[] { bossBar, bossLoss })
            {
                bar.rectTransform.pivot = new Vector2(0f, 0.5f);
                bar.rectTransform.anchoredPosition = new Vector2(-BossBarWidth * 0.5f, -72f);
            }
            for (int i = 0; i < bossNotches.Length; i++)
            {
                bossNotches[i] = AddImage(transform, "dot", new Vector2(0.5f, 1f), Vector2.zero, 10f, new Color(0.05f, 0.08f, 0.1f));
                bossNotches[i].sprite = null;
                bossNotches[i].rectTransform.sizeDelta = new Vector2(5f, 20f);
            }
            bossAdvice = AddText(transform, 21f, Gold, new Vector2(0.5f, 1f), new Vector2(0f, -106f));
            bossName = AddText(transform, 24f, Chalk, new Vector2(0.5f, 1f), new Vector2(0f, -34f));
            shade = AddImage(transform, "dot", new Vector2(0.5f, 0.5f), Vector2.zero, 10f, Color.clear);
            shade.sprite = null;
            MapView.Stretch(shade.rectTransform);
            ShowBoss(null, "");
            ShowItems();
        }

        Transform markLayer;

        public void Listen(Colony colony, Stomach stomach)
        {
            stomach.Changed += () =>
            {
                ShowItems();
                itemNameUntil = Time.time + 2.2f;
            };
            stomach.Refused += () => Say(stomach.IsFull ? "stomach is full" : "nothing to spit", 1.4f);
            colony.Lost += (fish, byItself) =>
            {
                if (!byItself || fish.Species.Role == Role.Bait) return;
                Say(fish.Food > 0.02f ? "someone is afraid of you" : fish.Species.Role == Role.Fighter ? "too hungry to be loyal!" : "someone left, looking for food", 2.4f, Coral);
                Sounds.Play("lost", 0.6f);
            };
            colony.Joined += fish => Sounds.Play("joined", 0.28f, fish.Species.Role switch { Role.Tank => 0.7f, Role.Fighter => 0.85f, Role.Bait => 1.35f, _ => 1.1f });
            colony.Reputation.Seen += count =>
            {
                eyeShock = 1f;
                Say(count == 1 ? "somebody saw that" : count + " fish saw that", 2.2f, Coral);
            };
            colony.Reputation.Unseen += () => Say("nobody saw", 1.6f);
        }

        // ---- Building blocks ----

        static Image AddImage(Transform parent, string picture, Vector2 corner, Vector2 place, float size, Color colour)
        {
            var made = new GameObject(picture, typeof(RectTransform)).AddComponent<Image>();
            made.transform.SetParent(parent, false);
            made.sprite = GameContent.Get<Sprite>(picture);
            made.color = colour;
            made.raycastTarget = false;
            made.preserveAspect = true;
            RectTransform rect = made.rectTransform;
            rect.anchorMin = rect.anchorMax = corner;
            rect.anchoredPosition = place;
            rect.sizeDelta = Vector2.one * size;
            return made;
        }

        static Lettering AddText(Transform parent, float size, Color colour, Vector2 corner, Vector2 place)
        {
            Lettering made = Lettering.Create(parent, "", size, colour);
            RectTransform rect = made.rectTransform;
            rect.anchorMin = rect.anchorMax = corner;
            rect.anchoredPosition = place;
            return made;
        }

        void AddCount(Role role, string icon, int row)
        {
            Image picture = AddImage(bar, icon, new Vector2(1f, 1f), new Vector2(-112f, -176f - row * 56f), 42f, Chalk);
            Lettering count = AddText(bar, 26f, Chalk, new Vector2(1f, 1f), new Vector2(-62f, -176f - row * 56f));
            counts[role] = (picture, count);
        }

        // ---- What others can show ----

        /// <summary>Shows a message at the top of the view, after those before it.</summary>
        public void Say(string text, float seconds = 3f) => Say(text, seconds, Chalk);

        public void Say(string text, float seconds, Color colour)
        {
            foreach ((string waiting, _) in messages)
                if (waiting == text) return;
            if (messageAge < messageTime && message.Text == text.ToUpperInvariant()) return;
            // Old news makes way.
            if (messages.Count > 1) messages.Clear();
            messages.Enqueue((text, colour));
            messageWait = seconds;
        }

        float messageWait = 3f;

        /// <summary>Shows what a button does here. Has to be called every frame.</summary>
        public void Prompt(Vector2 place, string text)
        {
            promptText = text;
            promptPlace = place;
        }

        /// <summary>Shows a hint at the bottom until it is taken away with null.</summary>
        public void ShowHint(string text)
        {
            if (hintText == text || goal != null) return;
            // The same hint for another kind of controller is not written out again.
            if (hintText == null || text == null) hintAge = 0f;
            hintText = text;
            if (text != null) hint.Text = text;
        }

        /// <summary>A hint that stays over all others.</summary>
        public void ShowGoal(string text)
        {
            goal = null;
            ShowHint(text);
            goal = text;
        }

        /// <summary>Only the thoughts above fish, for scenes.</summary>
        public void MarkThoughts() => showsThoughts = true;

        /// <param name="stages">Its health is marked in so many parts.</param>
        public void ShowBoss(Vitals boss, string title, int stages = 1)
        {
            Boss = boss;
            bossAdvice.Text = "";
            bossAdvice.enabled = bossLoss.enabled = boss != null;
            if (boss != null) bossLossPart = boss.Part;
            for (int i = 0; i < bossNotches.Length; i++)
            {
                bossNotches[i].enabled = boss != null && i < stages - 1;
                bossNotches[i].rectTransform.anchoredPosition = new Vector2(BossBarWidth * ((i + 1f) / stages - 0.5f), -72f);
            }
            bossName.Text = title;
            bossName.Written = 0f;
            bossName.enabled = bossBack.enabled = bossBar.enabled = boss != null;
        }

        /// <summary>What to do about the boss right now.</summary>
        public void AdviseOnBoss(string text) => bossAdvice.Text = text;

        /// <summary>Darkens everything: 0 is clear and 1 is black.</summary>
        public void Shade(float amount, Color colour)
        {
            colour.a = amount;
            shade.color = colour;
            shade.enabled = amount > 0f;
        }

        /// <summary>Hides the numbers, for scenes.</summary>
        public bool IsQuiet { get; set; }

        public Vector2 ToView(Vector2 world)
        {
            Vector3 place = Camera.main.WorldToViewportPoint(world);
            return new Vector2(place.x * area.rect.width, place.y * area.rect.height);
        }

        /// <summary>Draws an icon at a place in the water, for one frame.</summary>
        public Image Mark(string icon, Vector2 world, float size, Color colour, Vector2 offset = default)
        {
            if (marksUsed == marks.Count) marks.Add(AddImage(markLayer, icon, Vector2.zero, Vector2.zero, size, colour));
            Image mark = marks[marksUsed++];
            mark.enabled = true;
            mark.sprite = GameContent.Get<Sprite>(icon);
            mark.color = colour;
            mark.type = Image.Type.Simple;
            mark.rectTransform.anchoredPosition = ToView(world) + offset;
            mark.rectTransform.sizeDelta = Vector2.one * size;
            mark.rectTransform.localRotation = Quaternion.identity;
            return mark;
        }

        // ---- Every frame ----

        void LateUpdate()
        {
            Colony colony = Colony.Current;
            bool isPlaying = !IsQuiet && colony != null && LevelMap.Current != null;
            barGroup.alpha = Mathf.MoveTowards(barGroup.alpha, isPlaying ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            if (isPlaying)
            {
                bool isMap = MapView.Current.IsMap;
                ShowReputation(colony);
                ShowCounts(colony);
                if (isMap) MarkMap(colony);
                else MarkWater(colony);
            }
            else if (showsThoughts)
            {
                MarkWater(colony);
            }
            showsThoughts = false;
            for (int i = marksUsed; i < marks.Count; i++) marks[i].enabled = false;
            // From here on they count for the next frame.
            marksUsed = 0;
            ShowMessage();
            ShowPrompt();
            hintAge += Time.deltaTime;
            hint.Written = hintText == null ? 1f : Mathf.Clamp01(hintAge / 0.7f);
            hint.color = new Color(Chalk.r, Chalk.g, Chalk.b, hintText == null ? Mathf.Clamp01(1f - hintAge * 3f) : 1f);
            hint.enabled = hint.color.a > 0f && !IsQuiet;
            ShowBossHealth();
            itemName.enabled = Time.time < itemNameUntil;
        }

        void ShowReputation(Colony colony)
        {
            eyeShock = Mathf.MoveTowards(eyeShock, 0f, Time.deltaTime * 0.8f);
            bool isWatched = colony.Reputation.Witnesses > 0;
            eye.sprite = GameContent.Get<Sprite>(isWatched ? "icon_eye" : "icon_eye_shut");
            eye.color = Color.Lerp(isWatched ? Chalk : new Color(Chalk.r, Chalk.g, Chalk.b, 0.45f), Coral, eyeShock);
            eye.rectTransform.localScale = Vector3.one * (1f + 0.35f * eyeShock);
            fearRing.fillAmount = Mathf.MoveTowards(fearRing.fillAmount, colony.Reputation.Fear, Time.deltaTime * 0.5f);
        }

        void ShowCounts(Colony colony)
        {
            foreach ((Role role, (Image icon, Lettering count)) in counts)
            {
                int number = colony.Count(role) + (role == Role.Worker ? colony.Count(Role.Bait) : 0);
                count.Text = number.ToString();
                icon.color = count.color = new Color(Chalk.r, Chalk.g, Chalk.b, number > 0 ? 1f : 0.3f);
            }
        }

        void ShowItems()
        {
            Stomach stomach = Stomach.Current;
            int held = stomach == null ? 0 : stomach.Items.Count;
            for (int i = 0; i < slots.Count; i++)
            {
                bool isHeld = i < held, isReady = isHeld && i == stomach.Selected;
                slots[i].enabled = held > 0;
                slots[i].color = isReady ? Gold : new Color(Chalk.r, Chalk.g, Chalk.b, isHeld ? 0.5f : 0.14f);
                slots[i].rectTransform.localScale = Vector3.one * (isReady ? 1.16f : 1f);
                slotItems[i].enabled = isHeld;
                if (!isHeld) continue;
                slotItems[i].sprite = GameContent.Get<Sprite>(stomach.Items[i].Picture);
                slotItems[i].rectTransform.localScale = Vector3.one * (isReady ? 1.16f : 0.9f);
            }
            if (held > 0) itemName.Text = stomach.Items[stomach.Selected].Title;
        }

        void MarkWater(Colony colony)
        {
            float scale = Mathf.Clamp(11f / Camera.main.orthographicSize, 0.45f, 1.15f);
            foreach (ColonyFish fish in ColonyFish.All)
            {
                if (fish.IsGone || !CameraView.Contains(fish.Position, 1f)) continue;
                Vector2 above = fish.Position + Vector2.up * (fish.Species.Radius * 0.75f + 1.1f);
                if (fish.IsStunned)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = Time.time * 5f + i * 2f * Mathf.PI / 3f;
                        Mark("dot", above, 9f * scale, Gold, new Vector2(Mathf.Cos(angle) * 24f, Mathf.Sin(angle) * 7f) * scale);
                    }
                }
                else if (fish.Charm > 0.02f)
                {
                    Image ring = Mark("slot", above, 46f * scale, Gold);
                    ring.type = Image.Type.Filled;
                    ring.fillMethod = Image.FillMethod.Radial360;
                    ring.fillAmount = fish.Charm;
                    Mark("icon_swirl", above, 34f * scale, Gold).rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 160f);
                }
                else if (fish.Thought is { } thought)
                {
                    float bob = Mathf.Sin(Time.time * 3f + fish.Slot) * 3f;
                    Color colour = thought is "icon_angry" or "icon_bite" or "icon_shock" ? Coral : Color.white;
                    Mark("icon_thought", above, 62f * scale, Color.white, new Vector2(10f, 14f + bob) * scale);
                    Mark(thought, above, 34f * scale, colour, new Vector2(10f, 19f + bob) * scale);
                }
                else if (fish.State == Life.Staying)
                {
                    Mark("icon_sleep", above, 26f * scale, Cool, new Vector2(0f, Mathf.Sin(Time.time * 1.5f + fish.Position.x) * 3f));
                }
                if (fish.Vitals.Part < 0.99f && fish.Vitals.Side is Side.Raiders or Side.Monsters or Side.Colony && fish.State != Life.Wild) ShowHealth(fish.Vitals, scale);
            }
            foreach (Camp camp in Camp.All)
                if (camp.Pole.Part < 0.99f) ShowHealth(camp.Pole, scale);
            MarkMouth(colony, scale);
        }

        /// <summary>The pebbles left in the mouth, or what could be picked up.</summary>
        void MarkMouth(Colony colony, float scale)
        {
            var mouth = colony.Player.GetComponent<PlayerMouth>();
            if (mouth.IsLoaded)
            {
                for (int i = 0; i < mouth.Pebbles; i++)
                    Mark("item_pebble", colony.LeaderPosition + Vector2.up * 2.6f, 34f * scale, Color.white, new Vector2((i - (mouth.Pebbles - 1) * 0.5f) * 26f * scale, 0f));
                return;
            }
            if (mouth.State is not (MouthState.Closed or MouthState.Open)) return;
            foreach (Spittable thing in Spittable.Loose)
            {
                float distance = Vector2.Distance(thing.Position, mouth.MouthPosition);
                if (distance < PickUpHintRange && !thing.IsFlying)
                    Mark("slot", thing.Position, 46f * scale, new Color(Chalk.r, Chalk.g, Chalk.b, 0.7f * (1f - distance / PickUpHintRange)));
            }
        }

        void ShowHealth(Vitals vitals, float scale)
        {
            float width = 26f + vitals.Radius * 14f;
            Vector2 below = vitals.Position + Vector2.down * (vitals.Radius * 0.7f + 0.7f);
            Bar(below, width * scale, 7f * scale, new Color(0.03f, 0.05f, 0.07f, 0.7f), 1f);
            Bar(below, width * scale, 4f * scale, vitals.Side == Side.Colony ? Gold : Coral, vitals.Part);

            void Bar(Vector2 place, float long_, float thick, Color colour, float part)
            {
                Image drawn = Mark("dot", place, 1f, colour, new Vector2(-long_ * (1f - part) * 0.5f, 0f));
                drawn.sprite = null;
                drawn.rectTransform.sizeDelta = new Vector2(long_ * part, thick);
            }
        }

        void MarkMap(Colony colony)
        {
            MapView map = MapView.Current;
            foreach (BerryPatch patch in BerryPatch.All)
                if (patch.IsKnown || map.HasSeen(patch.Middle)) Mark("icon_berry", patch.Middle, 40f, patch.HasFood ? Gold : new Color(Chalk.r, Chalk.g, Chalk.b, 0.35f));
            foreach (Camp camp in Camp.All)
                if (camp.IsKnown || map.HasSeen(camp.Middle)) Mark("icon_skull", camp.Middle, 46f, Coral);
            foreach (Boulder boulder in Boulder.All)
                if (map.HasSeen(boulder.Place)) Mark("icon_boulder", boulder.Place, 36f, Chalk);
            foreach (CrackedWall wall in CrackedWall.All)
                if (map.HasSeen(wall.Place)) Mark("icon_star", wall.Place, 32f, Chalk);
            foreach (ColonyFish fish in ColonyFish.All)
                if (fish.State == Life.Staying) Mark("dot", fish.Position, 9f, Cool);
            if (DeepGame.Current != null && DeepGame.Current.IsExitKnown) Mark("icon_exit", DeepGame.Current.Exit, 48f, Gold);
            foreach (ColonyFish fish in colony.Followers) Mark("dot", fish.Position, 7f, Chalk);
            float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 4f);
            Mark("dot", colony.LeaderPosition, 17f * pulse, Gold);
        }

        void ShowMessage()
        {
            messageAge += Time.unscaledDeltaTime;
            if (messageAge > messageTime && messages.Count > 0)
            {
                (string text, Color colour) = messages.Dequeue();
                message.Text = text;
                message.color = colour;
                messageAge = 0f;
                messageTime = messageWait + 0.6f;
            }
            message.enabled = messageAge < messageTime;
            if (!message.enabled) return;
            message.Written = Mathf.Clamp01(messageAge / 0.45f);
            Color faded = message.color;
            faded.a = Mathf.Clamp01((messageTime - messageAge) * 2.5f);
            message.color = faded;
        }

        void ShowPrompt()
        {
            prompt.enabled = promptText != null && !IsQuiet && !MapView.Current.IsMap;
            if (prompt.enabled)
            {
                prompt.Text = promptText;
                Vector2 place = ToView(promptPlace);
                // Clear of the hints and the hunger in the corner.
                prompt.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(place.x, 260f, area.rect.width - 260f), Mathf.Max(place.y, 262f));
            }
            promptText = null;
        }

        void ShowBossHealth()
        {
            if (Boss == null)
            {
                if (bossBar.enabled) ShowBoss(null, "");
                return;
            }
            bossName.Written = Mathf.MoveTowards(bossName.Written, 1f, Time.deltaTime * 1.2f);
            // What it just lost stays for a moment, so that every bite can be seen.
            if (Boss.Part < bossPart) bossLossWaits = Time.time + 0.45f;
            bossPart = Boss.Part;
            if (Time.time > bossLossWaits) bossLossPart = Mathf.MoveTowards(bossLossPart, bossPart, 0.5f * Time.deltaTime);
            bossLossPart = Mathf.Max(bossLossPart, bossPart);
            bossLoss.rectTransform.sizeDelta = new Vector2(BossBarWidth * bossLossPart, 13f);
            bossBar.rectTransform.sizeDelta = new Vector2(BossBarWidth * bossPart, 13f);
            bossBar.color = Color.Lerp(bossBar.color, Boss.IsOpening ? Gold : Coral, 10f * Time.deltaTime);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
