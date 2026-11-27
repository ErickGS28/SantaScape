using UnityEngine;

namespace SantaEscape
{
    public enum PickupKind { Coin, Gift }

    /// <summary>Moneda o regalo. Gira y flota; la recogida la decide TrackManager.</summary>
    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public int value = 1;
        public float spinSpeed = 160f;
        public float bobAmount = 0.06f;

        [HideInInspector] public float baseY;
        float seed;

        void OnEnable() { seed = Random.value * 6.28f; }

        void Update()
        {
            var p = transform.position;
            p.y = baseY + Mathf.Sin(Time.time * 3f + seed) * bobAmount;
            transform.position = p;
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }

    /// <summary>Marca un objeto del pool con su prefab de origen.</summary>
    public class PooledObject : MonoBehaviour
    {
        [HideInInspector] public GameObject prefab;
    }
}
