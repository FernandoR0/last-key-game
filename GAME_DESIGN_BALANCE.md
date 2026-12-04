# LAST KEY · Diseño y balance competitivo

El trabajo del Desarrollador 2 cubre las reglas de juego, Danger, los desafíos NULL y ECHO, los bancos de mecanografía y la dificultad de las cinco rondas. La comparación toma como referencia `4f38e15`, con los recursos de reglas y contenido de cada versión.

## Cambios

| Mecánica | Versión de referencia | Rama de trabajo |
| --- | --- | --- |
| NULL · Precision Protocol | La ausencia de errores bastaba para cobrar 75 puntos. | Exige 12 aciertos dentro de la ventana, cero errores y seguir en juego. El HUD muestra el requisito, los puntos y la penalización activa. |
| NULL · Speed Check y Clean Streak | 30 WPM en 12 s o 25 aciertos consecutivos. | Se conservaron los objetivos. Las pruebas comprueban el umbral, el reinicio de la racha y una sola entrega por directiva. |
| Danger | +8 por error, −0,35 por acierto. Sudden Death ×4 y Precision ×2, acumulables hasta +64. | +6 por error, −0,95 por acierto. Sudden Death ×3 y Precision ×2. Si coinciden se aplica el mayor, +18. Danger se limita a 0–100. |
| Eliminación | A 100 Danger, con regreso en la ronda siguiente. | Se conserva el corte en 100 y el regreso con Danger en cero. Se comprobó que después de la eliminación cesa la puntuación. |
| ECHO | +150 puntos, −15 Danger al ganar y +15 al fallar. 8 s para aceptar y 12 s para escribir. Memory podía bloquear la entrada u ocultar el código. | +80 puntos, −18 Danger al ganar y +12 al fallar. Hasta 8 s para aceptar y 14 s para escribir. Se reserva el tiempo completo del intento. El código es visible en Memory y la revelación pendiente de la frase continúa al resolverlo. |
| Bancos | Classic 32, Code 54, Numbers 60 y Memory reutilizaba Classic. Un respaldo de texto para todos los modos. | Classic 42, Code 66, Numbers 70, Memory 12 propios. Sudden Death comparte Classic y tiene su propio respaldo. Cada banco se consume sin duplicados antes de pasar al respaldo de su modo. |
| Chaos | No existía. | Cinco rondas con un modificador distinto por ronda. Sobrecarga multiplica ×2 el Danger por error; Prisa reduce la ronda al 75 %; Tormenta ECHO adelanta la oferta al 30 % y eleva la recompensa ×1,5; Lastre reduce a la mitad la recuperación por acierto. El HUD muestra el efecto activo. |
| Dificultad | Bots fijos a 29, 36 y 43 WPM, con 90 %, 94 % y 96 % de precisión. La selección empezaba en las frases cortas cada ronda. | Bases de 27, 33 y 42 WPM y precisiones de 88 %, 92 % y 96 %. Progresan de −15 % a +15 % de velocidad y de −2 a +2 puntos porcentuales de precisión. Los cuatro participantes arrancan con el mismo texto, en una banda de longitud que sube en cada ronda. |
| Puntuación | 8 puntos por palabra, multiplicador hasta ×4 con escalones de 20 y posibilidad de cobrar una palabra tras un error. | 5 puntos por palabra completa sin errores y multiplicador hasta ×3 con escalones de 24. El acumulado de las cinco rondas determina la clasificación y conserva los empates. |

## Justificación y resultados

La reducción de Danger protege ritmos lentos en Classic y conserva el riesgo de Sudden Death. El ensayo de Danger distribuyó los errores de forma regular, aplicó Precision entre el 20 % y el 40 % de los intentos y registró la primera eliminación.

| Perfil simulado | Classic, antes → después | Sudden Death, antes → después |
| --- | --- | --- |
| 120 intentos y 80 % de precisión | Intento 46 → sobrevive | Intento 16 → 31 |
| 175 intentos y 90 % de precisión | Intento 151 → sobrevive | Intento 31 → 91 |
| 225 intentos y 97 % de precisión | Sobrevive → sobrevive | Intento 67 → sobrevive |

ECHO permite recuperar presión y sigue siendo opcional. Un error se puede corregir si queda tiempo. El caso de prueba en Memory verifica que el reloj de revelación se reanuda y que los bots también pueden escribir el código. El plazo de 14 s permite completar los 16 caracteres a 24 WPM incluso con algunos errores. Durante el balance final, la recompensa bajó de los 100 puntos del rediseño inicial a 80 porque NULL y ECHO representaban hasta el 52,4 % de los puntos del perfil principiante en Memory. Con 80 puntos, la proporción bajó al 46,8 %. El menor bono por palabra reduce la ventaja de los textos con muchas palabras o grupos cortos.

La simulación de partidas usa 30 semillas por combinación de modo y perfil, con cinco rondas por partida. El jugador simulado acepta ECHO cuando tiene menos de 50 Danger y distribuye los errores regularmente. Cada celda de eliminaciones tiene un máximo de 150. El perfil principiante jugó a 24 WPM/80 %, el intermedio a 35 WPM/90 % y el avanzado a 48 WPM/97 %.

| Modo | Eliminaciones principiante, antes → después | Eliminaciones intermedio, antes → después | Victorias avanzado, antes → después, de 30 |
| --- | --- | --- | --- |
| Classic | 150 → 0 | 60 → 0 | 24 → 20 |
| Code | 150 → 0 | 60 → 0 | 26 → 24 |
| Numbers | 150 → 0 | 60 → 0 | 21 → 16 |
| Memory | 150 → 0 | 0 → 0 | 20 → 12 |
| Sudden Death | 150 → 150 | 150 → 150 | 16 → 26 |

El perfil avanzado también pasó de 150 a 0 eliminaciones en Sudden Death. Los perfiles principiante e intermedio no ganaron partidas en estas semillas. La progresión reduce eliminaciones en los modos estándar, pero los resultados del perfil intermedio indican que sigue habiendo margen para ajustar la diferencia de puntuación frente al bot principal. El 46,8 % de bonificaciones en Memory también merece observarse con jugadores reales. Las semillas comparan implementaciones bajo un patrón de entrada controlado y no sustituyen una prueba de jugabilidad con personas.

## Verificación

| Etapa | Comprobaciones de .NET aprobadas |
| --- | ---: |
| Referencia | 22 |
| NULL | 36 |
| Danger | 48 |
| ECHO | 57 |
| Contenido | 78 |
| Dificultad y puntuación | 166 |

```sh
dotnet run --project Tests/LastKey.Core.Tests.csproj
dotnet run --project Tests/LastKey.Core.Tests.csproj -- --simulate-balance
```

La prueba integral cubre cinco rondas en cada modo y comprueba apertura, reinicio, distintos niveles de bots, acumulados y ganadores. Las comprobaciones de caracteres se contrastaron con el conjunto aceptado por el teclado visual. La ejecución de CoreQa y PolishQa en el Editor se detuvo durante la inicialización de la licencia y quedó sin resultados. La prueba interactiva de Windows y WebGL queda pendiente. En este equipo faltan los recursos privados de ActorCore y Mixamo indicados en la guía del repositorio.
