using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Takes an object and everything attached to it out of the physics, and puts it back.</summary>
    public sealed class PausedBodies
    {
        readonly List<Rigidbody2D> bodies = new();

        public void Pause(Component root)
        {
            foreach (Rigidbody2D body in root.GetComponentsInChildren<Rigidbody2D>())
            {
                if (!body.simulated) continue;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.simulated = false;
                bodies.Add(body);
            }
        }

        public void Resume()
        {
            foreach (Rigidbody2D body in bodies)
                if (body != null)
                    body.simulated = true;
            bodies.Clear();
        }
    }
}
