using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>The tail fin that shows the stamina. It empties from the top, down to its bones.</summary>
    public sealed class StaminaFin : MonoBehaviour
    {
        /// <summary>Left of the fish that shows the health. The layout of the scene leaves room for it.</summary>
        static readonly Vector2 Place = new(110f, 105f);
        const float Size = 94f;
        /// <summary>The end of its stem, which it wags around.</summary>
        static readonly Vector2 Root = new(0.5f, 0.02f);
        /// <summary>What was spent stays for a moment, and then runs out (seconds, tails per second).</summary>
        const float LossWaits = 0.35f, LossSpeed = 0.7f;
        static readonly Color Spent = new(1f, 1f, 1f, 0.45f), Tired = new(0.62f, 0.62f, 0.62f), Alarm = new(1f, 0.36f, 0.3f);

        PlayerController player;
        Stamina stamina;
        Image bones, loss, flesh;
        float shown = 1f, shownLoss = 1f;
        float lossRunsAt;
        float refusal;

        public static StaminaFin Create(Transform parent)
        {
            var place = (RectTransform)new GameObject("Stamina", typeof(RectTransform)).transform;
            place.SetParent(parent, false);
            place.anchorMin = place.anchorMax = Vector2.zero;
            place.pivot = Root;
            place.sizeDelta = Vector2.one * Size;
            place.anchoredPosition = Place + (Root - Vector2.one * 0.5f) * Size;
            var fin = place.gameObject.AddComponent<StaminaFin>();
            fin.bones = fin.Add("ui_tail_bone");
            fin.loss = fin.AddFilled();
            fin.flesh = fin.AddFilled();
            return fin;
        }

        Image Add(string picture)
        {
            Image made = Hud.AddImage(transform, picture, Vector2.zero, Vector2.zero, Size, Color.white);
            MapView.Stretch(made.rectTransform);
            return made;
        }

        Image AddFilled()
        {
            Image made = Add("ui_tail_whole");
            made.type = Image.Type.Filled;
            made.fillMethod = Image.FillMethod.Vertical;
            return made;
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

        void LateUpdate()
        {
            if (!HasStamina()) return;
            if (stamina.Amount < shown - 0.05f) lossRunsAt = Time.time + LossWaits;
            shown = stamina.Amount;
            if (Time.time > lossRunsAt) shownLoss = Mathf.MoveTowards(shownLoss, shown, LossSpeed * Time.deltaTime);
            shownLoss = Mathf.Max(shownLoss, shown);
            refusal = Mathf.MoveTowards(refusal, 0f, Time.deltaTime * 1.8f);

            flesh.fillAmount = shown;
            loss.fillAmount = shownLoss;
            float pulse = stamina.IsExhausted ? 0.5f + 0.5f * Mathf.Sin(Time.time * 9f) : 0f;
            bones.color = Color.Lerp(Color.white, Alarm, Mathf.Max(refusal, pulse));
            flesh.color = Color.Lerp(stamina.IsExhausted ? Tired : Color.white, Alarm, refusal);
            loss.color = Spent;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(refusal * 26f) * 13f * refusal);
            transform.localScale = Vector3.one * (1f + 0.12f * refusal);
        }
    }
}
