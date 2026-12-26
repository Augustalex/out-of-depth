using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Gives orders to followers at farms, homes and boulders, and shows which ones there are.</summary>
    [RequireComponent(typeof(DeepControls))]
    public sealed class Orders : MonoBehaviour
    {
        DeepControls controls;
        Site site;
        Boulder boulder;

        /// <summary>The place that orders would go to, or null.</summary>
        public Site Site => site;

        void Awake()
        {
            controls = GetComponent<DeepControls>();
            controls.Work += Work;
            controls.Guard += Guard;
            controls.Recall += Recall;
        }

        void OnDestroy()
        {
            controls.Work -= Work;
            controls.Guard -= Guard;
            controls.Recall -= Recall;
        }

        void Update()
        {
            Colony colony = Colony.Current;
            if (colony == null || colony.LeaderPosition == default) return;
            site = Site.Nearest(colony.LeaderPosition, Site.Reach);
            boulder = site != null ? null : Boulder.Nearest(colony.LeaderPosition);
            if (site != null) PromptSite();
            else if (boulder != null) PromptBoulder(colony);
        }

        void PromptSite()
        {
            string text = "";
            if (site.NextWorker() != null) text += $"{DeepControls.Key("work")}: {site.Offer}";
            else if (site.Crew.Count == 0) text += site is Farm ? "needs workers" : "needs a pair";
            if (site.NextGuard() != null) text += $"   {DeepControls.Key("guard")}: guard";
            if (site.IsInUse) text += $"   {DeepControls.Key("recall")}: call back";
            Hud.Current.Prompt(site.Ground + Vector2.down * 2.6f, text.Trim());
        }

        void PromptBoulder(Colony colony)
        {
            string text = boulder.IsRammed ? "heave!"
                : colony.Followers.Count >= boulder.Strength ? $"{DeepControls.Key("work")}: ram it together"
                : $"too heavy: {colony.Followers.Count} of {boulder.Strength} followers";
            Hud.Current.Prompt(boulder.Place, text);
        }

        void Work()
        {
            if (site != null)
            {
                if (site.SettleNext()) Sounds.Play(site is Farm ? "plant" : "joined", site.Middle, 0.7f);
                else Sounds.Play("refuse", 0.4f);
            }
            else if (boulder != null)
            {
                Sounds.Play(boulder.TryRam() ? "growl" : "refuse", 0.5f);
            }
        }

        void Guard()
        {
            if (site == null) return;
            Sounds.Play(site.PostGuard() ? "joined" : "refuse", 0.5f, 0.8f);
        }

        void Recall()
        {
            if (site == null || site.Recall() == 0) return;
            Sounds.Play("charm", 0.4f, 1.2f);
        }
    }
}
