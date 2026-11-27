using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SantaEscape
{
    /// <summary>
    /// Director del juego. Es el unico que llama a Tick de jugador, perseguidor y pista, en un orden fijo,
    /// asi el resultado no depende del orden de ejecucion de scripts.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Referencias")]
        public PlayerController player;
        public ChaserController chaser;
        public TrackManager track;
        public CameraRig cameraRig;
        public InputReader input;
        public AudioManager sound;
        public Effects fx;

        [Header("Velocidad (m/s)")]
        public float startSpeed = 11f;
        public float maxSpeed = 26f;
        [Tooltip("Aumento de velocidad por segundo.")]
        public float acceleration = 0.1f;

        [Header("Puntaje")]
        public int pointsPerCoin = 10;
        public int giftBonus = 10;

        [Header("Otros")]
        public float restartDelay = 0.8f;
        public float originShiftDistance = 1500f;

        public GameState State { get; private set; } = GameState.Menu;
        public float Speed { get; private set; }
        public double Distance { get; private set; }
        public int Coins { get; private set; }
        public int Best { get; private set; }
        public bool NewBest { get; private set; }
        public float DeadTime { get; private set; }
        public int Score { get { return (int)Distance + Coins * pointsPerCoin; } }

        public event Action<GameState> StateChanged;
        public event Action Stumbled, CoinCollected, Escaped;

        const string BestKey = "SantaEscape.Best";
        int runCount;

        void Awake()
        {
            Instance = this;
            QualitySettings.vSyncCount = 1;
            Best = PlayerPrefs.GetInt(BestKey, 0);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            // Fuerza el calculo del ambiente (sin iluminacion horneada) para que se vea igual en el editor y en el build.
            DynamicGI.UpdateEnvironment();

            player.Jumped += () => sound.PlayJump();
            player.Slid += () => sound.PlaySlide();
            player.Landed += () => sound.PlayLand();
            player.LaneChanged += () => sound.PlayLane();
            player.FootStep += () => sound.PlayStep();
            player.Stumbled += OnStumbled;
            player.Caught += OnCaught;
            track.PickupCollected += OnPickup;
            track.Escaped += OnEscaped;

            EnterMenu();
        }

        // ------------------------------------------------------------------ estados

        void SetState(GameState s)
        {
            State = s;
            if (StateChanged != null) StateChanged(s);
        }

        public void EnterMenu()
        {
            Time.timeScale = 1f;
            ResetRun();
            cameraRig.SetMenuPose();
            sound.DuckMusic(false);
            SetState(GameState.Menu);
            // Genera el decorado inicial para que el menu muestre la carcel.
            track.Tick(player.Z, 0f, startSpeed);
        }

        void ResetRun()
        {
            Distance = 0; Coins = 0; NewBest = false; DeadTime = 0f;
            Speed = startSpeed;
            track.ResetTrack(UnityEngine.Random.Range(1, int.MaxValue));
            player.ResetPlayer();
            chaser.ResetChaser();
            track.Tick(player.Z, 0f, Speed);
        }

        public void StartRun()
        {
            bool fromMenu = State == GameState.Menu;
            if (!fromMenu) ResetRun();
            runCount++;
            Time.timeScale = 1f;
            Speed = startSpeed;
            cameraRig.GoToGameplay(!fromMenu);
            sound.DuckMusic(false);
            sound.PlayWhistle();
            SetState(GameState.Playing);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            sound.DuckMusic(true);
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            sound.DuckMusic(false);
            SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        void OnCaught()
        {
            if (Score > Best)
            {
                Best = Score;
                NewBest = true;
                PlayerPrefs.SetInt(BestKey, Best);
                PlayerPrefs.Save();
            }
            DeadTime = 0f;
            sound.PlayHit();
            sound.PlayCaught();
            sound.DuckMusic(true);
            cameraRig.Shake(0.9f);
            fx.HitAt(player.transform.position + Vector3.up);
            SetState(GameState.Dead);
        }

        void OnStumbled()
        {
            sound.PlayHit();
            cameraRig.Shake(0.55f);
            fx.HitAt(player.transform.position + Vector3.up * 0.9f);
            if (Stumbled != null) Stumbled();
        }

        void OnPickup(Pickup p)
        {
            Vector3 pos = p.transform.position;
            if (p.kind == PickupKind.Gift)
            {
                Coins += giftBonus;
                sound.PlayGift();
                fx.GiftAt(pos);
            }
            else
            {
                Coins += p.value;
                sound.PlayCoin();
                fx.CoinAt(pos);
            }
            if (CoinCollected != null) CoinCollected();
        }

        void OnEscaped()
        {
            sound.PlayEscape();
            if (Escaped != null) Escaped();
        }

        // ------------------------------------------------------------------ bucle

        void Update()
        {
            InputCommands cmd = input.Poll();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            switch (State)
            {
                case GameState.Menu:
                    if (cmd.Confirm || cmd.Tap) StartRun();
                    break;

                case GameState.Playing:
                    if (cmd.Pause) { Pause(); break; }
                    Speed = Mathf.MoveTowards(Speed, maxSpeed, acceleration * dt);
                    player.Tick(dt, Speed, cmd);
                    if (!player.IsDead) Distance += player.ForwardSpeed * dt;
                    chaser.Tick(dt);
                    track.Tick(player.Z, (float)Distance, Speed);
                    if (player.Z > originShiftDistance) ShiftOrigin(player.Z);
                    break;

                case GameState.Paused:
                    if (cmd.Pause || cmd.Confirm) Resume();
                    break;

                case GameState.Dead:
                    DeadTime += dt;
                    player.TickDead(dt);
                    chaser.Tick(dt);
                    track.Tick(player.Z, (float)Distance, Speed);
                    if (DeadTime > restartDelay && (cmd.Confirm || cmd.Tap)) StartRun();
                    break;
            }

            cameraRig.SetSpeed(State == GameState.Playing ? player.ForwardSpeed : startSpeed);
        }

        void ShiftOrigin(float dz)
        {
            track.Shift(dz);
            player.Shift(dz);
            fx.Shift(dz);
        }

        /// <summary>Para pruebas: salta a una distancia recorrida (por ejemplo, para ver la puerta de la carcel).</summary>
        public void SetDistanceForTesting(double d) { Distance = d; }

        /// <summary>Util para pruebas y depuracion.</summary>
        public int RunCount { get { return runCount; } }
    }
}

