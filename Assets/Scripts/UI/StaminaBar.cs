using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>Shows how much stamina there is, what was just spent, and when there was too little.</summary>
    public sealed class StaminaBar : MonoBehaviour
    {
        static readonly Vector2 Place = new(306f, 38f), IconPlace = new(82f, 38f), Size = new(400f, 40f);
        const float IconSize = 46f;
        /// <summary>How much room it needs below the other bars.</summary>
        public const float Height = 38f;
        /// <summary>What was spent stays for a moment, and then runs out (seconds, bars per second).</summary>
        const float LossWaits = 0.35f, LossSpeed = 0.7f;
        static readonly Color Full = new(0.56f, 0.86f, 0.8f), Tired = new(0.62f, 0.62f, 0.62f), Spent = new(0.95f, 0.92f, 0.86f, 0.85f);

        PlayerController player;
        Stamina stamina;
        Image back, loss, fill, icon;
        float shown = 1f, shownLoss = 1f;
        float lossRunsAt;
        float refusal;

        public static StaminaBar Create(Transform parent)
        {
            var bar = new GameObject("Stamina", typeof(RectTransform)).AddComponent<StaminaBar>();
            bar.transform.SetParent(parent, false);
            MapView.Stretch((RectTransform)bar.transform);
            bar.back = bar.Add("stamina_back", Place, Size);
            bar.loss = bar.AddFilled(Spent);
            bar.fill = bar.AddFilled(Full);
            bar.icon = bar.Add("icon_stamina", IconPlace, Vector2.one * IconSize);
            return bar;
        }

        public void Show(PlayerController whose) => player = whose;

        /// <summary>The player has none before it wakes up, which is after this was made.</summary>
        bool HasStamina()
        {
            if (stamina != null) return true;
            if (player == null || player.Stamina == null) return false;
            stamina = player.Stamina;
            stamina.Refused += () => refusal = 1f;
            return true;
        }

        Image Add(string picture, Vector2 place, Vector2 size) => Hud.AddImage(transform, picture, Vector2.zero, place, size, Color.white);

        Image AddFilled(Color colour)
        {
            Image made = Add("stamina_fill", Place, Size);
            made.color = colour;
            made.type = Image.Type.Filled;
            made.fillMethod = Image.FillMethod.Horizontal;
            return made;
        }

        void LateUpdate()
        {
            if (!HasStamina()) return;
            if (stamina.Amount < shown - 0.05f) lossRunsAt = Time.time + LossWaits;
            shown = stamina.Amount;
            if (Time.time > lossRunsAt) shownLoss = Mathf.MoveTowards(shownLoss, shown, LossSpeed * Time.deltaTime);
            shownLoss = Mathf.Max(shownLoss, shown);
            refusal = Mathf.MoveTowards(refusal, 0f, Time.deltaTime * 2.2f);

            fill.fillAmount = Part(shown);
            loss.fillAmount = Part(shownLoss);
            Color colour = stamina.IsExhausted ? Color.Lerp(Tired, Hud.Coral, 0.5f + 0.5f * Mathf.Sin(Time.time * 9f)) : shown < Stamina.DodgeCost ? Hud.Coral : Full;
            fill.color = Color.Lerp(colour, Hud.Coral, refusal);
            back.color = icon.color = Color.Lerp(Color.white, Hud.Coral, Mathf.Max(refusal, stamina.IsExhausted ? 0.6f : 0f));
            var shake = new Vector2(Mathf.Sin(refusal * 34f) * 9f * refusal, 0f);
            foreach (Image part in new[] { back, loss, fill }) part.rectTransform.anchoredPosition = Place + shake;
            icon.rectTransform.anchoredPosition = IconPlace + shake;
        }

        /// <summary>The picture is clear at its round ends.</summary>
        static float Part(float amount) => amount <= 0f ? 0f : Mathf.Lerp(0.05f, 0.975f, amount);
    }
}
