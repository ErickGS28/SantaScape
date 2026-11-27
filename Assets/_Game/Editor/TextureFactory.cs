using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static SantaEscape.EditorTools.Noise;

namespace SantaEscape.EditorTools
{
    /// <summary>
    /// Genera por codigo todas las texturas del juego (color + relieve) sin depender de archivos externos.
    /// Las texturas "tile" repiten sin costuras; el relieve se calcula desde un mapa de alturas.
    /// </summary>
    public static class TextureFactory
    {
        public const string Dir = "Assets/_Game/Textures";

        delegate void Painter(int x, int y, float u, float v, out Color c, out float h);

        enum Kind { Albedo, Normal, Cutout, Sprite, Sky, Fx }

        public static void BuildAll()
        {
            Directory.CreateDirectory(Dir);

            Snow(); Pavement(); Brick(); WoodPlanks(); Crate(); Corrugated(); Hazard(); ChainLink(); Barbed();
            Cloth(); Fur(); Burlap(); Pine(); Candy(); WindowBars(); GiftWrap(); Coin(); Concrete(); Leather();
            Glow(); Sparkle(); Dot(); LaneLine(); UiPanel(); UiCircle(); UiCoinIcon(); Sky();

            AssetDatabase.Refresh();
            ApplyImportSettings();
        }

        public static Texture2D Load(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/" + name + ".png"); }

        // =====================================================================================
        //  Infraestructura
        // =====================================================================================

        class Entry { public string name; public Kind kind; public bool hasNormal; }
        static readonly System.Collections.Generic.List<Entry> entries = new System.Collections.Generic.List<Entry>();

        static void Make(string name, int w, int h, Kind kind, float normalStrength, Painter p)
        {
            var col = new Color[w * h];
            var hgt = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                    p(x, y, u, v, out col[y * w + x], out hgt[y * w + x]);
                }
            WritePng(name, w, h, col);
            Register(name, kind, false);
            if (normalStrength > 0f)
            {
                WritePng(name + "_n", w, h, NormalFromHeight(hgt, w, h, normalStrength));
                Register(name + "_n", Kind.Normal, true);
            }
        }

        static void Register(string name, Kind kind, bool normal)
        {
            entries.RemoveAll(e => e.name == name);
            entries.Add(new Entry { name = name, kind = kind, hasNormal = normal });
        }

        static void WritePng(string name, int w, int h, Color[] px)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels(px);
            t.Apply(false);
            File.WriteAllBytes(Dir + "/" + name + ".png", t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        static Color[] NormalFromHeight(float[] hg, int w, int h, float strength)
        {
            var o = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int xl = (x - 1 + w) % w, xr = (x + 1) % w, yd = (y - 1 + h) % h, yu = (y + 1) % h;
                    float dx = hg[y * w + xr] - hg[y * w + xl];
                    float dy = hg[yu * w + x] - hg[yd * w + x];
                    var n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    o[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return o;
        }

        static void ApplyImportSettings()
        {
            foreach (var e in entries)
            {
                string path = Dir + "/" + e.name + ".png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                imp.mipmapEnabled = true;
                imp.anisoLevel = 8;
                imp.filterMode = FilterMode.Trilinear;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.maxTextureSize = 2048;
                imp.npotScale = TextureImporterNPOTScale.None;

                switch (e.kind)
                {
                    case Kind.Normal:
                        imp.textureType = TextureImporterType.NormalMap;
                        break;
                    case Kind.Cutout:
                        imp.textureType = TextureImporterType.Default;
                        imp.alphaSource = TextureImporterAlphaSource.FromInput;
                        imp.alphaIsTransparency = true;
                        imp.mipMapsPreserveCoverage = true;
                        imp.alphaTestReferenceValue = 0.5f;
                        break;
                    case Kind.Sprite:
                        imp.textureType = TextureImporterType.Sprite;
                        imp.spriteImportMode = SpriteImportMode.Single;
                        imp.mipmapEnabled = false;
                        imp.wrapMode = TextureWrapMode.Clamp;
                        imp.filterMode = FilterMode.Bilinear;
                        imp.alphaIsTransparency = true;
                        if (e.name == "ui_panel") imp.spriteBorder = new Vector4(48, 48, 48, 48);
                        imp.textureCompression = TextureImporterCompression.Uncompressed;
                        break;
                    case Kind.Fx:
                        imp.textureType = TextureImporterType.Default;
                        imp.alphaIsTransparency = true;
                        imp.wrapMode = TextureWrapMode.Clamp;
                        imp.mipmapEnabled = true;
                        break;
                    case Kind.Sky:
                        imp.textureType = TextureImporterType.Default;
                        imp.wrapModeU = TextureWrapMode.Repeat;
                        imp.wrapModeV = TextureWrapMode.Clamp;
                        imp.anisoLevel = 1;
                        imp.textureCompression = TextureImporterCompression.CompressedHQ;
                        break;
                    default:
                        imp.textureType = TextureImporterType.Default;
                        imp.alphaIsTransparency = false;
                        break;
                }
                imp.SaveAndReimport();
            }
        }

        // =====================================================================================
        //  Texturas tile
        // =====================================================================================

        static void Snow()
        {
            Make("snow", 512, 512, Kind.Albedo, 2.2f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float n = Fbm(u, v, 6, 4, 11);
                float low = Fbm(u, v, 3, 3, 23);
                float fine = Hash(x, y, 5);
                c = Mix(RGB(0.74f, 0.82f, 0.95f), RGB(0.97f, 0.985f, 1f), Smooth(0.28f, 0.72f, n));
                c = Mix(c, RGB(0.86f, 0.91f, 1f), low * 0.35f);
                if (fine > 0.9965f) c = Mix(c, Color.white, 0.9f);       // destellos
                c.a = 1f;
                h = n * 0.85f + low * 0.5f + fine * 0.04f;
            });
        }

        static void Pavement()
        {
            Make("pavement", 512, 512, Kind.Albedo, 3.2f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float f1, f2, id;
                // Se deforma un poco la rejilla para que las losas no sean un voronoi perfecto.
                float wu = u + (Fbm(u, v, 5, 2, 3) - 0.5f) * 0.04f, wv = v + (Fbm(u, v, 5, 2, 9) - 0.5f) * 0.04f;
                Worley(Mathf.Repeat(wu, 1f), Mathf.Repeat(wv, 1f), 5, 31, out f1, out f2, out id);
                float edge = f2 - f1;
                float slab = Smooth(0.0f, 0.10f, edge);
                float grain = Fbm(u, v, 24, 3, 41);
                float tone = 0.42f + id * 0.14f + (grain - 0.5f) * 0.16f;
                Color stone = RGB(tone * 0.96f, tone * 1.0f, tone * 1.12f);
                Color joint = Mix(RGB(0.10f, 0.11f, 0.14f), RGB(0.82f, 0.88f, 0.98f), Fbm(u, v, 18, 2, 53) * 0.9f);
                c = Mix(joint, stone, slab);
                float frost = Smooth(0.58f, 0.78f, Fbm(u, v, 4, 4, 61));
                c = Mix(c, RGB(0.9f, 0.95f, 1f), frost * 0.45f);
                c.a = 1f;
                h = slab * 0.7f + id * 0.12f + grain * 0.12f;
            });
        }

        static void Brick()
        {
            Make("brick", 512, 512, Kind.Albedo, 3.6f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                const int bw = 64, bh = 32, row0 = 512 / bh;
                int row = y / bh;
                int xo = x + ((row & 1) == 1 ? bw / 2 : 0);
                int col = (xo / bw) % (512 / bw);
                int bx = xo % bw, by = y % bh;
                int de = Mathf.Min(Mathf.Min(bx, bw - 1 - bx), Mathf.Min(by, bh - 1 - by));
                float id = Hash(col, row, 71);
                float grain = Fbm(u, v, 64, 3, 83);
                float grime = Fbm(u, v, 5, 3, 89);

                float k = 0.78f + id * 0.42f;
                Color brick = RGB(0.50f * k, 0.19f * k, 0.14f * k);
                if (id > 0.88f) brick = Mix(brick, RGB(0.45f, 0.26f, 0.2f), 0.5f);    // ladrillo mas viejo
                brick = Mul(brick, 0.82f + grain * 0.4f);
                brick = Mul(brick, 1f - grime * 0.35f);
                brick = Mix(brick, RGB(0.9f, 0.93f, 1f), Smooth(0.7f, 0.85f, Fbm(u, v, 12, 3, 97)) * 0.25f);   // escarcha

                Color mortar = Mul(RGB(0.60f, 0.58f, 0.55f), 0.8f + Fbm(u, v, 48, 2, 101) * 0.35f);
                mortar = Mix(mortar, RGB(0.86f, 0.9f, 0.98f), 0.25f);

                float edge = Smooth(1.5f, 4f, de);
                c = Mix(mortar, brick, edge);
                c.a = 1f;
                h = edge * 0.75f + grain * 0.12f;
            });
        }

        static float WoodGrain(float u, float v, int seed, float stretch)
        {
            // Veta en la direccion de v: u variable, v casi constante.
            float n = Fbm(u + Fbm(u, v, 3, 2, seed + 5) * 0.25f, v, 18, 2, 3, seed);
            float rings = Mathf.Abs(Mathf.Sin((n * 9f + u * stretch) * Mathf.PI));
            return rings;
        }

        static void WoodPlanks()
        {
            Make("wood_planks", 512, 512, Kind.Albedo, 3f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                int plank = x / 128;
                int px = x % 128;
                float id = Hash(plank, 0, 5);
                float g = WoodGrain(u, v, 17 + plank, 3f);
                Color baseC = Mix(RGB(0.34f, 0.2f, 0.11f), RGB(0.55f, 0.36f, 0.2f), id);
                c = Mix(baseC, Mul(baseC, 0.55f), g * 0.7f);
                float gap = Smooth(0f, 3f, px) * Smooth(0f, 3f, 127 - px);
                c = Mix(RGB(0.07f, 0.04f, 0.02f), c, gap);
                c.a = 1f;
                h = gap * (0.6f + g * 0.12f);
            });
        }

        // Cara de caja de 1 m: marco, tablas verticales y una diagonal. No es tile.
        static void Crate()
        {
            Make("crate", 512, 512, Kind.Albedo, 3.5f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                const int fw = 62;       // ancho del marco
                bool inFrame = x < fw || x >= 512 - fw || y < fw || y >= 512 - fw;
                // Diagonal: distancia a la linea y = x.
                float dd = Mathf.Abs(x - y) / 1.4142f;
                bool inBrace = !inFrame && dd < 34f;
                float id; Color baseC; float g; float raised;

                if (inFrame)
                {
                    bool vertical = x < fw || x >= 512 - fw;
                    id = Hash(vertical ? (x < fw ? 1 : 2) : (y < fw ? 3 : 4), 1, 9);
                    g = vertical ? WoodGrain(u, v, 31, 3f) : WoodGrain(v, u, 33, 3f);
                    raised = 1f;
                    // Borde interior del marco
                    int dEdge = vertical ? Mathf.Min(Mathf.Abs(x - fw), Mathf.Abs(x - (512 - fw))) : Mathf.Min(Mathf.Abs(y - fw), Mathf.Abs(y - (512 - fw)));
                    int dCorner = Mathf.Min(Mathf.Min(x, 511 - x), Mathf.Min(y, 511 - y));
                    raised = Smooth(0f, 4f, Mathf.Min(dEdge, 40)) * 0.15f + 0.85f;
                    baseC = Mix(RGB(0.42f, 0.27f, 0.14f), RGB(0.62f, 0.42f, 0.23f), id);
                    // clavos en las esquinas
                    foreach (var cx in new[] { 31, 480 })
                        foreach (var cy in new[] { 31, 480 })
                        {
                            float nd = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                            if (nd < 9f) { baseC = RGB(0.22f, 0.22f, 0.24f); g = 0f; raised = 1.15f; }
                        }
                }
                else if (inBrace)
                {
                    id = 0.35f;
                    g = WoodGrain(u + v, v, 41, 3f);
                    raised = 0.95f * Smooth(0f, 5f, 34f - dd);
                    baseC = Mix(RGB(0.4f, 0.25f, 0.13f), RGB(0.58f, 0.39f, 0.21f), id);
                }
                else
                {
                    int plank = (x - fw) / ((512 - 2 * fw) / 4 + 1);
                    int pw = (512 - 2 * fw) / 4;
                    int px = (x - fw) % pw;
                    id = Hash(plank, 4, 12);
                    g = WoodGrain(u, v, 51 + plank, 3f);
                    baseC = Mix(RGB(0.36f, 0.22f, 0.12f), RGB(0.52f, 0.34f, 0.19f), id);
                    raised = Smooth(0f, 4f, px) * Smooth(0f, 4f, pw - 1 - px) * 0.6f;
                }
                c = Mix(baseC, Mul(baseC, 0.55f), g * 0.7f);
                c = Mix(RGB(0.05f, 0.03f, 0.02f), c, Smooth(0f, 0.25f, raised));    // juntas oscuras
                // escarcha en la parte baja
                c = Mix(c, RGB(0.88f, 0.93f, 1f), Smooth(0.72f, 0.9f, Fbm(u, v, 6, 3, 57)) * 0.28f);
                c.a = 1f;
                h = raised + g * 0.05f;
            });
        }

        static void Corrugated()
        {
            Make("corrugated", 512, 512, Kind.Albedo, 3.4f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                bool frameBand = y < 26 || y >= 512 - 26;
                float rib = 0.5f + 0.5f * Mathf.Sin(x * Mathf.PI * 2f / 32f);
                float streak = Fbm(u, v, 40, 4, 3, 113);                       // vetas verticales (goteo)
                float rust = Smooth(0.58f, 0.78f, Fbm(u, v, 8, 10, 3, 127) * 0.7f + streak * 0.3f);
                float scuff = Fbm(u, v, 20, 20, 3, 131);
                Color paint = RGB(0.82f, 0.84f, 0.88f);
                paint = Mul(paint, 0.78f + rib * 0.28f);
                paint = Mul(paint, 0.85f + scuff * 0.25f);
                Color rustC = Mix(RGB(0.42f, 0.2f, 0.1f), RGB(0.6f, 0.32f, 0.14f), scuff);
                c = Mix(paint, rustC, rust * 0.75f);
                if (frameBand) c = Mul(Mix(c, RGB(0.35f, 0.37f, 0.4f), 0.5f), 0.9f);
                // franja de borde blanca
                if (y >= 26 && y < 31 || y >= 512 - 31 && y < 512 - 26) c = Mix(c, RGB(0.95f, 0.95f, 0.95f), 0.7f);
                c.a = 1f;
                h = frameBand ? 0.7f : 0.15f + rib * 0.75f;
            });
        }

        static void Hazard()
        {
            Make("hazard", 512, 512, Kind.Albedo, 1.2f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                bool yellow = ((x + y) % 128) < 64;
                float scuff = Fbm(u, v, 24, 3, 139);
                Color y1 = RGB(0.96f, 0.74f, 0.06f), k1 = RGB(0.06f, 0.06f, 0.07f);
                c = yellow ? y1 : k1;
                c = Mul(c, 0.7f + scuff * 0.45f);
                // Pintura levantada: se muestra metal en las zonas mas gastadas.
                c = Mix(c, RGB(0.45f, 0.47f, 0.5f), Smooth(0.7f, 0.85f, Fbm(u, v, 16, 3, 149)) * 0.65f);
                c.a = 1f;
                h = (yellow ? 0.6f : 0.5f) + scuff * 0.2f;
            });
        }

        static void ChainLink()
        {
            Make("chainlink", 256, 256, Kind.Cutout, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                const int p = 32;
                float s1 = ((x + y) % p + p) % p, s2 = (((x - y) % p) + p) % p;
                float d1 = Mathf.Min(s1, p - s1) / 1.4142f, d2 = Mathf.Min(s2, p - s2) / 1.4142f;
                float d = Mathf.Min(d1, d2);
                float a = Mathf.Clamp01(1.25f - (d - 1.2f));
                float shade = 0.7f + 0.3f * Mathf.Sin((x + y) * 0.2f);
                c = new Color(0.55f * shade, 0.6f * shade, 0.66f * shade, a);
                h = 0f;
            });
        }

        static void Barbed()
        {
            Make("barbed", 512, 64, Kind.Cutout, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float a = 0f;
                float w1 = 32f + 9f * Mathf.Sin(x * Mathf.PI * 2f / 128f);
                float w2 = 32f - 9f * Mathf.Sin(x * Mathf.PI * 2f / 128f);
                a = Mathf.Max(a, Mathf.Clamp01(1.4f - (Mathf.Abs(y - w1) - 1.1f)));
                a = Mathf.Max(a, Mathf.Clamp01(1.4f - (Mathf.Abs(y - w2) - 1.1f)));
                // pinchos: cruz en cada cruce de hilos
                for (int k = 0; k < 4; k++)
                {
                    float cx = 32f + k * 128f;
                    float dx = x - cx, dy = y - 32f;
                    float dA = Mathf.Abs(dx - dy) / 1.4142f, dB = Mathf.Abs(dx + dy) / 1.4142f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 11f) a = Mathf.Max(a, Mathf.Clamp01(1.4f - (Mathf.Min(dA, dB) - 0.8f)));
                }
                c = new Color(0.5f, 0.52f, 0.56f, a);
                h = 0f;
            });
        }

        static void Cloth()
        {
            Make("cloth", 256, 256, Kind.Albedo, 1.6f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float warp = 0.5f + 0.5f * Mathf.Sin(x * Mathf.PI * 2f / 4f);
                float weft = 0.5f + 0.5f * Mathf.Sin(y * Mathf.PI * 2f / 4f);
                bool over = ((x / 4) + (y / 4)) % 2 == 0;
                float weave = over ? warp : weft;
                float n = Fbm(u, v, 16, 3, 157);
                float k = 0.78f + weave * 0.14f + n * 0.12f;
                c = RGB(k, k, k);
                // Pelusilla: motas mas claras
                if (Hash(x, y, 163) > 0.97f) c = Mul(c, 1.12f);
                c.a = 1f;
                h = weave * 0.6f + n * 0.3f;
            });
        }

        static void Fur()
        {
            Make("fur", 256, 256, Kind.Albedo, 2.4f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float f1, f2, id;
                Worley(u, v, 22, 171, out f1, out f2, out id);
                float tuft = 1f - Smooth(0f, 0.75f, f1);
                float n = Fbm(u, v, 32, 3, 173);
                float k = 0.84f + tuft * 0.16f + (n - 0.5f) * 0.1f;
                c = RGB(k * 0.97f, k * 0.985f, k);
                c.a = 1f;
                h = tuft * 0.8f + n * 0.3f;
            });
        }

        static void Burlap()
        {
            Make("burlap", 256, 256, Kind.Albedo, 2.2f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float warp = 0.5f + 0.5f * Mathf.Sin(x * Mathf.PI * 2f / 8f + Fbm(u, v, 8, 2, 181) * 2f);
                float weft = 0.5f + 0.5f * Mathf.Sin(y * Mathf.PI * 2f / 8f + Fbm(u, v, 8, 2, 187) * 2f);
                float weave = Mathf.Max(warp, weft);
                float n = Fbm(u, v, 6, 4, 191);
                Color tan = Mix(RGB(0.40f, 0.29f, 0.17f), RGB(0.64f, 0.5f, 0.32f), n);
                c = Mul(tan, 0.62f + weave * 0.5f);
                c.a = 1f;
                h = weave;
            });
        }

        static void Pine()
        {
            Make("pine", 512, 512, Kind.Albedo, 2.6f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float blotch = Fbm(u, v, 7, 4, 197);
                // agujas: ruido estirado en diagonal
                float needles = Fbm(Mathf.Repeat(u, 1f), Mathf.Repeat(v, 1f), 96, 12, 2, 203);
                Color deep = RGB(0.035f, 0.16f, 0.085f), lit = RGB(0.13f, 0.40f, 0.18f);
                c = Mix(deep, lit, blotch * 0.8f + needles * 0.35f);
                c = Mul(c, 0.8f + needles * 0.45f);
                c.a = 1f;
                h = needles * 0.9f + blotch * 0.3f;
            });
        }

        static void Candy()
        {
            Make("candy", 256, 256, Kind.Albedo, 1f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float t = ((x + y) % 128 + 128) % 128;
                float stripe = Smooth(28f, 34f, t) * (1f - Smooth(94f, 100f, t));
                c = Mix(RGB(0.95f, 0.95f, 0.97f), RGB(0.85f, 0.06f, 0.1f), stripe);
                c.a = 1f;
                h = 0.5f;
            });
        }

        static void Concrete()
        {
            Make("concrete", 512, 512, Kind.Albedo, 1.8f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float n = Fbm(u, v, 10, 5, 211);
                float pits = Smooth(0.82f, 0.95f, Hash(x / 2, y / 2, 223));
                float k = 0.55f + (n - 0.5f) * 0.4f - pits * 0.12f;
                c = RGB(k * 0.95f, k * 0.98f, k * 1.05f);
                c = Mix(c, RGB(0.9f, 0.94f, 1f), Smooth(0.62f, 0.8f, Fbm(u, v, 5, 3, 227)) * 0.4f);
                c.a = 1f;
                h = n * 0.7f - pits * 0.4f;
            });
        }

        static void Leather()
        {
            Make("leather", 256, 256, Kind.Albedo, 1.6f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float f1, f2, id;
                Worley(u, v, 28, 233, out f1, out f2, out id);
                float cell = Smooth(0f, 0.18f, f2 - f1);
                float n = Fbm(u, v, 12, 3, 239);
                float k = 0.55f + cell * 0.35f + n * 0.2f;
                c = RGB(k, k, k);
                c.a = 1f;
                h = cell * 0.6f + n * 0.2f;
            });
        }

        static void GiftWrap()
        {
            Make("giftwrap", 256, 256, Kind.Albedo, 0.8f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                Color red = RGB(0.78f, 0.06f, 0.1f);
                // Copos: puntos en rejilla desplazada
                float gx = (x % 64) - 32f, gy = (y % 64) - 32f;
                float gx2 = ((x + 32) % 64) - 32f, gy2 = ((y + 32) % 64) - 32f;
                float d1 = Mathf.Sqrt(gx * gx + gy * gy), d2 = Mathf.Sqrt(gx2 * gx2 + gy2 * gy2);
                float dot1 = 1f - Smooth(7f, 9f, d1), dot2 = 1f - Smooth(3.5f, 5f, d2);
                c = Mix(red, RGB(0.97f, 0.95f, 0.92f), Mathf.Max(dot1, dot2 * 0.8f));
                c = Mul(c, 0.92f + Fbm(u, v, 20, 2, 241) * 0.16f);
                c.a = 1f;
                h = 0.5f;
            });
        }

        // =====================================================================================
        //  Texturas puntuales
        // =====================================================================================

        static void Coin()
        {
            Make("coin", 256, 256, Kind.Albedo, 3f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color gold = RGB(1f, 0.74f, 0.18f);
                Color light = RGB(1f, 0.9f, 0.45f);
                Color dark = RGB(0.72f, 0.45f, 0.08f);
                // Estrella de 5 puntas
                float ang = Mathf.Atan2(dy, dx) + Mathf.PI * 0.5f;
                float k = 0.5f + 0.5f * Mathf.Cos(5f * ang);
                float starR = Mathf.Lerp(0.26f, 0.62f, Smooth(0.15f, 0.85f, k));
                bool inStar = r < starR;
                bool rim = r > 0.8f && r < 0.94f;
                bool inner = r < 0.8f;
                c = gold;
                h = 0.4f;
                if (r >= 0.94f) { c = dark; h = 0.9f; }
                else if (rim) { c = light; h = 1f; }
                else if (inner) { c = Mix(gold, dark, r * 0.35f); h = 0.3f; }
                if (inStar && inner) { c = light; h = 0.75f; }
                c = Mul(c, 0.94f + Fbm(u, v, 20, 2, 251) * 0.12f);
                c.a = 1f;
            });
        }

        static void WindowBars()
        {
            Make("window", 256, 256, Kind.Albedo, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                Color warm = Mix(RGB(1f, 0.62f, 0.25f), RGB(1f, 0.88f, 0.55f), Fbm(u, v, 3, 2, 257));
                warm = Mul(warm, 0.8f + 0.2f * (1f - v));
                bool bar = (x % 64) > 56 || (x % 64) < 8;
                bool frame = x < 14 || x > 241 || y < 14 || y > 241;
                bool mid = Mathf.Abs(y - 128) < 5;
                c = (bar || frame || mid) ? RGB(0.03f, 0.03f, 0.04f) : warm;
                c.a = 1f;
                h = 0f;
            });
        }

        // =====================================================================================
        //  FX y UI
        // =====================================================================================

        static void Glow()
        {
            Make("glow", 128, 128, Kind.Fx, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                a *= a;
                c = new Color(1f, 1f, 1f, a);
                h = 0f;
            });
        }

        static void Sparkle()
        {
            Make("sparkle", 128, 128, Kind.Fx, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Exp(-r * r * 22f);
                float cross = Mathf.Exp(-Mathf.Abs(dx) * 22f) * Mathf.Exp(-Mathf.Abs(dy) * 3.2f) + Mathf.Exp(-Mathf.Abs(dy) * 22f) * Mathf.Exp(-Mathf.Abs(dx) * 3.2f);
                float a = Mathf.Clamp01(core + cross * 0.9f) * (1f - Smooth(0.85f, 1f, r));
                c = new Color(1f, 1f, 1f, a);
                h = 0f;
            });
        }

        static void Dot()
        {
            Make("dot", 64, 64, Kind.Fx, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                c = new Color(1f, 1f, 1f, 1f - Smooth(0.55f, 1f, r));
                h = 0f;
            });
        }

        static void LaneLine()
        {
            Make("laneline", 32, 256, Kind.Fx, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float across = 1f - Smooth(0.2f, 1f, Mathf.Abs(u - 0.5f) * 2f);
                float along = Smooth(0f, 0.08f, Mathf.Repeat(v, 0.5f)) * (1f - Smooth(0.34f, 0.42f, Mathf.Repeat(v, 0.5f)));
                c = new Color(0.85f, 0.92f, 1f, across * along * 0.55f);
                h = 0f;
            });
        }

        static void UiPanel()
        {
            Make("ui_panel", 128, 128, Kind.Sprite, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                // Rectangulo redondeado, radio 40 px.
                float cx = Mathf.Abs(x + 0.5f - 64f), cy = Mathf.Abs(y + 0.5f - 64f);
                float qx = Mathf.Max(cx - (64f - 40f), 0f), qy = Mathf.Max(cy - (64f - 40f), 0f);
                float d = Mathf.Sqrt(qx * qx + qy * qy) - 40f;
                float a = Mathf.Clamp01(0.5f - d);
                c = new Color(1f, 1f, 1f, a);
                h = 0f;
            });
        }

        static void UiCircle()
        {
            Make("ui_circle", 128, 128, Kind.Sprite, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float dx = x + 0.5f - 64f, dy = y + 0.5f - 64f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) - 62f;
                c = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                h = 0f;
            });
        }

        static void UiCoinIcon()
        {
            Make("ui_coin", 128, 128, Kind.Sprite, 0f, (int x, int y, float u, float v, out Color c, out float h) =>
            {
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx) + Mathf.PI * 0.5f;
                float k = 0.5f + 0.5f * Mathf.Cos(5f * ang);
                float starR = Mathf.Lerp(0.24f, 0.6f, Smooth(0.15f, 0.85f, k));
                Color col;
                if (r > 0.9f) col = RGB(0.62f, 0.36f, 0.05f);
                else if (r > 0.76f) col = RGB(1f, 0.92f, 0.5f);
                else if (r < starR) col = RGB(1f, 0.95f, 0.6f);
                else col = Mix(RGB(1f, 0.74f, 0.16f), RGB(0.85f, 0.55f, 0.08f), r);
                float a = Mathf.Clamp01((0.98f - r) * 60f);
                col.a = a;
                c = col;
                h = 0f;
            });
        }

        // =====================================================================================
        //  Cielo (equirectangular): degradado, luna, estrellas y aurora. Sin costuras.
        // =====================================================================================

        public static readonly Color FogColor = new Color(0.20f, 0.25f, 0.45f, 1f);

        static void Sky()
        {
            const int W = 2048, H = 1024;
            var col = new Color[W * H];

            // Estrellas como puntos suaves.
            var stars = new System.Random(5);
            var starPx = new System.Collections.Generic.List<Vector3>();   // x, y, brillo
            for (int i = 0; i < 1400; i++)
            {
                float lat = Mathf.Asin(stars.NextDouble() < 0.9 ? (float)stars.NextDouble() * 0.95f + 0.05f : (float)stars.NextDouble());
                float sy = (0.5f - lat / Mathf.PI) * H;
                float sx = (float)stars.NextDouble() * W;
                starPx.Add(new Vector3(sx, sy, 0.35f + (float)stars.NextDouble() * 0.65f));
            }
            var starLayer = new float[W * H];
            foreach (var s in starPx)
            {
                float lat = (0.5f - s.y / H) * Mathf.PI;
                float stretch = 1f / Mathf.Max(0.25f, Mathf.Cos(lat));      // en los polos la equirectangular se estira
                int rx = Mathf.CeilToInt(2.2f * stretch), ry = 3;
                for (int dy = -ry; dy <= ry; dy++)
                    for (int dx = -rx; dx <= rx; dx++)
                    {
                        int px = ((int)s.x + dx + W) % W, py = (int)s.y + dy;
                        if (py < 0 || py >= H) continue;
                        float d2 = (dx / stretch) * (dx / stretch) + dy * dy;
                        starLayer[py * W + px] += s.z * Mathf.Exp(-d2 / 1.1f);
                    }
            }

            Vector3 moonDir = new Vector3(-0.35f, 0.42f, 0.84f).normalized;
            Color zenith = RGB(0.015f, 0.03f, 0.11f), mid = RGB(0.07f, 0.11f, 0.30f), horizon = FogColor;
            Color below = Mul(FogColor, 0.9f);

            for (int y = 0; y < H; y++)
            {
                float lat = (0.5f - (y + 0.5f) / H) * Mathf.PI;
                float sinLat = Mathf.Sin(lat), cosLat = Mathf.Cos(lat);
                for (int x = 0; x < W; x++)
                {
                    float lon = ((x + 0.5f) / W - 0.5f) * Mathf.PI * 2f;
                    var dir = new Vector3(cosLat * Mathf.Sin(lon), sinLat, cosLat * Mathf.Cos(lon));

                    Color c;
                    if (sinLat >= 0f)
                    {
                        float t = Mathf.Pow(sinLat, 0.55f);
                        c = t < 0.5f ? Color.Lerp(horizon, mid, t * 2f) : Color.Lerp(mid, zenith, (t - 0.5f) * 2f);
                    }
                    else c = Color.Lerp(horizon, below, Mathf.Clamp01(-sinLat * 4f));

                    // Estrellas, mas visibles arriba.
                    float st = starLayer[y * W + x];
                    if (st > 0f) c += new Color(1f, 0.97f, 0.9f) * (st * Mathf.Clamp01(sinLat * 2.4f) * 1.4f);

                    // Aurora: cortina con ruido circular (sin costura en lon).
                    float nx = Mathf.Cos(lon) * 1.7f, ny = Mathf.Sin(lon) * 1.7f;
                    float wob = Mathf.PerlinNoise(nx + 10f, ny + 20f + lat * 1.5f);
                    float centre = 0.30f + (wob - 0.5f) * 0.25f;
                    float band = Mathf.Exp(-Mathf.Pow((sinLat - centre) / 0.11f, 2f));
                    float rays = 0.45f + 0.55f * Mathf.PerlinNoise(lon * 9f + 3f, 4f + (Mathf.Sin(lon) * 2f));
                    float rayWrap = 0.45f + 0.55f * Mathf.PerlinNoise(nx * 6f + 40f, ny * 6f + 50f);
                    float aur = band * rayWrap * Mathf.Clamp01((sinLat - 0.08f) * 7f);
                    Color aurC = Color.Lerp(RGB(0.1f, 0.95f, 0.55f), RGB(0.55f, 0.25f, 0.95f), Mathf.Clamp01((sinLat - 0.28f) * 5f));
                    c += aurC * aur * 0.42f;

                    // Luna: disco con halo.
                    float md = Vector3.Dot(dir, moonDir);
                    float ang = Mathf.Acos(Mathf.Clamp(md, -1f, 1f));
                    float disc = 1f - Smooth(0.058f, 0.064f, ang);
                    float halo = Mathf.Exp(-ang * ang / 0.018f) * 0.55f + Mathf.Exp(-ang * ang / 0.15f) * 0.18f;
                    if (disc > 0f)
                    {
                        float crater = Mathf.PerlinNoise(lon * 40f + 70f, lat * 40f);
                        Color moon = Color.Lerp(RGB(0.82f, 0.86f, 0.95f), RGB(1f, 1f, 0.96f), crater);
                        c = Color.Lerp(c, moon * 1.6f, disc);
                    }
                    c += RGB(0.55f, 0.65f, 0.95f) * halo * 0.6f;

                    c.a = 1f;
                    col[y * W + x] = c;
                }
            }
            WritePng("sky", W, H, col);
            Register("sky", Kind.Sky, false);
        }
    }
}


