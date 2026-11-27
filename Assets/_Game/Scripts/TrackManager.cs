using System;
using System.Collections.Generic;
using UnityEngine;

namespace SantaEscape
{
    /// <summary>
    /// Pista infinita: coloca tramos de decorado por delante del jugador, genera filas de obstaculos y
    /// monedas con un camino siempre despejado, recicla todo con pools y resuelve las colisiones.
    /// </summary>
    public class TrackManager : MonoBehaviour
    {
        [Header("Decorado (prefabs de 40 m)")]
        public GameObject startChunk;
        public GameObject[] prisonChunks;
        public GameObject gateChunk;
        public GameObject[] forestChunks;

        [Header("Obstaculos")]
        public GameObject cratesPrefab;
        public GameObject fencePrefab;
        public GameObject gantryPrefab;
        public GameObject[] containerPrefabs;

        [Header("Recogibles")]
        public GameObject coinPrefab;
        public GameObject giftPrefab;

        [Header("Generacion")]
        public float spawnAhead = 150f;
        public float despawnBehind = 45f;
        [Tooltip("Distancia (m) a la que Santa sale de la carcel.")]
        public float escapeDistance = 700f;
        public float firstRowZ = 50f;
        [Tooltip("Desactivar para practicar sin obstaculos (y para pruebas automaticas).")]
        public bool spawnObstacles = true;

        public event Action<Pickup> PickupCollected;
        public event Action Escaped;

        class Chunk { public GameObject go; public float z; }

        readonly Dictionary<GameObject, Stack<GameObject>> pool = new Dictionary<GameObject, Stack<GameObject>>();
        readonly List<Chunk> chunks = new List<Chunk>();
        readonly List<Obstacle> obstacles = new List<Obstacle>();
        readonly List<Pickup> pickups = new List<Pickup>();
        public IReadOnlyList<Obstacle> Obstacles { get { return obstacles; } }
        public IReadOnlyList<Pickup> Pickups { get { return pickups; } }

        Transform chunkRoot, obstacleRoot, pickupRoot, poolRoot;
        System.Random rng = new System.Random(1);
        float playerZ, distance, speed;
        float nextChunkZ, nextRowZ, prevEndZ, noRowsUntil, gateZ;
        int chunkIndex, prevPath, lastChunkPick = -1;
        bool hasPrev, gatePlaced, escapedFired;
        float prevPathX;
        readonly bool[] mask = new bool[Game.Lanes];

        public bool IsEscaped { get { return gatePlaced && playerZ > gateZ + 20f; } }

        void Awake()
        {
            chunkRoot = MakeRoot("Chunks");
            obstacleRoot = MakeRoot("Obstacles");
            pickupRoot = MakeRoot("Pickups");
            poolRoot = MakeRoot("Pool");
            poolRoot.gameObject.SetActive(false);
        }

        Transform MakeRoot(string n)
        {
            var t = new GameObject(n).transform;
            t.SetParent(transform, false);
            return t;
        }

        // ------------------------------------------------------------------ pools

        GameObject Spawn(GameObject prefab, Vector3 position, Transform parent)
        {
            GameObject go = null;
            Stack<GameObject> st;
            if (pool.TryGetValue(prefab, out st) && st.Count > 0) go = st.Pop();
            if (go == null)
            {
                go = Instantiate(prefab);
                go.name = prefab.name;
                go.AddComponent<PooledObject>().prefab = prefab;
            }
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;
            go.SetActive(true);
            return go;
        }

        void Despawn(GameObject go)
        {
            var po = go.GetComponent<PooledObject>();
            if (po == null) { Destroy(go); return; }
            Stack<GameObject> st;
            if (!pool.TryGetValue(po.prefab, out st)) { st = new Stack<GameObject>(); pool[po.prefab] = st; }
            go.transform.SetParent(poolRoot, false);
            go.SetActive(false);
            st.Push(go);
        }

        // ------------------------------------------------------------------ ciclo

        public void ResetTrack(int seed)
        {
            foreach (var c in chunks) Despawn(c.go);
            foreach (var o in obstacles) Despawn(o.gameObject);
            foreach (var p in pickups) Despawn(p.gameObject);
            chunks.Clear(); obstacles.Clear(); pickups.Clear();

            rng = new System.Random(seed);
            chunkIndex = 0;
            nextChunkZ = -Game.ChunkLength;
            nextRowZ = firstRowZ;
            prevEndZ = 0f;
            noRowsUntil = -1e9f;
            hasPrev = false;
            gatePlaced = false;
            escapedFired = false;
            lastChunkPick = -1;
            playerZ = 0f; distance = 0f;
        }

        public void Tick(float playerZ, float distance, float speed)
        {
            this.playerZ = playerZ;
            this.distance = distance;
            this.speed = speed;

            SpawnChunks();
            SpawnRows();
            Cleanup();

            if (gatePlaced && !escapedFired && playerZ > gateZ + 20f)
            {
                escapedFired = true;
                if (Escaped != null) Escaped();
            }
        }

        /// <summary>Desplaza todo lo activo al mover el origen del mundo (evita perdida de precision en partidas largas).</summary>
        public void Shift(float dz)
        {
            var v = new Vector3(0f, 0f, dz);
            foreach (var c in chunks) { c.go.transform.position -= v; c.z -= dz; }
            foreach (var o in obstacles) o.transform.position -= v;
            foreach (var p in pickups) p.transform.position -= v;
            nextChunkZ -= dz; nextRowZ -= dz; prevEndZ -= dz; noRowsUntil -= dz; gateZ -= dz;
            playerZ -= dz;
        }

        float DistanceAt(float z) { return distance + (z - playerZ); }

        // ------------------------------------------------------------------ decorado

        void SpawnChunks()
        {
            while (nextChunkZ < playerZ + spawnAhead)
            {
                float d = DistanceAt(nextChunkZ);
                GameObject prefab;
                if (!gatePlaced && chunkIndex > 1 && d >= escapeDistance && gateChunk != null)
                {
                    prefab = gateChunk;
                    gatePlaced = true;
                    gateZ = nextChunkZ;
                    noRowsUntil = nextChunkZ + Game.ChunkLength;
                }
                else if (gatePlaced) prefab = PickRandom(forestChunks);
                else if (chunkIndex <= 1 && startChunk != null) prefab = startChunk;
                else prefab = PickRandom(prisonChunks);

                var go = Spawn(prefab, new Vector3(0f, 0f, nextChunkZ), chunkRoot);
                chunks.Add(new Chunk { go = go, z = nextChunkZ });
                nextChunkZ += Game.ChunkLength;
                chunkIndex++;
            }
        }

        GameObject PickRandom(GameObject[] list)
        {
            if (list == null || list.Length == 0) return startChunk;
            if (list.Length == 1) return list[0];
            int i;
            do { i = rng.Next(list.Length); } while (i == lastChunkPick);
            lastChunkPick = i;
            return list[i];
        }

        void Cleanup()
        {
            for (int i = chunks.Count - 1; i >= 0; i--)
                if (chunks[i].z + Game.ChunkLength < playerZ - despawnBehind) { Despawn(chunks[i].go); chunks.RemoveAt(i); }
            for (int i = obstacles.Count - 1; i >= 0; i--)
                if (obstacles[i].MaxZ < playerZ - despawnBehind * 0.5f) { Despawn(obstacles[i].gameObject); obstacles.RemoveAt(i); }
            for (int i = pickups.Count - 1; i >= 0; i--)
                if (pickups[i].transform.position.z < playerZ - despawnBehind * 0.5f) { Despawn(pickups[i].gameObject); pickups.RemoveAt(i); }
        }

        // ------------------------------------------------------------------ filas de obstaculos

        void SpawnRows()
        {
            int guard = 0;
            while (spawnObstacles && nextRowZ < playerZ + spawnAhead - 12f && guard++ < 64)
            {
                if (nextRowZ < noRowsUntil)
                {
                    nextRowZ = noRowsUntil + 14f;
                    hasPrev = false;
                    prevEndZ = noRowsUntil;
                    continue;
                }
                GenerateRow(nextRowZ);
            }
        }

        enum Cell { None, Crates, Fence, Container }

        void GenerateRow(float z)
        {
            float dist = DistanceAt(z);
            float d = Mathf.Clamp01(dist / 2500f);

            // Carril garantizado: siempre se puede pasar por el, saltando o deslizandose como mucho.
            int path;
            float timeFromPrev = (z - prevEndZ) / Mathf.Max(1f, speed);
            if (!hasPrev) path = 1;
            else if (timeFromPrev > 0.6f) path = rng.Next(Game.Lanes);
            else path = Mathf.Clamp(prevPath + rng.Next(-1, 2), 0, Game.Lanes - 1);

            float rowLen = 1.5f;
            int pathKind = 0;   // 0 libre, 1 se salta, 2 se desliza
            double roll = rng.NextDouble();
            bool gantryOk = dist >= 100f, wideOk = dist >= 120f;
            float pWide = wideOk ? 0.10f + 0.08f * d : 0f;
            float pGantry = gantryOk ? 0.16f : 0f;

            if (roll < pWide)
            {
                if (rng.NextDouble() < 0.5)
                {
                    for (int l = 0; l < Game.Lanes; l++) PlaceObstacle(fencePrefab, l, z);
                    rowLen = 0.6f; pathKind = 1;
                }
                else
                {
                    for (int l = 0; l < Game.Lanes; l++) mask[l] = true;
                    PlaceGantry(z, mask);
                    rowLen = 0.8f; pathKind = 2;
                }
            }
            else if (roll < pWide + pGantry)
            {
                int boards = 0;
                for (int l = 0; l < Game.Lanes; l++) { mask[l] = rng.NextDouble() < 0.5; if (mask[l]) boards++; }
                if (boards == 0) mask[rng.Next(Game.Lanes)] = true;
                if (boards >= Game.Lanes) mask[rng.Next(Game.Lanes)] = false;
                PlaceGantry(z, mask);
                rowLen = 0.8f;
                pathKind = mask[path] ? 2 : 0;
            }
            else
            {
                float pBlock = dist < 60f ? 0.3f : Mathf.Lerp(0.35f, 0.75f, d);
                for (int l = 0; l < Game.Lanes; l++)
                {
                    Cell c = Cell.None;
                    if (l == path)
                    {
                        if (rng.NextDouble() < 0.22f + 0.2f * d) c = rng.NextDouble() < 0.5 ? Cell.Crates : Cell.Fence;
                    }
                    else if (rng.NextDouble() < pBlock)
                    {
                        double k = rng.NextDouble();
                        bool containers = dist >= 60f;
                        if (containers && k < 0.34) c = Cell.Container;
                        else c = k < 0.7 ? Cell.Crates : Cell.Fence;
                    }

                    switch (c)
                    {
                        case Cell.Crates: PlaceObstacle(cratesPrefab, l, z); rowLen = Mathf.Max(rowLen, 1.6f); if (l == path) pathKind = 1; break;
                        case Cell.Fence: PlaceObstacle(fencePrefab, l, z); rowLen = Mathf.Max(rowLen, 0.6f); if (l == path) pathKind = 1; break;
                        case Cell.Container:
                        {
                            var prefab = containerPrefabs[rng.Next(containerPrefabs.Length)];
                            var o = PlaceObstacle(prefab, l, z);
                            rowLen = Mathf.Max(rowLen, o != null ? o.Length : 6f);
                            break;
                        }
                    }
                }
            }

            PlaceCoins(path, z, rowLen, pathKind);

            float gap = speed * Mathf.Lerp(1.5f, 0.95f, d) + 5f + (float)rng.NextDouble() * 5f;
            prevEndZ = z + rowLen;
            prevPath = path;
            prevPathX = Game.LaneX(path);
            hasPrev = true;
            nextRowZ = prevEndZ + gap;
        }

        /// <summary>Coloca un obstaculo en un carril (0..2) a la Z indicada. Lo usan el generador y las pruebas.</summary>
        public Obstacle PlaceObstacle(GameObject prefab, int lane, float z)
        {
            if (prefab == null) return null;
            var go = Spawn(prefab, new Vector3(Game.LaneX(lane), 0f, z), obstacleRoot);
            var o = go.GetComponent<Obstacle>();
            if (o == null) return null;
            o.SetAllBoxes();
            obstacles.Add(o);
            return o;
        }

        public Obstacle PlaceGantry(float z, bool[] boards)
        {
            if (gantryPrefab == null) return null;
            var go = Spawn(gantryPrefab, new Vector3(0f, 0f, z), obstacleRoot);
            var o = go.GetComponent<Obstacle>();
            if (o == null) return null;
            o.SetBoxes(boards);
            obstacles.Add(o);
            return o;
        }

        /// <summary>Quita obstaculos y recogibles ya generados (pruebas).</summary>
        public void ClearObstaclesAndPickups()
        {
            foreach (var o in obstacles) Despawn(o.gameObject);
            foreach (var p in pickups) Despawn(p.gameObject);
            obstacles.Clear(); pickups.Clear();
        }

        public Pickup PlacePickup(GameObject prefab, float x, float y, float z)
        {
            SpawnPickup(prefab, x, y, z);
            return pickups.Count > 0 ? pickups[pickups.Count - 1] : null;
        }

        // ------------------------------------------------------------------ monedas

        void PlaceCoins(int path, float z, float rowLen, int pathKind)
        {
            float x = Game.LaneX(path);

            // Tramo entre la fila anterior y esta: cambia de carril de forma suave.
            float a = prevEndZ + (hasPrev ? 4.5f : 0f) + 2f;
            float b = z - (pathKind == 1 ? 5f : pathKind == 2 ? 4f : 3f);
            if (hasPrev && b - a >= 4f && rng.NextDouble() < 0.8)
            {
                int n = Mathf.Min(14, Mathf.FloorToInt((b - a) / 1.7f) + 1);
                int giftAt = rng.NextDouble() < 0.1 ? n / 2 : -1;
                for (int i = 0; i < n; i++)
                {
                    float cz = a + i * 1.7f;
                    float t = n > 1 ? (float)i / (n - 1) : 1f;
                    float s = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, t));
                    SpawnPickup(i == giftAt ? giftPrefab : coinPrefab, Mathf.Lerp(prevPathX, x, s), 0.95f, cz);
                }
            }

            // Arco de monedas sobre lo que se salta; monedas bajas bajo lo que se desliza.
            if (pathKind == 1 && rng.NextDouble() < 0.9)
            {
                float start = z - 3.5f, end = z + rowLen + 3.5f;
                int n = Mathf.Max(3, Mathf.RoundToInt((end - start) / 1.5f));
                for (int i = 0; i < n; i++)
                {
                    float t = n > 1 ? (float)i / (n - 1) : 0.5f;
                    SpawnPickup(coinPrefab, x, 1.0f + 1.0f * Mathf.Sin(Mathf.PI * t), Mathf.Lerp(start, end, t));
                }
            }
            else if (pathKind == 2 && rng.NextDouble() < 0.8)
            {
                for (int i = 0; i < 4; i++) SpawnPickup(coinPrefab, x, 0.5f, z - 1.5f + i * 1.5f);
            }
        }

        void SpawnPickup(GameObject prefab, float x, float y, float z)
        {
            if (prefab == null) return;
            var go = Spawn(prefab, new Vector3(x, y, z), pickupRoot);
            var p = go.GetComponent<Pickup>();
            if (p == null) return;
            p.baseY = y;
            pickups.Add(p);
        }

        // ------------------------------------------------------------------ colisiones

        public bool TestHit(Vector3 min, Vector3 max, out Obstacle hit, out float hitMinZ)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                var o = obstacles[i];
                if (o.MaxZ < min.z || o.MinZ > max.z) continue;
                if (o.Overlaps(min, max, out hitMinZ)) { hit = o; return true; }
            }
            hit = null; hitMinZ = 0f;
            return false;
        }

        public void CollectPickups(Vector3 min, Vector3 max)
        {
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var p = pickups[i];
                Vector3 c = p.transform.position;
                float r = p.kind == PickupKind.Gift ? 0.6f : 0.5f;
                if (c.x + r < min.x || c.x - r > max.x) continue;
                if (c.y + r < min.y || c.y - r > max.y) continue;
                if (c.z + r < min.z || c.z - r > max.z) continue;
                pickups.RemoveAt(i);
                if (PickupCollected != null) PickupCollected(p);
                Despawn(p.gameObject);
            }
        }
    }
}

