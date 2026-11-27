using UnityEngine;

namespace SantaEscape.EditorTools
{
    /// <summary>Ruido periodico (las texturas repiten sin costuras) y utilidades de color.</summary>
    public static class Noise
    {
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }

        /// <summary>Ruido de valor suave con periodo px x py (en celdas).</summary>
        public static float Value(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            int xa = Mod(x0, px), xb = Mod(x0 + 1, px), ya = Mod(y0, py), yb = Mod(y0 + 1, py);
            float sx = fx * fx * (3f - 2f * fx), sy = fy * fy * (3f - 2f * fy);
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        /// <summary>Ruido fractal 0..1 sobre u,v en [0,1) con periodo base (px,py) celdas.</summary>
        public static float Fbm(float u, float v, int px, int py, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                int mx = px << o, my = py << o;
                sum += amp * Value(u * mx, v * my, mx, my, seed + o * 17);
                norm += amp;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        public static float Fbm(float u, float v, int period, int octaves, int seed) { return Fbm(u, v, period, period, octaves, seed); }

        /// <summary>Worley periodico. f1 = distancia al punto mas cercano, f2 = al segundo, id = hash de la celda mas cercana (0..1).</summary>
        public static void Worley(float u, float v, int cells, int seed, out float f1, out float f2, out float id)
        {
            float x = u * cells, y = v * cells;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            f1 = 9f; f2 = 9f; id = 0f;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = ix + dx, cy = iy + dy;
                    int wx = Mod(cx, cells), wy = Mod(cy, cells);
                    float px = cx + Hash(wx, wy, seed);
                    float py = cy + Hash(wx, wy, seed + 101);
                    float ddx = px - x, ddy = py - y;
                    float d = Mathf.Sqrt(ddx * ddx + ddy * ddy);
                    if (d < f1) { f2 = f1; f1 = d; id = Hash(wx, wy, seed + 7); }
                    else if (d < f2) f2 = d;
                }
        }

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, Mathf.Clamp01(t)); }
        public static Color Mul(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
        public static Color RGB(float r, float g, float b, float a = 1f) { return new Color(r, g, b, a); }
    }
}
