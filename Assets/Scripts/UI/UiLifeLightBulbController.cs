using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    [RequireComponent(typeof(Image))]
    public sealed class UiLifeLightBulbController : MonoBehaviour
    {
        [SerializeField] Sprite onSprite;
        [SerializeField] Sprite offSprite;

        // Not cached: this is called rarely, and may run before the UI is first shown.
        public void SetLit(bool isLit) => GetComponent<Image>().sprite = isLit ? onSprite : offSprite;
    }
}
