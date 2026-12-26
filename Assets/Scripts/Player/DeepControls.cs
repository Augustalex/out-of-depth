using System;
using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>The buttons that only the deep has: the light, dodging, the stomach and what to tell followers.</summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerInputManager), typeof(LeaderLight))]
    [RequireComponent(typeof(StayCall))]
    public sealed class DeepControls : MonoBehaviour
    {
        InputAction shine;
        InputAction dodge;
        InputAction spit;
        InputAction next;
        InputAction previous;
        InputAction act;
        InputAction stay;
        InputAction map;
        InputAction zoom;
        InputAction happy;
        LeaderLight light;
        StayCall stayCall;

        /// <summary>Whether the last thing touched was a gamepad.</summary>
        public static bool UsesGamepad { get; private set; }

        /// <summary>Do what can be done here: feast, or ram a boulder.</summary>
        public event Action Act;
        public event Action Map;

        /// <summary>From -1 to 1: how fast to zoom out.</summary>
        public float ZoomOut { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => UsesGamepad = false;

        /// <summary>What to press, in as few letters as possible.</summary>
        public static string Key(string action) => (action, UsesGamepad) switch
        {
            ("shine", false) => "F", ("shine", true) => "LT",
            ("dodge", false) => "C", ("dodge", true) => "B",
            ("spit", false) => "V", ("spit", true) => "X",
            ("browse", false) => "Q", ("browse", true) => "LB",
            ("act", false) => "E", ("act", true) => "Y",
            ("stay", false) => "R", ("stay", true) => "RT",
            ("map", false) => "M", ("map", true) => "SELECT",
            ("mouth", false) => "SPACE", ("mouth", true) => "A",
            ("sprint", false) => "SHIFT", ("sprint", true) => "RB",
            ("move", false) => "WASD", ("move", true) => "STICK",
            _ => "?",
        };

        void Awake()
        {
            light = GetComponent<LeaderLight>();
            stayCall = GetComponent<StayCall>();
            var player = GetComponent<PlayerController>();
            var stomach = GetComponent<Stomach>();
            var basics = GetComponent<PlayerInputManager>();
            basics.HasHappyButton = false;

            shine = Pressure("<Keyboard>/f", "<Keyboard>/l", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            dodge = Button("<Keyboard>/c", "<Keyboard>/k", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            spit = Button("<Keyboard>/v", "<Keyboard>/j", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            next = Button("<Keyboard>/tab", "<Keyboard>/q", "<Gamepad>/leftShoulder", "<Gamepad>/dpad/right");
            previous = Button("<Gamepad>/dpad/left");
            act = Button("<Keyboard>/e", "<Gamepad>/buttonNorth");
            stay = Pressure("<Keyboard>/r", "<Mouse>/middleButton", "<Gamepad>/rightTrigger");
            map = Button("<Keyboard>/m", "<Gamepad>/select");
            happy = Button("<Keyboard>/h", "<Gamepad>/dpad/down");
            zoom = new InputAction(type: InputActionType.Value, expectedControlType: "Axis");
            zoom.AddBinding("<Gamepad>/rightStick/y");

            dodge.performed += _ =>
            {
                if (player.TryDodge()) Sounds.Play("dodge", 0.6f, UnityEngine.Random.Range(0.95f, 1.1f));
            };
            spit.performed += _ => stomach.Spit();
            next.performed += _ => stomach.Browse(1);
            previous.performed += _ => stomach.Browse(-1);
            act.performed += _ => Act?.Invoke();
            map.performed += _ => Map?.Invoke();
            happy.performed += _ => basics.PlayHappy();
        }

        static InputAction Button(params string[] keys) => Bind(new InputAction(type: InputActionType.Button), keys);

        /// <summary>For triggers, where it matters how deep they are pressed.</summary>
        static InputAction Pressure(params string[] keys) => Bind(new InputAction(type: InputActionType.Value, expectedControlType: "Axis"), keys);

        static InputAction Bind(InputAction action, string[] keys)
        {
            foreach (string key in keys) action.AddBinding(key);
            return action;
        }

        InputAction[] All => new[] { shine, dodge, spit, next, previous, act, stay, map, zoom, happy };

        static bool HasDepth(InputAction action) => action.activeControl?.device is Gamepad;

        void OnEnable()
        {
            foreach (InputAction action in All) action.Enable();
        }

        void OnDisable()
        {
            foreach (InputAction action in All) action.Disable();
            ZoomOut = 0f;
            light.Press(0f, false);
            stayCall.Press(0f, false);
        }

        void OnDestroy()
        {
            foreach (InputAction action in All) action.Dispose();
        }

        void Update()
        {
            light.Press(shine.ReadValue<float>(), HasDepth(shine));
            stayCall.Press(stay.ReadValue<float>(), HasDepth(stay));
            float stick = zoom.ReadValue<float>();
            ZoomOut = Mathf.Abs(stick) < 0.25f ? 0f : -stick;
            if (Gamepad.current is { } pad && pad.lastUpdateTime > (Keyboard.current?.lastUpdateTime ?? 0.0) && pad.wasUpdatedThisFrame) UsesGamepad = true;
            else if (Keyboard.current is { wasUpdatedThisFrame: true } || Mouse.current is { leftButton: { wasPressedThisFrame: true } }) UsesGamepad = false;
        }
    }
}
