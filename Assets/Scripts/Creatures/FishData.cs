using UnityEngine;

namespace LightSnack
{
    public sealed class FishData : MonoBehaviour
    {
        [SerializeField] Vector3 initialScale = Vector3.one;

        public Vector3 InitialScale => initialScale;

        void Awake() => transform.localScale = initialScale;
    }
}
