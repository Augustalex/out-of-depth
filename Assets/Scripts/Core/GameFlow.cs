using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightSnack
{
    /// <summary>Title screen, starting the game, and restarting after game over.</summary>
    public sealed class GameFlow : MonoBehaviour
    {
        const float RestartPromptShift = 0.27f;

        static bool skipTitle;

        [SerializeField] GameObject titleScreenUIContainer;
        [SerializeField] GameObject pressAnyKeyPrompt;
        [SerializeField] GameObject playerObject;
        [SerializeField] GameObject inGameUI;
        [SerializeField] MusicController musicController;

        [Header("Timing (seconds)")]
        [SerializeField] float delayBeforePlayerEnable = 2f;
        [SerializeField, Tooltip("Starts by itself after this long. 0 waits for a key.")] float autoStartTime = 15f;
        [SerializeField, Tooltip("Ignores key presses this long after game over")] float restartDelay = 1f;

        PlayerHealth playerHealth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => skipTitle = false;

        void Awake()
        {
            playerHealth = playerObject.GetComponent<PlayerHealth>();
            playerHealth.Died += OnPlayerDied;
            playerObject.SetActive(false);
            inGameUI.SetActive(false);
        }

        void OnDestroy() => playerHealth.Died -= OnPlayerDied;

        IEnumerator Start()
        {
            titleScreenUIContainer.SetActive(!skipTitle);
            pressAnyKeyPrompt.SetActive(!skipTitle);
            if (!skipTitle) yield return WaitForTitle();
            skipTitle = false;

            titleScreenUIContainer.SetActive(false);
            musicController.EndIntroMode();
            yield return new WaitForSeconds(delayBeforePlayerEnable);

            playerObject.SetActive(true);
            inGameUI.SetActive(true);
        }

        IEnumerator WaitForTitle()
        {
            float autoStartAt = autoStartTime > 0f ? Time.time + autoStartTime : float.PositiveInfinity;
            do yield return null;
            while (!AnyInput.WasPressedThisFrame && Time.time < autoStartAt);
        }

        void OnPlayerDied() => StartCoroutine(WaitForRestart());

        IEnumerator WaitForRestart()
        {
            yield return new WaitForSeconds(restartDelay);
            ShowRestartPrompt();
            do yield return null;
            while (!AnyInput.WasPressedThisFrame);

            skipTitle = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Borrows the prompt from the hidden title screen and moves it beside the credits.</summary>
        void ShowRestartPrompt()
        {
            var canvas = (RectTransform)titleScreenUIContainer.transform.parent;
            var prompt = (RectTransform)pressAnyKeyPrompt.transform;
            prompt.SetParent(canvas, false);
            prompt.anchoredPosition += Vector2.right * (canvas.rect.width * RestartPromptShift);
            pressAnyKeyPrompt.SetActive(true);
        }
    }
}
