using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    public sealed class UiHungerController : MonoBehaviour
    {
        [SerializeField] Image fullFishImage;

        public void Show(float hunger) => fullFishImage.fillAmount = hunger;
    }
}
