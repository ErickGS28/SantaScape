# Santa Escape

Endless runner 3D (estilo Subway Surfers) en Unity 6000.6.2f1 (URP, Input System). Santa escapa de la cárcel
con su saco de regalos, perseguido por un guardia y su perro. Cruza la puerta a los 700 m y sigue por un bosque nevado.

## Jugar

Abre `Assets/_Game/Scenes/Game.unity` y pulsa Play.

| Acción | Teclado | Mando | Táctil |
|---|---|---|---|
| Cambiar de carril | A / D o flechas | D-pad o stick | deslizar a los lados |
| Saltar | W, flecha arriba, Espacio | A | deslizar arriba |
| Deslizarse | S, flecha abajo, Ctrl | B | deslizar abajo |
| Pausa | Esc o P | Start | botón en pantalla |
| Empezar / reintentar | Espacio o Enter | A | tocar |

## Reglas

- Un choque hace tropezar a Santa (frena y el guardia se acerca). Otro choque dentro de los siguientes 7 s lo atrapa.
- Cajas y vallas se saltan. Los carteles del pórtico se pasan deslizándose. Los contenedores se esquivan cambiando de carril.
- Chocar de lado al cambiar de carril devuelve a Santa al carril anterior (y cuenta como choque).
- Puntaje = metros + 10 por moneda (un regalo vale 10 monedas). El récord se guarda en `PlayerPrefs`.
- Cada fila de obstáculos deja siempre un carril pasable (como máximo saltando o deslizando).

## Ajustar la jugabilidad (sin tocar código)

Selecciona el objeto en la escena y edita el componente:

| Objeto | Parámetros |
|---|---|
| `Game > GameManager` | velocidad inicial y máxima, aceleración, puntos por moneda |
| `Game > TrackManager` | distancia de la puerta (`escapeDistance`), distancia de generación, `spawnObstacles` (desmarcar = practicar sin obstáculos) |
| `Player > PlayerController` | tiempo de cambio de carril, altura y duración del salto, duración del deslizamiento, ventana de captura, invulnerabilidad |
| `Main Camera > CameraRig` | posición, FOV y pose del menú |
| `Chasers > ChaserController` | distancias del guardia |

La dificultad sube con la distancia (más bloques por fila, filas más juntas); la lógica está en `TrackManager.GenerateRow`.

## Estructura

```
Assets/_Game/
  Scripts/    código del juego (asmdef SantaEscape)
  Editor/     constructor de un clic: texturas, mallas, materiales, prefabs, audio, escena, capturas
  Tests/PlayMode/   pruebas de mecánicas con un bot
  Textures, Materials, Meshes, Prefabs, Audio, Scenes   (generados)
  Fonts/      Lilita One (SIL OFL)
tools/
  compile_check.ps1   compila runtime y editor sin abrir Unity
  unity.ps1           ejecuta un método de editor o las pruebas en modo batch
```

Todo el arte y el audio se generan por código: **Santa Escape > Construir todo** lo regenera completo.
Lo que se edite a mano en la escena o en los prefabs generados se pierde al reconstruir. Para cambios
permanentes, edita los scripts de `Assets/_Game/Editor`.

## Herramientas de desarrollo

```powershell
powershell -NoProfile -File tools/compile_check.ps1                      # compilación rápida
powershell -NoProfile -File tools/unity.ps1 -Tests PlayMode              # pruebas (bot incluido); capturas en Shots/play
powershell -NoProfile -File tools/unity.ps1 -Method SantaEscape.EditorTools.Preview.Run   # capturas de modelos en Shots/
```

Cierra el editor antes de usar `unity.ps1` (Unity no abre el mismo proyecto dos veces).
