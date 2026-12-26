using System.Collections;
using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using Unity.Cinemachine;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Runs the game: the title, the levels, what happens after death, the journeys in between, and the end.</summary>
    public sealed class DeepGame : MonoBehaviour
    {
        const string SavedLevel = "deep.level";
        const float ExitRange = 7f;
        const float DeepAppetite = 0.34f;
        const float MapSize = 84f;
        const float HungerAfterDeath = 0.6f;
        static readonly string[] Levels = { "1_shelf", "2_forest", "3_deep" };
        static readonly Vector3 CameraDamping = new(0.9f, 0.9f, 0f);
        /// <summary>Where the fish is on the title screen, to the left of its name.</summary>
        static readonly Vector2 TitlePlace = new(-0.31f, 0.1f);

        Transform content;
        LevelPlan plan;
        Colony colony;
        Hud hud;
        Score score;
        Hints hints;
        GameObject title;
        GameObject prompt;
        GameObject bars;
        CinemachineCamera follower;
        CinemachinePositionComposer composer;
        Rigidbody2D[] playerParts;
        Vector2 startPlace;
        bool isPlaying;
        bool isLeaving;
        float dangerUntil;

        /// <summary>Set before the scene is loaded to start right away in a level. Used by tests.</summary>
        public static int? StartAt { get; set; }

        public static DeepGame Current { get; private set; }

        public PlayerController Player { get; private set; }
        public PlayerCameraController View { get; private set; }
        public int Level { get; private set; }
        public Vector2 Exit { get; private set; }
        public bool IsBossDefeated { get; private set; }
        public bool IsPlaying => isPlaying;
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
            body.AddComponent<Stomach>();
            body.AddComponent<DeepControls>();
            body.AddComponent<Orders>();
            var health = body.GetComponent<PlayerHealth>();
            health.EndsGame = false;
            health.Died += () => StartCoroutine(DieAndReturn());
            body.GetComponent<PlayerHunger>().Appetite = DeepAppetite;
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
            Camera.main.gameObject.AddComponent<Shake>();
            follower = FindAnyObjectByType<CinemachineCamera>();
            if (follower.TryGetComponent(out composer)) composer.Damping = CameraDamping;
            playerParts = body.GetComponentsInChildren<Rigidbody2D>(true);

            Boss.Defeated += OnBossDefeated;
            Camp.Conquered += _ => hud.Say("this place is yours now", 3.5f, new Color(1f, 0.84f, 0.5f));
            Camp.RaidStarted += (_, site) => hud.Say(site is Farm ? "raiders are going for a farm!" : "raiders are going for a home!", 3.5f, new Color(0.86f, 0.42f, 0.34f));
            Nest.Born += _ => { };
        }

        void OnDestroy()
        {
            Boss.Defeated -= OnBossDefeated;
            if (Current == this) Current = null;
            Time.timeScale = 1f;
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
            if (!skipsTitle) Frame(TitlePlace);
            yield return Load(first);
            if (!skipsTitle) yield return ShowTitle(first);
            Frame(Vector2.zero);
            title.SetActive(false);
            FindAnyObjectByType<MusicController>().SwitchMode(MusicController.GameMode.Silent);
            hints.Begin(colony);
            yield return Enter(!skipsTitle);
        }

        // ---- Title ----

        /// <summary>Where on the screen the camera keeps the player: 0 is the middle, 0.5 the edge.</summary>
        void Frame(Vector2 place)
        {
            if (composer != null) composer.Composition.ScreenPosition = place;
        }

        IEnumerator ShowTitle(int first)
        {
            Lettering again = null;
            if (first > 0)
            {
                again = Lettering.Create(hud.transform, "n: start over", 20f, new Color(0.914f, 0.847f, 0.827f, 0.8f), TextAnchor.LowerRight);
                RectTransform corner = again.rectTransform;
                corner.anchorMin = corner.anchorMax = new Vector2(1f, 0f);
                corner.anchoredPosition = new Vector2(-90f, 80f);
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                hud.Shade(1f - t, Color.black);
                yield return null;
            }
            hud.Shade(0f, Color.black);
            prompt.SetActive(true);
            while (!AnyInput.WasPressedThisFrame) yield return null;
            if (first > 0 && UnityEngine.InputSystem.Keyboard.current is { nKey: { wasPressedThisFrame: true } })
            {
                PlayerPrefs.SetInt(SavedLevel, 0);
                Hints.Forget();
                yield return Fade(0f, 1f, 0.5f);
                yield return Load(0);
            }
            if (again != null) Destroy(again.gameObject);
        }

        // ---- Levels ----

        IEnumerator Load(int number)
        {
            Unload();
            // Lets everything that was destroyed go away first.
            yield return null;
            Level = number;
            plan = LevelPlan.Read(GameContent.Get<TextAsset>(Levels[number]).text);
            Stage stage = Stage.Build(plan);
            content = new GameObject("Content").transform;
            startPlace = plan.Find("start").Position;
            Exit = plan.Find("exit").Position;
            IsBossDefeated = isLeaving = false;
            Teleport(startPlace);
            colony.Arrive();
            Garden.Grow(stage, content);
            Population.Create(plan, content);
            MapView.Current.Begin(stage.Map);
            Player.GetComponent<PlayerHealth>().Revive();
        }

        void Unload()
        {
            if (content != null) Destroy(content.gameObject);
            if (Stage.Current != null) Destroy(Stage.Current.gameObject);
            content = null;
        }

        IEnumerator Enter(bool showsName)
        {
            score.Play(plan.Music, 3f, fromStart: true);
            PlayerPrefs.SetInt(SavedLevel, Level);
            PlayerPrefs.Save();
            SetControl(true);
            hud.IsQuiet = false;
            bars.SetActive(true);
            isPlaying = true;
            if (showsName) hud.Say(plan.Name, 4f);
            yield return Fade(1f, 0f, 1.4f);
        }

        IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / time)
            {
                hud.Shade(Mathf.Lerp(from, to, t), Color.black);
                yield return null;
            }
            hud.Shade(to, Color.black);
        }

        void SetControl(bool isOn)
        {
            Player.GetComponent<PlayerInputManager>().enabled = isOn;
            Player.GetComponent<DeepControls>().enabled = isOn;
            Player.GetComponent<LeaderLight>().SetHeld(false);
        }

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
            if (LevelMap.Current == null) return;
            MapView.Current.Reveal(LevelMap.Current, colony.LeaderPosition);
            if (!isPlaying) return;

            float zoom = Player.GetComponent<DeepControls>().ZoomOut;
            if (Mathf.Abs(zoom) > 0f && Time.frameCount % 2 == 0) View.Zoom(-zoom);
            ChooseMusic();
            if (IsLast) WatchCages();
            else if (IsBossDefeated && !isLeaving && Vector2.Distance(colony.LeaderPosition, Exit) < ExitRange) StartCoroutine(Leave());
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
            hud.Say(IsLast ? "something is moving behind the stone" : "the way down is open", 4.5f, new Color(1f, 0.84f, 0.5f));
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
            Vector2 place = NearestBed();
            Teleport(place);
            // Those who are left come along. The dead stay dead.
            foreach (ColonyFish fish in colony.Followers)
                fish.BringTo(LevelMap.Current.NearestOpen(place + Random.insideUnitCircle * 5f, 1.5f));
            Player.GetComponent<PlayerHealth>().Revive();
            var hunger = Player.GetComponent<PlayerHunger>();
            hunger.Hunger = Mathf.Max(hunger.Hunger, HungerAfterDeath);
            colony.Reputation.Forget();
            yield return new WaitForSecondsRealtime(0.5f);
            SetControl(true);
            hud.IsQuiet = false;
            isPlaying = true;
            hud.Say(place == startPlace ? "you wake up where you began" : "you wake up at home", 3.5f);
            score.Play(plan.Music, 2f);
            yield return Fade(1f, 0f, 1.6f);
        }

        /// <summary>The closest home where somebody lives, or where the level began.</summary>
        Vector2 NearestBed()
        {
            Vector2 best = startPlace;
            float bestDistance = float.MaxValue;
            foreach (Site site in Site.All)
            {
                if (site is not Nest nest || !nest.IsInUse && !nest.IsConquered) continue;
                float distance = Vector2.Distance(site.Middle, colony.LeaderPosition);
                if (distance >= bestDistance) continue;
                best = site.Middle;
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
            // They stay behind and look after it.
            var left = new List<ColonyFish>(colony.Followers);
            foreach (ColonyFish fish in left)
            {
                fish.Pause(true);
                fish.Think("icon_heart", 6f);
            }
            if (left.Count > 0) hud.Say("they will not follow you into the deep", 3.4f);
            View.Hold = 15f;
            for (float t = 0f; t < 4.2f; t += Time.deltaTime)
            {
                // Lets them say goodbye, then dives.
                Player.SetMoveInput(t < 1.6f ? Vector2.zero : new Vector2(0.12f, -1f));
                hud.MarkThoughts();
                hud.Shade(Mathf.InverseLerp(2.8f, 4.1f, t), Color.black);
                yield return null;
            }
            LevelPlan next = LevelPlan.Read(GameContent.Get<TextAsset>(Levels[Level + 1]).text);
            Unload();
            bars.SetActive(false);
            yield return null;
            yield return Journey.Play(this, Level + 1, next.Name, next.Subtitle);
            yield return Load(Level + 1);
            yield return Enter(false);
        }

        // ---- The end ----

        bool hasFoundFamily;

        void WatchCages()
        {
            if (!hasFoundFamily)
            {
                foreach (Cage cage in Cage.All)
                    if (cage.HasSeenPlayer) hasFoundFamily = true;
                if (hasFoundFamily) StartCoroutine(FindFamily());
                return;
            }
            if (Cage.All.Count == 0 || isLeaving) return;
            foreach (Cage cage in Cage.All)
                if (!cage.IsOpen) return;
            StartCoroutine(End());
        }

        IEnumerator FindFamily()
        {
            score.Play("family", 1.5f, fromStart: true);
            plan.UseMusic("family");
            hud.IsQuiet = true;
            View.Hold = 12f;
            yield return new WaitForSeconds(3f);
            hud.Say("they have lights like yours", 3.5f);
            yield return new WaitForSeconds(4.2f);
            hud.Say("it is your family", 4f, new Color(1f, 0.84f, 0.5f));
            yield return new WaitForSeconds(2.5f);
            hud.IsQuiet = false;
            View.Hold = 0f;
            hud.ShowGoal($"{DeepControls.Key("mouth")}: bite the locks open");
        }

        IEnumerator End()
        {
            isLeaving = true;
            hud.ShowGoal(null);
            yield return new WaitForSeconds(2.5f);
            isPlaying = false;
            Player.GetComponent<PlayerHealth>().Protect(1000f);
            SetControl(false);
            hud.IsQuiet = true;
            View.Hold = 8f;
            yield return new WaitForSeconds(3f);
            foreach (Cage cage in Cage.All) Splash.Ring(cage.Prisoner.transform.position, 4f, new Color(1f, 0.6f, 0.5f, 0.6f), 1.2f);
            Player.GetComponent<PlayerInputManager>().PlayHappy();
            Sounds.Play("joined", 0.7f);
            yield return new WaitForSeconds(3.5f);
            yield return Fade(0f, 1f, 2.5f);

            string[] lines =
            {
                "together again", "a light snack", "art and music\ngustaf blix", "sound design\niram al-ojaili",
                "programmer\naugust alexandersson", "more music\nkevin macleod\nstellardrone\nsei mutsuki (peritune)\nemma_ma, holiznacc0",
                "thank you for playing",
            };
            foreach (string line in lines)
            {
                Lettering text = Lettering.Create(hud.transform, line, line.Contains('\n') ? 34f : 62f, new Color(0.914f, 0.847f, 0.827f));
                for (float t = 0f; t < 4.6f; t += Time.deltaTime)
                {
                    text.Written = t / 1.6f;
                    text.color = new Color(0.914f, 0.847f, 0.827f, Mathf.Clamp01((4.6f - t) * 1.5f));
                    yield return null;
                }
                Destroy(text.gameObject);
            }
            PlayerPrefs.SetInt(SavedLevel, 0);
            Hints.Forget();
            PlayerPrefs.Save();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
