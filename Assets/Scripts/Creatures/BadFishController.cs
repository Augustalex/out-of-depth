using UnityEngine;

namespace LightSnack
{
    public sealed class BadFishController : MonoBehaviour
    {
        [SerializeField] BodyController bodyController;
        [SerializeField] FishSquisher fishSquisher;

        public void SetMouthOpen(bool isOpen) => bodyController.SetMouthState(isOpen);

        public void PlayBite()
        {
            SetMouthOpen(false);
            fishSquisher.TriggerSquish(FishSquisher.SquishActionType.Attack);
        }
    }
}
