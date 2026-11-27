using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SantaEscape.EditorTools
{
    /// <summary>Crea los materiales URP del juego a partir de las texturas generadas.</summary>
    public static class MaterialFactory
    {
        public const string Dir = "Assets/_Game/Materials";
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Material Get(string name)
        {
            Material m;
            if (mats.TryGetValue(name, out m)) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/M_" + name + ".mat");
            if (m == null) Debug.LogError("Material no encontrado: " + name);
            mats[name] = m;
            return m;
        }

        static Color C(float r, float g, float b, float a = 1f) { return new Color(r, g, b, a); }
        static Texture2D T(string n) { return n == null ? null : TextureFactory.Load(n); }

        static Material Create(string name, string shaderName)
        {
            string path = Dir + "/M_" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            var m = new Material(Shader.Find(shaderName)) { name = "M_" + name };
            AssetDatabase.CreateAsset(m, path);
            mats[name] = m;
            return m;
        }

        // ------------------------------------------------------------------ Lit

        static Material Lit(string name, string tex, Color tint, float smooth, float metal = 0f, bool normal = true, float normalScale = 1f)
        {
            var m = Create(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", tint);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", T(tex));
                var n = normal ? T(tex + "_n") : null;
                if (n != null)
                {
                    m.SetTexture("_BumpMap", n);
                    m.SetFloat("_BumpScale", normalScale);
                    m.EnableKeyword("_NORMALMAP");
                }
            }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_SpecularHighlights", 1f);
            m.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Emit(Material m, Color hdr, string emissionTex = null)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", hdr);
            if (emissionTex != null) m.SetTexture("_EmissionMap", T(emissionTex));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
        }

        static Material Cutout(string name, string tex, Color tint, float smooth, float metal)
        {
            var m = Lit(name, tex, tint, smooth, metal, false);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_AlphaToMask")) m.SetFloat("_AlphaToMask", 1f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ Particulas / FX (sin luz)

        static Material Fx(string name, string tex, Color tint, bool additive, bool doubleSided = false)
        {
            var m = Create(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            if (doubleSided) m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", T(tex));
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------

        public static void BuildAll()
        {
            Directory.CreateDirectory(Dir);
            mats.Clear();

            // Entorno
            Lit("snow", "snow", C(1f, 1f, 1f), 0.32f, 0f, true, 1.2f);
            Lit("snow_road", "snow", C(0.84f, 0.89f, 1f), 0.28f, 0f, true, 1.0f);
            Lit("pavement", "pavement", C(1f, 1f, 1f), 0.3f, 0f, true, 1.2f);
            Lit("brick", "brick", C(1f, 1f, 1f), 0.12f, 0f, true, 1.3f);
            Lit("concrete", "concrete", C(1f, 1f, 1f), 0.1f, 0f, true, 1f);
            Lit("concrete_dark", "concrete", C(0.55f, 0.58f, 0.66f), 0.1f, 0f, true, 1f);
            Lit("wood", "wood_planks", C(1f, 1f, 1f), 0.15f, 0f, true, 1.2f);
            Lit("wood_dark", "wood_planks", C(0.55f, 0.42f, 0.36f), 0.12f, 0f, true, 1.2f);
            Lit("bark", "wood_planks", C(0.3f, 0.22f, 0.18f), 0.08f, 0f, true, 1.5f);
            Lit("pine", "pine", C(1f, 1f, 1f), 0.08f, 0f, true, 1.2f);
            Lit("candy", "candy", C(1f, 1f, 1f), 0.65f, 0f, true, 1f);
            Lit("steel", null, C(0.42f, 0.45f, 0.5f), 0.55f, 0.55f);
            Lit("steel_dark", null, C(0.14f, 0.15f, 0.18f), 0.5f, 0.5f);

            // Obstaculos
            Lit("crate", "crate", C(1f, 1f, 1f), 0.1f, 0f, true, 1.3f);
            Lit("hazard", "hazard", C(1f, 1f, 1f), 0.3f, 0.2f, true, 1f);
            Lit("container_red", "corrugated", C(0.78f, 0.17f, 0.13f), 0.35f, 0.25f, true, 1.2f);
            Lit("container_blue", "corrugated", C(0.14f, 0.33f, 0.66f), 0.35f, 0.25f, true, 1.2f);
            Lit("container_green", "corrugated", C(0.15f, 0.5f, 0.3f), 0.35f, 0.25f, true, 1.2f);
            Cutout("chainlink", "chainlink", C(1f, 1f, 1f), 0.5f, 0.5f);
            Cutout("barbed", "barbed", C(1f, 1f, 1f), 0.5f, 0.5f);

            // Personajes
            Lit("cloth_red", "cloth", C(0.86f, 0.05f, 0.07f), 0.12f, 0f, true, 1f);
            Lit("cloth_blue", "cloth", C(0.1f, 0.17f, 0.42f), 0.12f, 0f, true, 1f);
            Lit("cloth_dark", "cloth", C(0.06f, 0.08f, 0.13f), 0.12f, 0f, true, 1f);
            Lit("fur", "fur", C(1f, 1f, 1f), 0.05f, 0f, true, 1f);
            Lit("skin", null, C(0.96f, 0.66f, 0.54f), 0.3f);
            Lit("leather", "leather", C(0.09f, 0.075f, 0.075f), 0.4f, 0f, true, 1f);
            Lit("leather_brown", "leather", C(0.42f, 0.24f, 0.12f), 0.35f, 0f, true, 1f);
            Lit("burlap", "burlap", C(1f, 1f, 1f), 0.05f, 0f, true, 1f);
            var gold = Lit("gold", null, C(1f, 0.74f, 0.2f), 0.7f, 0.45f);
            Emit(gold, C(0.22f, 0.14f, 0.02f));
            Lit("eye", null, C(0.03f, 0.03f, 0.04f), 0.7f);
            Lit("pink", null, C(0.95f, 0.45f, 0.45f), 0.4f);
            Lit("dog_fur", "fur", C(0.3f, 0.2f, 0.14f), 0.08f, 0f, true, 1f);
            Lit("dog_light", "fur", C(0.75f, 0.62f, 0.45f), 0.08f, 0f, true, 1f);

            // Recogibles
            var coin = Lit("coin", "coin", C(1f, 1f, 1f), 0.75f, 0.4f, true, 1f);
            Emit(coin, C(0.5f, 0.38f, 0.1f), "coin");
            Lit("giftwrap_red", "giftwrap", C(1f, 1f, 1f), 0.35f, 0f, false);
            Lit("ribbon_gold", null, C(1f, 0.78f, 0.25f), 0.6f, 0.4f);
            Lit("ribbon_green", null, C(0.1f, 0.6f, 0.22f), 0.45f);

            // Luces (emisivas, con bloom)
            Emit(Lit("lamp", null, C(1f, 0.82f, 0.5f), 0.5f), C(3.2f, 2.2f, 1.0f));
            Emit(Lit("window", "window", C(1f, 1f, 1f), 0.2f, 0f, false), C(2.2f, 1.9f, 1.4f), "window");
            Emit(Lit("bulb_red", null, C(1f, 0.1f, 0.1f), 0.8f), C(4f, 0.25f, 0.2f));
            Emit(Lit("bulb_green", null, C(0.1f, 1f, 0.2f), 0.8f), C(0.3f, 3.6f, 0.6f));
            Emit(Lit("bulb_blue", null, C(0.2f, 0.4f, 1f), 0.8f), C(0.5f, 1.2f, 4f));
            Emit(Lit("bulb_yellow", null, C(1f, 0.8f, 0.2f), 0.8f), C(4f, 2.8f, 0.6f));
            Emit(Lit("searchlight", null, C(0.9f, 0.95f, 1f), 0.6f), C(3f, 3.2f, 3.6f));
            Lit("wire", null, C(0.05f, 0.05f, 0.06f), 0.3f);

            // FX
            Fx("fx_glow_warm", "glow", C(1f, 0.72f, 0.38f, 0.5f), true);
            Fx("fx_glow_cool", "glow", C(0.65f, 0.8f, 1f, 0.3f), true);
            Fx("fx_sparkle_gold", "sparkle", C(1f, 0.82f, 0.35f, 1f), true);
            Fx("fx_sparkle_white", "sparkle", C(1f, 1f, 1f, 1f), true);
            Fx("fx_snow", "dot", C(1f, 1f, 1f, 0.9f), false);
            Fx("fx_puff", "glow", C(0.92f, 0.96f, 1f, 0.8f), false);
            Fx("fx_laneline", "laneline", C(1f, 1f, 1f, 1f), false);
            Fx("fx_beam", null, C(0.7f, 0.85f, 1f, 0.07f), true, true);

            // Cielo
            var sky = Create("sky", "Skybox/Panoramic");
            sky.SetTexture("_MainTex", T("sky"));
            sky.SetFloat("_Exposure", 1f);
            sky.SetFloat("_Mapping", 1f);
            sky.SetFloat("_ImageType", 0f);
            EditorUtility.SetDirty(sky);

            AssetDatabase.SaveAssets();
        }
    }
}

