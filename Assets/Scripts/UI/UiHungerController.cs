using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>The fish that shows how well fed the player is, which is also its health.</summary>
    public sealed class UiHungerController : MonoBehaviour
    {
        const float LowBelow = 0.3f;
        /// <summary>A sudden loss of more than this is a wound.</summary>
        const float Wound = 0.05f;
        static readonly Color Alarm = new(1f, 0.36f, 0.3f);

        [SerializeField] Image fullFishImage;

        float shown = 1f;
        float flash;

        public void Show(float hunger)
        {
            if (shown - hunger > Wound) flash = 1f;
            shown = hunger;
        }

        void Update()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.6f);
            float pulse = shown < LowBelow ? 0.5f + 0.5f * Mathf.Sin(Time.time * 6f) : 0f;
            fullFishImage.color = Color.Lerp(Color.white, Alarm, Mathf.Max(flash, pulse));
            fullFishImage.fillAmount = Mathf.MoveTowards(fullFishImage.fillAmount, shown, Time.deltaTime * 0.7f);
            transform.localScale = Vector3.one * (1f + 0.12f * flash * Mathf.Abs(Mathf.Sin(flash * 9f)));
        }
    }
}
