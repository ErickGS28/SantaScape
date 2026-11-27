using UnityEngine;

namespace SantaEscape
{
    /// <summary>
    /// El guardia y su perro. Van detras de Santa, fuera de camara. Tras un tropiezo se acercan y vuelven a
    /// alejarse si Santa no vuelve a chocar; si choca otra vez dentro de la ventana, lo atrapan.
    /// </summary>
    public class ChaserController : MonoBehaviour
    {
        public PlayerController player;
        public HumanoidRig guard;
        public DogRig dog;
        public Transform guardRoot;
        public Transform dogRoot;

        [Header("Distancia detras de Santa (m)")]
        public float farGap = 16f;
        public float closeGap = 3.4f;
        public float caughtGap = 1.5f;

        public float Gap { get; private set; }

        float guardX, dogX;

        public void ResetChaser()
        {
            Gap = farGap + 4f;
            guardX = dogX = 0f;
            Place(0f);
            if (guard != null) guard.SnapToMode(HumanoidRig.Mode.Run);
        }

        public void Shift(float dz) { }

        public void Tick(float dt)
        {
            float target;
            if (player.IsDead) target = caughtGap;
            else if (player.CatchTimer > 0f)
            {
                // Se queda cerca mientras la ventana esta fresca y se aleja al final.
                float k = Mathf.Clamp01(player.CatchTimer / player.catchWindow * 1.7f);
                target = Mathf.Lerp(farGap, closeGap, k);
            }
            else target = farGap;

            float rate = target < Gap ? 13f : 2.4f;
            Gap = Mathf.MoveTowards(Gap, target, rate * dt);
            Place(dt);
        }

        void Place(float dt)
        {
            float z = player.Z - Gap;
            float follow = dt > 0f ? 1f - Mathf.Exp(-5f * dt) : 1f;
            guardX = Mathf.Lerp(guardX, player.X, follow);
            float dogTarget = Mathf.Clamp(player.X + (player.X > 0.1f ? -1.15f : 1.15f), -Game.LaneWidth, Game.LaneWidth);
            dogX = Mathf.Lerp(dogX, dogTarget, follow * 0.7f);

            bool visible = Gap < 13f;
            if (guardRoot != null)
            {
                guardRoot.gameObject.SetActive(visible);
                guardRoot.position = new Vector3(guardX, 0f, z);
            }
            if (dogRoot != null)
            {
                dogRoot.gameObject.SetActive(visible);
                dogRoot.position = new Vector3(dogX, 0f, z + 1.0f);
            }

            float v = Mathf.Max(8f, player.ForwardSpeed) * 1.08f;
            if (guard != null)
            {
                guard.speed = v;
                guard.reach = player.IsDead || Gap < closeGap + 0.8f ? 1f : 0f;
                guard.mode = player.IsDead && Gap <= caughtGap + 0.05f ? HumanoidRig.Mode.Idle : HumanoidRig.Mode.Run;
            }
            if (dog != null) { dog.speed = v; dog.running = !(player.IsDead && Gap <= caughtGap + 0.05f); }
        }
    }

    /// <summary>Galope procedural del perro del guardia.</summary>
    public class DogRig : MonoBehaviour
    {
        public Transform body, head, tail;
        public Transform legFL, legFR, legBL, legBR;
        public float speed;
        public bool running = true;
        float phase;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float freq = running ? 2.0f + speed * 0.07f : 0f;
            phase += dt * freq * Mathf.PI * 2f;

            float s = Mathf.Sin(phase);
            float s2 = Mathf.Sin(phase + 0.9f);
            // Galope: patas delanteras juntas, traseras juntas, desfasadas.
            Rot(legFL, running ? 50f * s : 0f);
            Rot(legFR, running ? 50f * Mathf.Sin(phase + 0.35f) : 0f);
            Rot(legBL, running ? -50f * s2 : 0f);
            Rot(legBR, running ? -50f * Mathf.Sin(phase + 1.25f) : 0f);

            if (body != null)
            {
                float bob = running ? Mathf.Abs(Mathf.Sin(phase)) * 0.09f : 0f;
                body.localPosition = new Vector3(0f, bob, 0f);
                body.localRotation = Quaternion.Euler(running ? 7f * Mathf.Sin(phase + 0.5f) : 0f, 0f, 0f);
            }
            if (head != null) head.localRotation = Quaternion.Euler(running ? -6f * Mathf.Sin(phase + 0.5f) : 0f, 0f, 0f);
            if (tail != null) tail.localRotation = Quaternion.Euler(-35f, 25f * Mathf.Sin(Time.time * 14f), 0f);
        }

        static void Rot(Transform t, float x) { if (t != null) t.localRotation = Quaternion.Euler(x, 0f, 0f); }
    }
}
