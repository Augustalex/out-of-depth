using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// How far a call to the fish reaches. A tap reaches only the closest one. Held down it reaches further and further,
    /// faster and faster. A trigger sets the reach directly, by how deep it is pressed.
    /// </summary>
    public sealed class Call
    {
        const float LeastPress = 0.06f;
        /// <summary>Where it starts when nobody is close.</summary>
        const float ShortReach = 3f;
        /// <summary>How far away the closest fish can be and still hear a tap.</summary>
        const float FarthestTap = 9f;
        const float FullReach = 18f;
        const float Acceleration = 11f;
        const float TriggerSpeed = 40f;

        readonly LineRenderer edge;
        readonly Color colour;
        float shortest;
        float growth;
        float press;
        bool isAnalog;

        public Call(Color colour)
        {
            this.colour = colour;
            edge = Splash.Ring(null, 72, colour, 0.16f);
            edge.enabled = false;
        }

        public bool IsPressed => press > LeastPress;
        public bool IsOut { get; private set; }
        public float Reach { get; private set; }
        /// <summary>The reach as a part of the longest one, from 0 to 1.</summary>
        public float Part => Reach / FullReach;

        /// <summary>How hard the button is pressed, from 0 to 1. Buttons that are only on or off grow over time.</summary>
        public void Press(float amount, bool hasDepth)
        {
            press = amount;
            isAnalog = hasDepth;
        }

        /// <summary>Starts a call that reaches just the closest fish, unless that one is far away.</summary>
        public void Begin(float closest)
        {
            IsOut = true;
            shortest = closest < FarthestTap ? closest + 0.05f : ShortReach;
            Reach = shortest;
            growth = 0f;
        }

        public void Grow(float deltaTime)
        {
            if (isAnalog)
            {
                float wanted = Mathf.Lerp(shortest, FullReach, Mathf.InverseLerp(LeastPress, 0.95f, press));
                Reach = Mathf.MoveTowards(Reach, wanted, TriggerSpeed * deltaTime);
                return;
            }
            growth += Acceleration * deltaTime;
            Reach = Mathf.Min(FullReach, Reach + growth * deltaTime);
        }

        public void End() => IsOut = false;

        /// <summary>Draws the edge, brightest while it is out.</summary>
        public void Show(Vector2 place, float brightness)
        {
            if (edge == null) return;
            edge.enabled = brightness > 0.01f;
            if (!edge.enabled) return;
            Splash.SetRing(edge, place, Reach, 0.015f, Time.time * 4f);
            Color faded = colour;
            faded.a *= brightness;
            edge.startColor = edge.endColor = faded;
        }

        public void Discard()
        {
            if (edge != null) Object.Destroy(edge.gameObject);
        }
    }
}
