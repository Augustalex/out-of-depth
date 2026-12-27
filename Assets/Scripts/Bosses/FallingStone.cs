using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Bosses
{
    /// <summary>Comes loose from the roof after a warning. Some leave something to spit back.</summary>
    public sealed class FallingStone : MonoBehaviour
    {
        const float Warning = 0.75f;
        const float FallSpeed = 21f;

        Vitals sender;
        float age;
        int number;
        SpriteRenderer drawn;

        public static void Drop(Transform parent, Vector2 below, Vitals sender, int number)
        {
            if (LevelMap.Current.RoofAbove(LevelMap.Current.NearestOpen(below, 1.5f)) is not { } roof) return;
            SpriteRenderer drawn = Pictures.Add(parent, "boulder", roof, Random.Range(0.42f, 0.62f), 95, "Rock");
            Color colour = Stage.Current.Plan.Rock;
            colour.a = 1f;
            drawn.color = colour;
            var stone = drawn.gameObject.AddComponent<FallingStone>();
            stone.drawn = drawn;
            stone.sender = sender;
            stone.number = number;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age < Warning)
            {
                // Dust, and a stone that is about to let go.
                transform.position += (Vector3)(Random.insideUnitCircle * (0.6f * Time.deltaTime));
                if (Random.value < Time.deltaTime * 9f) Splash.Debris(transform.position, drawn.color, 1, 1.5f, 0.4f);
                return;
            }
            float speed = Mathf.Min(FallSpeed, (age - Warning) * 34f);
            transform.position += Vector3.down * (speed * Time.deltaTime);
            transform.Rotate(0f, 0f, 90f * Time.deltaTime);
            Vector2 place = transform.position;

            foreach (Vitals other in Vitals.Active)
            {
                if (other.Side != Side.Colony || Vector2.Distance(other.Position, place) > other.Radius + 1.3f) continue;
                other.TakeHit(4f, sender, place + Vector2.up);
                Break(place);
                return;
            }
            if (LevelMap.Current.Distance(place) < 0.6f && age > Warning + 0.35f) Break(place);
        }

        void Break(Vector2 place)
        {
            Splash.Debris(place, drawn.color, 8, 8f, 0.7f);
            Sounds.Play("debris", place, 0.6f);
            Shake.Add(0.15f);
            if (number % 6 == 0) Spittable.CreatePebble(transform.parent, place + Vector2.up);
            else if (number % 3 == 0) Pickup.Create(transform.parent, place + Vector2.up, "bomb");
            Destroy(gameObject);
        }
    }
}
