using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;
using UnityEngine.Events;

namespace LightSnack.Items
{
    /// <summary>Cans, jars and snus. The player bites them open, and the followers eat what comes out.</summary>
    public static class Provisions
    {
        public static void Create(Transform parent, Vector2 place, string kind)
        {
            if (kind == "snus")
            {
                GameObject tin = Object.Instantiate(GameContent.Get<GameObject>("Snus"), LevelMap.Current.NearestOpen(place, 0.9f), Quaternion.identity, parent);
                tin.GetComponent<Edible>().onEaten.AddListener(() => Spill(tin, parent, 6));
                return;
            }

            GameObject made = Pickup.MakeLoose(parent, "food_" + kind, LevelMap.Current.NearestOpen(place, 0.9f), 0.62f, 3);
            var food = made.AddComponent<Edible>();
            food.BreaksWhenBitten = true;
            food.onEaten = new UnityEvent();
            food.onEaten.AddListener(() =>
            {
                Spill(made, parent, kind == "jar" ? 12 : 9);
                GameObject empty = Pickup.MakeLoose(parent, $"food_{kind}_open", made.transform.position, 0.62f, 3);
                empty.GetComponent<Rigidbody2D>().linearVelocity = Random.insideUnitCircle * 3f;
                Object.Destroy(empty, 40f);
            });
        }

        static void Spill(GameObject from, Transform parent, int crumbs)
        {
            Vector2 place = from.transform.position;
            Crumb.Scatter(place, crumbs, parent);
            Splash.Ring(place, 3f, new Color(1f, 0.85f, 0.6f, 0.5f));
            Sounds.Play("open_can", place);
        }
    }
}
