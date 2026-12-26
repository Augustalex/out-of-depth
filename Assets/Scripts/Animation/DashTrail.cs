using UnityEngine;

namespace LightSnack
{
    /// <summary>A streak and a burst of bubbles behind a dash.</summary>
    public sealed class DashTrail : MonoBehaviour
    {
        const float FadeTime = 0.28f;
        const int Bubbles = 14;

        TrailRenderer streak;
        ParticleSystem bubbles;
        float end;

        void Awake()
        {
            bubbles = GetComponentInChildren<BubbleController>(true)?.GetComponent<ParticleSystem>();
            streak = new GameObject("Streak").AddComponent<TrailRenderer>();
            streak.transform.SetParent(transform, false);
            streak.sharedMaterial = GameContent.Get<Material>("Glow Line");
            streak.time = FadeTime;
            streak.minVertexDistance = 0.2f;
            streak.sortingLayerName = "Characters";
            streak.sortingOrder = -30;
            streak.emitting = false;
        }

        void OnDisable()
        {
            streak.emitting = false;
            streak.Clear();
        }

        public void Play(float seconds, float width, float strength)
        {
            streak.widthCurve = AnimationCurve.EaseInOut(0f, width, 1f, 0f);
            streak.startColor = new Color(0.75f, 0.95f, 1f, strength);
            streak.endColor = new Color(0.75f, 0.95f, 1f, 0f);
            streak.Clear();
            streak.emitting = true;
            end = Time.time + seconds;
            if (bubbles != null) bubbles.Emit(Bubbles);
        }

        void Update()
        {
            if (streak.emitting && Time.time > end) streak.emitting = false;
        }
    }
}
