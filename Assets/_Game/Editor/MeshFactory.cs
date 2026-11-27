using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SantaEscape.EditorTools
{
    /// <summary>
    /// Mallas procedurales guardadas como assets. Todas llevan UV en metros (densidad de textura constante
    /// sin importar el tamano del objeto), normales suaves y tangentes para mapas de normales.
    /// </summary>
    public static class MeshFactory
    {
        public const string Dir = "Assets/_Game/Meshes";
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static void Reset()
        {
            cache.Clear();
            if (AssetDatabase.IsValidFolder(Dir)) AssetDatabase.DeleteAsset(Dir);
            Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();
        }

        static string Key(params object[] parts)
        {
            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                if (sb.Length > 0) sb.Append('_');
                sb.Append(p is float f ? f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) : p.ToString());
            }
            return sb.ToString().Replace(".", "p").Replace("-", "m");
        }

        static Mesh Store(string name, Mesh m)
        {
            m.name = name;
            m.RecalculateBounds();
            string path = Dir + "/" + name + ".asset";
            AssetDatabase.CreateAsset(m, path);
            cache[name] = m;
            return m;
        }

        public static Mesh SaveCustom(string name, Mesh m)
        {
            string path = Dir + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            return Store(name, m);
        }

        // ---------------------------------------------------------------------------------
        //  Caja redondeada (radio 0 = caja plana)
        // ---------------------------------------------------------------------------------

        static float[] Ticks(float half, float r, int seg)
        {
            var t = new List<float>();
            for (int i = 0; i <= seg; i++) t.Add(-half + r * i / seg);
            for (int i = 0; i <= seg; i++) t.Add(half - r + r * i / seg);
            return t.ToArray();
        }

        public static Mesh RoundedBox(Vector3 size, float radius, int seg = 3, float uvMeters = 1f)
        {
            string name = "box_" + Key(size.x, size.y, size.z, radius, seg, uvMeters);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;

            Vector3 h = size * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) - 0.0005f);
            bool flat = r < 0.002f;
            if (flat) { r = 0f; seg = 1; }

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int a = 0; a < 3; a++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int b = (a + 1) % 3, c = (a + 2) % 3;
                    float[] tb, tc;
                    if (flat) { tb = new[] { -h[b], h[b] }; tc = new[] { -h[c], h[c] }; }
                    else { tb = Ticks(h[b], r, seg); tc = Ticks(h[c], r, seg); }
                    int nb = tb.Length, nc = tc.Length;
                    int baseIdx = verts.Count;

                    for (int j = 0; j < nc; j++)
                        for (int i = 0; i < nb; i++)
                        {
                            var p = Vector3.zero;
                            p[a] = s * h[a]; p[b] = tb[i]; p[c] = tc[j];
                            Vector3 pos, n;
                            if (flat)
                            {
                                pos = p; n = Vector3.zero; n[a] = s;
                            }
                            else
                            {
                                var inner = new Vector3(
                                    Mathf.Clamp(p.x, -(h.x - r), h.x - r),
                                    Mathf.Clamp(p.y, -(h.y - r), h.y - r),
                                    Mathf.Clamp(p.z, -(h.z - r), h.z - r));
                                n = (p - inner).normalized;
                                pos = inner + n * r;
                            }
                            verts.Add(pos);
                            norms.Add(n);
                            // Caras laterales (eje X): la V de la textura sube por Y, asi las vetas y estrias quedan verticales.
                            if (a == 0) uvs.Add(new Vector2((p[c] + h[c]) / uvMeters, (p[b] + h[b]) / uvMeters));
                            else uvs.Add(new Vector2((p[b] + h[b]) / uvMeters, (p[c] + h[c]) / uvMeters));
                        }

                    for (int j = 0; j < nc - 1; j++)
                        for (int i = 0; i < nb - 1; i++)
                        {
                            int v00 = baseIdx + j * nb + i, v10 = v00 + 1, v01 = v00 + nb, v11 = v01 + 1;
                            if (s > 0) { tris.Add(v00); tris.Add(v10); tris.Add(v11); tris.Add(v00); tris.Add(v11); tris.Add(v01); }
                            else { tris.Add(v00); tris.Add(v11); tris.Add(v10); tris.Add(v00); tris.Add(v01); tris.Add(v11); }
                        }
                }

            var m = new Mesh();
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }

        // ---------------------------------------------------------------------------------
        //  Cilindro / cono
        // ---------------------------------------------------------------------------------

        public static Mesh Cylinder(float rTop, float rBottom, float height, int radial = 16, float uvMeters = 1f, bool caps = true, bool coinUv = false)
        {
            string name = "cyl_" + Key(rTop, rBottom, height, radial, uvMeters, caps ? 1 : 0, coinUv ? 1 : 0);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;

            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float half = height * 0.5f;
            float rAvg = (rTop + rBottom) * 0.5f;
            float circ = Mathf.PI * 2f * Mathf.Max(rAvg, 0.0001f);

            // Lado
            for (int ring = 0; ring < 2; ring++)
            {
                float y = ring == 0 ? -half : half;
                float rr = ring == 0 ? rBottom : rTop;
                for (int i = 0; i <= radial; i++)
                {
                    float t = (float)i / radial;
                    float ang = t * Mathf.PI * 2f;
                    float cx = Mathf.Cos(ang), sz = Mathf.Sin(ang);
                    verts.Add(new Vector3(cx * rr, y, sz * rr));
                    norms.Add(new Vector3(cx * height, rBottom - rTop, sz * height).normalized);
                    uvs.Add(coinUv ? new Vector2(0.5f, 0.01f) : new Vector2(t * circ / uvMeters, (y + half) / uvMeters));
                }
            }
            int rowLen = radial + 1;
            for (int i = 0; i < radial; i++)
            {
                int b0 = i, b1 = i + 1, t0 = rowLen + i, t1 = rowLen + i + 1;
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
            }

            if (caps)
                for (int cap = 0; cap < 2; cap++)
                {
                    float rr = cap == 0 ? rBottom : rTop;
                    if (rr <= 0.0001f) continue;
                    float y = cap == 0 ? -half : half;
                    Vector3 n = cap == 0 ? Vector3.down : Vector3.up;
                    int centre = verts.Count;
                    verts.Add(new Vector3(0, y, 0)); norms.Add(n); uvs.Add(new Vector2(0.5f, 0.5f));
                    for (int i = 0; i <= radial; i++)
                    {
                        float ang = (float)i / radial * Mathf.PI * 2f;
                        float cx = Mathf.Cos(ang), sz = Mathf.Sin(ang);
                        verts.Add(new Vector3(cx * rr, y, sz * rr)); norms.Add(n);
                        uvs.Add(coinUv ? new Vector2(0.5f + cx * 0.5f, 0.5f + sz * 0.5f) : new Vector2(0.5f + cx * rr / uvMeters, 0.5f + sz * rr / uvMeters));
                    }
                    for (int i = 0; i < radial; i++)
                    {
                        int a = centre + 1 + i, b = centre + 2 + i;
                        if (cap == 1) { tris.Add(centre); tris.Add(b); tris.Add(a); }
                        else { tris.Add(centre); tris.Add(a); tris.Add(b); }
                    }
                }

            var m = new Mesh();
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }

        // ---------------------------------------------------------------------------------
        //  Esfera
        // ---------------------------------------------------------------------------------

        public static Mesh Sphere(float radius, int lon = 20, int lat = 12)
        {
            string name = "sph_" + Key(radius, lon, lat);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;

            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int j = 0; j <= lat; j++)
            {
                float v = (float)j / lat;
                float phi = v * Mathf.PI;
                for (int i = 0; i <= lon; i++)
                {
                    float u = (float)i / lon;
                    float th = u * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    verts.Add(n * radius); norms.Add(n); uvs.Add(new Vector2(u * 2f, 1f - v));
                }
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = j * (lon + 1) + i, b = a + 1, c = a + lon + 1, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            var m = new Mesh();
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }

        // ---------------------------------------------------------------------------------
        //  Planos
        // ---------------------------------------------------------------------------------

        /// <summary>Suelo horizontal: x en [-w/2, w/2], z en [0, len].</summary>
        public static Mesh Ground(float width, float length, float uvMeters)
        {
            string name = "ground_" + Key(width, length, uvMeters);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;
            var m = new Mesh();
            float hw = width * 0.5f;
            m.SetVertices(new[] { new Vector3(-hw, 0, 0), new Vector3(hw, 0, 0), new Vector3(hw, 0, length), new Vector3(-hw, 0, length) });
            m.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetUVs(0, new[] { new Vector2(-hw / uvMeters, 0), new Vector2(hw / uvMeters, 0), new Vector2(hw / uvMeters, length / uvMeters), new Vector2(-hw / uvMeters, length / uvMeters) });
            m.SetTriangles(new[] { 0, 3, 2, 0, 2, 1 }, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }

        /// <summary>Plano vertical centrado en x, desde y=0, mirando a -Z. Se usa con material a doble cara.</summary>
        public static Mesh Wall(float width, float height, float uMeters, float vMeters)
        {
            string name = "wall_" + Key(width, height, uMeters, vMeters);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;
            var m = new Mesh();
            float hw = width * 0.5f;
            m.SetVertices(new[] { new Vector3(-hw, 0, 0), new Vector3(-hw, height, 0), new Vector3(hw, height, 0), new Vector3(hw, 0, 0) });
            m.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(0, height / vMeters), new Vector2(width / uMeters, height / vMeters), new Vector2(width / uMeters, 0) });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }

        /// <summary>Tira horizontal (decales de carril): x en [-w/2, w/2], z en [0, len], UV en metros.</summary>
        public static Mesh Strip(float width, float length, float uMeters, float vMeters)
        {
            string name = "strip_" + Key(width, length, uMeters, vMeters);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;
            var m = new Mesh();
            float hw = width * 0.5f;
            m.SetVertices(new[] { new Vector3(-hw, 0, 0), new Vector3(hw, 0, 0), new Vector3(hw, 0, length), new Vector3(-hw, 0, length) });
            m.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(width / uMeters, 0), new Vector2(width / uMeters, length / vMeters), new Vector2(0, length / vMeters) });
            m.SetTriangles(new[] { 0, 3, 2, 0, 2, 1 }, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }
        /// <summary>Plano horizontal centrado (para halos y manchas de luz).</summary>
        public static Mesh FlatQuad(float width, float length)
        {
            string name = "flat_" + Key(width, length);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;
            var m = new Mesh();
            float hw = width * 0.5f, hl = length * 0.5f;
            m.SetVertices(new[] { new Vector3(-hw, 0, -hl), new Vector3(hw, 0, -hl), new Vector3(hw, 0, hl), new Vector3(-hw, 0, hl) });
            m.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.SetTriangles(new[] { 0, 3, 2, 0, 2, 1 }, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }

        /// <summary>Cuadrado vertical centrado, mirando a -Z, para halos que siempre miran a la camara (billboard simple).</summary>
        public static Mesh Billboard(float size)
        {
            string name = "bb_" + Key(size);
            Mesh cached;
            if (cache.TryGetValue(name, out cached)) return cached;
            var m = new Mesh();
            float h = size * 0.5f;
            m.SetVertices(new[] { new Vector3(-h, -h, 0), new Vector3(-h, h, 0), new Vector3(h, h, 0), new Vector3(h, -h, 0) });
            m.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateTangents();
            return Store(name, m);
        }
    }
}

