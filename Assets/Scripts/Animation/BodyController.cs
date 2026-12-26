using UnityEngine;

namespace LightSnack
{
    /// <summary>Swaps between the open-mouth and closed-mouth bodies.</summary>
    public sealed class BodyController : MonoBehaviour
    {
        [SerializeField] GameObject mouthOpenObject;
        [SerializeField] GameObject mouthClosedObject;

        public bool IsMouthOpen { get; private set; }

        void Awake() => Apply();

        public void SetMouthState(bool isOpen)
        {
            if (IsMouthOpen == isOpen) return;
            IsMouthOpen = isOpen;
            Apply();
        }

        void Apply()
        {
            mouthOpenObject.SetActive(IsMouthOpen);
            mouthClosedObject.SetActive(!IsMouthOpen);
        }
    }
}
