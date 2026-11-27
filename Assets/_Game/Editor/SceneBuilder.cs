using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SantaEscape.EditorTools.Build;

namespace SantaEscape.EditorTools
{
    /// <summary>Arma la escena de juego: entorno, luces, post-proceso, jugador, perseguidores, particulas y UI.</summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Game.unity";
        const string ProfilePath = "Assets/_Game/GameVolumeProfile.asset";

        static Color C(float r, float g, float b, float a = 1f) { return new Color(r, g, b, a); }

        public static void Build()
        {
            Directory.CreateDirectory("Assets/_Game/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureRenderSettings();
            var sun = CreateSun();
            CreateVolume();

            // Jugador
            var player = new GameObject("Player");
            var pc = player.AddComponent<PlayerController>();
            var santa = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab("SantaModel"), player.transform);
            santa.name = "Santa";
            pc.rig = santa.GetComponent<HumanoidRig>();
            pc.runDust = MakeRunDust(player.transform);
            pc.landPuff = MakeLandPuff(player.transform);
            var warm = Go("WarmLight", player.transform, V(0f, 2.6f, 1.5f));
            var wl = warm.AddComponent<Light>();
            wl.type = LightType.Point; wl.color = C(1f, 0.74f, 0.45f); wl.intensity = 5f; wl.range = 11f; wl.shadows = LightShadows.None;

            // Perseguidores
            var chaserGo = new GameObject("Chasers");
            var chaser = chaserGo.AddComponent<ChaserController>();
            var guardRoot = new GameObject("GuardRoot");
            var guard = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab("GuardModel"), guardRoot.transform);
            guard.transform.localScale = Vector3.one * 1.08f;
            var dogRoot = new GameObject("DogRoot");
            var dog = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab("DogModel"), dogRoot.transform);
            chaser.player = pc;
            chaser.guardRoot = guardRoot.transform; chaser.dogRoot = dogRoot.transform;
            chaser.guard = guard.GetComponent<HumanoidRig>();
            chaser.dog = dog.GetComponent<DogRig>();
            guardRoot.transform.SetParent(chaserGo.transform, true);
            dogRoot.transform.SetParent(chaserGo.transform, true);

            // Camara
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 60f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 230f;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            var cd = cam.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.None;
            var rig = camGo.AddComponent<CameraRig>();
            rig.player = pc; rig.cam = cam;
            var snow = MakeSnowfall(camGo.transform);

            // Efectos
            var fxGo = new GameObject("Effects");
            var fx = fxGo.AddComponent<Effects>();
            fx.coinBurst = MakeBurst(fxGo.transform, "CoinBurst", "fx_sparkle_gold", C(1f, 0.86f, 0.4f), 0.2f, 0.34f, 2.5f, 5f, 0.35f, 0.55f, 0.15f);
            fx.giftBurst = MakeBurst(fxGo.transform, "GiftBurst", "fx_sparkle_white", C(1f, 0.9f, 0.5f), 0.25f, 0.5f, 3f, 7f, 0.6f, 0.95f, 0.25f);
            fx.hitBurst = MakeBurst(fxGo.transform, "HitBurst", "fx_puff", C(0.95f, 0.98f, 1f, 0.9f), 0.5f, 0.95f, 2f, 5.5f, 0.5f, 0.85f, 0.1f);
            fx.worldSpaceSystems = new[] { snow };

            // Sistemas
            var game = new GameObject("Game");
            var gm = game.AddComponent<GameManager>();
            var input = game.AddComponent<InputReader>();
            var audio = game.AddComponent<AudioManager>();
            var track = game.AddComponent<TrackManager>();
            WireAudio(audio);
            WireTrack(track);

            gm.player = pc; gm.chaser = chaser; gm.track = track; gm.cameraRig = rig; gm.input = input; gm.sound = audio; gm.fx = fx;
            pc.track = track;

            BuildUI(gm);
            EventSystemSetup();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ------------------------------------------------------------------ entorno

        static void ConfigureRenderSettings()
        {
            RenderSettings.skybox = MaterialFactory.Get("sky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = C(0.36f, 0.46f, 0.78f);
            RenderSettings.ambientEquatorColor = C(0.30f, 0.34f, 0.55f);
            RenderSettings.ambientGroundColor = C(0.17f, 0.17f, 0.27f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0125f;
            RenderSettings.fogColor = TextureFactory.FogColor;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.subtractiveShadowColor = C(0.2f, 0.25f, 0.4f);
        }

        static Light CreateSun()
        {
            var go = new GameObject("Moonlight");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = C(0.72f, 0.82f, 1f);
            l.intensity = 1.35f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.9f;
            l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
            go.transform.rotation = Quaternion.Euler(44f, -32f, 0f);
            var ud = l.GetUniversalAdditionalLightData();
            ud.softShadowQuality = SoftShadowQuality.High;
            return l;
        }

        static void CreateVolume()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(C(0.92f, 0.95f, 1f));
            bloom.highQualityFiltering.Override(true);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.26f);
            vig.smoothness.Override(0.55f);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var adj = profile.Add<ColorAdjustments>(true);
            adj.postExposure.Override(0.25f);
            adj.contrast.Override(10f);
            adj.saturation.Override(14f);

            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(-6f);
            wb.tint.Override(4f);

            foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Global Volume");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ particulas

        static ParticleSystem NewPS(string name, Transform parent, string mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialFactory.Get(mat);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            return ps;
        }

        static Gradient FadeOut(Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(c.a, 0.12f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static ParticleSystem MakeBurst(Transform parent, string name, string mat, Color col, float sMin, float sMax, float vMin, float vMax, float lMin, float lMax, float gravity)
        {
            var ps = NewPS(name, parent, mat);
            var main = ps.main;
            main.loop = false; main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lMin, lMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(vMin, vMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sMin, sMax);
            main.startColor = col;
            main.gravityModifier = gravity;
            main.maxParticles = 300;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.12f;
            var col2 = ps.colorOverLifetime; col2.enabled = true; col2.color = FadeOut(col);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.15f)));
            return ps;
        }

        static ParticleSystem MakeRunDust(Transform parent)
        {
            var ps = NewPS("RunDust", parent, "fx_puff");
            ps.transform.localPosition = V(0f, 0.05f, -0.15f);
            ps.transform.localRotation = Quaternion.Euler(-25f, 180f, 0f);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startColor = C(0.93f, 0.97f, 1f, 0.55f);
            main.gravityModifier = -0.02f;
            main.maxParticles = 120;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var em = ps.emission; em.enabled = false; em.rateOverTime = 26f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 28f; shape.radius = 0.18f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeOut(C(0.93f, 0.97f, 1f, 0.55f));
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.5f)));
            ps.Play();
            return ps;
        }

        static ParticleSystem MakeLandPuff(Transform parent)
        {
            var ps = NewPS("LandPuff", parent, "fx_puff");
            ps.transform.localPosition = V(0f, 0.06f, 0f);
            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var main = ps.main;
            main.loop = false; main.duration = 0.3f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startColor = C(0.93f, 0.97f, 1f, 0.7f);
            main.maxParticles = 60;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = FadeOut(C(0.93f, 0.97f, 1f, 0.7f));
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f)));
            return ps;
        }

        static ParticleSystem MakeSnowfall(Transform camera)
        {
            var ps = NewPS("Snowfall", camera, "fx_snow");
            ps.transform.localPosition = V(0f, 9f, 28f);
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = 8f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = C(1f, 1f, 1f, 0.9f);
            main.maxParticles = 6000;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var em = ps.emission; em.rateOverTime = 700f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = V(40f, 2f, 80f);
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.2f, 1.1f);
            vel.y = new ParticleSystem.MinMaxCurve(-3.2f, -1.8f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.3f; noise.quality = ParticleSystemNoiseQuality.Low;
            ps.Play();
            return ps;
        }

        // ------------------------------------------------------------------ cableado

        static void WireAudio(AudioManager a)
        {
            a.music = AudioSynth.Load("music_run");
            a.coin = AudioSynth.Load("sfx_coin"); a.gift = AudioSynth.Load("sfx_gift"); a.jump = AudioSynth.Load("sfx_jump");
            a.slide = AudioSynth.Load("sfx_slide"); a.land = AudioSynth.Load("sfx_land"); a.lane = AudioSynth.Load("sfx_lane");
            a.hit = AudioSynth.Load("sfx_hit"); a.caught = AudioSynth.Load("sfx_caught"); a.whistle = AudioSynth.Load("sfx_whistle");
            a.step = AudioSynth.Load("sfx_step"); a.escape = AudioSynth.Load("sfx_escape"); a.click = AudioSynth.Load("sfx_click");
        }

        static void WireTrack(TrackManager t)
        {
            t.startChunk = LoadPrefab("Chunk_Start");
            t.prisonChunks = new[] { LoadPrefab("Chunk_Prison_A"), LoadPrefab("Chunk_Prison_B"), LoadPrefab("Chunk_Prison_C") };
            t.gateChunk = LoadPrefab("Chunk_Gate");
            t.forestChunks = new[] { LoadPrefab("Chunk_Forest_A"), LoadPrefab("Chunk_Forest_B"), LoadPrefab("Chunk_Forest_C") };
            t.cratesPrefab = LoadPrefab("Obstacle_Crates");
            t.fencePrefab = LoadPrefab("Obstacle_Fence");
            t.gantryPrefab = LoadPrefab("Obstacle_Gantry");
            t.containerPrefabs = new[] { LoadPrefab("Container_Red"), LoadPrefab("Container_Blue"), LoadPrefab("Container_Green") };
            t.coinPrefab = LoadPrefab("Pickup_Coin");
            t.giftPrefab = LoadPrefab("Pickup_Gift");
        }

        static void EventSystemSetup()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            var m = es.AddComponent<InputSystemUIInputModule>();
            m.AssignDefaultActions();
        }

        // ------------------------------------------------------------------ UI

        static Font font;
        static Sprite panelSprite, circleSprite, coinSprite;

        static Sprite LoadSprite(string n) { return AssetDatabase.LoadAssetAtPath<Sprite>(TextureFactory.Dir + "/" + n + ".png"); }

        static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return rt;
        }

        static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, bool outline = true)
        {
            var rt = Rect(name, parent, anchor, anchor, new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = C(0.04f, 0.06f, 0.18f, 0.95f);
                o.effectDistance = new Vector2(size * 0.04f + 1.5f, -(size * 0.04f + 1.5f));
            }
            return t;
        }

        static Image Panel(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var rt = Stretch(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color; img.sprite = sprite; img.raycastTarget = false;
            if (sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        static CanvasGroup Group(Transform parent, string name)
        {
            var rt = Stretch(name, parent);
            return rt.gameObject.AddComponent<CanvasGroup>();
        }

        static void BuildUI(GameManager gm)
        {
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/LilitaOne-Regular.ttf");
            panelSprite = LoadSprite("ui_panel"); circleSprite = LoadSprite("ui_circle"); coinSprite = LoadSprite("ui_coin");

            var canvasGo = new GameObject("UI", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<HudController>();

            Color white = Color.white, gold = C(1f, 0.84f, 0.3f), red = C(1f, 0.36f, 0.3f);
            Vector2 TL = new Vector2(0f, 1f), TC = new Vector2(0.5f, 1f), TR = new Vector2(1f, 1f), MC = new Vector2(0.5f, 0.5f), BC = new Vector2(0.5f, 0f);

            // Destello de dano
            var flash = Panel(canvasGo.transform, "Flash", C(1f, 0.08f, 0.08f, 0f));
            hud.flash = flash;

            // ---- HUD ----
            var hudG = Group(canvasGo.transform, "HUD");
            hud.hudGroup = hudG;
            hud.scoreText = Label(hudG.transform, "Score", "0", 104, white, TextAnchor.MiddleCenter, TC, new Vector2(0f, -85f), new Vector2(600f, 130f));
            hud.bestText = Label(hudG.transform, "Best", "RECORD 0", 36, C(0.8f, 0.9f, 1f), TextAnchor.MiddleCenter, TC, new Vector2(0f, -158f), new Vector2(500f, 50f));
            var coinIcon = Rect("CoinIcon", hudG.transform, TL, TL, new Vector2(0.5f, 0.5f), new Vector2(75f, -75f), new Vector2(84f, 84f));
            var ci = coinIcon.gameObject.AddComponent<Image>(); ci.sprite = coinSprite; ci.raycastTarget = false;
            hud.coinIcon = coinIcon;
            var cl = Label(hudG.transform, "Coins", "0", 72, gold, TextAnchor.MiddleLeft, TL, new Vector2(240f, -75f), new Vector2(280f, 100f));
            hud.coinText = cl;

            // Boton de pausa (tactil)
            var pauseRt = Rect("PauseButton", hudG.transform, TR, TR, new Vector2(0.5f, 0.5f), new Vector2(-75f, -75f), new Vector2(92f, 92f));
            var pimg = pauseRt.gameObject.AddComponent<Image>(); pimg.sprite = circleSprite; pimg.color = C(0.05f, 0.08f, 0.22f, 0.6f);
            var pbtn = pauseRt.gameObject.AddComponent<Button>(); pbtn.targetGraphic = pimg;
            for (int i = -1; i <= 1; i += 2)
            {
                var bar = Rect("Bar", pauseRt, MC, MC, new Vector2(0.5f, 0.5f), new Vector2(i * 14f, 0f), new Vector2(15f, 44f));
                var bi = bar.gameObject.AddComponent<Image>(); bi.sprite = panelSprite; bi.type = Image.Type.Sliced; bi.color = white; bi.raycastTarget = false;
                bi.pixelsPerUnitMultiplier = 8f;
            }
            UnityEventTools.AddVoidPersistentListener(pbtn.onClick, gm.TogglePause);

            hud.toastText = Label(canvasGo.transform, "Toast", "Â¡LIBRE!", 150, gold, TextAnchor.MiddleCenter, MC, new Vector2(0f, 190f), new Vector2(1200f, 200f));

            // ---- Menu ----
            var menu = Group(canvasGo.transform, "Menu");
            hud.menuGroup = menu;
            var shade = Panel(menu.transform, "Shade", C(0.02f, 0.04f, 0.14f, 0.35f));
            Label(menu.transform, "Title", "SANTA ESCAPE", 190, C(1f, 0.97f, 0.9f), TextAnchor.MiddleCenter, TC, new Vector2(0f, -210f), new Vector2(1800f, 240f));
            Label(menu.transform, "Subtitle", "Â¡Huye de la cÃ¡rcel antes de Navidad!", 58, gold, TextAnchor.MiddleCenter, TC, new Vector2(0f, -345f), new Vector2(1500f, 80f));
            hud.menuPrompt = Label(menu.transform, "Prompt", "PULSA ESPACIO PARA CORRER", 76, white, TextAnchor.MiddleCenter, BC, new Vector2(0f, 205f), new Vector2(1500f, 110f));
            Label(menu.transform, "Controls", "A / D  mover        W / ESPACIO  saltar        S  deslizar        (tÃ¡ctil: desliza)", 38, C(0.85f, 0.92f, 1f), TextAnchor.MiddleCenter, BC, new Vector2(0f, 110f), new Vector2(1800f, 60f));
            hud.menuBest = Label(menu.transform, "Record", "", 46, gold, TextAnchor.MiddleCenter, BC, new Vector2(0f, 300f), new Vector2(800f, 70f));

            // ---- Pausa ----
            var pause = Group(canvasGo.transform, "Pause");
            hud.pauseGroup = pause;
            Panel(pause.transform, "Dim", C(0.02f, 0.04f, 0.14f, 0.6f));
            Label(pause.transform, "PauseTitle", "PAUSA", 170, white, TextAnchor.MiddleCenter, MC, new Vector2(0f, 120f), new Vector2(1200f, 220f));
            var resumeRt = Rect("ResumeButton", pause.transform, MC, MC, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(520f, 130f));
            var rimg = resumeRt.gameObject.AddComponent<Image>(); rimg.sprite = panelSprite; rimg.type = Image.Type.Sliced; rimg.color = C(0.78f, 0.1f, 0.14f);
            var rbtn = resumeRt.gameObject.AddComponent<Button>(); rbtn.targetGraphic = rimg;
            Label(resumeRt, "Label", "CONTINUAR", 64, white, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(500f, 100f));
            UnityEventTools.AddVoidPersistentListener(rbtn.onClick, gm.Resume);
            Label(pause.transform, "PauseHint", "ESC / P para continuar", 40, C(0.85f, 0.92f, 1f), TextAnchor.MiddleCenter, MC, new Vector2(0f, -220f), new Vector2(900f, 60f));

            // ---- Fin de partida ----
            var over = Group(canvasGo.transform, "GameOver");
            hud.overGroup = over;
            Panel(over.transform, "Dim", C(0.15f, 0.02f, 0.06f, 0.5f));
            var card = Rect("Card", over.transform, MC, MC, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(980f, 720f));
            var cimg = card.gameObject.AddComponent<Image>(); cimg.sprite = panelSprite; cimg.type = Image.Type.Sliced; cimg.color = C(0.05f, 0.09f, 0.24f, 0.9f); cimg.raycastTarget = false;
            Label(card, "Title", "Â¡ATRAPADO!", 130, red, TextAnchor.MiddleCenter, TC, new Vector2(0f, -100f), new Vector2(900f, 170f));
            hud.overScore = Label(card, "Score", "0", 170, gold, TextAnchor.MiddleCenter, MC, new Vector2(0f, 30f), new Vector2(900f, 200f));
            hud.overDetail = Label(card, "Detail", "", 50, white, TextAnchor.MiddleCenter, MC, new Vector2(0f, -80f), new Vector2(900f, 70f));
            hud.overBest = Label(card, "Best", "RECORD 0", 52, C(0.8f, 0.9f, 1f), TextAnchor.MiddleCenter, MC, new Vector2(0f, -150f), new Vector2(900f, 70f));
            var badge = Label(card, "NewBest", "Â¡NUEVO RECORD!", 62, gold, TextAnchor.MiddleCenter, MC, new Vector2(0f, 165f), new Vector2(800f, 90f));
            badge.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            hud.newBestBadge = badge.gameObject;
            hud.overPrompt = Label(card, "Prompt", "PULSA ESPACIO PARA REINTENTAR", 54, white, TextAnchor.MiddleCenter, BC, new Vector2(0f, 90f), new Vector2(900f, 80f));
        }
    }
}

