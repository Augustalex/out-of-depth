using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Tells followers to stay where they are. At a home with room they move in. The light calls them back.</summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerHealth))]
    public sealed class StayCall : MonoBehaviour
    {
        const float FadeTime = 0.35f;
        static readonly Color Cool = new(0.55f, 0.85f, 1f, 0.8f);

        Call call;
        PlayerController player;
        PlayerHealth health;
        float power;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            call = new Call(Cool);
        }

        void OnDestroy() => call.Discard();

        /// <summary>See <see cref="Call.Press"/>.</summary>
        public void Press(float amount, bool hasDepth) => call.Press(amount, hasDepth);

        void Update()
        {
            Colony colony = Colony.Current;
            bool isCalling = call.IsPressed && colony != null && !health.IsDead && !player.IsCaught && !colony.Light.IsShining;
            if (isCalling && !call.IsOut)
            {
                call.Begin(ClosestDistance(colony));
                Sounds.Play("charm", 0.4f, 0.55f);
            }
            else if (!isCalling && call.IsOut)
            {
                call.End();
            }
            power = isCalling ? 1f : Mathf.MoveTowards(power, 0f, Time.deltaTime / FadeTime);
            call.Show(transform.position, power);
            if (!isCalling) return;

            call.Grow(Time.deltaTime);
            for (int i = colony.Followers.Count - 1; i >= 0; i--)
                if (Vector2.Distance(colony.Followers[i].Position, colony.LeaderPosition) <= call.Reach) colony.Followers[i].Stay();
        }

        static float ClosestDistance(Colony colony)
        {
            float closest = float.MaxValue;
            foreach (ColonyFish fish in colony.Followers)
                closest = Mathf.Min(closest, Vector2.Distance(fish.Position, colony.LeaderPosition));
            return closest;
        }
    }
}
