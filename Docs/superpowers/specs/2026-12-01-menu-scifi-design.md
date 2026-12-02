# Menús estilo ciencia ficción — diseño corto

## Intención
Que todas las pantallas fuera de la partida se vean como la referencia (menú oscuro sci-fi sobre la escena 3D): Boot, Loading, Main Menu, Mode Select, Character Select, Match Setup, Pause, popup de Sonido, resultados de ronda y final. El HUD de gameplay no cambia.

## Objetivos
- Velo oscuro translúcido sobre la arena 3D (se sigue viendo detrás), scanlines, viñeta y leve parpadeo, generados por código.
- Título grande en fuente Orbitron (OFL) con brillo; opciones como lista de texto centrada; la seleccionada en blanco brillante con `[ ]` a los lados, el resto atenuadas.
- Navegación ↑/↓ + Enter + Esc (volver), además de Tab y ratón. Pie: "Enter Seleccionar · Esc Volver".
- Sonido de UI al mover la selección.

## No-objetivos / anti-objetivos
- No cambiar el HUD de gameplay, reglas, flujo de estados, cámaras ni escena.
- Romper la prueba `MinimalInterfaceQa`: se mantienen nombres de botones ("Modos de juego", "Classic", "Continuar con CIPHER", "Comenzar competencia", "Continuar", "Volver", "Pause", "Sound"…), el texto "Main title", 2 sliders y las mismas acciones.

## Enfoques
1. Re-estilizar en el código UGUI actual, sin assets.
2. **Elegido:** 1 + fuente Orbitron para títulos/opciones. Más fiel a la referencia, riesgo bajo.
3. Menú holográfico en world-space dentro de la arena. Descartado: toca cámaras/escena, alto riesgo.

## Decisiones técnicas (del implementador)
- Orbitron.ttf en `Assets/Resources/Fonts/`, cargada en runtime con `TMP_FontAsset.CreateFontAsset` (dinámica, funciona en WebGL). LiberationSans como fallback (acentos/ñ) y como fuente si Orbitron falta.
- Texturas de scanlines/viñeta procedurales, como ya se hace con `Gradient()`/`Pill()`.
- `InterfaceFocusCue` pasa a mostrar corchetes + color/escala en lugar de subrayado.
- Verificación: compilar en Unity 6000.6.3f1 en batchmode y correr pruebas del núcleo (`dotnet run`). La QA visual completa requiere los assets ActorCore/Mixamo.
