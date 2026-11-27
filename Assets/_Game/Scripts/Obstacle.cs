using UnityEngine;

namespace SantaEscape
{
    public enum ObstacleKind
    {
        /// <summary>Se salta (cajas).</summary>
        LowCrate,
        /// <summary>Se salta (valla con alambre).</summary>
        LowFence,
        /// <summary>Se pasa deslizandose (portico con carteles colgantes).</summary>
        Gantry,
        /// <summary>No se puede saltar ni deslizar: hay que cambiar de carril.</summary>
        Container
    }

    /// <summary>
    /// Obstaculo con cajas de colision propias (sin fisica de Unity). El origen del objeto esta en el centro
    /// de su cara frontal (la primera que toca el jugador) y las cajas se extienden hacia +Z.
    /// </summary>
    public class Obstacle : MonoBehaviour
    {
        [System.Serializable]
        public struct Box
        {
            public Vector3 center;
            public Vector3 size;
        }

        public ObstacleKind kind;
        public Box[] boxes = new Box[0];
        /// <summary>Visual asociado a cada caja (se oculta junto con su caja). Puede ser null.</summary>
        public GameObject[] boxVisuals = new GameObject[0];

        bool[] enabledBox;

        void Awake() { EnsureMask(); }

        void EnsureMask()
        {
            if (enabledBox == null || enabledBox.Length != boxes.Length)
            {
                enabledBox = new bool[boxes.Length];
                for (int i = 0; i < enabledBox.Length; i++) enabledBox[i] = true;
            }
        }

        /// <summary>Activa o desactiva cada caja (y su visual). Lo usa el portico para elegir carriles.</summary>
        public void SetBoxes(bool[] on)
        {
            EnsureMask();
            for (int i = 0; i < boxes.Length; i++)
            {
                bool v = i < on.Length && on[i];
                enabledBox[i] = v;
                if (i < boxVisuals.Length && boxVisuals[i] != null) boxVisuals[i].SetActive(v);
            }
        }

        public void SetAllBoxes()
        {
            EnsureMask();
            for (int i = 0; i < boxes.Length; i++)
            {
                enabledBox[i] = true;
                if (i < boxVisuals.Length && boxVisuals[i] != null) boxVisuals[i].SetActive(true);
            }
        }

        public float MinZ
        {
            get
            {
                float m = float.MaxValue;
                for (int i = 0; i < boxes.Length; i++) m = Mathf.Min(m, boxes[i].center.z - boxes[i].size.z * 0.5f);
                return transform.position.z + (m == float.MaxValue ? 0f : m);
            }
        }

        public float MaxZ
        {
            get
            {
                float m = float.MinValue;
                for (int i = 0; i < boxes.Length; i++) m = Mathf.Max(m, boxes[i].center.z + boxes[i].size.z * 0.5f);
                return transform.position.z + (m == float.MinValue ? 0f : m);
            }
        }

        /// <summary>Longitud en Z, para separar filas.</summary>
        public float Length { get { return MaxZ - MinZ; } }

        /// <summary>Prueba un volumen (en coordenadas de mundo) contra las cajas activas. Devuelve la Z minima de la caja tocada.</summary>
        public bool Overlaps(Vector3 min, Vector3 max, out float hitMinZ)
        {
            EnsureMask();
            Vector3 p = transform.position;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (!enabledBox[i]) continue;
                Vector3 c = p + boxes[i].center;
                Vector3 h = boxes[i].size * 0.5f;
                if (max.x <= c.x - h.x || min.x >= c.x + h.x) continue;
                if (max.y <= c.y - h.y || min.y >= c.y + h.y) continue;
                if (max.z <= c.z - h.z || min.z >= c.z + h.z) continue;
                hitMinZ = c.z - h.z;
                return true;
            }
            hitMinZ = 0f;
            return false;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            for (int i = 0; i < boxes.Length; i++)
                Gizmos.DrawWireCube(transform.position + boxes[i].center, boxes[i].size);
        }
#endif
    }
}
