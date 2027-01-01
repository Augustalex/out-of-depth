using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// Everything drawn on top of the water: who is watching, who follows, which weapons there are, thoughts, prompts,
    /// messages and the health of bosses.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        internal static readonly Color Chalk = new(0.914f, 0.847f, 0.827f);
        internal static readonly Color Coral = new(0.86f, 0.42f, 0.34f);
        internal static readonly Color Gold = new(1f, 0.84f, 0.5f);
        static readonly Color PainColour = new(0.8f, 0.1f, 0.08f);
        static readonly Color Cool = new(0.55f, 0.85f, 1f);

        readonly List<Image> marks = new();
        readonly List<Slot> slots = new();
        const float BossBarWidth = 710f;
        const float PickUpHintRange = 5f;
        const float FoodRange = 17f;
        const float SlotSpacing = 96f;
        /// <summary>For touch screens: the size of the health, how much room it has, and the buttons in the other corner.</summary>
        const float ThumbStatusSize = 0.74f, StatusHeight = 222f, ThumbButtonsWidth = 216f, ThumbCountsSize = 0.82f;
        /// <summary>Longer hints get two lines there, between the health and the buttons.</summary>
        const float ThumbHintWidth = 680f;
        static readonly Vector2 SlotPlace = new(200f, 66f);

        /// <summary>One kind of weapon.</summary>
        sealed class Slot
        {
            public ItemKind Kind;
            public Image Back;
            public Image Ring;
            public Image Picture;
            public Lettering Count;
            public Lettering Number;
        }

        readonly Queue<(string text, Color colour)> messages = new();
        readonly Farewells farewells = new();
        readonly Image[] lives = new Image[Pickup.PebbleLives];

        int marksUsed;
        RectTransform area;
        RectTransform bar, corner, status;
        GameObject battery;
        float shownBar, menuFade = 1f;
        CanvasGroup everything;
        /// <summary>From 0, where it is on a computer, to 1: out of the way of thumbs.</summary>
        float forThumbs;
        CanvasGroup barGroup;
        Image eye;
        MoralityMeter morality;
        FollowerCounts counts;
        Image painEdge;
        float pain;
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
        float slotPop;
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
            var hud = ScreenFit.CreateCanvas("Hud", 5).gameObject.AddComponent<Hud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            Current = this;
            area = (RectTransform)transform;
            painEdge = AddImage(transform, "pain", Vector2.zero, Vector2.zero, 10f, Color.clear);
            painEdge.preserveAspect = false;
            MapView.Stretch(painEdge.rectTransform);
            MapView.Create(transform);
            var layer = new GameObject("Marks", typeof(RectTransform));
            layer.transform.SetParent(transform, false);
            MapView.Stretch((RectTransform)layer.transform);
            markLayer = layer.transform;

            bar = new GameObject("Bar", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(transform, false);
            MapView.Stretch(bar);
            barGroup = bar.gameObject.AddComponent<CanvasGroup>();

            everything = gameObject.AddComponent<CanvasGroup>();
            corner = AddArea(bar, "Corner");
            status = AddArea(bar, "Status");
            eye = AddImage(corner, "icon_eye", new Vector2(1f, 1f), new Vector2(-140f, -78f), 82f, Chalk);
            morality = MoralityMeter.Create(corner);
            counts = FollowerCounts.Create(bar);

            var bottom = new Vector2(0.5f, 0f);
            // Dark behind, so that they can be seen over anything.
            foreach (ItemKind kind in ItemKind.All)
                slots.Add(new Slot
                {
                    Kind = kind, Back = AddImage(bar, "dot", bottom, SlotPlace, 72f, new Color(0.03f, 0.06f, 0.09f, 0.6f)), Ring = AddImage(bar, "slot", bottom, SlotPlace, 72f, Chalk), Picture = AddImage(bar, kind.Picture, bottom, SlotPlace, 46f, Color.white),
                    Count = AddText(bar, 22f, Chalk, bottom, SlotPlace), Number = AddText(bar, 17f, Chalk, bottom, SlotPlace),
                });
            for (int i = 0; i < lives.Length; i++) lives[i] = AddImage(bar, "dot", bottom, SlotPlace, 8f, Gold);
            itemName = AddText(bar, 19f, Chalk, bottom, SlotPlace + new Vector2(0f, 66f));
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
        }

        Transform markLayer;

        public void Listen(Colony colony, Stomach stomach)
        {
            stomach.Changed += () => slotPop = Mathf.Max(slotPop, 0.4f);
            stomach.Browsed += () =>
            {
                slotPop = 1f;
                if (stomach.Kinds == 1) Say($"you only have {stomach.Selected.Title}", 1.4f);
            };
            stomach.Refused += () => Say("nothing to spit", 1.4f);
            BerryPatch.Emptied += OnEmptied;
            colony.Player.GetComponent<PlayerHealth>().Hurt += () => pain = 1f;
            colony.Died += fish =>
            {
                counts.OnDied(fish);
                farewells.Add(fish.Position, fish.IsFamily);
                if (fish.IsFamily) Sounds.Play("deep_boom", 0.5f, 0.6f);
                else if (!IsFighting) Say($"a {fish.Species.Name} of yours died", 2.4f, Coral);
            };
            colony.Lost += (fish, byItself) =>
            {
                if (!byItself || fish.Species.Role == Role.Bait) return;
                if (!IsFighting) Say(fish.Food > 0.02f ? fish.Species.IsBad ? "a bad fish lost its respect for you" : "someone is afraid of you" : fish.Species.Role == Role.Fighter ? "too hungry to be loyal!" : "someone left, looking for food", 2.4f, Coral);
                Sounds.Play("lost", 0.6f);
            };
            colony.Joined += fish => Sounds.Play("joined", 0.28f, fish.Species.Role switch { Role.Tank => 0.7f, Role.Fighter => 0.85f, Role.Bait => 1.35f, _ => 1.1f });
            morality.Watch(colony.Morality);
            colony.Morality.Seen += count =>
            {
                eyeShock = 1f;
                if (!IsFighting && !colony.Morality.IsBad) Say(count == 1 ? "a good fish saw that" : count + " good fish saw that", 2.2f, Coral);
            };
            colony.Morality.Redeemed += () => Say("some morality redeemed", 2.6f, Gold);
            colony.Morality.Turned += () => TellMorality(colony.Morality);
            colony.Morality.Unseen += () =>
            {
                if (!IsFighting) Say("nobody saw", 1.6f);
            };
        }

        void TellMorality(Morality now)
        {
            if (now.IsBad)
            {
                Say("you are bad now. good fish fear you", 4f, Coral);
                Sounds.Play("growl", 0.5f, 0.7f);
            }
            else if (now.IsGood)
            {
                Say("you are good now. good fish trust you", 3.5f, Gold);
            }
            else if (now.Value < 0f)
            {
                Say("you are no longer bad", 3f, Gold);
            }
        }

        /// <summary>There is enough to look at then, without news about the colony.</summary>
        bool IsFighting => Boss != null;

        void OnEmptied(BerryPatch patch)
        {
            if (Vector2.Distance(patch.Middle, Colony.Current.LeaderPosition) < FoodRange * 1.5f) Say("nothing left to eat here. it grows back, slowly", 3f);
        }

        /// <summary>Takes the health and the battery from the scene, so that they can move together with the rest.</summary>
        public void Adopt(Transform bars)
        {
            bars.SetParent(status, false);
            MapView.Stretch((RectTransform)bars);
            battery = bars.GetComponentInChildren<UiBattery>(true).gameObject;
        }

        // ---- Building blocks ----

        static RectTransform AddArea(Transform parent, string name)
        {
            var area = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            area.SetParent(parent, false);
            MapView.Stretch(area);
            return area;
        }

        internal static Image AddImage(Transform parent, string picture, Vector2 corner, Vector2 place, float size, Color colour) =>
            AddImage(parent, picture, corner, place, Vector2.one * size, colour);

        internal static Image AddImage(Transform parent, string picture, Vector2 corner, Vector2 place, Vector2 size, Color colour)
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
            rect.sizeDelta = size;
            return made;
        }

        internal static Lettering AddText(Transform parent, float size, Color colour, Vector2 corner, Vector2 place)
        {
            Lettering made = Lettering.Create(parent, "", size, colour);
            RectTransform rect = made.rectTransform;
            rect.anchorMin = rect.anchorMax = corner;
            rect.anchoredPosition = place;
            return made;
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
            if (text != null) hint.Text = Controls.UsesTouch ? hint.Wrap(text, Mathf.Min(ThumbHintWidth, area.rect.width - 900f)) : text;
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

        /// <summary>What to do about the boss right now, or nothing.</summary>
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

        /// <summary>
        /// Thumbs cover the lower corners. There the health moves up, and the buttons themselves show the battery and the
        /// weapons.
        /// </summary>
        void MakeRoom()
        {
            ScreenFit.Fill(bar);
            forThumbs = Mathf.MoveTowards(forThumbs, Controls.UsesTouch ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            float part = Mathf.SmoothStep(0f, 1f, forThumbs), size = Mathf.Lerp(1f, ThumbStatusSize, part);
            status.pivot = Vector2.zero;
            status.localScale = Vector3.one * size;
            status.anchoredPosition = new Vector2(0f, (bar.rect.height - StatusHeight * size) * part);
            corner.anchoredPosition = new Vector2(-ThumbButtonsWidth * part, 0f);
            // Clear of the buttons below them.
            counts.transform.localScale = Vector3.one * Mathf.Lerp(1f, ThumbCountsSize, part);
            if (battery != null) battery.SetActive(part < 0.5f);
            bool isTouch = Controls.UsesTouch;
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, isTouch ? 1f : 0f);
            hint.rectTransform.anchoredPosition = isTouch ? new Vector2(-50f, -76f) : new Vector2(0f, 206f);
            message.rectTransform.anchoredPosition = new Vector2(0f, isTouch ? -230f : -190f);
        }

        void LateUpdate()
        {
            MakeRoom();
            Colony colony = Colony.Current;
            bool isPlaying = !IsQuiet && colony != null && LevelMap.Current != null, isPaused = GameSpeed.IsPaused;
            // The menu has the screen for itself.
            if (isPaused || menuFade < 1f)
            {
                menuFade = Mathf.MoveTowards(menuFade, isPaused ? 0f : 1f, Time.unscaledDeltaTime * 5f);
                everything.alpha = menuFade;
            }
            shownBar = Mathf.MoveTowards(shownBar, isPlaying ? 1f : 0f, GameSpeed.RealDeltaTime * 2f);
            barGroup.alpha = shownBar;
            if (isPlaying)
            {
                bool isMap = MapView.Current.IsMap;
                ShowWitnesses(colony);
                counts.Show(colony);
                ShowItems();
                if (isMap) MarkMap(colony);
                else MarkWater(colony);
                DeepGame.Current?.Signal?.Draw(this, area.rect.size, isMap);
            }
            else
            {
                counts.Skip();
                if (showsThoughts) MarkWater(colony);
            }
            pain = Mathf.MoveTowards(pain, 0f, Time.deltaTime * 1.5f);
            painEdge.color = new Color(PainColour.r, PainColour.g, PainColour.b, pain * pain);
            painEdge.enabled = pain > 0f;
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
        }

        void ShowWitnesses(Colony colony)
        {
            eyeShock = Mathf.MoveTowards(eyeShock, 0f, Time.deltaTime * 0.8f);
            bool isWatched = colony.Morality.Witnesses > 0;
            eye.sprite = GameContent.Get<Sprite>(isWatched ? "icon_eye" : "icon_eye_shut");
            eye.color = Color.Lerp(isWatched ? Chalk : new Color(Chalk.r, Chalk.g, Chalk.b, 0.45f), Coral, eyeShock);
            eye.rectTransform.localScale = Vector3.one * (1f + 0.35f * eyeShock);
        }

        /// <summary>Only the kinds that the player has, always in the same order, with the one that is ready in gold.</summary>
        void ShowItems()
        {
            Stomach stomach = Stomach.Current;
            slotPop = Mathf.MoveTowards(slotPop, 0f, Time.deltaTime * 3.5f);
            float x = SlotPlace.x - (stomach.Kinds - 1) * 0.5f * SlotSpacing;
            foreach (Image life in lives) life.enabled = false;
            foreach (Slot slot in slots)
            {
                int count = stomach.Count(slot.Kind);
                bool isReady = slot.Kind == stomach.Selected, isHeld = count > 0 && !Controls.UsesTouch;
                slot.Back.enabled = slot.Ring.enabled = slot.Picture.enabled = slot.Count.enabled = isHeld;
                slot.Number.enabled = isHeld && stomach.Kinds > 1 && Controls.InUse == InputKind.Keyboard;
                if (!isHeld) continue;

                float size = isReady ? 1.18f + 0.35f * slotPop : 0.88f;
                Color colour = isReady ? Gold : new Color(Chalk.r, Chalk.g, Chalk.b, 0.45f);
                Place(slot.Back, Vector2.zero);
                Place(slot.Ring, Vector2.zero);
                Place(slot.Picture, Vector2.zero);
                Place(slot.Count, new Vector2(34f, -24f));
                Place(slot.Number, new Vector2(-34f, 27f));
                slot.Ring.color = colour;
                slot.Picture.color = new Color(1f, 1f, 1f, isReady ? 1f : 0.7f);
                slot.Count.color = slot.Number.color = isReady ? Gold : Chalk;
                slot.Count.Text = count.ToString();
                slot.Number.Text = KeyNames.Of(Bindings.Key($"weapon {slot.Kind.Number}"));
                if (slot.Kind.IsPebble) ShowLives(x, size, stomach.PebbleLives, colour);
                x += SlotSpacing;

                void Place(Graphic part, Vector2 offset)
                {
                    part.rectTransform.anchoredPosition = new Vector2(x, SlotPlace.y) + offset;
                    part.rectTransform.localScale = Vector3.one * size;
                }
            }
            itemName.enabled = stomach.Selected != null && !Controls.UsesTouch;
            if (!itemName.enabled) return;
            string next = stomach.Kinds > 1 ? $"   {Controls.Name("browse")}: next" : "";
            itemName.Text = $"{Controls.Name("spit")}: spit {stomach.Selected.Title}{next}";
        }

        /// <summary>Under the pebbles: how many more times the next one can hit someone.</summary>
        void ShowLives(float x, float size, int left, Color colour)
        {
            for (int i = 0; i < lives.Length; i++)
            {
                lives[i].enabled = true;
                lives[i].color = i < left ? colour : new Color(colour.r, colour.g, colour.b, 0.22f);
                lives[i].rectTransform.anchoredPosition = new Vector2(x + (i - (lives.Length - 1) * 0.5f) * 13f, SlotPlace.y - 45f * size);
            }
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
                else if (fish.IsWellFed && fish.State == Life.Following)
                {
                    Mark("icon_star", above, 17f * scale, new Color(Gold.r, Gold.g, Gold.b, 0.75f));
                }
                if (fish.Vitals.Part < 0.99f && fish.Vitals.Side is Side.Raiders or Side.Avengers or Side.Monsters or Side.Colony && fish.State != Life.Wild) ShowHealth(fish.Vitals, scale);
            }
            foreach (Camp camp in Camp.All)
                if (camp.Pole.Part < 0.99f) ShowHealth(camp.Pole, scale);
            farewells.Show(this, area.rect.size);
            MarkFood(colony, scale);
            MarkMouth(colony, scale);
            MarkLocks(scale);
        }

        /// <summary>How much there is left to eat at the closest berries.</summary>
        void MarkFood(Colony colony, float scale)
        {
            if (BerryPatch.Nearest(colony.LeaderPosition, FoodRange, isEmptyToo: true) is not { } patch) return;
            Vector2 below = patch.Ground + Vector2.down * 1.5f;
            float near = Mathf.Clamp01((FoodRange - Vector2.Distance(patch.Middle, colony.LeaderPosition)) / 3f);
            Color faint = new(Chalk.r, Chalk.g, Chalk.b, 0.3f * near), full = new(Gold.r, Gold.g, Gold.b, near);
            Mark("slot", below, 66f * scale, faint);
            Image ring = Mark("slot", below, 66f * scale, full);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillAmount = patch.FoodLeft;
            Mark("icon_berry", below, 40f * scale, patch.HasFood ? full : new Color(0.6f, 0.6f, 0.6f, 0.5f * near));
        }

        /// <summary>What there is for the mouth to do: bones to pick up, and the lock of a cage.</summary>
        void MarkMouth(Colony colony, float scale)
        {
            var mouth = colony.Player.GetComponent<PlayerMouth>();
            if (mouth.State is not (MouthState.Closed or MouthState.Open)) return;
            foreach (Spittable thing in Spittable.Loose)
            {
                float distance = Vector2.Distance(thing.Position, mouth.MouthPosition);
                if (distance < PickUpHintRange && !thing.IsFlying)
                    Mark("slot", thing.Position, 46f * scale, new Color(Chalk.r, Chalk.g, Chalk.b, 0.7f * (1f - distance / PickUpHintRange)));
            }
        }

        /// <summary>Its size gives away that it can be bitten.</summary>
        void MarkLocks(float scale)
        {
            foreach (Cage cage in Cage.All)
                if (!cage.IsOpen && cage.HasSeenPlayer && !IsQuiet)
                    Mark("slot", cage.LockPlace, (74f + 8f * Mathf.Sin(Time.time * 4f)) * scale, Gold);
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
            foreach (Reef reef in Reef.All)
                if (reef.IsKnown || map.HasSeen(reef.Middle)) Mark("icon_home", reef.Middle, 42f, Cool);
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
            messageAge += GameSpeed.RealDeltaTime;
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
            BerryPatch.Emptied -= OnEmptied;
            if (Current == this) Current = null;
        }
    }
}
