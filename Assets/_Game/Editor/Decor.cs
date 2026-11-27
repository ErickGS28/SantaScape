using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SantaEscape.EditorTools.Build;

namespace SantaEscape.EditorTools
{
    /// <summary>
    /// Tramos de decorado de 40 m (carcel, puerta de salida y bosque nevado). Todo lo estatico se fusiona
    /// en una malla por material; solo lo animado (reflectores) queda como objetos aparte.
    /// </summary>
    public static class Decor
    {
        const float Len = Game.ChunkLength;
        const float PathHalf = 4.2f;
        const float WallX = 5.2f;

        static readonly string[] BulbMats = { "bulb_red", "bulb_green", "bulb_blue", "bulb_yellow" };

        public static void BuildAll()
        {
            Chunk("Chunk_Start", 101, Prison, 0);
            Chunk("Chunk_Prison_A", 102, Prison, 1);
            Chunk("Chunk_Prison_B", 103, Prison, 2);       // torre con reflector
            Chunk("Chunk_Prison_C", 104, Prison, 3);       // bloque de celdas
            Chunk("Chunk_Gate", 105, Gate, 0);
            Chunk("Chunk_Forest_A", 106, ForestChunk, 0);
            Chunk("Chunk_Forest_B", 107, ForestChunk, 1);       // cabana a la izquierda
            Chunk("Chunk_Forest_C", 108, ForestChunk, 2);       // cabana a la derecha + rocas
        }

        delegate void Fill(Combiner c, Transform root, System.Random r, int variant);

        static void Chunk(string name, int seed, Fill fill, int variant)
        {
            var root = Go(name);
            var c = new Combiner(name);
            fill(c, root.transform, new System.Random(seed), variant);
            c.Finish(root.transform);
            SavePrefab(root, name);
        }

        // ------------------------------------------------------------------ utilidades

        static float Rnd(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        static Mesh Cyl(float rt, float rb, float h, int radial = 12, float uv = 1f) { return MeshFactory.Cylinder(rt, rb, h, radial, uv); }

        static void Terrain(Combiner c, System.Random r, string pathMat, float pathZ0, float pathLen, float uvPath)
        {
            // Nieve a todo lo ancho, un poco por debajo del camino.
            c.Add(MeshFactory.Ground(160f, Len, 4f), "snow", V(0f, -0.04f, 0f));
            if (pathLen > 0f) c.Add(MeshFactory.Ground(PathHalf * 2f, pathLen, uvPath), pathMat, V(0f, 0f, pathZ0));
            // Marcas de carril
            for (int i = -1; i <= 1; i += 2)
                c.Add(MeshFactory.Strip(0.16f, pathLen, 0.16f, 6f), "fx_laneline", V(i * Game.LaneWidth * 0.5f, 0.018f, pathZ0));
            // Lomos de nieve a los lados del camino (y a lo lejos).
            for (int side = -1; side <= 1; side += 2)
            {
                float z = pathZ0 - 2f;
                while (z < pathZ0 + pathLen)
                {
                    float l = Rnd(r, 7f, 12f);
                    float w = Rnd(r, 0.9f, 1.4f), h = Rnd(r, 0.3f, 0.55f);
                    c.Add(MeshFactory.RoundedBox(V(w, h, l), 0.2f, 3, 2f), "snow", V(side * (PathHalf + 0.15f + w * 0.2f), h * 0.2f - 0.05f, z + l * 0.5f), V(0f, Rnd(r, -3f, 3f), 0f));
                    z += l * 0.8f;
                }
            }
            // Colinas lejanas
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 4; k++)
                {
                    float w = Rnd(r, 10f, 20f), h = Rnd(r, 2.5f, 5f), l = Rnd(r, 12f, 22f);
                    c.Add(MeshFactory.RoundedBox(V(w, h, l), Mathf.Min(w, h, l) * 0.45f, 3, 6f), "snow", V(side * Rnd(r, 22f, 48f), h * 0.2f - 1.4f, Rnd(r, 0f, Len)), V(0f, Rnd(r, -30f, 30f), 0f));
                }
        }

        // ------------------------------------------------------------------ pinos

        static void Pine(Combiner c, System.Random r, Vector3 p, float scale, bool bulbs)
        {
            const float H = 8f;
            c.Add(Cyl(0.16f, 0.24f, 2.4f, 8, 1f), "bark", p + V(0f, 1.2f * scale, 0f), default(Vector3), Vector3.one * scale);
            for (int i = 0; i < 4; i++)
            {
                float t = i / 3f;
                float radius = Mathf.Lerp(2.4f, 0.95f, t);
                float tierH = 2.9f;
                float baseY = 1.4f + i * 1.65f;
                var s = Vector3.one * scale;
                c.Add(Cyl(0.02f, radius, tierH, 14, 2f), "pine", p + V(0f, (baseY + tierH * 0.5f) * scale, 0f), V(0f, Rnd(r, 0f, 360f), 0f), s);
                // Nieve acumulada: mismo cono, desde el 38% hacia arriba.
                float f0 = 0.38f;
                c.Add(Cyl(0.0f, radius * (1f - f0) * 1.045f, tierH * (1f - f0) + 0.02f, 14, 2f), "snow",
                    p + V(0f, (baseY + tierH * (f0 + (1f - f0) * 0.5f) + 0.01f) * scale, 0f), default(Vector3), s);
                if (bulbs)
                    for (int k = 0; k < 4; k++)
                    {
                        float f = Rnd(r, 0.08f, 0.5f), a = Rnd(r, 0f, 6.28f);
                        float rr = radius * (1f - f) * 1.04f;
                        c.Add(MeshFactory.Sphere(0.1f, 8, 6), BulbMats[r.Next(BulbMats.Length)],
                            p + V(Mathf.Cos(a) * rr * scale, (baseY + f * tierH) * scale, Mathf.Sin(a) * rr * scale));
                    }
            }
            if (bulbs) c.Add(MeshFactory.Sphere(0.22f, 10, 7), "bulb_yellow", p + V(0f, (1.4f + 3 * 1.65f + 2.8f) * scale, 0f));
        }

        static void Trees(Combiner c, System.Random r, int count, float xMin, float xMax, float scaleMin, float scaleMax, float bulbChance, float zMin = 0f, float zMax = Len)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < count; i++)
                {
                    float x = side * Rnd(r, xMin, xMax);
                    float z = Rnd(r, zMin, zMax);
                    Pine(c, r, V(x, -0.05f, z), Rnd(r, scaleMin, scaleMax), r.NextDouble() < bulbChance);
                }
        }

        // ------------------------------------------------------------------ elementos de la carcel

        static void PrisonWalls(Combiner c, System.Random r, float z0, float length)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float cx = side * (WallX + 0.45f), cz = z0 + length * 0.5f;
                c.Add(Box(0.9f, 5.2f, length, 0.03f, 2f), "brick", V(cx, 2.6f, cz));
                c.Add(Box(1.2f, 0.3f, length, 0.05f, 1.5f), "concrete", V(side * (WallX + 0.4f), 5.35f, cz));
                c.Add(Box(1.05f, 0.22f, length, 0.1f, 2f), "snow", V(side * (WallX + 0.4f), 5.6f, cz));
                // Pilastras
                for (float z = z0 + 5f; z < z0 + length; z += 10f)
                    c.Add(Box(0.5f, 5.4f, 0.8f, 0.04f, 1.5f), "concrete", V(side * (WallX - 0.1f), 2.7f, z));
                // Alambre de puas y sus soportes
                for (int k = 0; k < 2; k++)
                    c.Add(MeshFactory.Wall(length, 0.5f, 2f, 0.25f), "barbed", V(side * (WallX + 0.1f + k * 0.2f), 5.72f, cz), V(0f, 90f, 0f));
                for (float z = z0 + 2.5f; z < z0 + length; z += 5f)
                    c.Add(Box(0.07f, 0.75f, 0.07f, 0.02f, 0.3f), "steel_dark", V(side * (WallX - 0.1f), 5.95f, z), V(0f, 0f, side * 28f));
            }
        }

        static void WallLamp(Combiner c, int side, float z)
        {
            float x = side * WallX;
            c.Add(Box(0.8f, 0.1f, 0.1f, 0.03f, 0.3f), "steel_dark", V(x - side * 0.4f, 4.5f, z));
            c.Add(Cyl(0.08f, 0.3f, 0.2f, 14, 0.4f), "steel_dark", V(x - side * 0.85f, 4.5f, z));
            c.Add(MeshFactory.Sphere(0.13f, 12, 8), "lamp", V(x - side * 0.85f, 4.35f, z));
            c.Add(MeshFactory.Billboard(2.8f), "fx_glow_warm", V(x - side * 0.85f, 4.3f, z - 0.05f));
            c.Add(MeshFactory.FlatQuad(7f, 7f), "fx_glow_warm", V(side * 2.9f, 0.03f, z));
        }

        static void SearchTower(Combiner c, Transform root, int side, float z)
        {
            float x = side * 10.5f;
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    c.Add(Box(0.3f, 9.6f, 0.3f, 0.06f, 0.8f), "wood_dark", V(x + a * 1.2f, 4.8f, z + b * 1.2f), V(-b * 3f, 0f, a * 3f));
            for (float y = 2.5f; y < 9f; y += 3f)
                c.Add(Box(2.6f, 0.14f, 0.14f, 0.04f, 0.5f), "wood_dark", V(x, y, z - 1.2f));
            c.Add(Box(3.4f, 0.25f, 3.4f, 0.06f, 1f), "wood_dark", V(x, 9.7f, z));
            c.Add(Box(3.0f, 1.7f, 3.0f, 0.08f, 1.2f), "wood", V(x, 10.7f, z));
            c.Add(Cyl(0f, 2.6f, 1.5f, 4, 2f), "wood_dark", V(x, 12.3f, z), V(0f, 45f, 0f));
            c.Add(Cyl(0f, 2.45f, 1.1f, 4, 2f), "snow", V(x, 12.45f, z), V(0f, 45f, 0f));
            c.Add(Box(0.1f, 0.9f, 1.8f, 0.03f, 1f), "window", V(x - side * 1.52f, 10.8f, z), V(0f, 0f, 0f));

            // Reflector con haz que barre.
            var pivot = Go("Searchlight", root, V(x - side * 1.7f, 10.6f, z));
            Part(pivot.transform, "Lamp", MeshFactory.Cylinder(0.35f, 0.35f, 0.5f, 16, 0.5f), "steel_dark", V(0f, 0f, 0f), V(0f, 0f, 90f));
            Part(pivot.transform, "Lens", MeshFactory.Sphere(0.3f, 14, 9), "searchlight", V(-side * 0.3f, 0f, 0f), default(Vector3), V(0.5f, 1f, 1f), false);
            var dir = new Vector3(-side, -0.38f, 0.1f).normalized;
            var beam = Go("Beam", pivot.transform, dir * 13f);
            beam.transform.localRotation = Quaternion.FromToRotation(Vector3.up, -dir);
            var mf = beam.AddComponent<MeshFilter>(); mf.sharedMesh = MeshFactory.Cylinder(0.3f, 3.3f, 26f, 20, 1f, false);
            var mr = beam.AddComponent<MeshRenderer>(); mr.sharedMaterial = MaterialFactory.Get("fx_beam");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var sw = pivot.AddComponent<SweepLight>(); sw.amplitude = 34f; sw.speed = 0.5f; sw.phase = side;
            pivot.transform.localRotation = Quaternion.identity;
            c.Add(MeshFactory.Billboard(4f), "fx_glow_cool", V(x - side * 2.0f, 10.6f, z - 0.2f));
        }

        static void CellBlock(Combiner c, System.Random r, int side, float z0, float length)
        {
            float width = 12f, height = 10.5f, nearX = side * 10.2f;
            float cx = nearX + side * width * 0.5f;
            c.Add(Box(width, height, length, 0.1f, 2f), "brick", V(cx, height * 0.5f - 0.05f, z0 + length * 0.5f));
            c.Add(Box(width + 0.5f, 0.45f, length + 0.5f, 0.1f, 1.5f), "concrete", V(cx, height + 0.2f, z0 + length * 0.5f));
            c.Add(Box(width + 0.2f, 0.4f, length + 0.2f, 0.18f, 2f), "snow", V(cx, height + 0.58f, z0 + length * 0.5f));
            float faceX = nearX - side * 0.03f;
            float yaw = side < 0 ? -90f : 90f;
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 8; k++)
                {
                    float z = z0 + 2.5f + k * 4.4f;
                    float y = 2.1f + row * 3.0f;
                    bool lit = r.NextDouble() < 0.62;
                    if (lit)
                    {
                        c.Add(MeshFactory.Wall(1.1f, 1.6f, 1.1f, 1.6f), "window", V(faceX, y, z), V(0f, yaw, 0f));
                        c.Add(MeshFactory.Billboard(3.2f), "fx_glow_warm", V(faceX - side * 0.2f, y + 0.8f, z - 0.1f));
                    }
                    else c.Add(MeshFactory.Wall(1.1f, 1.6f, 1.1f, 1.6f), "steel_dark", V(faceX, y, z), V(0f, yaw, 0f));
                    c.Add(Box(1.4f, 0.12f, 0.35f, 0.04f, 0.5f), "concrete", V(faceX - side * 0.12f, y - 0.05f, z));
                }
        }

        // ------------------------------------------------------------------ elementos del bosque

        static void CandyLamp(Combiner c, int side, float z)
        {
            float x = side * (PathHalf + 0.5f);
            c.Add(Cyl(0.09f, 0.1f, 3.6f, 10, 0.5f), "candy", V(x, 1.8f, z));
            c.Add(Cyl(0.09f, 0.09f, 0.9f, 10, 0.5f), "candy", V(x - side * 0.4f, 3.6f, z), V(0f, 0f, 90f));
            c.Add(Cyl(0.09f, 0.09f, 0.4f, 10, 0.5f), "candy", V(x - side * 0.82f, 3.45f, z));
            c.Add(MeshFactory.Sphere(0.15f, 12, 8), "lamp", V(x - side * 0.82f, 3.15f, z));
            c.Add(MeshFactory.Billboard(2.4f), "fx_glow_warm", V(x - side * 0.82f, 3.15f, z - 0.05f));
            c.Add(MeshFactory.FlatQuad(5.5f, 5.5f), "fx_glow_warm", V(side * 2.7f, 0.03f, z));
            c.Add(MeshFactory.RoundedBox(V(0.7f, 0.25f, 0.7f), 0.1f, 3, 1f), "snow", V(x, 0.06f, z));
        }

        static void LightString(Combiner c, System.Random r, float z)
        {
            float span = 5.6f, y0 = 5.8f, sag = 0.9f;
            for (int side = -1; side <= 1; side += 2)
            {
                c.Add(Cyl(0.11f, 0.15f, y0 + 0.2f, 10, 0.6f), "wood_dark", V(side * span, (y0 + 0.2f) * 0.5f, z));
                c.Add(MeshFactory.RoundedBox(V(0.9f, 0.3f, 0.9f), 0.12f, 3, 1f), "snow", V(side * span, 0.08f, z));
            }
            const int n = 17;
            Vector3 prev = default(Vector3);
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                float x = Mathf.Lerp(-span, span, t);
                float y = y0 - sag * (1f - Mathf.Pow(2f * t - 1f, 2f));
                var p = V(x, y, z);
                c.Add(MeshFactory.Sphere(0.13f, 10, 7), BulbMats[i % BulbMats.Length], p + V(0f, -0.1f, 0f));
                if (i > 0)
                {
                    Vector3 mid = (p + prev) * 0.5f, d = p - prev;
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    c.Add(Box(d.magnitude + 0.02f, 0.035f, 0.035f, 0.01f, 0.2f), "wire", mid, V(0f, 0f, ang));
                }
                prev = p;
            }
            // Resplandor general
            c.Add(MeshFactory.Billboard(14f), "fx_glow_cool", V(0f, y0 - sag, z - 0.1f));
        }

        static void Cabin(Combiner c, System.Random r, int side, float x, float z)
        {
            // La cabana mira al camino (cara hacia -side en X).
            float yaw = side < 0 ? -90f : 90f;
            float w = 5.5f, d = 4.5f, h = 2.8f;
            c.Add(Box(d, h, w, 0.06f, 1.2f), "wood", V(x, h * 0.5f, z));
            c.Add(Box(d + 0.4f, 0.3f, w + 0.4f, 0.08f, 1f), "wood_dark", V(x, 0.05f, z));
            // Tejado a dos aguas con nieve.
            for (int s = -1; s <= 1; s += 2)
            {
                c.Add(Box(0.25f, 3.4f, w + 0.9f, 0.05f, 1.2f), "wood_dark", V(x + s * 1.34f, h + 1.05f, z), V(0f, 0f, s * 52f));
                c.Add(Box(0.4f, 3.3f, w + 0.8f, 0.14f, 2f), "snow", V(x + s * 1.34f, h + 1.27f, z), V(0f, 0f, s * 52f));
            }
            // Chimenea
            c.Add(Box(0.8f, 2.2f, 0.8f, 0.04f, 1f), "brick", V(x + side * 0.9f, h + 1.6f, z + 1.3f));
            c.Add(Box(0.95f, 0.18f, 0.95f, 0.07f, 1f), "snow", V(x + side * 0.9f, h + 2.78f, z + 1.3f));
            // Cara frontal hacia el camino: ventanas y puerta
            float fx = x - side * (d * 0.5f + 0.02f);
            c.Add(MeshFactory.Wall(1.3f, 1.2f, 1.3f, 1.2f), "window", V(fx, 1.1f, z - 1.4f), V(0f, yaw, 0f));
            c.Add(MeshFactory.Wall(1.3f, 1.2f, 1.3f, 1.2f), "window", V(fx, 1.1f, z + 1.4f), V(0f, yaw, 0f));
            c.Add(Box(0.1f, 2.0f, 1.0f, 0.03f, 1f), "wood_dark", V(fx - side * 0.03f, 1.0f, z));
            c.Add(MeshFactory.Billboard(5.5f), "fx_glow_warm", V(fx - side * 0.3f, 1.7f, z - 1.4f));
            c.Add(MeshFactory.Billboard(5.5f), "fx_glow_warm", V(fx - side * 0.3f, 1.7f, z + 1.4f));
            c.Add(MeshFactory.FlatQuad(9f, 7f), "fx_glow_warm", V(fx - side * 3.2f, 0.03f, z));
            // Guirnalda en el alero
            for (int i = 0; i < 9; i++)
                c.Add(MeshFactory.Sphere(0.1f, 8, 6), BulbMats[i % 4], V(fx - side * 0.1f, h + 0.05f, z - 2.4f + i * 0.6f));
        }

        static void Rocks(Combiner c, System.Random r, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float s = Rnd(r, 0.9f, 2.4f);
                float x = (r.NextDouble() < 0.5 ? -1 : 1) * Rnd(r, 6f, 12f), z = Rnd(r, 2f, Len - 2f);
                float yaw = Rnd(r, 0f, 180f);
                c.Add(MeshFactory.RoundedBox(V(s * 1.3f, s * 0.9f, s * 1.1f), s * 0.35f, 3, 1.5f), "concrete_dark", V(x, s * 0.3f, z), V(Rnd(r, -8f, 8f), yaw, Rnd(r, -8f, 8f)));
                c.Add(MeshFactory.RoundedBox(V(s * 1.15f, s * 0.35f, s * 0.95f), s * 0.17f, 3, 2f), "snow", V(x, s * 0.78f, z), V(0f, yaw, 0f));
            }
        }

        // ------------------------------------------------------------------ tramos

        static void Prison(Combiner c, Transform root, System.Random r, int variant)
        {
            Terrain(c, r, "pavement", 0f, Len, 2f);
            PrisonWalls(c, r, 0f, Len);

            switch (variant)
            {
                case 0:
                case 1:
                    WallLamp(c, -1, 10f); WallLamp(c, 1, 30f);
                    if (variant == 1) WallLamp(c, 1, 10f);
                    break;
                case 2:
                    WallLamp(c, -1, 5f); WallLamp(c, 1, 35f);
                    SearchTower(c, root, -1, 22f);
                    break;
                case 3:
                    WallLamp(c, 1, 10f); WallLamp(c, 1, 30f); WallLamp(c, -1, 20f);
                    CellBlock(c, r, -1, 3f, 34f);
                    break;
            }

            // Arboles detras del muro (solo se ven las copas).
            Trees(c, r, variant == 3 ? 5 : 9, 8f, 26f, 1.0f, 1.7f, 0f);
        }

        static void Gate(Combiner c, Transform root, System.Random r, int variant)
        {
            // Primera mitad: carcel. Segunda: nieve y bosque.
            c.Add(MeshFactory.Ground(160f, Len, 4f), "snow", V(0f, -0.04f, 0f));
            c.Add(MeshFactory.Ground(PathHalf * 2f, 21f, 2f), "pavement", V(0f, 0f, 0f));
            c.Add(MeshFactory.Ground(PathHalf * 2f, Len - 21f, 3f), "snow_road", V(0f, 0f, 21f));
            for (int i = -1; i <= 1; i += 2)
                c.Add(MeshFactory.Strip(0.16f, Len, 0.16f, 6f), "fx_laneline", V(i * Game.LaneWidth * 0.5f, 0.018f, 0f));

            for (int side = -1; side <= 1; side += 2)
            {
                float z = -2f;
                while (z < Len)
                {
                    float l = Rnd(r, 7f, 12f), w = Rnd(r, 0.9f, 1.4f), h = Rnd(r, 0.3f, 0.55f);
                    c.Add(MeshFactory.RoundedBox(V(w, h, l), 0.2f, 3, 2f), "snow", V(side * (PathHalf + 0.15f + w * 0.2f), h * 0.2f - 0.05f, z + l * 0.5f));
                    z += l * 0.8f;
                }
            }

            PrisonWalls(c, r, 0f, 19f);
            WallLamp(c, -1, 8f); WallLamp(c, 1, 14f);

            // Pilares de la puerta y arco.
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * (WallX + 0.1f);
                c.Add(Box(1.5f, 7f, 1.5f, 0.06f, 1.5f), "brick", V(px, 3.5f, 20f));
                c.Add(Box(1.8f, 0.4f, 1.8f, 0.07f, 1.5f), "concrete", V(px, 7.1f, 20f));
                c.Add(Box(1.5f, 0.3f, 1.5f, 0.12f, 2f), "snow", V(px, 7.45f, 20f));
                c.Add(MeshFactory.Sphere(0.3f, 12, 8), "lamp", V(px, 7.9f, 20f));
                c.Add(MeshFactory.Billboard(5f), "fx_glow_warm", V(px, 7.9f, 19.9f));
                // Hoja de la reja, abierta contra el muro: barrotes a lo largo de Z.
                float hx = side * (WallX - 0.95f);
                for (int k = 0; k < 8; k++)
                    c.Add(Box(0.07f, 4.2f, 0.07f, 0.02f, 0.3f), "steel_dark", V(hx, 2.1f, 21.4f + k * 0.38f));
                c.Add(Box(0.09f, 0.1f, 3.0f, 0.03f, 0.3f), "steel_dark", V(hx, 4.15f, 22.8f));
                c.Add(Box(0.09f, 0.1f, 3.0f, 0.03f, 0.3f), "steel_dark", V(hx, 0.4f, 22.8f));
            }
            c.Add(Box(WallX * 2f + 1.6f, 0.55f, 0.7f, 0.08f, 1f), "steel_dark", V(0f, 7.0f, 20f));
            c.Add(Box(WallX * 2f + 1.7f, 0.22f, 0.72f, 0.04f, 1f), "hazard", V(0f, 6.65f, 20f));
            c.Add(Box(WallX * 2f + 1.4f, 0.2f, 0.5f, 0.1f, 1f), "snow", V(0f, 7.37f, 20f));
            // Guirnalda bajo el arco: celebracion.
            const int n = 21;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                float x = Mathf.Lerp(-WallX, WallX, t);
                float y = 6.4f - 0.7f * (1f - Mathf.Pow(2f * t - 1f, 2f));
                c.Add(MeshFactory.Sphere(0.14f, 10, 7), BulbMats[i % 4], V(x, y, 19.55f));
            }
            c.Add(MeshFactory.Billboard(16f), "fx_glow_cool", V(0f, 6f, 19.4f));

            // Bosque tras la puerta
            Trees(c, r, 8, 7f, 24f, 1.0f, 1.7f, 0.35f, 22f, Len);
            Trees(c, r, 4, 8f, 24f, 1.0f, 1.7f, 0f, 0f, 18f);
            CandyLamp(c, -1, 30f); CandyLamp(c, 1, 36f);
        }

        static void ForestFiller(Combiner c, System.Random r)
        {
            Trees(c, r, 5, 6.3f, 11f, 0.9f, 1.4f, 0.75f);
            Trees(c, r, 8, 11f, 30f, 1.0f, 1.9f, 0.1f);
        }

        static void ForestChunk(Combiner c, Transform root, System.Random r, int variant)
        {
            Terrain(c, r, "snow_road", 0f, Len, 3f);
            ForestFiller(c, r);
            for (int side = -1; side <= 1; side += 2)
                for (int z = 5; z < (int)Len; z += 10) CandyLamp(c, side, z + (side > 0 ? 5 : 0));
            switch (variant)
            {
                case 0:
                    LightString(c, r, 12f);
                    break;
                case 1:
                    LightString(c, r, 32f);
                    Cabin(c, r, -1, -14f, 17f);
                    Rocks(c, r, 3);
                    break;
                case 2:
                    LightString(c, r, 20f);
                    Cabin(c, r, 1, 14f, 22f);
                    Rocks(c, r, 5);
                    break;
            }
        }
    }
}

