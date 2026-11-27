using UnityEngine;

namespace SantaEscape
{
    /// <summary>Rafagas de particulas reutilizables y desplazamiento de particulas al mover el origen del mundo.</summary>
    public class Effects : MonoBehaviour
    {
        public ParticleSystem coinBurst, giftBurst, hitBurst;
        [Tooltip("Sistemas con particulas en espacio mundo que hay que desplazar al mover el origen.")]
        public ParticleSystem[] worldSpaceSystems;

        ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[2048];

        public void CoinAt(Vector3 p) { Emit(coinBurst, p, 8); }
        public void GiftAt(Vector3 p) { Emit(giftBurst, p, 24); }
        public void HitAt(Vector3 p) { Emit(hitBurst, p, 30); }

        static void Emit(ParticleSystem ps, Vector3 p, int count)
        {
            if (ps == null) return;
            ps.transform.position = p;
            ps.Emit(count);
        }

        public void Shift(float dz)
        {
            if (worldSpaceSystems == null) return;
            for (int s = 0; s < worldSpaceSystems.Length; s++)
            {
                var ps = worldSpaceSystems[s];
                if (ps == null) continue;
                if (buffer.Length < ps.main.maxParticles) buffer = new ParticleSystem.Particle[ps.main.maxParticles];
                int n = ps.GetParticles(buffer);
                for (int i = 0; i < n; i++) buffer[i].position -= new Vector3(0f, 0f, dz);
                ps.SetParticles(buffer, n);
            }
        }
    }

    /// <summary>Barre un haz de luz de un lado a otro (reflector de la torre).</summary>
    public class SweepLight : MonoBehaviour
    {
        public float amplitude = 38f;
        public float speed = 0.55f;
        public float phase;
        Quaternion baseRot;

        void Awake() { baseRot = transform.localRotation; }

        void Update()
        {
            float a = Mathf.Sin(Time.time * speed + phase) * amplitude;
            transform.localRotation = baseRot * Quaternion.Euler(0f, a, 0f);
        }
    }

    /// <summary>Hace parpadear suavemente una luz decorativa (bombillas del tendido).</summary>
    public class Twinkle : MonoBehaviour
    {
        public float speed = 2f;
        public float amount = 0.25f;
        Vector3 baseScale;
        float seed;

        void Awake() { baseScale = transform.localScale; seed = Random.value * 10f; }
        void Update() { transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * speed + seed) * amount); }
    }
}
