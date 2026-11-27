using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SantaEscape.EditorTools
{
    /// <summary>
    /// Constructor de un clic: texturas, materiales, mallas, prefabs, audio y escena.
    /// Menu: Santa Escape > Construir todo. Se puede repetir las veces que haga falta (regenera todo).
    /// Desde consola: Unity -batchmode -executeMethod SantaEscape.EditorTools.GameBuilder.BuildAll
    /// </summary>
    public static class GameBuilder
    {
        [MenuItem("Santa Escape/Construir todo")]
        public static void BuildAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Step("Carpetas", 0.02f);
                foreach (var d in new[] { "Textures", "Materials", "Meshes", "Prefabs", "Audio", "Scenes" })
                    Directory.CreateDirectory("Assets/_Game/" + d);

                Step("Texturas", 0.08f);
                TextureFactory.BuildAll();
                Step("Materiales", 0.3f);
                MaterialFactory.BuildAll();
                Step("Mallas", 0.35f);
                MeshFactory.Reset();
                Step("Personajes", 0.4f);
                Characters.BuildAll();
                Step("Obstaculos", 0.5f);
                Props.BuildAll();
                Step("Decorado", 0.6f);
                Decor.BuildAll();
                Step("Audio", 0.8f);
                AudioSynth.WriteAll();
                Step("Escena", 0.9f);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                SceneBuilder.Build();
                ApplyProjectSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Santa Escape] Juego construido. Abre " + SceneBuilder.ScenePath + " y pulsa Play.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void Step(string label, float t)
        {
            if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("Santa Escape", label, t);
            else Debug.Log("[Santa Escape] " + label);
        }

        static void ApplyProjectSettings()
        {
            PlayerSettings.productName = "Santa Escape";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            // URP: MSAA y sombras mas nitidas en los dos niveles de calidad del proyecto.
            foreach (var name in new[] { "PC_RPAsset", "Mobile_RPAsset" })
            {
                var guids = AssetDatabase.FindAssets(name + " t:UniversalRenderPipelineAsset");
                if (guids.Length == 0) { Debug.LogWarning("No se encontro " + name); continue; }
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
                bool pc = name.StartsWith("PC");
                var so = new SerializedObject(asset);
                SetInt(so, "m_MSAA", pc ? 4 : 2);
                SetBool(so, "m_SupportsHDR", true);
                SetFloat(so, "m_ShadowDistance", pc ? 70f : 45f);
                SetInt(so, "m_ShadowCascadeCount", pc ? 3 : 2);
                SetInt(so, "m_MainLightShadowmapResolution", pc ? 4096 : 2048);
                SetBool(so, "m_SoftShadowsSupported", true);
                SetInt(so, "m_SoftShadowQuality", 3);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        static void SetInt(SerializedObject so, string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; else Debug.LogWarning("Propiedad URP no encontrada: " + n); }
        static void SetFloat(SerializedObject so, string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; else Debug.LogWarning("Propiedad URP no encontrada: " + n); }
        static void SetBool(SerializedObject so, string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; else Debug.LogWarning("Propiedad URP no encontrada: " + n); }
    }
}
