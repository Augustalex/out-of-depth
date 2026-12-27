using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>One level in the scene: its shape, its rock and the ways through it.</summary>
    public sealed class Stage : MonoBehaviour
    {
        const float RoofThickness = 40f;

        public static Stage Current { get; private set; }

        public LevelPlan Plan { get; private set; }
        public LevelMap Map { get; private set; }
        public PathFinder Paths { get; private set; }
        /// <summary>Whether the surface is within the level.</summary>
        public bool IsOpenToTheSky => Plan.Surface <= Map.Size.y;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        public static Stage Build(LevelPlan plan)
        {
            var stage = new GameObject("Stage").AddComponent<Stage>();
            Current = stage;
            stage.Plan = plan;
            stage.Map = new LevelMap(plan);
            stage.Paths = new PathFinder(stage.Map);
            stage.gameObject.AddComponent<TerrainView>().Show(stage.Map, plan,
                GameContent.Get<Material>("Terrain"), GameContent.Get<Material>("Cave Walls"));
            stage.AddRoof();
            if (stage.IsOpenToTheSky) Sky.Create(stage.transform, plan.Surface, plan.Night);
            WaterLightFeature.Surroundings = new WaterLightFeature.Environment
            {
                SurfaceHeight = plan.Surface, SunBrightness = plan.SunBrightness, Tint = plan.Water,
            };
            return stage;
        }

        /// <summary>Blows a hole in the rock.</summary>
        public void Carve(Vector2 centre, float radius)
        {
            Map.Carve(centre, radius);
            GetComponent<TerrainView>().Reshape(centre, radius + 2f);
            Paths.Refresh();
        }

        void AddRoof()
        {
            var roof = gameObject.AddComponent<BoxCollider2D>();
            float height = Mathf.Min(Map.Surface, Map.Size.y);
            roof.size = new Vector2(Map.Size.x, RoofThickness);
            roof.offset = new Vector2(Map.Size.x * 0.5f, height + RoofThickness * 0.5f);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            WaterLightFeature.Surroundings = null;
            Paths.Dispose();
            Map.Dispose();
        }
    }
}
