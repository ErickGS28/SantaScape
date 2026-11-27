using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SantaEscape.EditorTools.Build;

namespace SantaEscape.EditorTools
{
    /// <summary>Obstaculos y recogibles. Cada obstaculo lleva sus cajas de colision (ver Obstacle).</summary>
    public static class Props
    {
        public static void BuildAll()
        {
            BuildCrates();
            BuildFence();
            BuildGantry();
            BuildContainer("Container_Red", "container_red", 5f);
            BuildContainer("Container_Blue", "container_blue", 8f);
            BuildContainer("Container_Green", "container_green", 5f);
            BuildCoin();
            BuildGift();
        }

        static Obstacle.Box B(Vector3 c, Vector3 s) { return new Obstacle.Box { center = c, size = s }; }

        // Dos cajas junto con nieve encima. Se saltan.
        static void BuildCrates()
        {
            var root = Go("Crates");
            var o = root.AddComponent<Obstacle>();
            o.kind = ObstacleKind.LowCrate;
            var crate = Box(1f, 1f, 1f, 0.05f, 1f, 4);
            Part(root.transform, "CrateA", crate, "crate", V(-0.56f, 0.5f, 0.56f), V(0f, 3f, 0f), V(1.02f, 1f, 1.02f));
            Part(root.transform, "CrateB", crate, "crate", V(0.56f, 0.5f, 0.52f), V(0f, -4f, 0f), V(1.02f, 1f, 1.02f));
            var cap = Box(0.96f, 0.1f, 0.96f, 0.045f, 1f);
            Part(root.transform, "SnowA", cap, "snow", V(-0.56f, 1.02f, 0.56f), V(0f, 3f, 0f));
            Part(root.transform, "SnowB", cap, "snow", V(0.56f, 1.02f, 0.52f), V(0f, -4f, 0f));
            Part(root.transform, "Drift", Box(1.5f, 0.2f, 0.5f, 0.09f, 1f), "snow", V(0.1f, 0.06f, -0.1f), default(Vector3), null, false);
            o.boxes = new[] { B(V(0f, 0.5f, 0.55f), V(2.15f, 1f, 1.15f)) };
            SavePrefab(root, "Obstacle_Crates");
        }

        // Valla de red con alambre de puas. Se salta.
        static void BuildFence()
        {
            var root = Go("Fence");
            var o = root.AddComponent<Obstacle>();
            o.kind = ObstacleKind.LowFence;
            float w = Game.LaneWidth;
            Part(root.transform, "PostL", Box(0.12f, 1.3f, 0.12f, 0.04f, 0.5f), "wood_dark", V(-w * 0.5f + 0.06f, 0.65f, 0.1f));
            Part(root.transform, "PostR", Box(0.12f, 1.3f, 0.12f, 0.04f, 0.5f), "wood_dark", V(w * 0.5f - 0.06f, 0.65f, 0.1f));
            Part(root.transform, "RailTop", MeshFactory.Cylinder(0.03f, 0.03f, w - 0.1f, 8, 0.3f), "steel", V(0f, 1.1f, 0.1f), V(0f, 0f, 90f));
            Part(root.transform, "RailLow", MeshFactory.Cylinder(0.03f, 0.03f, w - 0.1f, 8, 0.3f), "steel", V(0f, 0.12f, 0.1f), V(0f, 0f, 90f));
            Part(root.transform, "Mesh", MeshFactory.Wall(w - 0.14f, 1.0f, 0.5f, 0.5f), "chainlink", V(0f, 0.1f, 0.1f), default(Vector3), null, false);
            Part(root.transform, "Barbed", MeshFactory.Wall(w - 0.14f, 0.3f, 2f, 0.25f), "barbed", V(0f, 1.1f, 0.1f), default(Vector3), null, false);
            Part(root.transform, "SnowBase", Box(1.9f, 0.16f, 0.55f, 0.08f, 1f), "snow", V(0f, 0.04f, 0.1f), default(Vector3), null, false);
            Part(root.transform, "SnowPost", Box(0.2f, 0.07f, 0.2f, 0.03f, 0.5f), "snow", V(-w * 0.5f + 0.06f, 1.31f, 0.1f), default(Vector3), null, false);
            Part(root.transform, "SnowPostR", Box(0.2f, 0.07f, 0.2f, 0.03f, 0.5f), "snow", V(w * 0.5f - 0.06f, 1.31f, 0.1f), default(Vector3), null, false);
            o.boxes = new[] { B(V(0f, 0.7f, 0.1f), V(w, 1.4f, 0.3f)) };
            SavePrefab(root, "Obstacle_Fence");
        }

        // Portico con carteles colgantes (uno por carril). Se pasa deslizandose.
        static void BuildGantry()
        {
            var root = Go("Gantry");
            var o = root.AddComponent<Obstacle>();
            o.kind = ObstacleKind.Gantry;
            float half = 3.9f, top = 4.3f;
            Part(root.transform, "PostL", Box(0.34f, top, 0.34f, 0.07f, 0.8f), "concrete_dark", V(-half, top * 0.5f, 0.15f));
            Part(root.transform, "PostR", Box(0.34f, top, 0.34f, 0.07f, 0.8f), "concrete_dark", V(half, top * 0.5f, 0.15f));
            Part(root.transform, "FootL", Box(0.6f, 0.25f, 0.6f, 0.07f, 0.8f), "concrete", V(-half, 0.125f, 0.15f));
            Part(root.transform, "FootR", Box(0.6f, 0.25f, 0.6f, 0.07f, 0.8f), "concrete", V(half, 0.125f, 0.15f));
            Part(root.transform, "Beam", Box(half * 2f + 0.5f, 0.36f, 0.42f, 0.08f, 0.8f), "steel_dark", V(0f, top, 0.15f));
            Part(root.transform, "BeamHazard", Box(half * 2f + 0.52f, 0.14f, 0.44f, 0.04f, 1f), "hazard", V(0f, top - 0.08f, 0.15f));
            Part(root.transform, "BeamSnow", Box(half * 2f + 0.3f, 0.1f, 0.34f, 0.045f, 1f), "snow", V(0f, top + 0.21f, 0.15f), default(Vector3), null, false);

            var boxes = new List<Obstacle.Box>();
            var visuals = new List<GameObject>();
            for (int l = 0; l < Game.Lanes; l++)
            {
                float x = Game.LaneX(l);
                var board = Go("Board" + l, root.transform, V(x, 0f, 0.15f));
                // Cartel colgante: de y=1.1 a 3.5.
                Part(board.transform, "Panel", Box(2.0f, 2.4f, 0.16f, 0.05f, 1.5f), "hazard", V(0f, 2.3f, 0f));
                Part(board.transform, "FrameTop", Box(2.06f, 0.1f, 0.2f, 0.03f, 0.6f), "steel_dark", V(0f, 3.5f, 0f));
                Part(board.transform, "FrameBot", Box(2.06f, 0.1f, 0.2f, 0.03f, 0.6f), "steel_dark", V(0f, 1.1f, 0f));
                Part(board.transform, "ChainL", Box(0.05f, 0.62f, 0.05f, 0.02f, 0.3f), "steel_dark", V(-0.8f, 3.8f, 0f));
                Part(board.transform, "ChainR", Box(0.05f, 0.62f, 0.05f, 0.02f, 0.3f), "steel_dark", V(0.8f, 3.8f, 0f));
                Part(board.transform, "LampL", MeshFactory.Sphere(0.1f, 12, 8), "bulb_red", V(-0.8f, 1.0f, -0.03f));
                Part(board.transform, "LampR", MeshFactory.Sphere(0.1f, 12, 8), "bulb_red", V(0.8f, 1.0f, -0.03f));
                Part(board.transform, "SnowTop", Box(1.9f, 0.08f, 0.2f, 0.035f, 1f), "snow", V(0f, 3.6f, 0f), default(Vector3), null, false);
                boxes.Add(B(V(x, 2.3f, 0.15f), V(2.0f, 2.4f, 0.24f)));
                visuals.Add(board);
            }
            o.boxes = boxes.ToArray();
            o.boxVisuals = visuals.ToArray();
            SavePrefab(root, "Obstacle_Gantry");
        }

        // Contenedor alto: no se salta ni se desliza.
        static void BuildContainer(string name, string mat, float length)
        {
            var root = Go(name);
            var o = root.AddComponent<Obstacle>();
            o.kind = ObstacleKind.Container;
            float w = 2.0f, h = 2.6f;
            Part(root.transform, "Body", Box(w, h, length, 0.05f, 2.6f), mat, V(0f, h * 0.5f, length * 0.5f));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = 0; sz < 2; sz++)
                    Part(root.transform, "Corner", Box(0.14f, h + 0.02f, 0.14f, 0.04f, 0.5f), "steel_dark",
                        V(sx * (w * 0.5f), h * 0.5f, sz == 0 ? 0.04f : length - 0.04f));
            Part(root.transform, "RoofRail1", Box(0.14f, 0.12f, length, 0.04f, 0.5f), "steel_dark", V(-w * 0.5f, h, length * 0.5f));
            Part(root.transform, "RoofRail2", Box(0.14f, 0.12f, length, 0.04f, 0.5f), "steel_dark", V(w * 0.5f, h, length * 0.5f));
            Part(root.transform, "SnowRoof", Box(w - 0.1f, 0.2f, length - 0.2f, 0.09f, 2f), "snow", V(0f, h + 0.1f, length * 0.5f), default(Vector3), null, false);
            // Puertas en el extremo trasero
            Part(root.transform, "DoorBars", Box(0.08f, h - 0.3f, 0.06f, 0.025f, 0.3f), "steel", V(-0.05f, h * 0.5f, length + 0.01f));
            Part(root.transform, "DoorBars2", Box(0.08f, h - 0.3f, 0.06f, 0.025f, 0.3f), "steel", V(0.05f, h * 0.5f, length + 0.01f));
            o.boxes = new[] { B(V(0f, h * 0.5f, length * 0.5f), V(w, h, length)) };
            SavePrefab(root, name);
        }

        // ------------------------------------------------------------------ Recogibles

        static void BuildCoin()
        {
            var root = Go("Coin");
            var p = root.AddComponent<Pickup>();
            p.kind = PickupKind.Coin; p.value = 1;
            // Moneda de pie: el cilindro tiene su eje en Y, se gira para mirar a +Z/-Z.
            Part(root.transform, "Disc", MeshFactory.Cylinder(0.34f, 0.34f, 0.08f, 28, 1f, true, true), "coin", V(0f, 0f, 0f), V(90f, 0f, 0f), null, false);
            SavePrefab(root, "Pickup_Coin");
        }

        static void BuildGift()
        {
            var root = Go("Gift");
            var p = root.AddComponent<Pickup>();
            p.kind = PickupKind.Gift; p.value = 10; p.spinSpeed = 110f; p.bobAmount = 0.1f;
            Part(root.transform, "Box", Box(0.5f, 0.5f, 0.5f, 0.04f, 0.5f), "giftwrap_red", V(0f, 0f, 0f), default(Vector3), null, false);
            Part(root.transform, "RibbonX", Box(0.535f, 0.535f, 0.09f, 0.02f, 0.3f), "ribbon_gold", V(0f, 0f, 0f), default(Vector3), null, false);
            Part(root.transform, "RibbonZ", Box(0.09f, 0.535f, 0.535f, 0.02f, 0.3f), "ribbon_gold", V(0f, 0f, 0f), default(Vector3), null, false);
            Part(root.transform, "BowL", MeshFactory.Sphere(0.1f, 12, 8), "ribbon_gold", V(-0.09f, 0.3f, 0f), V(0f, 0f, 30f), V(1.2f, 0.7f, 0.6f), false);
            Part(root.transform, "BowR", MeshFactory.Sphere(0.1f, 12, 8), "ribbon_gold", V(0.09f, 0.3f, 0f), V(0f, 0f, -30f), V(1.2f, 0.7f, 0.6f), false);
            Part(root.transform, "BowKnot", MeshFactory.Sphere(0.05f, 8, 6), "ribbon_gold", V(0f, 0.27f, 0f), default(Vector3), null, false);
            root.transform.localScale = Vector3.one * 1.25f;
            SavePrefab(root, "Pickup_Gift");
        }
    }
}
