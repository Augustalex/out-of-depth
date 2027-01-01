#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LightSnack.Tests
{
    public sealed class FamilySignalTests : DeepTest
    {
        static Image Mark(string name) => Hud.Current.GetComponentsInChildren<Image>()
            .FirstOrDefault(i => i.enabled && i.transform.parent.name == "Marks" && i.sprite != null && i.sprite.name == name);

        [UnityTest]
        public IEnumerator OnlyActiveTimeCountsAndOnlyCaptivesCall()
        {
            yield return Begin();
            var signal = new FamilySignal();
            Vector2 from = PlayerBody.position;
            Cage far = Cage.All.Single();
            Cage.Create(DeepGame.Content, from + Vector2.right * 90f, 0);
            Cage near = Cage.All.Last();
            signal.Tick(false, from, 40f);
            signal.Tick(true, from, 19.9f);
            GameSpeed.IsPaused = true;
            signal.Tick(true, from, 200f);
            GameSpeed.IsPaused = false;
            Assert.IsNull(signal.Caller);
            signal.Tick(true, from, 0.11f);
            Assert.AreSame(near, signal.Caller);
            Assert.IsFalse(MapView.Current.HasSeen(near.transform.position));
            signal.Draw(Hud.Current, ((RectTransform)Hud.Current.transform).rect.size, true);
            Assert.IsFalse(MapView.Current.HasSeen(near.transform.position));
            for (int i = 0; i < 3; i++) near.GetComponentInChildren<Edible>().Resists();
            signal.Tick(true, from, 179.9f);
            Assert.IsNull(signal.Caller);
            signal.Tick(true, from, 0.1f);
            Assert.AreSame(far, signal.Caller);
            for (int i = 0; i < 3; i++) far.GetComponentInChildren<Edible>().Resists();
            signal.Tick(true, from, 180f);
            Assert.IsNull(signal.Caller);
        }

        [UnityTest]
        public IEnumerator TheChartRemembersTheBearingInTheFog()
        {
            yield return Begin();
            yield return Frames(3);
            var caller = Cage.All.Single();
            var place = (Vector2)caller.transform.position;
            Game.Signal.Tick(true, PlayerBody.position, 20f);
            yield return Frames(2);
            Image arrow = Mark("icon_arrow");
            Assert.IsNotNull(arrow);
            Vector2 bearing = place - (Vector2)Camera.main.transform.position;
            Assert.Greater(Vector2.Dot(arrow.transform.right, bearing.normalized), 0.99f);
            var pulse = DeepGame.Content.Find("Family pulse").GetComponent<AudioSource>();
            Assert.AreEqual("family_call", pulse.clip.name);
            Assert.Greater(Camera.main.transform.InverseTransformPoint(pulse.transform.position).x, 0f);
            Game.Signal.Tick(true, place + Vector2.right * 100f, 0.1f);
            Assert.Less(Camera.main.transform.InverseTransformPoint(pulse.transform.position).x, 0f);
            Game.Signal.Tick(true, PlayerBody.position, 10f);
            yield return Frames(2);
            Assert.IsNull(Mark("icon_arrow"));
            Game.View.Place(84f);
            yield return Frames(5);
            Assert.IsNotNull(Mark("icon_arrow"));
            Game.LeadCamera(place - Vector2.right * 60f);
            yield return Frames(5);
            Assert.IsTrue(MapView.Current.IsMap);
            Assert.IsFalse(MapView.Current.HasSeen(place));
            Assert.IsNull(Mark("icon_arrow"));
            var heart = Mark("icon_heart");
            Assert.IsNotNull(heart);
            float scale = ((RectTransform)Hud.Current.transform).rect.height / 168f;
            float offset = Vector2.Distance(Hud.Current.ToView(place), heart.rectTransform.anchoredPosition) / scale;
            Assert.That(offset, Is.InRange(1f, 24f));
        }
    }
}
#endif
