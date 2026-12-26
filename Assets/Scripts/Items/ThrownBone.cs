using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>Bones that are spat hard enough hurt the first enemy they hit.</summary>
    public sealed class ThrownBone : MonoBehaviour
    {
        const float LeastSpeed = 6f;

        void FixedUpdate()
        {
            var body = GetComponent<Rigidbody2D>();
            if (body.linearVelocity.magnitude < LeastSpeed)
            {
                Destroy(this);
                return;
            }
            if (Projectile.FindHit(body.position, 0.5f) is not { } target) return;
            target.TakeHit(1f, Colony.Current.LeaderVitals, body.position - body.linearVelocity);
            Sounds.Play("hit_1", body.position, 0.7f);
            Destroy(this);
        }
    }
}
