using UnityEngine;

namespace LightSnack
{
    /// <summary>Swaps the blowfish between its small and puffed-up bodies.</summary>
    public sealed class BlowFishController : MonoBehaviour
    {
        [SerializeField] GameObject smallStateObject;
        [SerializeField] GameObject bigStateObject;

        BodyController smallBody;
        FishSquisher squisher;
        BlowFishSoundController sounds;

        public bool IsPuffed { get; private set; }
        public bool IsMouthOpen => !IsPuffed && smallBody.IsMouthOpen;

        void Awake()
        {
            smallBody = smallStateObject.GetComponentInChildren<BodyController>(true);
            squisher = GetComponentInChildren<FishSquisher>(true);
            sounds = GetComponent<BlowFishSoundController>();
            ShowBody();
        }

        public void SetPuffed(bool isPuffed)
        {
            if (IsPuffed == isPuffed) return;
            IsPuffed = isPuffed;
            smallBody.SetMouthState(false);
            ShowBody();
            squisher.TriggerSquish(FishSquisher.SquishActionType.Attack);
            if (isPuffed) sounds.PlayPuffSound();
            else sounds.PlayCalmSound();
        }

        public void SetMouthOpen(bool isOpen)
        {
            smallBody.SetMouthState(isOpen);
            if (isOpen) sounds.PlayIdleSound();
        }

        void ShowBody()
        {
            smallStateObject.SetActive(!IsPuffed);
            bigStateObject.SetActive(IsPuffed);
        }
    }
}
