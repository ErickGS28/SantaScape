using UnityEngine;

namespace SantaEscape
{
    public enum GameState { Menu, Playing, Paused, Dead }

    /// <summary>Ordenes de entrada de un frame. Teclado, mando, deslizamiento tactil y pruebas automaticas producen lo mismo.</summary>
    public struct InputCommands
    {
        public bool Left, Right, Jump, Slide, Pause;
        /// <summary>Tecla de confirmar (Espacio, Enter, A del mando).</summary>
        public bool Confirm;
        /// <summary>Toque o clic en pantalla (sirve para empezar o reintentar).</summary>
        public bool Tap;
    }

    /// <summary>Constantes de geometria compartidas por el juego y el constructor de escena.</summary>
    public static class Game
    {
        public const float LaneWidth = 2.2f;
        public const int Lanes = 3;
        public const float ChunkLength = 40f;

        /// <summary>Posicion X del carril 0..2 (el 1 es el central).</summary>
        public static float LaneX(int lane) { return (lane - 1) * LaneWidth; }
    }
}
