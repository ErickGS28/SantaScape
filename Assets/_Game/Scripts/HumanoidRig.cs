using System;
using UnityEngine;

namespace SantaEscape
{
    /// <summary>
    /// Animacion procedural de un personaje humanoide (Santa y guardia): ciclo de carrera, salto, deslizamiento,
    /// tropiezo y caida. Sin clips ni Animator: cada articulacion se calcula a partir de una fase.
    /// Convencion: rotacion X positiva = el miembro cuelga hacia atras / el cuerpo se inclina hacia delante.
    /// </summary>
    public class HumanoidRig : MonoBehaviour
    {
        public enum Mode { Idle, Run, Jump, Slide, Stumble, Fall }

        [Header("Articulaciones")]
        public Transform visual;      // inclinacion lateral (pivote en los pies)
        public Transform hips;        // pivote de cuerpo (altura de cadera)
        public Transform torso;
        public Transform head;
        public Transform thighL, thighR, shinL, shinR;
        public Transform armL, armR, foreL, foreR;
        public Transform sack;        // saco de Santa (opcional)
        public Transform pompom;      // borla del gorro (opcional)
        public float hipsHeight = 0.8f;

        [Header("Estado (lo escribe el controlador)")]
        public Mode mode = Mode.Idle;
        public float speed;           // m/s, regula la cadencia
        public float airVelocity;     // velocidad vertical, para abrir/cerrar piernas
        public float lean;            // -1..1 inclinacion lateral
        [Range(0f, 1f)] public float reach;   // brazos hacia delante (guardia que atrapa)

        public event Action Step;

        struct Pose
        {
            public float hipsY, pitch, roll, headPitch, headYaw;
            public float thighL, thighR, kneeL, kneeR;
            public float shoulderL, shoulderR, elbowL, elbowR;
            public float sack, pompom;
        }

        Pose current, snapshot;
        Mode lastMode = (Mode)(-1);
        float blendT = 1f;
        const float BlendTime = 0.14f;
        float phase;
        float fallT;
        float lastCos = 1f;
        Renderer[] renderers;
        float visualRoll;

        void Awake() { renderers = GetComponentsInChildren<Renderer>(true); }

        public void SetVisible(bool v)
        {
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = v;
        }

        public void SnapToMode(Mode m)
        {
            mode = m;
            lastMode = m;
            blendT = 1f;
            fallT = 0f;
            current = Evaluate(m, Time.time);
            Apply(0f);
        }

        /// <summary>Fija una pose concreta sin animar (previsualizacion y pruebas).</summary>
        public void PoseAt(Mode m, float phaseRadians, float verticalVelocity = 0f)
        {
            mode = m;
            lastMode = m;
            blendT = 1f;
            phase = phaseRadians;
            airVelocity = verticalVelocity;
            fallT = 1f;
            current = Evaluate(m, 0.4f);
            Apply(0f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (mode != lastMode)
            {
                snapshot = current;
                blendT = 0f;
                if (mode == Mode.Fall) fallT = 0f;
                lastMode = mode;
            }

            if (mode == Mode.Run)
            {
                float freq = 1.6f + speed * 0.045f;
                phase += dt * freq * Mathf.PI * 2f;
                float c = Mathf.Cos(phase);
                if ((lastCos > 0f) != (c > 0f) && Step != null) Step();
                lastCos = c;
            }
            else
            {
                // Mantiene la fase cerca de un ciclo valido para entrar al paso sin saltos.
                phase += dt * 2f;
            }
            fallT += dt;

            Pose target = Evaluate(mode, Time.time);
            blendT = Mathf.Min(1f, blendT + dt / BlendTime);
            float k = blendT * blendT * (3f - 2f * blendT);
            current = LerpPose(snapshot, target, k);
            if (blendT >= 1f) current = target;
            Apply(dt);
        }

        Pose Evaluate(Mode m, float time)
        {
            var p = new Pose();
            switch (m)
            {
                case Mode.Idle:
                {
                    float b = Mathf.Sin(time * 2.2f);
                    p.hipsY = b * 0.012f - 0.01f;
                    p.pitch = 2f + b * 1.2f;
                    p.roll = Mathf.Sin(time * 0.9f) * 1.5f;
                    p.headPitch = -2f + Mathf.Sin(time * 1.1f) * 3f;
                    p.headYaw = Mathf.Sin(time * 0.7f) * 18f;
                    p.thighL = -2f; p.thighR = 2f; p.kneeL = 2f; p.kneeR = 2f;
                    p.shoulderL = 4f + b * 2f; p.shoulderR = 4f - b * 2f;
                    p.elbowL = -12f; p.elbowR = -12f;
                    p.sack = b * 2f;
                    p.pompom = Mathf.Sin(time * 1.4f) * 8f;
                    break;
                }
                case Mode.Run:
                {
                    float sL = Mathf.Sin(phase), sR = -sL;
                    float cL = Mathf.Cos(phase), cR = -cL;
                    p.hipsY = -0.07f * Mathf.Abs(sL) + 0.01f;
                    p.pitch = 11f + 2.5f * Mathf.Cos(phase * 2f);
                    p.roll = 3.5f * sL;
                    p.headPitch = -8f;
                    p.headYaw = 0f;
                    p.thighL = -40f * sL + 4f; p.thighR = -40f * sR + 4f;
                    p.kneeL = 14f + 68f * Mathf.Max(0f, cL); p.kneeR = 14f + 68f * Mathf.Max(0f, cR);
                    p.shoulderL = 46f * sL - 8f; p.shoulderR = 46f * sR - 8f;
                    p.elbowL = -78f - 16f * sL; p.elbowR = -78f - 16f * sR;
                    p.sack = 9f * Mathf.Sin(phase * 2f + 0.9f);
                    p.pompom = 14f * Mathf.Sin(phase * 2f + 1.7f) - 6f;
                    if (reach > 0f)
                    {
                        p.shoulderL = Mathf.Lerp(p.shoulderL, -92f, reach); p.shoulderR = Mathf.Lerp(p.shoulderR, -92f, reach);
                        p.elbowL = Mathf.Lerp(p.elbowL, -12f, reach); p.elbowR = Mathf.Lerp(p.elbowR, -12f, reach);
                    }
                    break;
                }
                case Mode.Jump:
                {
                    // Subiendo: rodillas recogidas. Bajando: piernas que se estiran para aterrizar.
                    float up = Mathf.Clamp01(airVelocity / 8f + 0.5f);
                    p.hipsY = 0.04f;
                    p.pitch = Mathf.Lerp(14f, 3f, up);
                    p.headPitch = -6f;
                    p.thighL = Mathf.Lerp(-18f, -62f, up); p.kneeL = Mathf.Lerp(10f, 78f, up);
                    p.thighR = Mathf.Lerp(8f, 14f, up);    p.kneeR = Mathf.Lerp(18f, 92f, up);
                    p.shoulderL = Mathf.Lerp(-120f, -158f, up); p.shoulderR = Mathf.Lerp(-120f, -158f, up);
                    p.elbowL = -18f; p.elbowR = -18f;
                    p.sack = Mathf.Lerp(18f, -14f, up);
                    p.pompom = Mathf.Lerp(26f, -30f, up);
                    break;
                }
                case Mode.Slide:
                {
                    p.hipsY = -0.5f;
                    p.pitch = -72f;
                    p.headPitch = 58f;
                    p.thighL = -82f; p.thighR = -76f; p.kneeL = 8f; p.kneeR = 14f;
                    p.shoulderL = -40f; p.shoulderR = -40f;
                    p.elbowL = -20f; p.elbowR = -20f;
                    p.sack = -25f;
                    p.pompom = 38f;
                    break;
                }
                case Mode.Stumble:
                {
                    float w = Mathf.Sin(time * 22f);
                    p.hipsY = -0.16f;
                    p.pitch = 26f + w * 4f;
                    p.roll = w * 5f;
                    p.headPitch = -22f;
                    p.thighL = -34f; p.kneeL = 46f; p.thighR = 18f; p.kneeR = 26f;
                    p.shoulderL = -70f + 26f * w; p.shoulderR = -70f - 26f * w;
                    p.elbowL = -30f; p.elbowR = -30f;
                    p.sack = 20f * w;
                    p.pompom = 30f;
                    break;
                }
                case Mode.Fall:
                {
                    float t = Mathf.Clamp01(fallT / 0.35f);
                    t = t * t;
                    p.hipsY = Mathf.Lerp(-0.1f, -0.52f, t);
                    p.pitch = Mathf.Lerp(28f, 88f, t);
                    p.headPitch = Mathf.Lerp(-22f, -50f, t);
                    p.thighL = Mathf.Lerp(-20f, 10f, t); p.kneeL = Mathf.Lerp(40f, 20f, t);
                    p.thighR = Mathf.Lerp(12f, 18f, t); p.kneeR = Mathf.Lerp(20f, 6f, t);
                    p.shoulderL = Mathf.Lerp(-60f, -165f, t); p.shoulderR = Mathf.Lerp(-60f, -158f, t);
                    p.elbowL = Mathf.Lerp(-30f, -8f, t); p.elbowR = Mathf.Lerp(-30f, -8f, t);
                    p.sack = Mathf.Lerp(0f, -30f, t);
                    p.pompom = Mathf.Lerp(30f, 60f, t);
                    break;
                }
            }
            return p;
        }

        static Pose LerpPose(Pose a, Pose b, float t)
        {
            var r = new Pose();
            r.hipsY = Mathf.Lerp(a.hipsY, b.hipsY, t);
            r.pitch = Mathf.Lerp(a.pitch, b.pitch, t);
            r.roll = Mathf.Lerp(a.roll, b.roll, t);
            r.headPitch = Mathf.Lerp(a.headPitch, b.headPitch, t);
            r.headYaw = Mathf.Lerp(a.headYaw, b.headYaw, t);
            r.thighL = Mathf.Lerp(a.thighL, b.thighL, t); r.thighR = Mathf.Lerp(a.thighR, b.thighR, t);
            r.kneeL = Mathf.Lerp(a.kneeL, b.kneeL, t); r.kneeR = Mathf.Lerp(a.kneeR, b.kneeR, t);
            r.shoulderL = Mathf.Lerp(a.shoulderL, b.shoulderL, t); r.shoulderR = Mathf.Lerp(a.shoulderR, b.shoulderR, t);
            r.elbowL = Mathf.Lerp(a.elbowL, b.elbowL, t); r.elbowR = Mathf.Lerp(a.elbowR, b.elbowR, t);
            r.sack = Mathf.Lerp(a.sack, b.sack, t);
            r.pompom = Mathf.Lerp(a.pompom, b.pompom, t);
            return r;
        }

        void Apply(float dt)
        {
            if (hips == null) return;
            hips.localPosition = new Vector3(0f, hipsHeight + current.hipsY, 0f);
            hips.localRotation = Quaternion.Euler(current.pitch, 0f, current.roll);

            // Inclinacion lateral suave del cuerpo entero al cambiar de carril.
            if (visual != null)
            {
                float target = -lean * 9f;
                visualRoll = dt > 0f ? Mathf.Lerp(visualRoll, target, 1f - Mathf.Exp(-14f * dt)) : target;
                visual.localRotation = Quaternion.Euler(0f, lean * 10f, visualRoll);
            }

            if (head != null) head.localRotation = Quaternion.Euler(current.headPitch, current.headYaw, 0f);
            if (thighL != null) thighL.localRotation = Quaternion.Euler(current.thighL, 0f, 0f);
            if (thighR != null) thighR.localRotation = Quaternion.Euler(current.thighR, 0f, 0f);
            if (shinL != null) shinL.localRotation = Quaternion.Euler(current.kneeL, 0f, 0f);
            if (shinR != null) shinR.localRotation = Quaternion.Euler(current.kneeR, 0f, 0f);
            if (armL != null) armL.localRotation = Quaternion.Euler(current.shoulderL, 0f, -7f);
            if (armR != null) armR.localRotation = Quaternion.Euler(current.shoulderR, 0f, 7f);
            if (foreL != null) foreL.localRotation = Quaternion.Euler(current.elbowL, 0f, 0f);
            if (foreR != null) foreR.localRotation = Quaternion.Euler(current.elbowR, 0f, 0f);
            if (sack != null) sack.localRotation = Quaternion.Euler(current.sack, 0f, 0f);
            if (pompom != null) pompom.localRotation = Quaternion.Euler(current.pompom, 0f, 0f);
        }
    }
}
