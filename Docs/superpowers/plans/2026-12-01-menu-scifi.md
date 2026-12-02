# Menús sci-fi — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Re-estilizar todas las pantallas no-gameplay de LAST KEY al estilo de menú sci-fi oscuro de la referencia, sin romper flujo ni QA.

**Architecture:** La UI es UGUI procedural en `LastKeyGame.UI.cs` (partial de `LastKeyGame`). Se añade un archivo de tema (`MenuTheme.cs`) con fuente, colores y texturas procedurales; un componente de animación (`MenuFx.cs`) para parpadeo/scanlines; se reemplazan los helpers `Backdrop/Header/ActionButton` por versiones sci-fi y se re-maquetan las pantallas en `Switch()`/`DrawResults()`/`CreateSoundPopup()`.

**Tech Stack:** Unity 6000.6 (proyecto 6000.6.0f1, editor local 6000.6.3f1), UGUI, TextMeshPro, C#.

**Spec:** `docs/superpowers/specs/2026-12-01-menu-scifi-design.md`

## Global Constraints
- No cambiar el HUD de gameplay (`hud`), `Competition`, cámaras, escena, música ni flujo de `ExperienceState`.
- Nombres de GameObject de botones intactos: "Modos de juego", "Classic", "Code", "Numbers", "Memory", "Sudden Death", "Continuar con <ALIAS>", "Comenzar competencia", "Continuar", "Volumen", "Menú principal", "Volver", "Siguiente ronda", "Volver a jugar", "Sound", "Pause", "Aceptar reto", "Seguir escribiendo". Texto "Main title" existe en MainMenu. Popup de sonido con exactamente 2 `Slider`.
- Fuente Orbitron (SIL OFL) en `Assets/Resources/Fonts/Orbitron.ttf` + licencia `OFL.txt`; si falta, usar LiberationSans sin error.
- Pie de controles: "Enter Seleccionar · Esc Volver".

## Review Focus
- Texto con tildes/ñ ("Menú", "Tómate", "Precisión") debe renderizar (fallback LiberationSans en Orbitron).
- Esc en Gameplay debe seguir pausando y en Paused reanudando (no duplicar con el nuevo Esc=Volver).
- Popup de sonido abierto: ↑/↓ no deben mover la selección del menú de detrás; Esc lo cierra.
- Enter en el menú no debe activar dos veces (StandaloneInputModule ya envía Submit con Enter): la navegación ↑/↓ solo mueve selección, Enter lo maneja el EventSystem.
- Botón de personaje seleccionado (CharacterSelect) debe seguir distinguiéndose aunque no tenga foco.

---

### Task 1: Tema (fuente + texturas + colores)

**Files:** Create `Assets/LastKey/Runtime/MenuTheme.cs`, `Assets/Resources/Fonts/Orbitron.ttf`, `Assets/Resources/Fonts/OFL.txt`

**Interfaces — Produces:** `static class MenuTheme { static TMP_FontAsset Display(TMP_FontAsset fallback); static Sprite Scanlines(); static Sprite Vignette(); static readonly Color Glow, Dim, Accent, Veil; }`

- [ ] Descargar Orbitron variable/Regular TTF y OFL desde `github.com/google/fonts/ofl/orbitron`.
- [ ] `Display`: `Resources.Load<Font>("Fonts/Orbitron")` → `TMP_FontAsset.CreateFontAsset(font)`, añadir `fallback` a `fallbackFontAssetTable`; cachear; devolver `fallback` si null.
- [ ] Texturas procedurales (patrón de `Gradient()`): scanlines 1×4 repetida, viñeta radial 256².

### Task 2: Componentes de menú y navegación

**Files:** Create `Assets/LastKey/Runtime/MenuFx.cs`; Modify `InterfaceFocusCue.cs`, `LastKeyGame.UI.cs` (`ActionButton`, `Backdrop`, `Header`, `NavigateInterface`)

- [ ] `MenuFx : MonoBehaviour` — desplaza UV de scanlines y aplica parpadeo sutil de alpha al título (unscaled time).
- [ ] `InterfaceFocusCue`: al seleccionar, texto `[  texto  ]` color Glow + escala 1.06; al deseleccionar, texto original color Dim. Campo `public bool Marked` para estado persistente (personaje elegido).
- [ ] `ActionButton`: mismo nombre de GameObject y firma; fondo casi transparente con raycast, texto Orbitron centrado; sonido "ui" en `OnSelect` (mover).
- [ ] `NavigateInterface`: ↑/↓ (y Tab/Shift+Tab) mueven entre selectables del contenedor activo (popup si abierto); Esc en menús invoca el botón "Volver" (o "Menú principal" / "Continuar" en Paused) si existe; Gameplay/Paused mantiene su Esc actual.

### Task 3: Re-maquetar pantallas

**Files:** Modify `LastKeyGame.UI.cs` (`Switch`, `DrawResults`, `CreateSoundPopup`, `VolumeSlider`), `LastKeyGame.cs` sólo si un helper lo requiere.

- [ ] `Backdrop()`: velo oscuro Veil + viñeta + scanlines + `MenuFx`; escena 3D visible detrás.
- [ ] Cada pantalla: título centrado Orbitron grande con glow (outline/underlay TMP), lista vertical centrada de opciones, panel enmarcado con esquineras `[ ]` laterales tipo referencia, pie de controles.
- [ ] Resultados: tabla con mismo contenido en paleta oscura.
- [ ] Popup sonido: tarjeta oscura con borde Glow, mismos 2 sliders.
- [ ] Chrome (marca LAST KEY e iconos) en blanco fuera de gameplay.

### Task 4: Verificación y commit

- [ ] `dotnet run --project Tests/LastKey.Core.Tests.csproj` → PASS.
- [ ] Unity batchmode compile (`-batchmode -quit -projectPath . -logFile -`) sin `error CS`.
- [ ] Si el proyecto abre la escena, ejecutar build/QA `--minimal-ui-qa` → `LAST_KEY_MINIMAL_INTERFACE_QA_PASS`; si faltan assets privados, documentarlo.
- [ ] Commit en rama `feature/menu-scifi`.
