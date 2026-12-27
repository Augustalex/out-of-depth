using LightSnack.Bosses;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Makes a fish look like a small angler: one of the player's family.</summary>
    [RequireComponent(typeof(ColonyFish), typeof(Rigidbody2D))]
    public sealed class FamilyLook : MonoBehaviour
    {
        const int Order = 10;
        const float MaxPitch = 28f;

        ColonyFish fish;
        Rigidbody2D body;
        AnglerPuppet puppet;
        float light = 1f;

        internal void Dress(ColonyFish wearer)
        {
            fish = wearer;
            body = GetComponent<Rigidbody2D>();
            foreach (SpriteRenderer part in GetComponentsInChildren<SpriteRenderer>(true)) part.enabled = false;
            foreach (SpriteMask mask in GetComponentsInChildren<SpriteMask>(true)) mask.enabled = false;

            Family.Member looks = default;
            for (int i = 0; i < Family.Count; i++)
                if (Family.Get(i).Species == fish.Species.Name) looks = Family.Get(i);
            puppet = AnglerPuppet.Create(transform, looks.Size, looks.Tint, looks.Light, Order);
            // The body has a size of its own.
            puppet.transform.localScale /= transform.localScale.x;
            puppet.Lamp.Configure(looks.Light, 1.3f, 0.25f, 14f);
            fish.Vitals.Hurt += (_, _, _) => puppet.Flinch(3f);
        }

        void LateUpdate()
        {
            light = Mathf.MoveTowards(light, fish.IsGone ? 0f : 1f, Time.deltaTime * 2f);
            puppet.Lamp.Brightness = light * (0.92f + 0.08f * Mathf.Sin(Time.time * 7f));
            if (fish.IsGone) return;
            Vector2 velocity = body.linearVelocity;
            puppet.FacesRight = fish.FacesRight;
            puppet.Pitch = Mathf.Clamp(velocity.y * 4f, -MaxPitch, MaxPitch) * Mathf.Clamp01(velocity.magnitude);
            puppet.Effort = 0.5f + velocity.magnitude * 0.2f;
            puppet.Mouth = fish.IsLunging ? 1f : fish.IsAngry ? 0.4f : 0f;
            puppet.Look = fish.Interest - fish.Position;
        }
    }
}
