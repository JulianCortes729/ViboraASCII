# Mapa de ViboraASCII

> Relevamiento del 2026-12-14. Unity 6000.5.7f1 · URP · 2D · Input System (nuevo).
> Commit de referencia: `612e394` en la rama `chore/tests-presentation`.

## Qué es el juego

El clásico juego de la víbora, dibujado **enteramente con caracteres ASCII** sobre un único
componente de texto (TextMeshPro). No hay sprites ni tilemaps: el tablero, la víbora, la
manzana, el marco, el HUD y los carteles de menú y pausa son todos glifos de una fuente
monoespaciada, coloreados con etiquetas `<color=#hex>` dentro de un solo string que se
regenera por frame. La víbora acelera a medida que come, guarda el récord en disco, suena
con clips generados por código (sin assets de audio) y tira un destello en cruz al comer.
Ganar es llenar el tablero entero.

## Cómo correrlo

1. Abrir el proyecto con Unity **6000.5.7f1**.
2. Abrir `Assets/Scenes/Game.unity` — **no** `SampleScene`, ver la deuda D1.
3. Play. `Enter` arranca la partida, flechas o WASD mueven, `Escape` pausa, `Enter`
   reinicia después de perder.

**Tests:** Window → General → Test Runner → EditMode → Run All. Hoy: **128 tests en verde**
en dos asambleas. Por línea de comandos hay que cerrar el editor primero.

**Chequeo rápido** (compilación + estilo), sin abrir Unity:

```powershell
node "C:/Users/julia/Desktop/GameDev-IA/scripts/unity-check.js" "C:/Users/julia/Documents/GitHub/ViboraASCII"
```

## Estructura

```
Assets/
  Scenes/Game.unity          la escena jugable (la única que importa)
  Scenes/SampleScene.unity   plantilla URP vacía, sin el bootstrap
  _Recovery/0.unity          basura de una recuperación de Unity
  Scripts/Core/              C# puro, sin UnityEngine: las reglas del juego
  Scripts/Infrastructure/    el mundo real: input, tiempo, disco, cableado
  Scripts/Presentation/      el dibujo y el sonido
  Settings/AsciiPalette.asset  glifos y colores
  Fonts/CASCADIAMONO SDF.asset fuente monoespaciada
  Tests/EditMode/            Vibora.Core.Tests
  Tests/EditMode/Presentation/ Vibora.Presentation.Tests
  TextMesh Pro/              tercero, no tocar
docs/mapa.md                 este archivo
```

Cinco asambleas propias, con las dependencias apuntando siempre hacia adentro:

```
Vibora.Core  ←  Vibora.Presentation  ←  Vibora.Infrastructure
     ↑                                         │
     └─────────────────────────────────────────┘
```

`Core` no referencia a nadie y **no usa UnityEngine**: por eso se testea sin abrir el editor.

## Sistemas

| Sistema | Estado | Archivos clave | Notas |
|---|---|---|---|
| Reglas de la partida | ✅ funciona | `Core/GameLoop.cs`, `Core/SnakeModel.cs` | Víbora en buffer circular; `PeekNext` decide si come **antes** de mover |
| Grilla y posiciones | ✅ funciona | `Core/GridModel.cs`, `Core/GridPos.cs` | `GridPos` es un `struct` con `IEquatable`: cero allocations al comparar |
| Estados del juego | ✅ funciona | `Core/GameStateMachine.cs`, `Core/GameState.cs` | MainMenu → Playing ↔ Paused → GameOver. Devuelve un `StateChange` y no ejecuta efectos |
| Movimiento e input | ✅ funciona | `Core/DirectionBuffer.cs`, `Infrastructure/InputSystemReader.cs` | Buffer de 2 giros: permite encadenar dos curvas en un tick |
| Metrónomo | ✅ funciona | `Infrastructure/TickDriver.cs`, `Core/TickAccumulator.cs` | Tope de 4 pasos por frame contra la espiral de la muerte |
| Velocidad | ✅ funciona | `Core/SpeedCurve.cs` | Se recalcula **desde el score**, nunca se incrementa: no se puede desincronizar |
| Manzana | ✅ funciona | `Core/FoodSpawner.cs`, `Core/IRandom.cs` | Respawn después de crecer; si no hay celda libre, se ganó |
| Récord | ✅ funciona | `Core/HighScoreTracker.cs`, `Infrastructure/JsonScoreRepository.cs` | `highscore.json` en `Application.persistentDataPath` |
| Render ASCII | ✅ funciona | `Presentation/AsciiRenderer.cs` (446 líneas) | Un solo `StringBuilder` por frame, color arrastrado entre celdas iguales. Ver D3 |
| Paleta | ✅ funciona | `Presentation/AsciiPalette.cs` + `Settings/AsciiPalette.asset` | ScriptableObject. Ver D6 |
| Carteles menú/pausa | ✅ funciona | `Presentation/OverlayText.cs` | C# puro, centrado vertical, testeado |
| Destello al comer | ✅ funciona | `Presentation/RayEffect.cs` | Onda que viaja por la fila y la columna. C# puro, recibe el `deltaTime` |
| Sonido | ✅ funciona | `Presentation/SfxPlayer.cs` | Clips sintetizados en código: comer, récord, morir |
| Cableado | ✅ funciona | `Infrastructure/GameBootstrap.cs` (243 líneas) | Composition root manual: el único que sabe quién usa a quién |
| Obstáculos / niveles | ⬜ no existe | — | — |
| Power-ups | ⬜ no existe | — | — |
| Menú de opciones | ⬜ no existe | — | `SfxPlayer` tiene `_volume` pero nadie lo expone |

**Cómo se comunican.** Inyección por constructor en todo el Core; nadie llama a
`FindObjectOfType` ni hay singletons. Las piezas de escena (`TickDriver`, `InputSystemReader`,
`AsciiRenderer`, `SfxPlayer`) entran al bootstrap por `[SerializeField]`. El único evento es
`TickDriver.Ticked`, al que `GameBootstrap` se suscribe en `OnEnable` y del que se
desuscribe en `OnDisable`. Quien dibuja ve la partida solo a través de `IBoardView`, que es
de lectura.

**El ciclo de un frame.** `Update` del bootstrap lee confirmar y pausa → `TickDriver.Update`
acumula tiempo y dispara `Ticked` las veces que corresponda → `OnTick` avanza un paso,
recalcula la velocidad, dispara sonido y destello, y marca `_needsRedraw` → `LateUpdate`
dibuja solo si hay algo nuevo **o** si el destello sigue vivo.

## Flujo de escenas

Hay una sola escena jugable y no hay transiciones: el menú y la pausa son **carteles
dibujados sobre el mismo tablero**, no escenas ni canvas aparte. `GameStateMachine` decide
qué cartel va y `OverlayText` qué línea toca en cada fila.

## Datos

- **Configuración del juego:** campos `[SerializeField]` de `GameBootstrap` en la escena
  (tamaño del tablero, largo inicial, velocidad base/incremento/techo, semilla fija para
  reproducir bugs).
- **Presentación:** `Assets/Settings/AsciiPalette.asset` — un glifo y un color por
  `CellKind` (vacío, pared, cuerpo, cabeza, manzana, muerta, HUD, rayo).
- **Guardado:** `highscore.json` en `Application.persistentDataPath`, un solo `int`.
  Tolera que no exista, que esté vacío, que sea JSON roto y que tenga un número negativo:
  en todos esos casos arranca de cero y loguea un warning. No hay guardado de partida.

## Input

Input System nuevo, con tres `InputActionReference` asignadas en el Inspector del
`InputSystemReader`: mover, confirmar y pausar. Zona muerta de 0.5 y buffer de 2 giros.
`TryToDirection` convierte el `Vector2` crudo a una de las cuatro direcciones y está
testeada aparte. **No hay input táctil**: hoy el juego se maneja solo con teclado o gamepad.

## Terceros (no tocar)

- `Assets/TextMesh Pro/` — se actualiza desde el Package Manager, no se edita.
- Paquetes de Unity (URP, Input System, Recorder, AI Assistant, Visual Scripting, etc.).

## Deudas, por riesgo

| # | Deuda | Riesgo |
|---|---|---|
| **D1** | **Build Settings contiene solo `SampleScene.unity`.** `Game.unity` no está en la lista, así que **un build hoy no incluye el juego**: se compila la plantilla URP vacía. | 🔴 Alto — rompe cualquier export |
| **D2** | `Assets/_Recovery/0.unity` es basura de una recuperación de Unity (copia de SampleScene, sin el bootstrap) y sigue versionada. | 🟡 Confunde y pesa |
| **D3** | `AsciiRenderer` (446 líneas) hace tres trabajos: armar el cuadro, escribir con color arrastrado y calcular el tamaño de fuente. Anda y es el camino caliente, pero es el archivo más difícil de tocar sin romper algo. | 🟡 Medio |
| **D4** | `Vibora.Core.Tests` testea **tres** capas: Core, `InputSystemReader` y `JsonScoreRepository`. Separarlo obliga a mover tests que funcionan: es deuda elegida, no olvido. | 🟡 Bajo |
| **D5** | `IConfirmReader` está implementado por `InputSystemReader`, pero el único consumidor (`GameBootstrap`) tiene el tipo concreto: hoy la interfaz no desacopla nada. | 🟡 Bajo |
| **D6** | Los valores por defecto de `AsciiPalette` en C# están desincronizados del `.asset`: el rayo es verde en el código y **magenta** en el asset. Cambiar el default no cambia el juego. | 🟡 Bajo, pero engaña |
| **D7** | Nada medido en un build real: los números de rendimiento salen del Editor. | ⚪ A confirmar |
| **D8** | `unity-check` marca `IRandom.cs:24` por "método `this`". Es **falso positivo**: es encadenamiento de constructores (`: this(...)`), no un método. No arreglarlo. | ⚪ Ruido |

## Qué falta para terminar

No hay GDD ni backlog dentro del repo (`docs/` estaba vacío, y el `CLAUDE.md` que los tenía
ya no está en el disco). Lo verificable contra el código:

- El bucle principal está **completo y jugable**: arrancar, mover, comer, acelerar, perder,
  ganar, récord, pausa, reinicio, sonido y efecto visual.
- Falta todo lo que agregue **variedad**: obstáculos, niveles, power-ups.
- Falta lo que haga **publicable** un build: D1, plataformas objetivo sin definir, y sin
  input táctil no hay versión móvil jugable.

## Preguntas abiertas

1. **¿`Game.unity` entra a Build Settings y `SampleScene` se borra?** Es el arreglo de D1 y
   son dos clics, pero no lo toco sin confirmar que `SampleScene` no sirve para algo.
2. **¿Se borra `Assets/_Recovery/`?**
3. **¿Qué plataformas son el objetivo?** `.gamedev/config.json` las tiene sin definir. En
   WebGL `Application.persistentDataPath` se comporta distinto (IndexedDB) y en móvil no hay
   teclado: las dos cosas afectan sistemas que hoy funcionan en PC.
4. **¿El volumen tiene que ser configurable?** `SfxPlayer._volume` existe y nadie lo mueve.
