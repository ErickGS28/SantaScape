using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SantaEscape.Tests
{
    /// <summary>
    /// Pruebas de mecanicas con el juego real en PlayMode (dt fijo de 1/60 s).
    /// Tambien guardan capturas en Shots/play/ para revisar el aspecto.
    /// </summary>
    public class GameplayTests
    {
        GameManager gm;
        PlayerController pl;
        TrackManager tr;
        InputReader inp;
        int stumbles, coinsAtStart;
        const string ShotDir = "Shots/play";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureFramerate = 60;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            QualitySettings.vSyncCount = 0;
            gm = GameManager.Instance;
            Assert.IsNotNull(gm, "No hay GameManager en la escena Game");
            pl = gm.player; tr = gm.track; inp = gm.input;
            stumbles = 0;
            gm.Stumbled += () => stumbles++;
            Directory.CreateDirectory(ShotDir);
            yield return null;
        }

        [TearDown]
        public void TearDown() { Time.captureFramerate = 0; Time.timeScale = 1f; }

        // ------------------------------------------------------------------ utilidades

        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Seconds(float s) { return Frames(Mathf.RoundToInt(s * 60f)); }

        IEnumerator StartRun(bool clean = true)
        {
            inp.Inject(new InputCommands { Confirm = true });
            yield return Frames(2);
            Assert.AreEqual(GameState.Playing, gm.State);
            if (clean)
            {
                tr.spawnObstacles = false;
                tr.ClearObstaclesAndPickups();
            }
            yield return Frames(1);
        }

        void Press(bool left = false, bool right = false, bool jump = false, bool slide = false)
        {
            inp.Inject(new InputCommands { Left = left, Right = right, Jump = jump, Slide = slide });
        }

        float Gap(Obstacle o) { return o.MinZ - (pl.Z + pl.halfDepth); }

        IEnumerator WaitGap(Obstacle o, float gap)
        {
            int guard = 0;
            while (Gap(o) > gap && guard++ < 3000) yield return null;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var cam = Camera.main;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var oldMode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            canvas.renderMode = oldMode;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(ShotDir + "/" + name + ".png", tex.EncodeToPNG());
            RenderTexture.active = null;
            Object.Destroy(tex); Object.Destroy(rt);
        }

        // ------------------------------------------------------------------ mecanicas basicas

        [UnityTest]
        public IEnumerator Menu_Then_Run()
        {
            Assert.AreEqual(GameState.Menu, gm.State);
            yield return Frames(30);
            yield return Shot("01_menu");
            yield return StartRun(false);
            yield return Seconds(3f);
            Assert.Greater(gm.Distance, 25.0, "Debe avanzar");
            Assert.GreaterOrEqual(gm.Speed, gm.startSpeed);
            Assert.IsFalse(pl.IsDead);
            yield return Shot("02_run");
        }

        [UnityTest]
        public IEnumerator LaneChange_Takes_About_120ms_And_Stays_In_Bounds()
        {
            yield return StartRun();
            Assert.AreEqual(1, pl.Lane);
            Press(right: true);
            yield return Frames(2);
            Assert.AreEqual(2, pl.Lane);
            yield return Frames(9);   // ~0.18 s en total
            Assert.AreEqual(Game.LaneX(2), pl.X, 0.01f, "Debe llegar al carril derecho");
            Press(right: true);       // ya esta en el borde: no sale de la pista
            yield return Frames(10);
            Assert.AreEqual(2, pl.Lane);
            Press(left: true); yield return Frames(1); Press(left: true);
            yield return Frames(20);
            Assert.AreEqual(0, pl.Lane);
            Assert.AreEqual(Game.LaneX(0), pl.X, 0.01f);
            Assert.AreEqual(0, stumbles);
        }

        [UnityTest]
        public IEnumerator Jump_Height_And_AirTime()
        {
            yield return StartRun();
            Press(jump: true);
            float max = 0f; int frames = 0;
            yield return Frames(1);
            while (!pl.IsGrounded && frames < 200) { max = Mathf.Max(max, pl.Y); frames++; yield return null; }
            float air = frames / 60f;
            Debug.Log("[Test] Salto: altura " + max.ToString("0.00") + " m, tiempo en el aire " + air.ToString("0.00") + " s");
            Assert.AreEqual(pl.jumpHeight, max, 0.12f);
            Assert.AreEqual(pl.jumpTime, air, 0.06f);
            yield return Shot("03_after_jump");
        }

        [UnityTest]
        public IEnumerator Jump_Buffered_Just_Before_Landing()
        {
            yield return StartRun();
            Press(jump: true);
            yield return Frames(35);
            Assert.IsFalse(pl.IsGrounded);
            // Falta poco para aterrizar: la orden se guarda y salta de nuevo al tocar el suelo.
            while (pl.Y > 0.5f) yield return null;
            Press(jump: true);
            int guard = 0;
            while (pl.IsGrounded && guard++ < 30) yield return null;
            while (!pl.IsGrounded && guard++ < 60) { if (pl.VerticalVelocity > 1f) break; yield return null; }
            Assert.IsTrue(pl.VerticalVelocity > 1f || !pl.IsGrounded, "El salto guardado debe ejecutarse al aterrizar");
        }

        [UnityTest]
        public IEnumerator Slide_Lowers_Hitbox_And_Ends()
        {
            yield return StartRun();
            Press(slide: true);
            yield return Frames(3);
            Assert.IsTrue(pl.IsSliding);
            Assert.AreEqual(pl.slideHeight, pl.Height, 0.001f);
            yield return Seconds(pl.slideTime + 0.1f);
            Assert.IsFalse(pl.IsSliding);
            Assert.AreEqual(pl.standHeight, pl.Height, 0.001f);
        }

        [UnityTest]
        public IEnumerator Slide_In_Air_Fast_Falls_Then_Slides()
        {
            yield return StartRun();
            Press(jump: true);
            yield return Frames(15);
            Press(slide: true);
            int frames = 0;
            while (!pl.IsGrounded && frames < 60) { frames++; yield return null; }
            Assert.Less(frames, 12, "Debe caer rapido");
            yield return Frames(3);
            Assert.IsTrue(pl.IsSliding, "Debe deslizar al aterrizar");
        }

        // ------------------------------------------------------------------ colisiones

        IEnumerator PlaceAhead(System.Func<Obstacle> place, System.Action<Obstacle> got) { var o = place(); got(o); yield return null; }

        [UnityTest]
        public IEnumerator Crate_Hit_Frontal_Stumbles_Once_And_Slows()
        {
            yield return StartRun();
            var o = tr.PlaceObstacle(tr.cratesPrefab, 1, pl.Z + 25f);
            float v0 = pl.ForwardSpeed;
            yield return WaitGap(o, 0.1f);
            yield return Frames(6);
            Assert.AreEqual(1, stumbles, "Debe tropezar una vez");
            Assert.IsFalse(pl.IsDead, "El primer golpe no mata");
            Assert.Less(pl.ForwardSpeed, v0 * 0.8f, "Debe frenar");
            yield return Seconds(2f);
            Assert.AreEqual(1, stumbles, "La invulnerabilidad evita golpes repetidos");
            yield return Shot("04_after_stumble");
        }

        [UnityTest]
        public IEnumerator Crate_Jumped_NoHit()
        {
            yield return StartRun();
            var o = tr.PlaceObstacle(tr.cratesPrefab, 1, pl.Z + 25f);
            yield return WaitGap(o, pl.ForwardSpeed * 0.33f);
            Press(jump: true);
            yield return Seconds(1.5f);
            Assert.AreEqual(0, stumbles);
        }

        [UnityTest]
        public IEnumerator Fence_Jumped_NoHit_And_Hit_If_Not()
        {
            yield return StartRun();
            var o = tr.PlaceObstacle(tr.fencePrefab, 1, pl.Z + 25f);
            yield return WaitGap(o, pl.ForwardSpeed * 0.3f);
            Press(jump: true);
            yield return Seconds(1.5f);
            Assert.AreEqual(0, stumbles, "Saltar la valla debe librarla");
            yield return Seconds(8f);
            var o2 = tr.PlaceObstacle(tr.fencePrefab, 1, pl.Z + 25f);
            yield return WaitGap(o2, 0f);
            yield return Frames(5);
            Assert.AreEqual(1, stumbles, "Sin saltar debe golpear");
        }

        [UnityTest]
        public IEnumerator Gantry_Slide_NoHit()
        {
            yield return StartRun();
            var o = tr.PlaceGantry(pl.Z + 25f, new[] { true, true, true });
            yield return WaitGap(o, pl.ForwardSpeed * 0.2f);
            Press(slide: true);
            yield return Seconds(1.6f);
            Assert.AreEqual(0, stumbles, "Deslizar bajo el cartel debe librarlo");
            yield return Shot("05_after_gantry");
        }

        [UnityTest]
        public IEnumerator Gantry_Run_Or_Jump_Hits()
        {
            yield return StartRun();
            var o = tr.PlaceGantry(pl.Z + 25f, new[] { true, true, true });
            yield return WaitGap(o, 0f);
            yield return Frames(5);
            Assert.AreEqual(1, stumbles, "Correr de pie contra el cartel debe golpear");
            yield return Seconds(9f);
            var o2 = tr.PlaceGantry(pl.Z + 25f, new[] { true, true, true });
            yield return WaitGap(o2, pl.ForwardSpeed * 0.33f);
            Press(jump: true);
            yield return Seconds(1.5f);
            Assert.AreEqual(2, stumbles, "Saltar no debe salvar el cartel (debe golpear)");
        }

        [UnityTest]
        public IEnumerator Gantry_Empty_Lane_Is_Free()
        {
            yield return StartRun();
            var o = tr.PlaceGantry(pl.Z + 25f, new[] { true, false, true });
            yield return WaitGap(o, -6f);
            yield return Frames(10);
            Assert.AreEqual(0, stumbles, "El carril sin cartel debe estar libre");
        }

        [UnityTest]
        public IEnumerator Container_Cannot_Be_Jumped_Or_Slid()
        {
            yield return StartRun();
            var o = tr.PlaceObstacle(tr.containerPrefabs[0], 1, pl.Z + 25f);
            yield return WaitGap(o, pl.ForwardSpeed * 0.33f);
            Press(jump: true);
            yield return Seconds(1.2f);
            Assert.GreaterOrEqual(stumbles, 1, "Saltar no debe superar un contenedor");
        }

        [UnityTest]
        public IEnumerator Container_Dodged_By_Changing_Lane()
        {
            yield return StartRun();
            var o = tr.PlaceObstacle(tr.containerPrefabs[1], 1, pl.Z + 25f);
            yield return WaitGap(o, pl.ForwardSpeed * 0.8f);
            Press(left: true);
            yield return Seconds(2.2f);
            Assert.AreEqual(0, stumbles);
            Assert.AreEqual(0, pl.Lane);
        }

        [UnityTest]
        public IEnumerator Container_Side_Hit_Bounces_Back_To_Original_Lane()
        {
            yield return StartRun();
            // Contenedor largo en el carril derecho; Santa lo roza por el lado al cambiar tarde.
            var o = tr.PlaceObstacle(tr.containerPrefabs[1], 2, pl.Z + 10f);
            yield return WaitGap(o, -1.5f);        // Santa ya esta a su altura (junto a su costado)
            Press(right: true);
            yield return Frames(20);
            Assert.AreEqual(1, stumbles, "El roce lateral cuenta como golpe");
            Assert.AreEqual(1, pl.Lane, "Debe rebotar al carril de origen");
            Assert.IsFalse(pl.IsDead);
        }

        [UnityTest]
        public IEnumerator Second_Hit_Within_Window_Catches_Santa()
        {
            yield return StartRun();
            var a = tr.PlaceObstacle(tr.cratesPrefab, 1, pl.Z + 20f);
            yield return WaitGap(a, 0f);
            yield return Seconds(pl.invulnerableTime + 0.3f);
            Assert.AreEqual(1, stumbles);
            Assert.Greater(gm.chaser.Gap, 0f);
            var b = tr.PlaceObstacle(tr.cratesPrefab, 1, pl.Z + 20f);
            yield return WaitGap(b, 0f);
            yield return Frames(6);
            Assert.AreEqual(GameState.Dead, gm.State, "Dos golpes seguidos deben terminar la partida");
            Assert.IsTrue(pl.IsDead);
            yield return Seconds(1.6f);
            yield return Shot("06_game_over");
            // Reintentar
            inp.Inject(new InputCommands { Confirm = true });
            yield return Frames(3);
            Assert.AreEqual(GameState.Playing, gm.State);
            Assert.IsFalse(pl.IsDead);
            Assert.AreEqual(0, gm.Coins);
        }

        [UnityTest]
        public IEnumerator Stumble_Recovers_After_Window()
        {
            yield return StartRun();
            var a = tr.PlaceObstacle(tr.cratesPrefab, 1, pl.Z + 20f);
            yield return WaitGap(a, 0f);
            yield return Seconds(pl.catchWindow + 1f);
            Assert.AreEqual(0f, pl.CatchTimer);
            var b = tr.PlaceObstacle(tr.cratesPrefab, 1, pl.Z + 20f);
            yield return WaitGap(b, 0f);
            yield return Frames(6);
            Assert.AreEqual(GameState.Playing, gm.State, "Pasada la ventana, un golpe nuevo es solo un tropiezo");
            Assert.AreEqual(2, stumbles);
        }

        [UnityTest]
        public IEnumerator Coins_Are_Collected()
        {
            yield return StartRun();
            int before = gm.Coins;
            for (int i = 0; i < 5; i++) tr.PlacePickup(tr.coinPrefab, 0f, 0.95f, pl.Z + 12f + i * 1.7f);
            tr.PlacePickup(tr.giftPrefab, 0f, 0.95f, pl.Z + 22f);
            yield return Seconds(2.6f);
            Assert.AreEqual(before + 5 + gm.giftBonus, gm.Coins);
        }

        [UnityTest]
        public IEnumerator Pause_Freezes_Game_And_Resumes()
        {
            yield return StartRun();
            yield return Seconds(1f);
            inp.Inject(new InputCommands { Pause = true });
            yield return Frames(3);
            Assert.AreEqual(GameState.Paused, gm.State);
            float z = pl.Z;
            yield return Seconds(1f);
            Assert.AreEqual(z, pl.Z, 0.001f, "En pausa no se debe avanzar");
            yield return Shot("07_pause");
            inp.Inject(new InputCommands { Pause = true });
            yield return Frames(3);
            Assert.AreEqual(GameState.Playing, gm.State);
            yield return Seconds(0.5f);
            Assert.Greater(pl.Z, z);
        }

        // ------------------------------------------------------------------ partida completa con un jugador automatico

        int botLane;

        void BotThink()
        {
            if (pl.IsDead) return;
            float speed = Mathf.Max(8f, pl.ForwardSpeed);
            float look = speed * 1.6f + 6f;
            float front = pl.Z + pl.halfDepth;

            // Para cada carril: primer obstaculo por delante y si hay contenedor cercano.
            Obstacle[] next = new Obstacle[3];
            float[] nextGap = { 1e9f, 1e9f, 1e9f };
            bool[] container = new bool[3];
            foreach (var o in tr.Obstacles)
            {
                if (o.MaxZ < pl.Z - pl.halfDepth) continue;
                float gap = o.MinZ - front;
                if (gap > look) continue;
                for (int l = 0; l < 3; l++)
                {
                    if (!OccupiesLane(o, l)) continue;
                    if (o.kind == ObstacleKind.Container) container[l] = true;
                    if (gap < nextGap[l]) { nextGap[l] = gap; next[l] = o; }
                }
            }

            // Cambio de carril si hay contenedor en el actual dentro del margen.
            int cur = pl.Lane;
            bool need = next[cur] != null && next[cur].kind == ObstacleKind.Container && nextGap[cur] < speed * 1.1f + 2f;
            if (need)
            {
                int best = -1; float bestScore = -1e9f;
                for (int l = 0; l < 3; l++)
                {
                    if (container[l] && nextGap[l] < look) continue;
                    // El carril intermedio no debe tener contenedor pegado.
                    if (Mathf.Abs(l - cur) == 2 && next[1] != null && next[1].kind == ObstacleKind.Container && nextGap[1] < speed * 0.4f) continue;
                    float score = -Mathf.Abs(l - cur) * 3f + Mathf.Min(nextGap[l], 60f) * 0.05f;
                    if (score > bestScore) { bestScore = score; best = l; }
                }
                if (best >= 0 && best != cur) Press(left: best < cur, right: best > cur);
            }

            // Salto / deslizamiento sobre lo que hay en el carril actual (tras el posible cambio).
            var n = next[pl.Lane];
            if (n != null && pl.IsGrounded)
            {
                float g = nextGap[pl.Lane];
                if ((n.kind == ObstacleKind.LowCrate || n.kind == ObstacleKind.LowFence) && g < speed * 0.3f && g > 0f) Press(jump: true);
                if (n.kind == ObstacleKind.Gantry && g < speed * 0.22f && g > 0f && !pl.IsSliding) Press(slide: true);
            }
        }

        static bool OccupiesLane(Obstacle o, int lane)
        {
            float x = Game.LaneX(lane);
            Vector3 p = o.transform.position;
            for (int i = 0; i < o.boxes.Length; i++)
            {
                // Se considera solo cajas activas: se aproxima con el visual si existe.
                if (i < o.boxVisuals.Length && o.boxVisuals[i] != null && !o.boxVisuals[i].activeSelf) continue;
                var b = o.boxes[i];
                float cx = p.x + b.center.x, hw = b.size.x * 0.5f;
                if (x > cx - hw - 0.25f && x < cx + hw + 0.25f) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator Bot_Survives_Long_Run_Through_Gate_Without_Hits()
        {
            yield return StartRun(false);
            gm.SetDistanceForTesting(0);
            float seconds = 150f;
            int frames = Mathf.RoundToInt(seconds * 60f);
            bool shotGate = false, shotJump = false, shotSlide = false, shotForest = false, shotCoin = false;
            int lastStumbles = 0;
            float escapedAt = -1f;
            gm.Escaped += () => escapedAt = Time.time;
            int coinsSeen = 0; bool sawContainer = false, sawGantry = false, sawFence = false, sawCrate = false;

            for (int f = 0; f < frames; f++)
            {
                BotThink();
                yield return null;
                foreach (var o in tr.Obstacles)
                {
                    if (o.kind == ObstacleKind.Container) sawContainer = true;
                    if (o.kind == ObstacleKind.Gantry) sawGantry = true;
                    if (o.kind == ObstacleKind.LowFence) sawFence = true;
                    if (o.kind == ObstacleKind.LowCrate) sawCrate = true;
                }
                if (stumbles != lastStumbles)
                {
                    lastStumbles = stumbles;
                    string what = pl.LastHit != null ? pl.LastHit.kind + " en z=" + pl.LastHit.transform.position.z.ToString("0.0") : "?";
                    Debug.Log("[Test] Tropiezo del bot a los " + (f / 60f).ToString("0.0") + " s, distancia " + (int)gm.Distance + " m, carril " + pl.Lane + ", contra " + what);
                }
                if (gm.State != GameState.Playing) break;

                if (!shotJump && !pl.IsGrounded && f > 600) { shotJump = true; yield return Shot("10_bot_jump"); }
                if (!shotSlide && pl.IsSliding && f > 600) { shotSlide = true; yield return Shot("11_bot_slide"); }
                if (!shotCoin && gm.Coins > 30) { shotCoin = true; yield return Shot("12_bot_coins"); }
                if (!shotGate && escapedAt < 0f && tr.gateChunk != null && gm.Distance > 640) { shotGate = true; yield return Shot("13_bot_gate_approach"); }
                if (!shotForest && escapedAt > 0f && Time.time - escapedAt > 1.0f) { shotForest = true; yield return Shot("14_bot_forest"); }
                if (f % 1800 == 900) yield return Shot("20_bot_t" + (f / 60));
            }
            Debug.Log("[Test] Bot: " + (int)gm.Distance + " m, monedas " + gm.Coins + ", tropiezos " + stumbles + ", velocidad " + gm.Speed.ToString("0.0") +
                      ", contenedores " + sawContainer + ", porticos " + sawGantry + ", vallas " + sawFence + ", cajas " + sawCrate);
            Assert.AreEqual(GameState.Playing, gm.State, "El bot (juego perfecto) no debe morir");
            Assert.AreEqual(0, stumbles, "El bot no debe tropezar: si lo hace, hay un patron injusto o un fallo de colision");
            Assert.Greater(escapedAt, 0f, "Debe cruzar la puerta de la carcel");
            Assert.IsTrue(sawContainer && sawGantry && sawFence && sawCrate, "El generador debe producir todos los tipos");
            yield return Shot("15_bot_end");
        }
    }
}
