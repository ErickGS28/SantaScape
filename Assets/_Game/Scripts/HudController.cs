using UnityEngine;
using UnityEngine.UI;

namespace SantaEscape
{
    /// <summary>Interfaz: marcador, menu, pausa y pantalla de fin. Solo lee el estado del GameManager.</summary>
    public class HudController : MonoBehaviour
    {
        [Header("Juego")]
        public CanvasGroup hudGroup;
        public Text scoreText, coinText, bestText;
        public RectTransform coinIcon;
        public Text toastText;
        public Image flash;

        [Header("Menu")]
        public CanvasGroup menuGroup;
        public Text menuBest;
        public Text menuPrompt;

        [Header("Pausa")]
        public CanvasGroup pauseGroup;

        [Header("Fin de partida")]
        public CanvasGroup overGroup;
        public Text overScore, overDetail, overBest, overPrompt;
        public GameObject newBestBadge;

        GameManager gm;
        float coinPunch, toastTime, flashAlpha;
        float lastToastDuration = 2.2f;

        void Start()
        {
            gm = GameManager.Instance;
            gm.StateChanged += OnState;
            gm.Stumbled += OnStumbled;
            gm.CoinCollected += OnCoin;
            gm.Escaped += OnEscaped;
            menuT = 1f;
            SetGroup(menuGroup, true, 1f);
            SetGroup(hudGroup, false, 0f);
            SetGroup(pauseGroup, false, 0f);
            SetGroup(overGroup, false, 0f);
            if (flash != null) flash.color = new Color(1f, 0.1f, 0.1f, 0f);
            if (toastText != null) toastText.gameObject.SetActive(false);
            OnState(gm.State);
        }

        void OnDestroy()
        {
            if (gm == null) return;
            gm.StateChanged -= OnState;
            gm.Stumbled -= OnStumbled;
            gm.CoinCollected -= OnCoin;
            gm.Escaped -= OnEscaped;
        }

        // Los grupos se desvanecen en Update; este es el objetivo.
        float menuT, hudT, pauseT, overT;
        bool menuOn, hudOn, pauseOn, overOn;

        static void SetGroup(CanvasGroup g, bool on, float alpha)
        {
            if (g == null) return;
            g.alpha = alpha;
            g.interactable = on;
            g.blocksRaycasts = on;
        }

        void OnState(GameState s)
        {
            menuOn = s == GameState.Menu;
            hudOn = s == GameState.Playing || s == GameState.Paused || s == GameState.Dead;
            pauseOn = s == GameState.Paused;
            overOn = s == GameState.Dead;

            if (menuBest != null) menuBest.text = gm.Best > 0 ? "RECORD  " + gm.Best : "";
            if (s == GameState.Dead && newBestBadge != null) newBestBadge.SetActive(gm.NewBest);
        }

        void OnStumbled() { flashAlpha = 0.5f; }
        void OnCoin() { coinPunch = 1f; }

        void OnEscaped() { Toast("Â¡LIBRE!", 3f); }

        public void Toast(string text, float seconds)
        {
            if (toastText == null) return;
            toastText.text = text;
            toastText.gameObject.SetActive(true);
            toastTime = seconds;
            lastToastDuration = seconds;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Fade(menuGroup, menuOn, ref menuT, dt, 4f);
            Fade(hudGroup, hudOn, ref hudT, dt, 5f);
            Fade(pauseGroup, pauseOn, ref pauseT, dt, 10f);
            Fade(overGroup, overOn && gm.DeadTime > 0.7f, ref overT, dt, 4f);

            if (hudOn)
            {
                scoreText.text = gm.Score.ToString();
                coinText.text = gm.Coins.ToString();
                if (bestText != null) bestText.text = "RECORD " + Mathf.Max(gm.Best, gm.Score);
            }

            if (gm.State == GameState.Dead)
            {
                overScore.text = gm.Score.ToString();
                overDetail.text = ((int)gm.Distance) + " m   Â·   " + gm.Coins + " monedas";
                overBest.text = "RECORD  " + gm.Best;
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
                overPrompt.color = new Color(1f, 1f, 1f, gm.DeadTime > gm.restartDelay ? pulse : 0f);
            }
            if (gm.State == GameState.Menu && menuPrompt != null)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
                menuPrompt.color = new Color(1f, 1f, 1f, pulse);
                menuPrompt.transform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(Time.unscaledTime * 4f));
            }

            // Pequeno golpe visual en el contador de monedas.
            if (coinIcon != null)
            {
                coinPunch = Mathf.MoveTowards(coinPunch, 0f, dt * 5f);
                float s = 1f + 0.35f * coinPunch;
                coinIcon.localScale = Vector3.one * s;
            }

            if (flash != null && flashAlpha > 0f)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.4f);
                flash.color = new Color(1f, 0.08f, 0.08f, flashAlpha);
            }

            if (toastText != null && toastText.gameObject.activeSelf)
            {
                toastTime -= dt;
                float t = 1f - Mathf.Clamp01(toastTime / lastToastDuration);
                float pop = t < 0.12f ? Mathf.Lerp(0.4f, 1.15f, t / 0.12f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.12f) / 0.1f));
                toastText.transform.localScale = Vector3.one * pop;
                float a = toastTime < 0.5f ? Mathf.Clamp01(toastTime / 0.5f) : 1f;
                var c = toastText.color; c.a = a; toastText.color = c;
                if (toastTime <= 0f) toastText.gameObject.SetActive(false);
            }
        }

        static void Fade(CanvasGroup g, bool on, ref float t, float dt, float speed)
        {
            if (g == null) return;
            t = Mathf.MoveTowards(t, on ? 1f : 0f, dt * speed);
            g.alpha = t;
            bool interactive = on && t > 0.5f;
            g.interactable = interactive;
            g.blocksRaycasts = interactive;
        }
    }
}

