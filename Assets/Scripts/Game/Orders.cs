using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Lets followers feast or ram boulders, and shows what can be done where the player is.</summary>
    [RequireComponent(typeof(DeepControls))]
    public sealed class Orders : MonoBehaviour
    {
        DeepControls controls;
        Pasture pasture;
        Boulder boulder;

        void Awake()
        {
            controls = GetComponent<DeepControls>();
            controls.Act += Act;
        }

        void OnDestroy() => controls.Act -= Act;

        void Update()
        {
            Colony colony = Colony.Current;
            if (colony == null || colony.LeaderPosition == default) return;
            Vector2 place = colony.LeaderPosition;
            pasture = Site.Nearest<Pasture>(place, Site.Reach + 3f);
            boulder = pasture != null ? null : Boulder.Nearest(place);
            if (pasture != null) Hud.Current.Prompt(pasture.Ground + Vector2.up * 3.6f, AboutFood(colony));
            else if (boulder != null) Hud.Current.Prompt(boulder.Place, AboutBoulder(colony));
            else if (Site.Nearest<Nest>(place, Site.Reach) is { } nest) Hud.Current.Prompt(nest.Ground + Vector2.down * 2.6f, AboutHome(nest, colony));
        }

        string AboutFood(Colony colony) =>
            Pasture.Open == pasture ? $"{DeepControls.Key("act")}: enough"
            : !pasture.HasFood ? "growing back"
            : colony.Followers.Count == 0 ? "food for followers"
            : $"{DeepControls.Key("act")}: feast";

        string AboutBoulder(Colony colony) =>
            boulder.IsRammed ? "heave!"
            : colony.Followers.Count >= boulder.Strength ? $"{DeepControls.Key("act")}: ram it together"
            : $"too heavy: {colony.Followers.Count} of {boulder.Strength} followers";

        static string AboutHome(Nest nest, Colony colony) =>
            !nest.IsFull && colony.Followers.Count > 0 ? $"{DeepControls.Key("stay")}: move in"
            : nest.Crew.Count == 0 ? "a home for two or more"
            : nest.Crew.Count == 1 ? "needs one more" : "";

        void Act()
        {
            if (pasture != null) Sounds.Play(pasture.ToggleFeast() ? "harvest" : "refuse", 0.6f);
            else if (boulder != null) Sounds.Play(boulder.TryRam() ? "growl" : "refuse", 0.5f);
        }
    }
}
