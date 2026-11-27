using UnityEngine;
using UnityEngine.InputSystem;

namespace SantaEscape
{
    /// <summary>
    /// Lee teclado, mando, pantalla tactil y raton (arrastrar = deslizar) y devuelve ordenes por frame.
    /// No necesita un asset de acciones. Las pruebas pueden inyectar ordenes con <see cref="Inject"/>.
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        [Tooltip("Distancia de deslizamiento como fraccion del alto de pantalla.")]
        public float swipeDistance = 0.045f;
        [Tooltip("Segundos maximos para que un arrastre cuente como deslizamiento.")]
        public float swipeMaxTime = 0.45f;

        InputCommands injected;
        bool tracking;
        Vector2 startPos;
        float startTime;
        Vector2 lastStick;

        public void Inject(InputCommands c)
        {
            injected.Left |= c.Left; injected.Right |= c.Right; injected.Jump |= c.Jump; injected.Slide |= c.Slide;
            injected.Pause |= c.Pause; injected.Confirm |= c.Confirm; injected.Tap |= c.Tap;
        }

        public InputCommands Poll()
        {
            var c = injected;
            injected = default;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) c.Left = true;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) c.Right = true;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) c.Jump = true;
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame) c.Slide = true;
                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) c.Pause = true;
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) c.Confirm = true;
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                if (gp.dpad.left.wasPressedThisFrame) c.Left = true;
                if (gp.dpad.right.wasPressedThisFrame) c.Right = true;
                if (gp.dpad.up.wasPressedThisFrame || gp.buttonSouth.wasPressedThisFrame) c.Jump = true;
                if (gp.dpad.down.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame) c.Slide = true;
                if (gp.startButton.wasPressedThisFrame) c.Pause = true;
                if (gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame) c.Confirm = true;

                // Stick izquierdo: cuenta al cruzar el umbral, no mientras se mantiene.
                Vector2 s = gp.leftStick.ReadValue();
                if (s.x < -0.6f && lastStick.x >= -0.6f) c.Left = true;
                if (s.x > 0.6f && lastStick.x <= 0.6f) c.Right = true;
                if (s.y > 0.6f && lastStick.y <= 0.6f) c.Jump = true;
                if (s.y < -0.6f && lastStick.y >= -0.6f) c.Slide = true;
                lastStick = s;
            }

            PollPointer(ref c);
            return c;
        }

        void PollPointer(ref InputCommands c)
        {
            bool down = false, held = false;
            Vector2 pos = default;

            var ts = Touchscreen.current;
            var ms = Mouse.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasPressedThisFrame))
            {
                down = ts.primaryTouch.press.wasPressedThisFrame;
                held = ts.primaryTouch.press.isPressed;
                pos = ts.primaryTouch.position.ReadValue();
            }
            else if (ms != null)
            {
                down = ms.leftButton.wasPressedThisFrame;
                held = ms.leftButton.isPressed;
                pos = ms.position.ReadValue();
            }

            if (down)
            {
                c.Tap = true;
                tracking = true;
                startPos = pos;
                startTime = Time.unscaledTime;
            }
            else if (!held)
            {
                tracking = false;
            }

            if (tracking && held)
            {
                Vector2 d = pos - startPos;
                if (Time.unscaledTime - startTime > swipeMaxTime)
                {
                    // Reinicia el origen: un arrastre lento sigue contando como deslizamiento.
                    startPos = pos;
                    startTime = Time.unscaledTime;
                }
                else if (d.magnitude > Screen.height * swipeDistance)
                {
                    if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) { if (d.x > 0f) c.Right = true; else c.Left = true; }
                    else { if (d.y > 0f) c.Jump = true; else c.Slide = true; }
                    tracking = false;
                }
            }
        }
    }
}
