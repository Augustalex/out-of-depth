using LightSnack.Simulation;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Works the big fish's jaw: it hangs open at the sight of prey and gapes before a lunge.</summary>
    public sealed class BadFishController : MonoBehaviour
    {
        const float AjarJaw = 0.45f;

        [SerializeField] BigFishRig rig;

        FishAgent agent;

        public bool IsMouthOpen { get; private set; }

        /// <summary>How far the jaw is open while it has something in its mouth.</summary>
        public float? Grip { get; set; }

        void Awake() => agent = GetComponent<FishAgent>();

        public void SetMouthOpen(bool isOpen)
        {
            IsMouthOpen = isOpen;
            bool isAttacking = agent.Phase is HuntPhase.WindUp or HuntPhase.Lunge;
            rig.JawTarget = Grip ?? (!isOpen ? 0f : isAttacking ? 1f : AjarJaw);
        }
    }
}
