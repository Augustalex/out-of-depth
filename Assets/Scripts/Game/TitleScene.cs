using System.Collections;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// The title hangs in the sky above the level. To begin, the bulb falls out of it into the sea and sinks all the way
    /// down to the fish that is waiting there with nothing on its line, and the view follows it without a cut.
    /// </summary>
    [DefaultExecutionOrder(1060)] // After the camera has found its place.
    public sealed class TitleScene : MonoBehaviour
    {
        const float ViewSize = 12f;
        /// <summary>From the surface up to the middle of the view.</summary>
        const float Height = 10.3f;
        /// <summary>From the top of a level without a sky up to the surface.</summary>
        const float Overhead = 26f;
        /// <summary>The bulb wiggles for so long before it falls (seconds).</summary>
        const float LooseTime = 0.55f;
        const float Gravity = 26f;
        /// <summary>From the splash until the fish has it: at least this, and more for every unit down (seconds).</summary>
        const float SinkTime = 3.3f, SinkTimePerUnit = 0.016f;
        const float Haste = 2.6f;
        /// <summary>How bright it is outside when the level itself gets no sun.</summary>
        const float Moonlight = 0.3f;

        DeepGame game;
        PlayerController player;
        LevelPlan plan;
        Stage stage;
        RectTransform title;
        CanvasGroup titleGroup;
        Graphic prompt;
        Image bulbPicture, flash;
        Sky sky;
        Spray spray;
        MusicController music;
        AmbiencePlayer ambience;
        AudioSource air;
        bool isCovered;
        float surface;
        Vector2 mouth;
        Vector2 top;

        /// <param name="title">The title on the screen, which will hang in the world.</param>
        public static TitleScene Create(DeepGame game, GameObject title)
        {
            var scene = new GameObject("Title Scene").AddComponent<TitleScene>();
            scene.game = game;
            scene.player = game.Player;
            scene.title = (RectTransform)title.transform;
            scene.Build();
            return scene;
        }

        void Build()
        {
            stage = Stage.Current;
            plan = stage.Plan;
            prompt = FindPrompt();
            if (!title.TryGetComponent(out titleGroup)) titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            bulbPicture = title.Find("Bulb").GetComponent<Image>();
            flash = title.Find("Light").GetComponent<Image>();
            isCovered = !stage.IsOpenToTheSky;
            surface = isCovered ? stage.Map.Size.y + Overhead : plan.Surface;
            sky = isCovered ? Sky.Create(transform, surface, plan.Night) : stage.GetComponentInChildren<Sky>();
            mouth = plan.TryFind("entrance", out LevelPlan.Thing entrance) ? entrance.Position : plan.Find("start").Position;
            if (isCovered)
            {
                sky.OpenShaft(mouth);
                stage.GetComponent<TerrainView>().ShowSurface(surface);
            }
            spray = Spray.Create(transform, surface);
            // Over open water the view comes down along the sun beams.
            top = new Vector2(isCovered ? mouth.x : game.CameraHome.x + 16f, surface + Height);

            music = FindAnyObjectByType<MusicController>();
            ambience = FindAnyObjectByType<AmbiencePlayer>();
            air = gameObject.AddComponent<AudioSource>();
            air.clip = GameContent.Get<AudioClip>("sea_air");
            air.loop = true;
            air.Play();

            player.GetComponent<PlayerHunger>().enabled = false;
            player.GetComponent<PlayerAim>().enabled = false;
            player.GetComponent<LeaderLight>().HasBulb = false;
            See(top, ViewSize, 0f);
        }

        /// <summary>The one that is painted asks for a key, which nobody has on a phone.</summary>
        Graphic FindPrompt()
        {
            var painted = title.Find("Prompt").GetComponent<Graphic>();
            if (!Controls.UsesTouch) return painted;
            painted.enabled = false;
            Lettering written = Lettering.Create(painted.transform, "touch\nto begin", 33f, Hud.Chalk);
            written.Weight = 0.085f;
            written.rectTransform.anchoredPosition = new Vector2(150f, 104f);
            return written;
        }

        void OnDestroy()
        {
            if (player != null) player.GetComponent<PlayerHunger>().enabled = true;
            if (!isCovered || stage == null || Stage.Current != stage) return;
            stage.GetComponent<TerrainView>().ShowSurface(plan.Surface);
            LightWater(1f);
        }

        /// <summary>Nothing may happen to the fish while nobody can help it.</summary>
        void Update() => player.GetComponent<PlayerHealth>().Protect(1f);

        /// <summary>Keeps the title in its place in the world.</summary>
        void LateUpdate()
        {
            Camera view = Camera.main;
            // Makes room for the menu.
            titleGroup.alpha = Mathf.MoveTowards(titleGroup.alpha, GameSpeed.IsPaused ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            float canvasHeight = ((RectTransform)title.parent).rect.height;
            float zoom = ViewSize / view.orthographicSize;
            title.localScale = Vector3.one * zoom;
            title.anchoredPosition = (top - (Vector2)view.transform.position) * (canvasHeight * 0.5f / view.orthographicSize);
        }

        /// <param name="part">How much of the way down it has come, from 0 to 1.</param>
        void See(Vector2 place, float size, float part)
        {
            game.LeadCamera(place);
            game.View.Place(size);
            if (isCovered) LightWater(part);
            float under = Mathf.InverseLerp(surface + 3f, surface - 5f, place.y);
            air.volume = 0.55f * (1f - under) * Settings.Sound;
            if (ambience != null) ambience.Loudness = under;
            if (music != null) music.Muffled = under;
        }

        /// <summary>From the light of this sky to that of the level.</summary>
        void LightWater(float part)
        {
            if (WaterLightFeature.Surroundings is not { } around) return;
            around.SurfaceHeight = Mathf.Lerp(surface, plan.Surface, part);
            around.SunBrightness = Mathf.Lerp(Mathf.Max(plan.SunBrightness, Moonlight), plan.SunBrightness, part);
        }

        /// <summary>The middle of the way down at a height.</summary>
        float WayAt(float height)
        {
            Vector2 home = game.CameraHome;
            if (!isCovered) return Mathf.Lerp(home.x, top.x, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(home.y, top.y, height)));
            // Cuts the corners, which is calmer to look at.
            if (height >= mouth.y) return Mathf.Lerp(mouth.x, Sky.ShaftMiddle(mouth, surface, height), 0.45f);
            return Mathf.Lerp(home.x, mouth.x, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(home.y, mouth.y, height)));
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        /// <summary>From the title to the fish. Pressing something again makes it faster.</summary>
        public IEnumerator Dive()
        {
            var light = player.GetComponent<LeaderLight>();
            SpriteRenderer bulb = TakeBulb(light.Lamp, out SpriteRenderer flare);
            var lamp = bulb.GetComponentInChildren<WaterLamp>();
            Vector2 start = bulb.transform.position;
            Vector3 startSize = bulb.transform.localScale;
            float fallTime = Mathf.Sqrt(2f * (start.y - surface) / Gravity);
            float splashAt = LooseTime + fallTime;
            float sinkTime = SinkTime + SinkTimePerUnit * (surface - game.CameraHome.y);
            float endsAt = splashAt + sinkTime;
            Vector2 splashOffset = Vector2.zero;
            bool isIn = false, isHurried = false;
            float speed = 1f, nextBubble = 0f;
            Sounds.Play("tick", 0.7f, 1.3f);

            for (float now = 0f; now < endsAt; now += Time.deltaTime * speed)
            {
                if (now > LooseTime && AnyInput.WasPressedThisFrame) isHurried = true;
                speed = Mathf.MoveTowards(speed, isHurried ? Haste : 1f, Time.deltaTime * 4f);
                SetAlpha(prompt, 1f - now / 0.35f);

                float part = Ease((now - LooseTime) / (endsAt - LooseTime));
                float height = Mathf.Lerp(top.y, game.CameraHome.y, part);
                var eye = new Vector2(WayAt(height), height);
                float middle = Mathf.Sin(part * Mathf.PI);
                See(eye, Mathf.Lerp(ViewSize, game.View.Resting, part) + middle * middle * 2f, part);

                Transform picture = light.Lamp.Picture.transform;
                Vector2 place;
                float turn;
                if (now < LooseTime)
                {
                    float shake = now / LooseTime;
                    place = start + Vector2.down * (0.12f * shake);
                    turn = Mathf.Sin(now * 34f) * 13f * shake;
                    lamp.Brightness = Mathf.PerlinNoise1D(now * 22f) > 0.42f ? 1f : 0.35f;
                }
                else if (now < splashAt)
                {
                    float fallen = now - LooseTime;
                    place = start + Vector2.down * (0.12f + 0.5f * Gravity * fallen * fallen);
                    turn = -70f * fallen * fallen;
                    lamp.Brightness = 1f;
                }
                else
                {
                    if (!isIn)
                    {
                        isIn = true;
                        splashOffset = new Vector2(start.x, surface) - eye;
                        sky.Ripple(start.x, 1.1f);
                        spray.Burst(start.x);
                        Sounds.Play("splash", 0.8f);
                        Splash.Flash(new Vector2(start.x, surface - 1f), new Color(1f, 0.87f, 0.63f), 5f, 26f, 0.8f);
                        if (music != null) music.SwitchMode(MusicController.GameMode.Silent);
                    }
                    float sunk = (now - splashAt) / sinkTime;
                    place = eye + Sink(splashOffset, (Vector2)picture.position - game.CameraHome, sunk, now - splashAt);
                    turn = Mathf.LerpAngle(-70f * fallTime * fallTime + Mathf.Sin((now - splashAt) * 2.3f) * 26f, picture.eulerAngles.z, Mathf.SmoothStep(0f, 1f, sunk * 1.6f - 0.6f));
                    Vector3 size = picture.lossyScale;
                    bulb.transform.localScale = Vector3.Lerp(startSize, new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), 1f), Mathf.SmoothStep(0f, 1f, sunk));
                    if (now > nextBubble && sunk < 0.8f)
                    {
                        nextBubble = now + Mathf.Lerp(0.05f, 0.25f, sunk);
                        spray.Bubble(place + Random.insideUnitCircle * 0.4f, Random.insideUnitCircle);
                    }
                    bulb.color = Color.Lerp(Color.white, light.Lamp.Picture.color, sunk);
                    LookAt(place, 1f - Mathf.SmoothStep(0f, 1f, sunk * 3f - 2f));
                }
                Color shine = flare.color;
                shine.a = Mathf.MoveTowards(shine.a, isIn ? 0f : lamp.Brightness, Time.deltaTime * (isIn ? 4f : 12f));
                flare.color = shine;
                bulb.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, 0f, turn));
                yield return null;
            }

            Receive(light);
            Destroy(bulb.gameObject);
        }

        /// <summary>The fish looks up at what is coming, and is level again when it is there.</summary>
        void LookAt(Vector2 place, float amount)
        {
            Vector2 offset = place - (Vector2)player.transform.position;
            if (offset.magnitude > 32f) return;
            float up = Mathf.Clamp01(offset.normalized.y) * 0.55f * amount;
            player.Look = new Vector2(player.Facing.x, up);
        }

        /// <summary>
        /// Where the bulb is in the view while it sinks: from where it went in, a bit further down and then swaying up to
        /// the end of the line.
        /// </summary>
        static Vector2 Sink(Vector2 from, Vector2 to, float part, float time)
        {
            float rise = Mathf.SmoothStep(0f, 1f, part), inwards = Mathf.SmoothStep(0f, 1f, part * 2.6f);
            float plunge = time * 3.2f * Mathf.Exp(1f - time * 3.2f) * 1.3f;
            float sway = Mathf.Sin(time * 2.1f) * 1.3f * Mathf.SmoothStep(0f, 1f, part * 4f) * Mathf.SmoothStep(0f, 1f, (1f - part) * 3f);
            float x = Mathf.Lerp(Mathf.Lerp(from.x, 0f, inwards), to.x, Mathf.SmoothStep(0f, 1f, part * 2f - 1f));
            return new Vector2(x + sway, Mathf.Lerp(from.y, to.y, rise) - plunge);
        }

        /// <summary>Takes the bulb out of the title, as something in the world in the same place.</summary>
        SpriteRenderer TakeBulb(WaterLamp model, out SpriteRenderer flare)
        {
            SpriteRenderer bulb = ToWorld(bulbPicture, 40);
            flare = ToWorld(flash, 39);
            flare.transform.SetParent(bulb.transform, true);
            var glow = new MaterialPropertyBlock();
            glow.SetFloat("_Emission", 1f);
            flare.SetPropertyBlock(glow);
            var lamp = new GameObject("Lamp").AddComponent<WaterLamp>();
            lamp.transform.SetParent(bulb.transform, false);
            lamp.Copy(model, bulb);
            bulbPicture.enabled = flash.enabled = false;
            return bulb;
        }

        SpriteRenderer ToWorld(Image picture, int order)
        {
            Canvas canvas = picture.canvas;
            Camera view = Camera.main;
            Vector2 place = view.ScreenToWorldPoint(RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, picture.rectTransform.position));
            float unit = view.orthographicSize * 2f / ((RectTransform)title.parent).rect.height;
            float size = picture.rectTransform.rect.height * unit / picture.sprite.bounds.size.y;
            return Pictures.Add(transform, picture.sprite, place, size, order, "Bulb", "Light");
        }

        void Receive(LeaderLight light)
        {
            light.HasBulb = true;
            player.Look = null;
            player.GetComponent<PlayerAim>().enabled = true;
            Color warm = new(1f, 0.87f, 0.63f);
            Splash.Flash(light.Place, warm, 5f, 30f, 0.9f);
            Splash.Ring(light.Place, 5f, new Color(warm.r, warm.g, warm.b, 0.6f), 0.9f, 0.16f);
            Sounds.Play("charm", 0.6f, 0.8f);
        }

        static void SetAlpha(Graphic graphic, float alpha)
        {
            Color colour = graphic.color;
            colour.a = Mathf.Clamp01(alpha);
            graphic.color = colour;
        }
    }
}
