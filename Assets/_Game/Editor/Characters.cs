using UnityEditor;
using UnityEngine;
using static SantaEscape.EditorTools.Build;

namespace SantaEscape.EditorTools
{
    /// <summary>Modelos de Santa, guardia y perro armados con mallas redondeadas y materiales con textura.</summary>
    public static class Characters
    {
        public static void BuildAll()
        {
            BuildHumanoid("SantaModel", true);
            BuildHumanoid("GuardModel", false);
            BuildDog("DogModel");
        }

        static GameObject BuildHumanoid(string name, bool santa)
        {
            string coat = santa ? "cloth_red" : "cloth_blue";
            string pants = santa ? "cloth_red" : "cloth_dark";
            string trim = santa ? "fur" : "leather";
            float tw = santa ? 0.66f : 0.6f;       // ancho del torso

            var root = Go(name);
            var visual = Go("Visual", root.transform);
            var hips = Go("Hips", visual.transform, V(0f, 0.8f, 0f));

            Part(hips.transform, "Pelvis", Box(0.5f, 0.24f, 0.34f, 0.1f), pants, V(0f, -0.02f, 0f));

            // Piernas: muslo + pantorrilla con bota.
            Transform[] thigh = new Transform[2], shin = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                string L = s == 0 ? "L" : "R";
                var th = Go("Thigh" + L, hips.transform, V(side * 0.15f, -0.05f, 0f));
                Part(th.transform, "ThighMesh", Box(0.21f, 0.42f, 0.23f, 0.09f), pants, V(0f, -0.18f, 0f));
                var sh = Go("Shin" + L, th.transform, V(0f, -0.38f, 0f));
                Part(sh.transform, "ShinMesh", Box(0.18f, 0.3f, 0.2f, 0.08f), pants, V(0f, -0.1f, 0f));
                Part(sh.transform, "BootCuff", Box(0.25f, 0.07f, 0.27f, 0.03f, 0.5f), trim, V(0f, -0.165f, 0f));
                Part(sh.transform, "Boot", Box(0.22f, 0.22f, 0.38f, 0.08f, 0.6f), "leather", V(0f, -0.265f, 0.06f));
                thigh[s] = th.transform; shin[s] = sh.transform;
            }

            // Torso
            var torso = Go("Torso", hips.transform, V(0f, 0.02f, 0f));
            Part(torso.transform, "Coat", Box(tw, 0.6f, 0.5f, 0.22f, 0.8f), coat, V(0f, 0.3f, 0f));
            if (santa)
            {
                Part(torso.transform, "Hem", Box(tw + 0.05f, 0.1f, 0.54f, 0.045f, 0.4f), "fur", V(0f, 0.04f, 0f));
                Part(torso.transform, "ChestFur", Box(0.11f, 0.5f, 0.05f, 0.025f, 0.4f), "fur", V(0f, 0.32f, 0.245f));
                Part(torso.transform, "Button1", MeshFactory.Sphere(0.028f, 10, 7), "leather", V(0f, 0.43f, 0.265f));
                Part(torso.transform, "Button2", MeshFactory.Sphere(0.028f, 10, 7), "leather", V(0f, 0.34f, 0.272f));
            }
            else
            {
                Part(torso.transform, "Pocket", Box(0.16f, 0.14f, 0.04f, 0.015f, 0.4f), "cloth_dark", V(0.15f, 0.4f, 0.245f));
                Part(torso.transform, "Badge", Box(0.09f, 0.1f, 0.03f, 0.02f, 0.4f), "gold", V(-0.15f, 0.43f, 0.255f));
                Part(torso.transform, "Collar", Box(0.36f, 0.08f, 0.3f, 0.03f, 0.4f), "cloth_dark", V(0f, 0.58f, 0.03f));
            }
            Part(torso.transform, "Belt", Box(tw + 0.02f, 0.09f, 0.52f, 0.035f, 0.5f), "leather", V(0f, 0.2f, 0f));
            Part(torso.transform, "Buckle", Box(0.14f, 0.11f, 0.03f, 0.012f, 0.3f), "gold", V(0f, 0.2f, 0.268f));

            // Brazos (hombro + codo).
            Transform[] arm = new Transform[2], fore = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                string L = s == 0 ? "L" : "R";
                var a = Go("Arm" + L, torso.transform, V(side * (tw * 0.5f + 0.04f), 0.5f, 0f));
                Part(a.transform, "Shoulder", MeshFactory.Sphere(0.105f, 14, 9), coat, V(0f, 0f, 0f));
                Part(a.transform, "UpperArm", Box(0.17f, 0.3f, 0.17f, 0.075f, 0.6f), coat, V(0f, -0.13f, 0f));
                var f = Go("Fore" + L, a.transform, V(0f, -0.27f, 0f));
                Part(f.transform, "ForeArm", Box(0.16f, 0.26f, 0.16f, 0.07f, 0.6f), coat, V(0f, -0.1f, 0f));
                Part(f.transform, "Cuff", Box(0.2f, 0.075f, 0.2f, 0.035f, 0.4f), santa ? "fur" : "leather", V(0f, -0.2f, 0f));
                Part(f.transform, "Glove", MeshFactory.Sphere(0.085f, 14, 9), "leather", V(0f, -0.285f, 0f), default(Vector3), V(1f, 1.05f, 1.1f));
                if (santa && s == 0)
                {
                    // Grillete roto con un trozo de cadena colgando.
                    var cuff = MeshFactory.Cylinder(0.105f, 0.105f, 0.055f, 16, 0.3f);
                    Part(f.transform, "Shackle", cuff, "steel_dark", V(0f, -0.235f, 0f));
                    for (int k = 0; k < 3; k++)
                        Part(f.transform, "Chain" + k, Box(0.04f, 0.055f, 0.02f, 0.012f, 0.2f), "steel", V(0.02f, -0.3f - k * 0.05f, 0.06f - k * 0.01f), V(0f, k % 2 == 0 ? 0f : 90f, 0f));
                }
                if (!santa && s == 1)
                {
                    // Porra en la mano derecha.
                    Part(f.transform, "Baton", MeshFactory.Cylinder(0.03f, 0.04f, 0.5f, 10, 0.5f), "leather", V(0f, -0.3f, 0.2f), V(80f, 0f, 0f));
                }
                arm[s] = a.transform; fore[s] = f.transform;
            }

            // Cabeza
            var head = Go("Head", torso.transform, V(0f, 0.62f, 0f));
            Part(head.transform, "Skull", MeshFactory.Sphere(0.19f, 22, 14), "skin", V(0f, 0.2f, 0f), default(Vector3), V(1f, 1.03f, 1f));
            Part(head.transform, "Nose", MeshFactory.Sphere(0.043f, 12, 8), "pink", V(0f, 0.17f, 0.185f));
            Part(head.transform, "EyeL", MeshFactory.Sphere(0.026f, 10, 7), "eye", V(-0.07f, 0.235f, 0.165f));
            Part(head.transform, "EyeR", MeshFactory.Sphere(0.026f, 10, 7), "eye", V(0.07f, 0.235f, 0.165f));
            Part(head.transform, "EarL", MeshFactory.Sphere(0.04f, 8, 6), "skin", V(-0.185f, 0.2f, 0f));
            Part(head.transform, "EarR", MeshFactory.Sphere(0.04f, 8, 6), "skin", V(0.185f, 0.2f, 0f));

            Transform pompom = null;
            if (santa)
            {
                Part(head.transform, "BrowL", Box(0.075f, 0.03f, 0.04f, 0.014f, 0.2f), "fur", V(-0.07f, 0.285f, 0.165f), V(0f, 0f, -10f));
                Part(head.transform, "BrowR", Box(0.075f, 0.03f, 0.04f, 0.014f, 0.2f), "fur", V(0.07f, 0.285f, 0.165f), V(0f, 0f, 10f));
                Part(head.transform, "Beard", Box(0.4f, 0.27f, 0.23f, 0.11f, 0.4f), "fur", V(0f, 0.07f, 0.07f));
                Part(head.transform, "BeardFront", MeshFactory.Sphere(0.15f, 16, 10), "fur", V(0f, 0.025f, 0.115f), default(Vector3), V(1.15f, 1.05f, 0.85f));
                Part(head.transform, "MustacheL", MeshFactory.Sphere(0.062f, 12, 8), "fur", V(-0.065f, 0.12f, 0.19f), V(0f, 0f, -14f), V(1.6f, 0.7f, 1f));
                Part(head.transform, "MustacheR", MeshFactory.Sphere(0.062f, 12, 8), "fur", V(0.065f, 0.12f, 0.19f), V(0f, 0f, 14f), V(1.6f, 0.7f, 1f));
                // Gorro: aro de piel + cono caido hacia atras con borla.
                Part(head.transform, "HatBrim", MeshFactory.Cylinder(0.215f, 0.215f, 0.1f, 24, 0.5f), "fur", V(0f, 0.31f, -0.005f));
                var hat = Go("Hat", head.transform, V(0f, 0.33f, -0.01f), V(-24f, 0f, 0f));
                Part(hat.transform, "HatCone", MeshFactory.Cylinder(0.065f, 0.2f, 0.4f, 20, 0.6f), "cloth_red", V(0f, 0.19f, 0f));
                var pp = Go("Pompom", hat.transform, V(0f, 0.4f, 0f));
                Part(pp.transform, "PompomBall", MeshFactory.Sphere(0.075f, 14, 9), "fur", V(0f, 0.03f, 0f));
                pompom = pp.transform;

                // Saco con regalos.
                var sack = Go("Sack", torso.transform, V(0f, 0.52f, -0.24f));
                Part(sack.transform, "SackBody", MeshFactory.Sphere(0.33f, 20, 14), "burlap", V(0f, -0.1f, -0.2f), default(Vector3), V(1.05f, 1.15f, 0.9f));
                Part(sack.transform, "SackNeck", MeshFactory.Cylinder(0.06f, 0.14f, 0.14f, 14, 0.4f), "burlap", V(0f, 0.34f, -0.2f));
                Part(sack.transform, "Rope", MeshFactory.Cylinder(0.11f, 0.11f, 0.03f, 14, 0.4f), "leather_brown", V(0f, 0.3f, -0.2f));
                Part(sack.transform, "GiftA", Box(0.2f, 0.2f, 0.2f, 0.025f, 0.2f), "giftwrap_red", V(0.08f, 0.45f, -0.2f), V(12f, 25f, 8f));
                Part(sack.transform, "RibbonA", Box(0.215f, 0.04f, 0.215f, 0.01f, 0.2f), "ribbon_green", V(0.08f, 0.45f, -0.2f), V(12f, 25f, 8f));
                Part(sack.transform, "GiftB", Box(0.17f, 0.17f, 0.17f, 0.025f, 0.2f), "ribbon_green", V(-0.1f, 0.42f, -0.23f), V(-8f, -20f, -12f));
                Part(sack.transform, "RibbonB", Box(0.04f, 0.18f, 0.18f, 0.01f, 0.2f), "gold", V(-0.1f, 0.42f, -0.23f), V(-8f, -20f, -12f));
                sackT = sack.transform;
            }
            else
            {
                Part(head.transform, "Mustache", MeshFactory.Sphere(0.075f, 12, 8), "leather", V(0f, 0.12f, 0.185f), default(Vector3), V(2f, 0.5f, 0.9f));
                Part(head.transform, "Brow", Box(0.2f, 0.03f, 0.05f, 0.012f, 0.2f), "leather", V(0f, 0.285f, 0.16f));
                Part(head.transform, "CapBand", MeshFactory.Cylinder(0.205f, 0.205f, 0.1f, 24, 0.5f), "cloth_dark", V(0f, 0.32f, -0.005f));
                Part(head.transform, "CapTop", MeshFactory.Cylinder(0.215f, 0.2f, 0.12f, 24, 0.5f), "cloth_blue", V(0f, 0.42f, -0.005f));
                Part(head.transform, "Visor", Box(0.34f, 0.025f, 0.2f, 0.01f, 0.3f), "leather", V(0f, 0.3f, 0.18f), V(10f, 0f, 0f));
                Part(head.transform, "CapBadge", Box(0.07f, 0.07f, 0.02f, 0.01f, 0.3f), "gold", V(0f, 0.37f, 0.205f));
            }

            // Rig
            var rig = root.AddComponent<HumanoidRig>();
            rig.visual = visual.transform; rig.hips = hips.transform; rig.torso = torso.transform; rig.head = head.transform;
            rig.thighL = thigh[0]; rig.thighR = thigh[1]; rig.shinL = shin[0]; rig.shinR = shin[1];
            rig.armL = arm[0]; rig.armR = arm[1]; rig.foreL = fore[0]; rig.foreR = fore[1];
            rig.sack = sackT; rig.pompom = pompom;
            rig.hipsHeight = 0.8f;
            sackT = null;
            return SavePrefab(root, name);
        }

        static Transform sackT;

        static GameObject BuildDog(string name)
        {
            var root = Go(name);
            var dog = root.AddComponent<DogRig>();
            var body = Go("Body", root.transform, V(0f, 0.55f, 0f));
            Part(body.transform, "Torso", Box(0.4f, 0.34f, 0.8f, 0.15f, 0.6f), "dog_fur", V(0f, 0f, 0f));
            Part(body.transform, "Belly", Box(0.3f, 0.12f, 0.5f, 0.05f, 0.6f), "dog_light", V(0f, -0.13f, 0.04f));
            Part(body.transform, "Collar", Box(0.34f, 0.07f, 0.1f, 0.03f, 0.3f), "cloth_red", V(0f, 0.08f, 0.33f));
            Part(body.transform, "Tag", MeshFactory.Sphere(0.03f, 8, 6), "gold", V(0f, -0.02f, 0.4f));

            var head = Go("Head", body.transform, V(0f, 0.15f, 0.42f));
            Part(head.transform, "Skull", Box(0.27f, 0.26f, 0.3f, 0.11f, 0.4f), "dog_fur", V(0f, 0.05f, 0.05f));
            Part(head.transform, "Snout", Box(0.16f, 0.13f, 0.22f, 0.06f, 0.4f), "dog_light", V(0f, -0.02f, 0.22f));
            Part(head.transform, "Nose", MeshFactory.Sphere(0.032f, 10, 7), "eye", V(0f, 0.01f, 0.33f));
            Part(head.transform, "EyeL", MeshFactory.Sphere(0.022f, 8, 6), "eye", V(-0.07f, 0.1f, 0.18f));
            Part(head.transform, "EyeR", MeshFactory.Sphere(0.022f, 8, 6), "eye", V(0.07f, 0.1f, 0.18f));
            Part(head.transform, "EarL", Box(0.07f, 0.17f, 0.05f, 0.025f, 0.3f), "leather_brown", V(-0.11f, 0.19f, 0.02f), V(0f, 0f, 22f));
            Part(head.transform, "EarR", Box(0.07f, 0.17f, 0.05f, 0.025f, 0.3f), "leather_brown", V(0.11f, 0.19f, 0.02f), V(0f, 0f, -22f));

            var tail = Go("Tail", body.transform, V(0f, 0.08f, -0.4f), V(-35f, 0f, 0f));
            Part(tail.transform, "TailMesh", Box(0.07f, 0.07f, 0.3f, 0.03f, 0.3f), "dog_fur", V(0f, 0f, -0.14f));

            Transform[] legs = new Transform[4];
            float[] lx = { -0.13f, 0.13f, -0.13f, 0.13f };
            float[] lz = { 0.27f, 0.27f, -0.27f, -0.27f };
            string[] ln = { "LegFL", "LegFR", "LegBL", "LegBR" };
            for (int i = 0; i < 4; i++)
            {
                var leg = Go(ln[i], body.transform, V(lx[i], -0.1f, lz[i]));
                Part(leg.transform, "LegMesh", Box(0.11f, 0.42f, 0.12f, 0.05f, 0.4f), "dog_fur", V(0f, -0.18f, 0f));
                Part(leg.transform, "Paw", Box(0.12f, 0.07f, 0.17f, 0.03f, 0.3f), "dog_light", V(0f, -0.38f, 0.02f));
                legs[i] = leg.transform;
            }
            dog.body = body.transform; dog.head = head.transform; dog.tail = tail.transform;
            dog.legFL = legs[0]; dog.legFR = legs[1]; dog.legBL = legs[2]; dog.legBR = legs[3];
            return SavePrefab(root, name);
        }
    }
}
