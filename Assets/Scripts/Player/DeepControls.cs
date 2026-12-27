using System;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack
{
    /// <summary>What only the deep has buttons for: the light, dodging, weapons and what to tell followers.</summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerInputManager), typeof(LeaderLight))]
    [RequireComponent(typeof(StayCall), typeof(Stomach), typeof(PlayerAim))]
    public sealed class DeepControls : MonoBehaviour
    {
        PlayerController player;
        PlayerInputManager input;
        Stomach stomach;
        PlayerAim aim;
        LeaderLight light;
        StayCall stayCall;
        EarlyPress dodge;

        public event Action Ram;
        public event Action Map;

        /// <summary>From -1 to 1: how fast to zoom out.</summary>
        public float ZoomOut { get; private set; }

        void Awake()
        {
            player = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputManager>();
            stomach = GetComponent<Stomach>();
            aim = GetComponent<PlayerAim>();
            light = GetComponent<LeaderLight>();
            stayCall = GetComponent<StayCall>();
            dodge = new EarlyPress(Dodge);
            input.Played += Play;
            input.LetGo += LetGo;
        }

        void OnDestroy()
        {
            input.Played -= Play;
            input.LetGo -= LetGo;
        }

        void Play(Controls controls)
        {
            light.Press(controls.Shine.Depth, controls.Shine.HasDepth);
            stayCall.Press(controls.Stay.Depth, controls.Stay.HasDepth);
            dodge.Update(controls.Dodge.WasPressed);
            aim.Point(controls);
            if (controls.Touch.IsCancelled) stomach.Relax();
            stomach.Hold(controls.Spit.IsHeld);
            if (controls.Browse.WasPressed) stomach.Browse(1);
            if (controls.BrowseBack.WasPressed) stomach.Browse(-1);
            for (int i = 0; i < controls.Weapons.Count; i++)
                if (controls.Weapons[i].WasPressed) stomach.Pick(i + 1);
            if (controls.Ram.WasPressed) Ram?.Invoke();
            if (controls.Map.WasPressed) Map?.Invoke();
            ZoomOut = controls.ZoomOut;
        }

        void LetGo()
        {
            light.Press(0f, false);
            stayCall.Press(0f, false);
            stomach.Relax();
            aim.LetGo();
            dodge.Forget();
            ZoomOut = 0f;
        }

        bool Dodge()
        {
            if (!player.TryDodge()) return false;
            Sounds.Play("dodge", 0.6f, UnityEngine.Random.Range(0.95f, 1.1f));
            return true;
        }
    }
}
