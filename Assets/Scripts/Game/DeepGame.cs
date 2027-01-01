using System.Collections;
using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightSnack
{
    /// <summary>Runs the game: the title, the levels, what happens after death, the journeys in between, and the end.</summary>
    public sealed class DeepGame : MonoBehaviour
    {
        const string SavedLevel = "deep.level";
        const float ExitRange = 7f;
        const float MapSize = 84f;
        static readonly string[] Levels = { "1_shelf", "2_forest", "3_deep" };
        /// <summary>What lies between each level and the next.</summary>
        static readonly string[] Passages = { "between_1", "between_2" };
        static readonly Vector3 CameraDamping = new(0.9f, 0.9f, 0f);

        Transform content;
        LevelPlan plan;
        string levelName = "";
        Colony colony;
        Hud hud;
        Score score;
        Hints hints;
        GameObject title;
        GameObject prompt;
        GameObject bars;
        Menu menu;
        CinemachineCamera follower;
        Transform followed;
        CinemachinePositionComposer composer;
        Rigidbody2D[] playerParts;
        Vector2 startPlace;
        bool isOnTitle;
        bool isPlaying;
        bool isLeaving;
        bool isReloading;
        bool hasFoundFamily;
        float dangerUntil;
        float nextReminder;

        /// <summary>Set before the scene is loaded to start right away in a level. Used by tests.</summary>
        public static int? StartAt { get; set; }

        public static DeepGame Current { get; private set; }
        /// <summary>Holds everything in the level, and goes away with it.</summary>
        public static Transform Content => Current != null ? Current.content : null;

        public PlayerController Player { get; private set; }
        public PlayerCameraController View { get; private set; }
        public FamilySignal Signal { get; private set; }
        public int Level { get; private set; }
        public Vector2 Exit { get; private set; }
        /// <summary>What shines in at the end of the way out.</summary>
        public Color LightOutside { get; private set; }
        public bool IsBossDefeated { get; private set; }
        public bool IsPlaying => isPlaying;
        public bool IsOnTitle => isOnTitle;
        /// <summary>Whether the menu can open. It can during scenes too, but not while there is no level.</summary>
        public bool CanPause => LevelMap.Current != null && !isReloading;
        public string LevelTitle => levelName + $", {Level + 1} of {Levels.Length}";
        /// <summary>Whether the map shows the way out.</summary>
        public bool IsExitKnown => IsBossDefeated || MapView.Current != null && MapView.Current.HasSeen(Exit);
        bool IsLast => Level == Levels.Length - 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            Current = null;
            StartAt = null;
        }

        void Awake()
        {
            Current = this;
            Player = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
            Player.gameObject.SetActive(true);
            GameObject body = Player.gameObject;
            body.AddComponent<PlayerVitals>();
            body.AddComponent<LeaderLight>();
            body.AddComponent<StayCall>();
            body.AddComponent<Stomach>();
            body.AddComponent<PlayerAim>();
            body.AddComponent<Collector>();
            body.AddComponent<DeepControls>();
            body.AddComponent<Orders>();
            var health = body.GetComponent<PlayerHealth>();
            health.EndsGame = false;
            health.Died += () => StartCoroutine(DieAndReturn());
            View = body.GetComponent<PlayerInputManager>().Camera;
            View.MaxSize = 110f;
            var controls = body.GetComponent<DeepControls>();
            controls.Map += () =>
            {
                View.ToggleMap(MapSize);
                Sounds.Play("map", 0.5f);
            };

            colony = gameObject.AddComponent<Colony>();
            colony.Begin(Player);
            hud = Hud.Create();
            hud.Listen(colony, body.GetComponent<Stomach>());
            score = gameObject.AddComponent<Score>();
            hints = gameObject.AddComponent<Hints>();

            Transform canvas = GameObject.Find("Canvas").transform;
            title = canvas.Find("Intro").gameObject;
            prompt = title.transform.Find("Prompt").gameObject;
            bars = canvas.Find("UI").gameObject;
            hud.Adopt(bars.transform);
            menu = Menu.Create(this);
            MouseFinger.CreateIfAsked();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform) SparePhone();
            Camera.main.gameObject.AddComponent<Shake>();
            follower = FindAnyObjectByType<CinemachineCamera>();
            followed = follower.Follow;
            if (follower.TryGetComponent(out composer)) composer.Damping = CameraDamping;
            playerParts = body.GetComponentsInChildren<Rigidbody2D>(true);

            Boss.Defeated += OnBossDefeated;
            Camp.Conquered += _ => hud.Say("this place is yours now", 3.5f, Hud.Gold);
            Cage.Opened += OnCageOpened;
        }

        /// <summary>
        /// Keeps a phone cool, which would halve the frame rate if it got hot. On an iPhone 15 Pro Max this takes the
        /// graphics from 18 to 7 ms a frame. Signs and texts stay as sharp as the screen.
        /// </summary>
        static void SparePhone()
        {
            // It would settle for 30 otherwise.
            Application.targetFrameRate = 60;
            WaterLightFeature.Detail = 0.6f;
            UniversalRenderPipeline.asset.renderScale = 0.8f;
        }

        void OnDestroy()
        {
            Boss.Defeated -= OnBossDefeated;
            Cage.Opened -= OnCageOpened;
            if (Current == this) Current = null;
            GameSpeed.Reset();
            Cursor.visible = true;
        }

        IEnumerator Start()
        {
            hud.IsQuiet = true;
            hud.Shade(1f, Color.black);
            bars.SetActive(false);
            SetControl(false);
            int first = StartAt ?? Mathf.Clamp(PlayerPrefs.GetInt(SavedLevel, 0), 0, Levels.Length - 1);
            bool skipsTitle = StartAt.HasValue;
            StartAt = null;
            title.SetActive(!skipsTitle);
            Family.Recall(first);
            yield return Load(first, comesIn: false);
            if (!skipsTitle) yield return ShowTitle(first);
            title.SetActive(false);
            FindAnyObjectByType<MusicController>().SwitchMode(MusicController.GameMode.Silent);
            hints.Begin(colony);
            yield return Enter(!skipsTitle, comesIn: false, isInView: !skipsTitle);
        }

        // ---- Title ----

        /// <summary>Where on the screen the camera keeps the player: 0 is the middle, 0.5 the edge.</summary>
        public void Frame(Vector2 place)
        {
            if (composer != null) composer.Composition.ScreenPosition = place;
        }

        /// <summary>Moves the camera by hand, until <see cref="ReleaseCamera"/>.</summary>
        public void LeadCamera(Vector2 place)
        {
            follower.Follow = null;
            follower.transform.position = new Vector3(place.x, place.y, follower.transform.position.z);
        }

        /// <summary>Lets the camera follow the player again, from where it is.</summary>
        public void ReleaseCamera()
        {
            follower.Follow = followed;
            View.Hold = 0f;
        }

        /// <summary>Where the camera comes to rest when it follows the player.</summary>
        public Vector2 CameraHome => followed.position;

        IEnumerator ShowTitle(int first)
        {
            isOnTitle = true;
            PlayTime.Playing = false;
            TitleScene scene = TitleScene.Create(this, title);
            if (first > 0)
            {
                Lettering place = Lettering.Create(title.transform, LevelTitle, 20f, new Color(0.914f, 0.847f, 0.827f, 0.8f), TextAnchor.LowerRight);
                place.rectTransform.anchoredPosition = new Vector2(790f, -476f);
            }
            StartCoroutine(RevealTitle());
            while (!AnyInput.WasPressedThisFrame) yield return null;
            isOnTitle = false;
            PlayTime.Playing = true;
            yield return scene.Dive();
            Destroy(scene.gameObject);
            ReleaseCamera();
            Player.GetComponent<PlayerHealth>().Revive();
        }

        /// <summary>Someone who can't wait doesn't have to: it hurries once something was pressed.</summary>
        IEnumerator RevealTitle()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / (isOnTitle ? 1.6f : 0.4f))
            {
                hud.Shade(1f - t, Color.black);
                yield return null;
            }
            hud.Shade(0f, Color.black);
            if (isOnTitle) prompt.SetActive(true);
        }

        // ---- Levels ----

        static LevelPlan Read(string name) => LevelPlan.Read(GameContent.Get<TextAsset>(name).text);

        /// <param name="comesIn">Swims in from outside, where the level has an entrance.</param>
        IEnumerator Load(int number, bool comesIn)
        {
            Level = number;
            LevelPlan level = Read(Levels[number]);
            levelName = level.Name;
            startPlace = level.Find("start").Position;
            Exit = level.Find("exit").Position;
            LightOutside = IsLast ? Homecoming.Glare : Read(Passages[number]).Water;
            IsBossDefeated = isLeaving = hasFoundFamily = false;
            yield return Build(level, comesIn && level.TryFind("entrance", out LevelPlan.Thing entrance) ? entrance.Position : startPlace);
            Pebbles.Scatter(Stage.Current, content);
        }

        /// <summary>Makes a place with everything in it, in place of the one before.</summary>
        IEnumerator Build(LevelPlan place, Vector2 at)
        {
            Unload();
            // Lets everything that was destroyed go away first.
            yield return null;
            plan = place;
            Stage stage = Stage.Build(plan);
            content = new GameObject("Content").transform;
            Teleport(at);
            colony.Arrive();
            Garden.Grow(stage, content);
            Population.Create(plan, content);
            Family.Arrive(at, content);
            MapView.Current.Begin(stage.Map);
            Signal = new FamilySignal();
            Player.GetComponent<PlayerHealth>().Revive();
        }

        void Unload()
        {
            if (content != null) Destroy(content.gameObject);
            if (Stage.Current != null) Destroy(Stage.Current.gameObject);
            Signal = null;
            content = null;
        }

        /// <param name="isInView">It is on the screen already, and doesn't have to come out of the dark.</param>
        IEnumerator Enter(bool showsName, bool comesIn, bool isInView = false)
        {
            score.Play(plan.Music, 3f, fromStart: true);
            PlayerPrefs.SetInt(SavedLevel, Level);
            Family.Save();
            PlayerPrefs.Save();
            if (comesIn)
            {
                StartCoroutine(Fade(1f, 0f, 1.6f));
                yield return SwimAlone(new Route(colony.LeaderPosition, startPlace), 6f, null);
            }
            SetControl(true);
            hud.IsQuiet = false;
            bars.SetActive(true);
            isPlaying = true;
            if (showsName) hud.Say(LevelTitle, 4f);
            if (isInView) yield return ShowBars();
            else if (!comesIn) yield return Fade(1f, 0f, 1.4f);
        }

        /// <summary>The bars come in from the closest edge of the screen.</summary>
        IEnumerator ShowBars()
        {
            var place = (RectTransform)bars.transform;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                place.anchoredPosition = (Controls.UsesTouch ? Vector2.up : Vector2.down) * (240f * Mathf.Pow(1f - t, 3f));
                yield return null;
            }
            place.anchoredPosition = Vector2.zero;
        }

        /// <summary>Swims along a line until the end of it, or until the time is up.</summary>
        IEnumerator SwimAlone(Route route, float time, System.Action<float> each)
        {
            for (float t = 0f; t < time && route.Progress < 1f; t += Time.deltaTime)
            {
                Player.SetMoveInput(route.Steer(colony.LeaderPosition));
                each?.Invoke(t);
                yield return null;
            }
            Player.SetMoveInput(Vector2.zero);
        }

        IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                hud.Shade(Mathf.Lerp(from, to, t), Color.black);
                yield return null;
            }
            hud.Shade(to, Color.black);
        }

        void SetControl(bool isOn) => Player.GetComponent<PlayerInputManager>().enabled = isOn;

        /// <summary>Moves the player with everything that hangs from it, and the view.</summary>
        public void Teleport(Vector2 place)
        {
            Vector2 before = Player.transform.position;
            Vector2 change = place - before;
            Player.transform.position = place;
            foreach (Rigidbody2D part in playerParts)
            {
                if (part == null) continue;
                part.linearVelocity = Vector2.zero;
                part.position = part.gameObject == Player.gameObject ? place : part.position + change;
            }
            Physics2D.SyncTransforms();
            follower.OnTargetObjectWarped(follower.Follow, change);
            follower.ForceCameraPosition(new Vector3(place.x, place.y, follower.transform.position.z), Quaternion.identity);
            Camera.main.transform.position = follower.transform.position;
        }

        // ---- While playing ----

        void Update()
        {
            Shader.SetGlobalVector("_Disturbance", new Vector4(colony.LeaderPosition.x, colony.LeaderPosition.y, colony.LeaderVelocity.x, 0f));
            // The game draws a sight of its own in place of the arrow.
            Cursor.visible = (isOnTitle || menu.IsOpen) && Controls.InUse == InputKind.Keyboard;
            if (LevelMap.Current == null) return;
            MapView.Current.Reveal(LevelMap.Current, colony.LeaderPosition);
            Signal?.Tick(isPlaying && !hud.IsQuiet, colony.LeaderPosition, GameSpeed.RealDeltaTime);
            if (!isPlaying) return;

            float zoom = Player.GetComponent<DeepControls>().ZoomOut;
            if (Mathf.Abs(zoom) > 0f && Time.frameCount % 2 == 0) View.Zoom(-zoom);
            ChooseMusic();
            WatchCages();
        }

        void ChooseMusic()
        {
            if (Boss.Current != null && (Boss.Current.IsAwake || Boss.Current.Vitals.IsDead)) return;
            Vitals foe = Vitals.FindFoe(colony.LeaderVitals, colony.LeaderPosition, 19f);
            if (foe != null) dangerUntil = Time.time + 5f;
            score.Play(Time.time < dangerUntil ? "enemy" : plan.Music, Time.time < dangerUntil ? 1f : 4f);
        }

        void OnBossDefeated(Boss boss)
        {
            IsBossDefeated = true;
            foreach (Cage cage in Cage.All) cage.IsCalling = true;
        }

        IEnumerator DieAndReturn()
        {
            isPlaying = false;
            SetControl(false);
            hud.IsQuiet = true;
            Sounds.Play("deep_boom", 0.6f, 0.7f);
            score.Play("", 1.5f);
            yield return new WaitForSeconds(0.8f);
            yield return Fade(0f, 1f, 1.4f);
            Vector2 place = NearestRest();
            Teleport(place);
            Family.MakePeace();
            // Those who are left come along. The dead stay dead.
            foreach (ColonyFish fish in colony.Followers)
                fish.BringTo(LevelMap.Current.NearestOpen(place + Random.insideUnitCircle * 5f, 1.5f));
            Player.GetComponent<PlayerHealth>().Revive();
            Player.GetComponent<LeaderLight>().Recharge();
            yield return new WaitForSeconds(0.5f);
            SetControl(true);
            hud.IsQuiet = false;
            isPlaying = true;
            hud.Say(place == startPlace ? "you wake up where you began" : "you wake up by the berries", 3.5f);
            score.Play(plan.Music, 2f);
            yield return Fade(1f, 0f, 1.6f);
        }

        /// <summary>The closest berries that the player has been to, or where the level began.</summary>
        Vector2 NearestRest()
        {
            Vector2 best = startPlace;
            float bestDistance = Vector2.Distance(startPlace, colony.LeaderPosition);
            foreach (BerryPatch patch in BerryPatch.All)
            {
                if (!patch.IsKnown) continue;
                float distance = Vector2.Distance(patch.Middle, colony.LeaderPosition);
                if (distance >= bestDistance) continue;
                best = patch.Middle;
                bestDistance = distance;
            }
            return best;
        }

        IEnumerator Leave()
        {
            isLeaving = true;
            isPlaying = false;
            Player.GetComponent<PlayerHealth>().Protect(60f);
            SetControl(false);
            hud.IsQuiet = true;
            score.Play("journey", 2.5f, fromStart: true);
            Family.Gather();
            // The others stay behind and look after it.
            var left = new List<ColonyFish>();
            foreach (ColonyFish fish in colony.Followers)
                if (!fish.IsFamily) left.Add(fish);
            foreach (ColonyFish fish in left)
            {
                fish.Pause(true);
                fish.Think("icon_heart", 6f);
            }
            yield return SwimOut(Color.black);
            LevelPlan passage = Read(Passages[Level]);
            yield return Build(passage, passage.Find("start").Position);
            yield return Journey.Play(this, passage, Read(Levels[Level + 1]));
            yield return Load(Level + 1, comesIn: true);
            yield return Enter(false, comesIn: true);
        }

        /// <summary>On through the tunnel, into the dark or the light.</summary>
        IEnumerator SwimOut(Color into)
        {
            hud.ShowGoal(null);
            LevelPlan.Thing exit = plan.Find("exit");
            var route = new Route(colony.LeaderPosition, Exit, new Vector2(exit.Number(0, Exit.x), exit.Number(1, Exit.y)));
            const float Time = 4.2f;
            yield return SwimAlone(route, Time, t =>
            {
                hud.MarkThoughts();
                hud.Shade(Mathf.InverseLerp(Time - 1.8f, Time - 0.2f, t), into);
            });
            hud.Shade(1f, into);
            bars.SetActive(false);
        }

        // ---- The family ----

        /// <summary>So long nobody says what to do, in case the player finds out (seconds).</summary>
        const float Patience = 14f, ExitPatience = 30f;

        /// <summary>From when it finds the one in this level. Nothing is taught from there on.</summary>
        public bool IsWithFamily => hasFoundFamily;

        void WatchCages()
        {
            bool isFound = false, isShut = Cage.IsAnyShut;
            foreach (Cage cage in Cage.All) isFound |= cage.HasSeenPlayer && !cage.IsOpen;
            if (isFound && !hasFoundFamily)
            {
                hasFoundFamily = true;
                StartCoroutine(FindFamily());
            }
            if (isLeaving || Vector2.Distance(colony.LeaderPosition, Exit) > ExitRange) return;
            if (!isShut) StartCoroutine(IsLast ? End() : Leave());
            else if (Time.time > nextReminder)
            {
                nextReminder = Time.time + 6f;
                foreach (Cage cage in Cage.All)
                    if (!cage.IsOpen) cage.Blink(0.8f);
            }
        }

        /// <summary>Not a word: they know each other by their lights, which flash in turns and then together.</summary>
        IEnumerator FindFamily()
        {
            score.Play("family", 1.5f, fromStart: true);
            plan.UseMusic("family");
            hud.IsQuiet = true;
            View.Hold = 12f;
            Cage cage = Cage.All[0];
            var light = Player.GetComponent<LeaderLight>();
            // Its own light comes on first.
            yield return new WaitForSeconds(2f);
            light.Blink();
            yield return new WaitForSeconds(1.1f);
            if (!cage.IsOpen) cage.Blink(0.5f);
            foreach (ColonyFish fish in colony.Followers)
                if (fish.IsFamily) fish.Think("icon_heart", 4f);
            yield return new WaitForSeconds(1.1f);
            for (int i = 0; i < 2; i++)
            {
                light.Blink();
                if (!cage.IsOpen) cage.Blink(0.5f);
                yield return new WaitForSeconds(0.8f);
            }
            hud.IsQuiet = false;
            View.Hold = 0f;
            yield return new WaitForSeconds(Patience);
            if (cage.IsBitten) yield break;
            hud.ShowGoal($"{Controls.Name("mouth")}: bite");
            while (!cage.IsBitten) yield return null;
            hud.ShowGoal(null);
        }

        void OnCageOpened(Cage cage)
        {
            StartCoroutine(Reunite());
            StartCoroutine(PointOut());
        }

        /// <summary>The light and the current in the tunnel show the way. This is for those who don't see them.</summary>
        IEnumerator PointOut()
        {
            int level = Level;
            yield return new WaitForSeconds(ExitPatience);
            if (!isLeaving && Level == level) hud.ShowGoal("swim out through the tunnel");
        }

        /// <summary>Everyone is happy for a moment.</summary>
        IEnumerator Reunite()
        {
            yield return new WaitForSeconds(IsLast ? 1.6f : 0.9f);
            foreach (ColonyFish fish in colony.Followers)
            {
                if (!fish.IsFamily) continue;
                Splash.Ring(fish.Position, 4f, new Color(1f, 0.6f, 0.5f, 0.6f), 1.2f);
                fish.Think("icon_heart", 5f);
            }
            Player.GetComponent<PlayerInputManager>().PlayHappy();
            Sounds.Play("joined", 0.7f);
        }

        // ---- The end ----

        IEnumerator End()
        {
            isLeaving = true;
            isPlaying = false;
            Player.GetComponent<PlayerHealth>().Protect(1000f);
            SetControl(false);
            hud.IsQuiet = true;
            Family.Gather();
            yield return SwimOut(Homecoming.Glare);
            Unload();
            yield return null;
            yield return Homecoming.Play(this);

            StartOver();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        // ---- From the menu ----

        public void PlayLevelAgain() => Reload(Level);
        public void LeaveToTitle() => Reload(null);

        public void StartFromBeginning()
        {
            StartOver();
            Reload(null);
        }

        /// <param name="level">To start right away in a level, or null for the title.</param>
        void Reload(int? level)
        {
            StopAllCoroutines();
            StartCoroutine(FadeAndReload(level));
        }

        IEnumerator FadeAndReload(int? level)
        {
            isReloading = true;
            isPlaying = isOnTitle = false;
            menu.Close();
            SetControl(false);
            Player.GetComponent<PlayerHealth>().Protect(10f);
            yield return Fade(0f, 1f, 0.5f);
            StartAt = level;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        static void StartOver()
        {
            PlayerPrefs.SetInt(SavedLevel, 0);
            Family.Forget();
            Hints.Forget();
            PlayerPrefs.Save();
        }
    }
}
