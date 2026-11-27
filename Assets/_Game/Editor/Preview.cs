using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static SantaEscape.EditorTools.Build;

namespace SantaEscape.EditorTools
{
    /// <summary>Renderiza capturas de modelos y decorado desde el editor (sin Play) a la carpeta Shots/ del proyecto.</summary>
    public static class Preview
    {
        const string OutDir = "Shots";
        static Camera cam;

        [MenuItem("Santa Escape/Capturas de modelos")]
        public static void Run()
        {
            Directory.CreateDirectory(OutDir);
            var scene = EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "Player" || go.name == "Chasers" || go.name == "UI" || go.name == "Game" || go.name == "Effects") go.SetActive(false);

            cam = Camera.main;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.GetComponent<CameraRig>().enabled = false;
            var snow = cam.GetComponentInChildren<ParticleSystem>();
            if (snow != null) snow.gameObject.SetActive(false);

            Characters_();
            Obstacles_();
            Chunks_();
            Debug.Log("[Preview] Listo: " + Path.GetFullPath(OutDir));
        }

        static GameObject Spawn(string prefab, Vector3 pos, float yaw = 0f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(prefab));
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static void Shot(string name, Vector3 pos, Vector3 look, float fov = 50f, int w = 1280, int h = 720)
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            cam.fieldOfView = fov;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(OutDir + "/" + name + ".png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
        }

        static void Clear(System.Collections.Generic.List<GameObject> list)
        {
            foreach (var g in list) if (g != null) Object.DestroyImmediate(g);
            list.Clear();
        }

        // ------------------------------------------------------------------

        static void Characters_()
        {
            var made = new System.Collections.Generic.List<GameObject>();

            // Poses de Santa en fila, vistas de frente y de espaldas.
            var modes = new[] { HumanoidRig.Mode.Idle, HumanoidRig.Mode.Run, HumanoidRig.Mode.Jump, HumanoidRig.Mode.Slide, HumanoidRig.Mode.Stumble, HumanoidRig.Mode.Fall };
            float[] phases = { 0f, 0.9f, 0f, 0f, 0f, 0f };
            float[] vys = { 0f, 0f, 5f, 0f, 0f, 0f };
            for (int i = 0; i < modes.Length; i++)
            {
                var s = Spawn("SantaModel", new Vector3((i - 2.5f) * 1.8f, 0f, 0f));
                s.GetComponent<HumanoidRig>().PoseAt(modes[i], phases[i], vys[i]);
                made.Add(s);
            }
            Shot("santa_front", new Vector3(0f, 1.5f, 8.5f), new Vector3(0f, 0.9f, 0f), 42);
            Shot("santa_back", new Vector3(0f, 1.9f, -8.5f), new Vector3(0f, 0.9f, 0f), 42);
            Clear(made);

            // Primer plano de Santa corriendo, camara como en juego.
            for (float ph = 0f; ph < 6.3f; ph += 1.57f)
            {
                var s = Spawn("SantaModel", Vector3.zero);
                s.GetComponent<HumanoidRig>().PoseAt(HumanoidRig.Mode.Run, ph);
                Shot("santa_run_game_" + Mathf.RoundToInt(ph * 100f), new Vector3(0f, 3.4f, -6.6f), new Vector3(0f, 1.1f, 6.5f), 62);
                Shot("santa_run_close_" + Mathf.RoundToInt(ph * 100f), new Vector3(1.8f, 1.4f, 3.0f), new Vector3(0f, 0.95f, 0f), 40);
                Object.DestroyImmediate(s);
            }

            var santa = Spawn("SantaModel", Vector3.zero);
            santa.GetComponent<HumanoidRig>().PoseAt(HumanoidRig.Mode.Idle, 0f);
            Shot("santa_menu", new Vector3(1.55f, 1.45f, 3.3f), new Vector3(0f, 1.15f, 0f), 42);
            Object.DestroyImmediate(santa);

            var g = Spawn("GuardModel", new Vector3(-1f, 0f, 0f));
            g.GetComponent<HumanoidRig>().PoseAt(HumanoidRig.Mode.Run, 0.9f);
            var d = Spawn("DogModel", new Vector3(1.1f, 0f, 0f));
            made.Add(g); made.Add(d);
            Shot("guard_dog_front", new Vector3(0f, 1.5f, 5.5f), new Vector3(0f, 0.9f, 0f), 45);
            Shot("guard_dog_back", new Vector3(2f, 2.4f, -5.5f), new Vector3(0f, 0.9f, 0f), 45);
            Clear(made);
        }

        static void Obstacles_()
        {
            var made = new System.Collections.Generic.List<GameObject>();
            var chunk = Spawn("Chunk_Prison_A", new Vector3(0f, 0f, -10f));
            made.Add(chunk);
            made.Add(Spawn("Obstacle_Crates", new Vector3(Game.LaneX(0), 0f, 8f)));
            made.Add(Spawn("Obstacle_Fence", new Vector3(Game.LaneX(1), 0f, 8f)));
            made.Add(Spawn("Container_Red", new Vector3(Game.LaneX(2), 0f, 8f)));
            made.Add(Spawn("Pickup_Coin", new Vector3(Game.LaneX(1), 1.0f, 3f), 25f));
            made.Add(Spawn("Pickup_Coin", new Vector3(Game.LaneX(1), 1.0f, 4.7f), -20f));
            made.Add(Spawn("Pickup_Gift", new Vector3(Game.LaneX(0), 1.0f, 3.5f), 35f));
            var gantry = Spawn("Obstacle_Gantry", new Vector3(0f, 0f, 22f));
            gantry.GetComponent<Obstacle>().SetBoxes(new[] { true, false, true });
            made.Add(gantry);
            made.Add(Spawn("Container_Blue", new Vector3(Game.LaneX(0), 0f, 34f)));
            made.Add(Spawn("SantaModel", new Vector3(0f, 0f, -0.5f)));
            made[made.Count - 1].GetComponent<HumanoidRig>().PoseAt(HumanoidRig.Mode.Run, 0.9f);
            Shot("obstacles_game", new Vector3(0f, 3.5f, -6.6f), new Vector3(0f, 1.15f, 6.5f), 62);
            Shot("obstacles_close", new Vector3(3.5f, 2.2f, 1.5f), new Vector3(0f, 1.0f, 8f), 55);
            Shot("gantry_front", new Vector3(0f, 2.5f, 12f), new Vector3(0f, 2f, 24f), 60);
            Clear(made);
        }

        static void Chunks_()
        {
            var made = new System.Collections.Generic.List<GameObject>();
            string[] names = { "Chunk_Prison_A", "Chunk_Prison_B", "Chunk_Prison_C", "Chunk_Gate", "Chunk_Forest_A", "Chunk_Forest_B", "Chunk_Forest_C" };
            foreach (var n in names)
            {
                bool gate = n == "Chunk_Gate";
                float z0 = gate ? -20f : -40f;
                made.Add(Spawn(n, new Vector3(0f, 0f, 0f)));
                string next = gate ? "Chunk_Forest_A" : n;
                made.Add(Spawn(next, new Vector3(0f, 0f, 40f)));
                made.Add(Spawn(gate ? "Chunk_Prison_A" : n, new Vector3(0f, 0f, -40f)));
                var s = Spawn("SantaModel", new Vector3(0f, 0f, gate ? 8f : 5f));
                s.GetComponent<HumanoidRig>().PoseAt(HumanoidRig.Mode.Run, 0.9f);
                made.Add(s);
                float pz = gate ? 8f : 5f;
                Shot(n + "_game", new Vector3(0f, 3.5f, pz - 6.6f), new Vector3(0f, 1.15f, pz + 6.5f), 62);
                if (gate) Shot(n + "_wide", new Vector3(0f, 6f, 0f), new Vector3(0f, 3f, 24f), 70);
                else Shot(n + "_high", new Vector3(-6f, 6f, pz - 8f), new Vector3(0f, 2.5f, pz + 22f), 70);
                Clear(made);
            }
        }
    }
}
