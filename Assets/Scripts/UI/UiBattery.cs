using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>A bulb that empties from the top as the light is used.</summary>
    public sealed class UiBattery : MonoBehaviour
    {
        const float LowBelow = 0.2f;

        [SerializeField, Tooltip("The lit bulb, drawn over the dark one")] Image lit;

        /// <summary>From 0 to 1.</summary>
        public void Show(float charge)
        {
            lit.fillAmount = charge;
            bool flickers = charge < LowBelow && Mathf.Repeat(Time.time * 6f, 1f) < 0.35f;
            lit.color = new Color(1f, 1f, 1f, flickers ? 0.45f : 1f);
        }
    }
}
