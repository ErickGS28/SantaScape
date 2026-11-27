using UnityEngine;

namespace SantaEscape
{
    /// <summary>Camara de tercera persona: sigue a Santa por detras, se abre con la velocidad y tiembla al tropezar.</summary>
    public class CameraRig : MonoBehaviour
    {
        public PlayerController player;
        public Camera cam;

        [Header("Juego")]
        public Vector3 followOffset = new Vector3(0f, 3.5f, -6.6f);
        public float lookAhead = 6.5f;
        public float lookHeight = 1.15f;
        public float baseFov = 60f;
        public float maxFovBoost = 12f;

        [Header("Menu (relativo a Santa)")]
        public Vector3 menuOffset = new Vector3(1.55f, 1.45f, 3.3f);
        public Vector3 menuLookAt = new Vector3(0f, 1.15f, 0f);
        public float menuFov = 42f;

        /// <summary>0 = pose de menu, 1 = pose de juego.</summary>
        public float Blend { get; private set; }
        float blendTarget;
        float sx, sy;
        float shake, shakeSeed;
        float runSpeed = 12f;
        bool snap = true;

        public void SetMenuPose() { blendTarget = 0f; Blend = 0f; snap = true; }
        public void GoToGameplay(bool instant = false) { blendTarget = 1f; if (instant) { Blend = 1f; snap = true; } }
        public void Shake(float amount) { shake = Mathf.Max(shake, amount); shakeSeed = Random.value * 100f; }
        public void SetSpeed(float s) { runSpeed = s; }

        void LateUpdate()
        {
            if (player == null) return;
            float dt = Time.unscaledDeltaTime;
            if (Time.timeScale > 0f) dt = Time.deltaTime;

            Blend = Mathf.MoveTowards(Blend, blendTarget, dt / 1.1f);
            float b = Blend * Blend * (3f - 2f * Blend);

            float px = player.X, py = player.Y, pz = player.Z;
            if (snap) { sx = px * 0.6f; sy = py * 0.3f; snap = false; }
            float k = 1f - Mathf.Exp(-7f * dt);
            sx = Mathf.Lerp(sx, px * 0.6f, k);
            sy = Mathf.Lerp(sy, py * 0.3f, 1f - Mathf.Exp(-5f * dt));

            // Pose de juego.
            Vector3 gamePos = new Vector3(sx + followOffset.x, followOffset.y + sy, pz + followOffset.z);
            Vector3 gameLook = new Vector3(px * 0.35f, lookHeight + py * 0.15f, pz + lookAhead);
            float speedT = Mathf.InverseLerp(11f, 27f, runSpeed);
            float gameFov = baseFov + maxFovBoost * speedT;

            // Pose de menu.
            Vector3 menuPos = new Vector3(px, 0f, pz) + menuOffset;
            Vector3 menuLook = new Vector3(px, 0f, pz) + menuLookAt;

            Vector3 pos = Vector3.Lerp(menuPos, gamePos, b);
            Vector3 look = Vector3.Lerp(menuLook, gameLook, b);
            float fov = Mathf.Lerp(menuFov, gameFov, b);

            if (shake > 0.001f)
            {
                shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
                float t = Time.unscaledTime * 38f + shakeSeed;
                pos += new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * shake * 0.9f;
            }

            transform.position = pos;
            Quaternion rot = Quaternion.LookRotation(look - pos, Vector3.up);
            // Pequeno balanceo al cambiar de carril.
            float roll = -Mathf.Clamp(player.LateralVelocity / 18f, -1f, 1f) * 2.2f * b;
            transform.rotation = rot * Quaternion.Euler(0f, 0f, roll);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-6f * dt));
        }
    }
}
