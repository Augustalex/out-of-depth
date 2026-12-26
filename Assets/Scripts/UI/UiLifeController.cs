using UnityEngine;

namespace LightSnack
{
    /// <summary>Shows one lit bulb per remaining life.</summary>
    public sealed class UiLifeController : MonoBehaviour
    {
        [SerializeField] UiLifeLightBulbController[] lightBulbs;

        public void ShowLives(int lives)
        {
            for (int i = 0; i < lightBulbs.Length; i++) lightBulbs[i].SetLit(i < lives);
        }
    }
}
