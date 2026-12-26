using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Runs the game: the title, the levels and what comes between them.</summary>
    public sealed class DeepGame : MonoBehaviour
    {
        void Start()
        {
            LevelPlan plan = LevelPlan.Read(GameContent.Get<TextAsset>("1_shelf").text);
            Stage.Build(plan);
        }
    }
}
