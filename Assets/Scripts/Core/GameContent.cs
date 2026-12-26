using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Every picture, sound, prefab, material and level by its file name, for things that are put together in code.
    /// Filled in by the menu Light Snack/Build Content.
    /// </summary>
    public sealed class GameContent : ScriptableObject
    {
        [SerializeField] Object[] items = System.Array.Empty<Object>();

        static GameContent loaded;

        readonly Dictionary<(System.Type, string), Object> byName = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => loaded = null;

        public static T Get<T>(string name) where T : Object =>
            Find<T>(name) ?? throw new KeyNotFoundException($"There is no {typeof(T).Name} called {name}. Run Light Snack/Build Content");

        /// <summary>The item, or null if there is none by that name.</summary>
        public static T Find<T>(string name) where T : Object
        {
            if (loaded == null)
            {
                loaded = Resources.Load<GameContent>("GameContent");
                loaded.byName.Clear();
                foreach (Object item in loaded.items)
                    if (item != null)
                        loaded.byName[(item.GetType(), item.name)] = item;
            }
            // The older pictures are sheets with a single sprite, which Unity named with a number.
            return loaded.byName.TryGetValue((typeof(T), name), out Object found)
                || loaded.byName.TryGetValue((typeof(T), name + "_0"), out found) ? (T)found : null;
        }

        /// <summary>All items called name_1, name_2 and so on.</summary>
        public static List<T> Numbered<T>(string name) where T : Object
        {
            var found = new List<T>();
            while (Find<T>($"{name}_{found.Count + 1}") is { } item) found.Add(item);
            return found;
        }

#if UNITY_EDITOR
        public void Fill(Object[] content) => items = content;
#endif
    }
}
