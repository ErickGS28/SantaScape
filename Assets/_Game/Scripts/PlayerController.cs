using System;
using UnityEngine;

namespace SantaEscape
{
    /// <summary>
    /// Santa: movimiento por carriles, salto, deslizamiento y colisiones. Todo es cinematico (sin Rigidbody):
    /// la posicion se integra a mano y las colisiones son cajas contra cajas con barrido en Z, asi que
    /// a cualquier velocidad o cuadro lento no se atraviesa nada.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("Referencias")]
        public TrackManager track;
        public HumanoidRig rig;
        public ParticleSystem runDust;
        public ParticleSystem landPuff;

        [Header("Carriles")]
        [Tooltip("Segundos para pasar de un carril al contiguo.")]
        public float laneChangeTime = 0.12f;

        [Header("Salto")]
        public float jumpHeight = 2.05f;
        [Tooltip("Segundos en el aire (subida y bajada).")]
        public float jumpTime = 0.64f;
        public float fastFallSpeed = 26f;
        [Tooltip("Segundos que se recuerda una orden pulsada un poco antes de poder ejecutarse.")]
        public float inputBuffer = 0.2f;

        [Header("Deslizamiento")]
        public float slideTime = 0.75f;

        [Header("Colision")]
        public float halfWidth = 0.3f;
        public float halfDepth = 0.28f;
        public float standHeight = 1.65f;
        public float slideHeight = 0.7f;

        [Header("Tropiezo")]
        [Tooltip("Invulnerable tras tropezar.")]
        public float invulnerableTime = 1.5f;
        [Tooltip("Si se vuelve a chocar dentro de esta ventana, el guardia atrapa a Santa.")]
        public float catchWindow = 7f;
        public float slowTime = 1.4f;
        [Range(0.2f, 1f)] public float slowFactor = 0.55f;

        // Estado publico (lo leen la camara, el perseguidor, el HUD y las pruebas).
        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }
        public int Lane { get; private set; } = 1;
        public bool IsGrounded { get; private set; } = true;
        public bool IsSliding { get { return slideTimer > 0f; } }
        public bool IsDead { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float LateralVelocity { get; private set; }
        public float VerticalVelocity { get { return vy; } }
        public float CatchTimer { get { return catchTimer; } }
        public float InvulnerableTimer { get { return invuln; } }
        public float Height { get { return IsSliding ? slideHeight : standHeight; } }
        public Obstacle LastHit { get; private set; }

        public event Action Jumped, Landed, Slid, LaneChanged, Stumbled, Caught;

        int fromLane = 1;
        float vy, slideTimer, jumpBuf, slideBuf, invuln, catchTimer, slowTimer, deadSpeed;
        float gravity, jumpVelocity;
        Vector3 pos;

        void Awake()
        {
            RecomputeJump();
            if (rig != null) rig.Step += OnStep;
        }

        void OnDestroy() { if (rig != null) rig.Step -= OnStep; }

        public event Action FootStep;
        void OnStep() { if (IsGrounded && !IsSliding && FootStep != null) FootStep(); }

        void RecomputeJump()
        {
            gravity = 8f * jumpHeight / (jumpTime * jumpTime);
            jumpVelocity = 4f * jumpHeight / jumpTime;
        }

        public void ResetPlayer()
        {
            RecomputeJump();
            IsDead = false;
            Lane = fromLane = 1;
            X = Game.LaneX(1); Y = 0f; Z = 0f; vy = 0f;
            IsGrounded = true;
            slideTimer = jumpBuf = slideBuf = invuln = catchTimer = slowTimer = 0f;
            ForwardSpeed = 0f; LateralVelocity = 0f; LastHit = null;
            ApplyTransform();
            if (rig != null) { rig.SetVisible(true); rig.lean = 0f; rig.SnapToMode(HumanoidRig.Mode.Idle); }
            SetDust(false);
        }

        /// <summary>Tras desplazar el origen del mundo.</summary>
        public void Shift(float dz) { Z -= dz; ApplyTransform(); }

        // ---------------- Ordenes ----------------

        public void ChangeLane(int dir)
        {
            int target = Mathf.Clamp(Lane + dir, 0, Game.Lanes - 1);
            if (target == Lane) return;
            fromLane = Lane;
            Lane = target;
            if (LaneChanged != null) LaneChanged();
        }

        void StartJump()
        {
            IsGrounded = false;
            slideTimer = 0f;
            vy = jumpVelocity;
            SetDust(false);
            if (Jumped != null) Jumped();
        }

        void StartSlide()
        {
            slideTimer = slideTime;
            if (Slid != null) Slid();
        }

        // ---------------- Simulacion ----------------

        /// <param name="baseSpeed">Velocidad de carrera del juego (m/s) antes del castigo por tropiezo.</param>
        public void Tick(float dt, float baseSpeed, InputCommands cmd)
        {
            if (IsDead) return;

            if (cmd.Left) ChangeLane(-1);
            if (cmd.Right) ChangeLane(1);
            if (cmd.Jump) jumpBuf = inputBuffer;
            if (cmd.Slide) slideBuf = inputBuffer;
            jumpBuf -= dt;
            slideBuf -= dt;

            // Tropiezo: frena y se recupera.
            slowTimer = Mathf.Max(0f, slowTimer - dt);
            float rec = slowTime > 0f ? 1f - slowTimer / slowTime : 1f;
            float slow = Mathf.Lerp(slowFactor, 1f, rec * rec * (3f - 2f * rec));
            ForwardSpeed = baseSpeed * slow;
            invuln = Mathf.Max(0f, invuln - dt);
            catchTimer = Mathf.Max(0f, catchTimer - dt);

            // Salto y deslizamiento (con memoria de la orden).
            if (jumpBuf > 0f && IsGrounded) { StartJump(); jumpBuf = 0f; }
            if (slideBuf > 0f)
            {
                if (IsGrounded) { StartSlide(); slideBuf = 0f; }
                else vy = Mathf.Min(vy, -fastFallSpeed);   // caida rapida
            }

            if (slideTimer > 0f) slideTimer -= dt;

            // Carril.
            float targetX = Game.LaneX(Lane);
            float prevX = X;
            X = Mathf.MoveTowards(X, targetX, Game.LaneWidth / laneChangeTime * dt);
            LateralVelocity = dt > 0f ? (X - prevX) / dt : 0f;

            // Vertical.
            if (!IsGrounded)
            {
                vy -= gravity * dt;
                Y += vy * dt;
                if (Y <= 0f)
                {
                    Y = 0f;
                    vy = 0f;
                    IsGrounded = true;
                    if (landPuff != null) landPuff.Play();
                    if (Landed != null) Landed();
                }
            }

            // Avance con barrido: la caja cubre desde la Z anterior hasta la nueva.
            float prevZ = Z;
            Z += ForwardSpeed * dt;

            if (invuln <= 0f) CheckObstacles(prevZ);
            if (!IsDead) track.CollectPickups(CollisionMin(prevZ), CollisionMax());

            ApplyTransform();
            UpdateRig();
        }

        Vector3 CollisionMin(float fromZ) { return new Vector3(X - halfWidth, Y + 0.05f, Mathf.Min(fromZ, Z) - halfDepth); }
        Vector3 CollisionMax() { return new Vector3(X + halfWidth, Y + Height, Z + halfDepth); }

        void CheckObstacles(float prevZ)
        {
            Obstacle hit;
            float hitMinZ;
            if (!track.TestHit(CollisionMin(prevZ), CollisionMax(), out hit, out hitMinZ)) return;

            LastHit = hit;
            bool frontal = prevZ + halfDepth <= hitMinZ + 0.35f;
            bool changingLane = Mathf.Abs(X - Game.LaneX(Lane)) > 0.02f && Lane != fromLane;
            // Chocar de lado al cambiar de carril: rebota al carril de origen.
            if (!frontal && changingLane) Lane = fromLane;

            if (catchTimer > 0f)
            {
                Die();
                return;
            }

            catchTimer = catchWindow;
            invuln = invulnerableTime;
            slowTimer = slowTime;
            if (Stumbled != null) Stumbled();
        }

        void Die()
        {
            IsDead = true;
            deadSpeed = ForwardSpeed;
            slideTimer = 0f;
            SetDust(false);
            if (rig != null) rig.mode = HumanoidRig.Mode.Fall;
            if (Caught != null) Caught();
        }

        /// <summary>Despues de ser atrapado: frena y cae.</summary>
        public void TickDead(float dt)
        {
            deadSpeed = Mathf.MoveTowards(deadSpeed, 0f, 40f * dt);
            Z += deadSpeed * dt;
            X = Mathf.MoveTowards(X, Game.LaneX(Lane), 6f * dt);
            if (!IsGrounded)
            {
                vy -= gravity * dt;
                Y = Mathf.Max(0f, Y + vy * dt);
                if (Y <= 0f) { IsGrounded = true; vy = 0f; }
            }
            ApplyTransform();
            if (rig != null) { rig.speed = 0f; rig.lean = 0f; rig.SetVisible(true); }
        }

        void ApplyTransform()
        {
            pos.x = X; pos.y = Y; pos.z = Z;
            transform.position = pos;
        }

        void UpdateRig()
        {
            if (rig == null) return;

            HumanoidRig.Mode m;
            if (!IsGrounded) m = HumanoidRig.Mode.Jump;
            else if (IsSliding) m = HumanoidRig.Mode.Slide;
            else if (slowTimer > slowTime * 0.55f) m = HumanoidRig.Mode.Stumble;
            else m = HumanoidRig.Mode.Run;

            rig.mode = m;
            rig.speed = ForwardSpeed;
            rig.airVelocity = vy;
            rig.lean = Mathf.Clamp(LateralVelocity / (Game.LaneWidth / laneChangeTime), -1f, 1f);

            // Parpadeo mientras es invulnerable.
            bool visible = invuln <= 0f || ((int)(Time.time * 14f) & 1) == 0;
            rig.SetVisible(visible);

            SetDust(IsGrounded && !IsSliding && m == HumanoidRig.Mode.Run);
        }

        void SetDust(bool on)
        {
            if (runDust == null) return;
            var em = runDust.emission;
            em.enabled = on;
        }
    }
}
