using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SantaEscape.EditorTools
{
    /// <summary>Utilidades para armar objetos y prefabs desde codigo.</summary>
    public static class Build
    {
        public const string PrefabDir = "Assets/_Game/Prefabs";

        public static GameObject Go(string name, Transform parent = null, Vector3 pos = default(Vector3), Vector3 euler = default(Vector3))
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            return go;
        }

        public static GameObject Part(Transform parent, string name, Mesh mesh, string mat, Vector3 pos, Vector3 euler = default(Vector3), Vector3? scale = null, bool cast = true)
        {
            var go = Go(name, parent, pos, euler);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialFactory.Get(mat);
            r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static Mesh Box(float x, float y, float z, float radius, float uv = 1f, int seg = 3)
        {
            return MeshFactory.RoundedBox(new Vector3(x, y, z), radius, seg, uv);
        }

        public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        public static GameObject SavePrefab(GameObject go, string name)
        {
            Directory.CreateDirectory(PrefabDir);
            string path = PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static GameObject LoadPrefab(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + name + ".prefab");
        }

        // ---------------- Combinar mallas por material (decorado) ----------------

        /// <summary>Acumula partes estaticas y las fusiona en una malla por material: pocos draw calls por tramo.</summary>
        public class Combiner
        {
            readonly Dictionary<string, List<CombineInstance>> byMat = new Dictionary<string, List<CombineInstance>>();
            readonly string prefix;
            public Combiner(string prefix) { this.prefix = prefix; }

            public void Add(Mesh mesh, string mat, Vector3 pos, Vector3 euler = default(Vector3), Vector3? scale = null)
            {
                List<CombineInstance> list;
                if (!byMat.TryGetValue(mat, out list)) { list = new List<CombineInstance>(); byMat[mat] = list; }
                var ci = new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale ?? Vector3.one) };
                list.Add(ci);
            }

            /// <summary>Crea los hijos con las mallas fusionadas bajo parent.</summary>
            public void Finish(Transform parent)
            {
                foreach (var kv in byMat)
                {
                    var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                    m.CombineMeshes(kv.Value.ToArray(), true, true);
                    m.RecalculateBounds();
                    MeshFactory.SaveCustom(prefix + "_" + kv.Key, m);
                    var mat = MaterialFactory.Get(kv.Key);
                    bool transparent = mat != null && mat.renderQueue >= (int)RenderQueue.Transparent;
                    var go = Go(kv.Key, parent);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = transparent ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    r.receiveShadows = !transparent;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                }
            }
        }
    }
}
