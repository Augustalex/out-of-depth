using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>The family swimming with the player where there is no level: between levels, and home.</summary>
    public sealed class Escort : MonoBehaviour
    {
        const float TopSpeed = 14f;

        sealed class Swimmer
        {
            public AnglerPuppet Puppet;
            public Vector2 Place;
            public Vector2 Velocity;
            public Vector2 Offset;
            public float Phase;
        }

        readonly List<Swimmer> swimmers = new();
        Rigidbody2D leader;

        public static Escort Create(Transform parent, PlayerController player)
        {
            var escort = new GameObject("Escort").AddComponent<Escort>();
            escort.transform.SetParent(parent, false);
            escort.leader = player.GetComponent<Rigidbody2D>();
            for (int i = 0; i < Family.Count; i++)
                if (Family.IsAlong(i)) escort.Add(i);
            return escort;
        }

        void Add(int number)
        {
            Family.Member member = Family.Get(number);
            float side = swimmers.Count % 2 == 0 ? 1f : -1f;
            var swimmer = new Swimmer
            {
                Offset = new Vector2(-3.4f - swimmers.Count * 1.5f, side * (1.7f + 0.5f * swimmers.Count)), Phase = number * 2.1f,
                Puppet = AnglerPuppet.Create(transform, member.Size, member.Tint, member.Light, 30 + number * 40),
            };
            swimmer.Puppet.Lamp.Configure(member.Light, 1.3f, 0.25f, 14f);
            swimmer.Place = leader.position + swimmer.Offset;
            swimmer.Puppet.transform.position = swimmer.Place;
            swimmers.Add(swimmer);
        }

        void Update()
        {
            foreach (Swimmer swimmer in swimmers)
            {
                Vector2 wobble = new(Mathf.Sin(Time.time * 0.7f + swimmer.Phase), Mathf.Sin(Time.time * 1.1f + swimmer.Phase * 2f));
                Vector2 goal = leader.position + swimmer.Offset + wobble * 0.6f;
                Vector2 wanted = leader.linearVelocity + (goal - swimmer.Place) * 1.6f;
                swimmer.Velocity = Vector2.Lerp(swimmer.Velocity, Vector2.ClampMagnitude(wanted, TopSpeed), 1f - Mathf.Exp(-3f * Time.deltaTime));
                swimmer.Place += swimmer.Velocity * Time.deltaTime;
                AnglerPuppet puppet = swimmer.Puppet;
                puppet.transform.position = swimmer.Place;
                if (Mathf.Abs(swimmer.Velocity.x) > 0.5f) puppet.FacesRight = swimmer.Velocity.x > 0f;
                puppet.Pitch = Mathf.Clamp(swimmer.Velocity.y * 4f, -28f, 28f);
                puppet.Effort = 0.5f + swimmer.Velocity.magnitude * 0.15f;
                puppet.Look = leader.position - swimmer.Place;
            }
        }
    }
}
