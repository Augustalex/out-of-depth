using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>
    /// Picks up weapons by itself: whatever lies close enough is slurped in, and kept far back in the mouth where nobody
    /// sees it. What there is no room for stays where it is.
    /// </summary>
    [RequireComponent(typeof(Stomach), typeof(PlayerMouth), typeof(PlayerController))]
    public sealed class Collector : MonoBehaviour
    {
        /// <summary>From the lips: where things start to come closer, and where they are taken.</summary>
        const float PullRange = 4.6f, TakeRange = 2.5f;
        /// <summary>The player's middle is this far behind its lips.</summary>
        const float BodyLength = 1.4f;
        const float PullSpeed = 11f;
        const float SlurpTime = 0.17f;

        readonly List<Morsel> coming = new();
        Stomach stomach;
        PlayerMouth mouth;
        PlayerController player;
        PlayerHealth health;
        Rigidbody2D body;

        sealed class Morsel
        {
            public Pickup Thing;
            public ItemKind Kind;
            public int Lives;
            public Vector2 From;
            public Vector3 Size;
            public float Progress;
        }

        void Awake()
        {
            stomach = GetComponent<Stomach>();
            mouth = GetComponent<PlayerMouth>();
            player = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            body = GetComponent<Rigidbody2D>();
        }

        bool HasRoomFor(ItemKind kind)
        {
            int count = stomach.Count(kind);
            foreach (Morsel morsel in coming)
                if (morsel.Kind == kind) count++;
            return count < kind.Most;
        }

        void FixedUpdate()
        {
            if (health.IsDead || player.IsCaught || !body.simulated) return;
            Vector2 lips = mouth.MouthPosition;
            for (int i = Pickup.All.Count - 1; i >= 0; i--)
            {
                Pickup thing = Pickup.All[i];
                float distance = Mathf.Min(Vector2.Distance(thing.Position, lips), Vector2.Distance(thing.Position, body.position) - BodyLength);
                if (distance > PullRange || !thing.IsFree || !HasRoomFor(thing.Kind)) continue;
                if (LevelMap.Current is { } map && !map.CanSee(lips, thing.Position, 0f)) continue;
                if (distance < TakeRange)
                {
                    Slurp(thing);
                    continue;
                }
                Vector2 pull = (lips - thing.Position).normalized * PullSpeed + body.linearVelocity * 0.5f;
                thing.Body.linearVelocity = Vector2.Lerp(thing.Body.linearVelocity, pull, 0.1f);
            }
        }

        void Slurp(Pickup thing)
        {
            thing.enabled = false;
            thing.Body.simulated = false;
            coming.Add(new Morsel { Thing = thing, Kind = thing.Kind, Lives = thing.Lives, From = thing.Position, Size = thing.transform.localScale });
            mouth.Sip();
        }

        // After the player has moved.
        void LateUpdate()
        {
            for (int i = coming.Count - 1; i >= 0; i--)
            {
                Morsel morsel = coming[i];
                // Gone with the level it lay in.
                if (morsel.Thing == null)
                {
                    coming.RemoveAt(i);
                    continue;
                }
                morsel.Progress += Time.deltaTime / SlurpTime;
                float t = Mathf.Clamp01(morsel.Progress);
                morsel.Thing.transform.position = Vector2.Lerp(morsel.From, mouth.Throat, t * t);
                morsel.Thing.transform.localScale = morsel.Size * Mathf.Lerp(1f, 0.35f, t * t);
                if (t < 1f) continue;
                coming.RemoveAt(i);
                Destroy(morsel.Thing.gameObject);
                stomach.Add(morsel.Kind, morsel.Lives);
            }
        }
    }
}
