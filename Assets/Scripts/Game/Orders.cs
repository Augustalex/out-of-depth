using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Lets followers ram boulders, and shows how many it takes.</summary>
    [RequireComponent(typeof(DeepControls))]
    public sealed class Orders : MonoBehaviour
    {
        DeepControls controls;
        Boulder boulder;

        void Awake()
        {
            controls = GetComponent<DeepControls>();
            controls.Ram += Ram;
        }

        void OnDestroy() => controls.Ram -= Ram;

        void Update()
        {
            Colony colony = Colony.Current;
            if (colony == null || colony.LeaderPosition == default) return;
            boulder = Boulder.Nearest(colony.LeaderPosition);
            if (boulder == null) return;
            Hud.Current.Prompt(boulder.Place, boulder.IsRammed ? "heave!"
                : colony.Followers.Count >= boulder.Strength ? $"{DeepControls.Key("ram")}: ram it together"
                : $"too heavy: {colony.Followers.Count} of {boulder.Strength} followers");
        }

        void Ram()
        {
            if (boulder != null) Sounds.Play(boulder.TryRam() ? "growl" : "refuse", 0.5f);
        }
    }
}
