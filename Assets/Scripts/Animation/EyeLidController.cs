using UnityEngine;

namespace LightSnack
{
    public sealed class EyeLidController : MonoBehaviour
    {
        public enum EyeState { Open, Normal, Closed }

        [SerializeField] GameObject eyesOpenObject;
        [SerializeField] GameObject eyesNormalObject;
        [SerializeField] GameObject eyesClosedObject;

        EyeState state = EyeState.Normal;

        void Awake() => Apply();

        public void SetEyeState(EyeState newState)
        {
            if (state == newState) return;
            state = newState;
            Apply();
        }

        void Apply()
        {
            Show(eyesOpenObject, EyeState.Open);
            Show(eyesNormalObject, EyeState.Normal);
            Show(eyesClosedObject, EyeState.Closed);
        }

        void Show(GameObject eyes, EyeState shownIn)
        {
            if (eyes != null) eyes.SetActive(state == shownIn);
        }
    }
}
