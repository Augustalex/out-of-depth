using System;
using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>The buttons that only the deep has: the light, dodging, the stomach and orders to followers.</summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerInputManager))]
    public sealed class DeepControls : MonoBehaviour
    {
        InputAction shine;
        InputAction dodge;
        InputAction spit;
        InputAction next;
        InputAction previous;
        InputAction work;
        InputAction guard;
        InputAction recall;
        InputAction map;
        InputAction zoom;
        InputAction happy;

        /// <summary>Whether the last thing touched was a gamepad.</summary>
        public static bool UsesGamepad { get; private set; }

        public event Action Work;
        public event Action Guard;
        public event Action Recall;
        public event Action Map;

        /// <summary>From -1 to 1: how fast to zoom out.</summary>
        public float ZoomOut { get; private set; }
        /// <summary>Set while there is a place here to give orders at.</summary>
        public bool HasOrders { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => UsesGamepad = false;

        /// <summary>What to press, in as few letters as possible.</summary>
        public static string Key(string action) => (action, UsesGamepad) switch
        {
            ("shine", false) => "F", ("shine", true) => "LT",
            ("dodge", false) => "C", ("dodge", true) => "B",
            ("spit", false) => "V", ("spit", true) => "X",
            ("browse", false) => "Q", ("browse", true) => "LB",
            ("work", false) => "E", ("work", true) => "Y",
            ("guard", false) => "G", ("guard", true) => "LEFT",
            ("recall", false) => "R", ("recall", true) => "RIGHT",
            ("map", false) => "M", ("map", true) => "SELECT",
            ("mouth", false) => "SPACE", ("mouth", true) => "A",
            ("sprint", false) => "SHIFT", ("sprint", true) => "RT",
            ("move", false) => "WASD", ("move", true) => "STICK",
            _ => "?",
        };

        void Awake()
        {
            var light = GetComponent<LeaderLight>();
            var player = GetComponent<PlayerController>();
            var stomach = GetComponent<Stomach>();
            var basics = GetComponent<PlayerInputManager>();
            basics.HasHappyButton = false;

            shine = Button("<Keyboard>/f", "<Keyboard>/l", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            dodge = Button("<Keyboard>/c", "<Keyboard>/k", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            spit = Button("<Keyboard>/v", "<Keyboard>/j", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            next = Button("<Keyboard>/tab", "<Keyboard>/q", "<Gamepad>/rightShoulder");
            previous = Button("<Gamepad>/leftShoulder");
            work = Button("<Keyboard>/e", "<Gamepad>/buttonNorth");
            guard = Button("<Keyboard>/g", "<Gamepad>/dpad/left");
            recall = Button("<Keyboard>/r", "<Gamepad>/dpad/right");
            map = Button("<Keyboard>/m", "<Gamepad>/select");
            happy = Button("<Keyboard>/h", "<Gamepad>/dpad/down");
            zoom = new InputAction(type: InputActionType.Value, expectedControlType: "Axis");
            zoom.AddBinding("<Gamepad>/rightStick/y");

            shine.started += _ => light.SetHeld(true);
            shine.canceled += _ => light.SetHeld(false);
            dodge.performed += _ =>
            {
                if (player.TryDodge()) Sounds.Play("dodge", 0.6f, UnityEngine.Random.Range(0.95f, 1.1f));
            };
            spit.performed += _ => stomach.Spit();
            next.performed += _ => stomach.Browse(1);
            previous.performed += _ => stomach.Browse(-1);
            work.performed += _ => Work?.Invoke();
            guard.performed += _ => Guard?.Invoke();
            recall.performed += _ => Recall?.Invoke();
            map.performed += _ => Map?.Invoke();
            happy.performed += _ => basics.PlayHappy();
        }

        static InputAction Button(params string[] keys)
        {
            var action = new InputAction(type: InputActionType.Button);
            foreach (string key in keys) action.AddBinding(key);
            return action;
        }

        InputAction[] All => new[] { shine, dodge, spit, next, previous, work, guard, recall, map, zoom, happy };

        void OnEnable()
        {
            foreach (InputAction action in All) action.Enable();
        }

        void OnDisable()
        {
            foreach (InputAction action in All) action.Disable();
            ZoomOut = 0f;
        }

        void OnDestroy()
        {
            foreach (InputAction action in All) action.Dispose();
        }

        void Update()
        {
            float stick = zoom.ReadValue<float>();
            ZoomOut = Mathf.Abs(stick) < 0.25f ? 0f : -stick;
            if (Gamepad.current is { } pad && pad.lastUpdateTime > (Keyboard.current?.lastUpdateTime ?? 0.0) && pad.wasUpdatedThisFrame) UsesGamepad = true;
            else if (Keyboard.current is { wasUpdatedThisFrame: true } || Mouse.current is { leftButton: { wasPressedThisFrame: true } }) UsesGamepad = false;
        }
    }
}
