using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>
    /// Where the player points: at the mouse, or along the right stick. Shows a sight there, and turns the fish towards
    /// it while it is about to spit.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerMouth), typeof(Stomach))]
    public sealed class PlayerAim : MonoBehaviour
    {
        /// <summary>A mouse that nobody touches for so long is not in use (seconds).</summary>
        const float MouseRest = 8f;
        /// <summary>Remembers the stick for a moment, since it springs back when it is let go of (seconds).</summary>
        const float StickMemory = 0.25f;
        /// <summary>Keeps looking the same way for a moment after it has spat (seconds).</summary>
        const float LookOn = 0.3f;
        const float FoeRange = 19f;
        static readonly Color Chalk = new(0.95f, 0.9f, 0.84f);
        static readonly Color Gold = new(1f, 0.84f, 0.5f);

        PlayerController player;
        PlayerMouth mouth;
        Stomach stomach;
        Vector2? pointer;
        float pointedAt = float.NegativeInfinity;
        Vector2 stick;
        float stickUntil;
        float lookUntil;

        /// <summary>The stick is held in a direction right now.</summary>
        public bool IsStickOut { get; private set; }

        /// <summary>The place in the water under the mouse, or null when the mouse is not in use.</summary>
        public Vector2? Target =>
            pointer is { } place && Time.time < pointedAt + MouseRest ? Camera.main.ScreenToWorldPoint(place) : null;

        /// <summary>The direction of the stick, or null when it is not in use.</summary>
        public Vector2? Stick => Time.time < stickUntil ? stick : TowardsFoe();

        /// <summary>A thumb that only holds the button leaves the aiming to the fish.</summary>
        Vector2? TowardsFoe()
        {
            if (!Controls.UsesTouch || pointer != null || !stomach.IsAiming || Colony.Current is not { } colony) return null;
            Vitals foe = Vitals.FindFoe(colony.LeaderVitals, colony.LeaderPosition, FoeRange);
            return foe != null ? (foe.Position - colony.LeaderPosition).normalized : null;
        }

        void Awake()
        {
            player = GetComponent<PlayerController>();
            mouth = GetComponent<PlayerMouth>();
            stomach = GetComponent<Stomach>();
        }

        void OnDisable() => LetGo();

        /// <summary>Call every frame.</summary>
        public void Point(Controls controls)
        {
            pointer = controls.Pointer;
            if (controls.IsPointing) pointedAt = Time.time;
            IsStickOut = controls.AimStick != Vector2.zero;
            if (!IsStickOut) return;
            stick = controls.AimStick;
            stickUntil = Time.time + StickMemory;
        }

        public void LetGo()
        {
            pointer = null;
            IsStickOut = false;
            stickUntil = lookUntil = 0f;
            if (player != null) player.Look = null;
        }

        /// <summary>Where it wants to spit from here, or null when nothing points anywhere.</summary>
        public Vector2? DirectionFrom(Vector2 from)
        {
            Vector2? way = Target is { } target ? target - from : Stick;
            return way is { sqrMagnitude: > 0.01f } found ? found.normalized : null;
        }

        /// <summary>It still has to turn around before it can spit there.</summary>
        public bool IsTurning => DirectionFrom(player.transform.position) is { } way && player.IsTurnedAwayFrom(way);

        void Update()
        {
            bool isAiming = stomach.IsAiming || mouth.State == MouthState.Aiming || IsStickOut && stomach.Selected != null;
            if (isAiming) lookUntil = Time.time + LookOn;
            player.Look = Time.time < lookUntil && !player.IsCaught ? DirectionFrom(player.transform.position) : null;
        }

        void LateUpdate()
        {
            if (Hud.Current == null || Hud.Current.IsQuiet || LevelMap.Current == null || MapView.Current is { IsMap: true }) return;
            if (Target is not { } target) return;
            bool canSpit = stomach.Selected != null || mouth.IsLoaded;
            bool isOnTarget = canSpit && Thrown.FindHit(target) != null;
            Color colour = isOnTarget ? Gold : Chalk;
            colour.a = canSpit ? 0.95f : 0.45f;
            Hud.Current.Mark("dot", target, 8f, colour);
            if (canSpit) Hud.Current.Mark("slot", target, isOnTarget ? 46f : 34f, colour);
        }
    }
}
