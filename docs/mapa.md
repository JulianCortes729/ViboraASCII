# Mapa de ViboraASCII

> Actualizado el 2027-01-01, con la pantalla CRT (tarea 8 de `docs/specs/pantalla-crt.md`).
> Unity 6000.5.7f1 · URP · 2D · Input System (nuevo). Versión 1.3.
> Plataforma objetivo: **solo PC** (`.gamedev/config.json`). Web y móvil quedaron descartadas.
> Los relevamientos anteriores son del 2026-12-29, con los efectos de comer, del 2026-12-27, al cerrar los niveles, y del 2026-12-21, al cerrar los menús; el primero, del 2026-12-14 (commit `1e38e66`).

## Qué es el juego

El clásico juego de la víbora, dibujado **enteramente con caracteres ASCII** sobre un único
componente de texto (TextMeshPro). No hay sprites ni tilemaps: el tablero, la víbora, la
manzana, el marco, el HUD y los menús son glifos de una fuente monoespaciada, coloreados con
etiquetas `<color=#hex>` dentro de un solo string. Cada celda del tablero ocupa 2 caracteres
(así queda cuadrada), en un cuadro de 96×27 (tablero de 46×25 más el marco), que con Cascadia Mono
es la proporción de 16:9 y llena una pantalla de 1920×1080. La víbora acelera a medida que come, guarda el
progreso de la campaña y el volumen en disco, suena con clips generados por código (sin assets de audio) y
festeja cada manzana: anillos que se abren, el bocado que baja por el cuerpo y destellos en el contador
y en la manzana nueva. Un nivel se gana comiendo su objetivo de manzanas.
Todo se ve como en un monitor CRT de arcade: vidrio curvo, líneas de barrido, halo y un marco negro.

Al abrir el juego, el menú se **construye solo** (intro de ~4,9 s): dos víboras dibujan el
marco, un barrido pinta el piso, se abre el panel, el título se tipea con interferencia y la
víbora del título se come la manzana para revelar las opciones. Volver al menú tiene una
intro corta (720 ms). Todo se saltea con cualquier tecla.

## Cómo correrlo

1. Abrir el proyecto con Unity **6000.5.7f1**.
2. Abrir `Assets/Scenes/Game.unity`. Es la única escena y la única en Build Settings.
3. Play. Arranca con la intro y sigue al menú principal (JUGAR, OPCIONES, SALIR).

**Controles:** flechas o WASD mueven y navegan; Enter o Espacio eligen y reinician al perder;
Escape pausa y vuelve atrás; mouse en los menús (hover y click); cualquier tecla o click
saltea la intro (Alt, Win y Alt+Tab no). En el build, Alt+Enter alterna entre ventana y
pantalla completa, y la ventana se puede estirar y maximizar.

**Tests:** Window → General → Test Runner → EditMode → Run All. Hoy: **1257 tests en verde**
en dos asambleas. Por línea de comandos hay que cerrar el editor primero.

**Chequeo rápido** (compilación + estilo), sin abrir Unity:

```powershell
node "C:/Users/julia/Desktop/GameDev-IA/scripts/unity-check.js" "C:/Users/julia/Documents/GitHub/ViboraASCII"
```

**Build de Windows:** `builds/windows/ViboraASCII.exe` (release, 103 MB). Hay un Development
Build en `builds/windows-dev/` para conectar el Profiler. `builds/` no va al repositorio.

## Estructura

```
Assets/
  Scenes/Game.unity              la única escena, y la única en Build Settings
  Scripts/Core/                  C# puro, sin UnityEngine: las reglas del juego
  Scripts/Core/Levels/           mapa de texto de un nivel (parser), LevelDefinition y validador
  Scripts/Core/Menus/            MenuFlow (qué pantalla, qué ítem) y MenuScreen
  Scripts/Core/Settings/         SfxVolume y el puerto ISettingsRepository
  Scripts/Infrastructure/        el mundo real: input, tiempo, disco, cableado
  Scripts/Editor/                solo editor: el Inspector de los niveles (LevelAssetEditor)
  Scripts/Presentation/          el dibujo (canvas, capas, serializador) y el sonido
  Scripts/Presentation/Menu/     el menú: director, capa, posiciones, intro y animaciones
  Levels/                        los 8 LevelAsset y LevelCatalog.asset (el orden de juego)
  Settings/AsciiPalette.asset    glifos y colores
  Settings/MenuConfig.asset      tiempos y ritmo de los menús
  Settings/CrtScreen.mat         los ajustes de la pantalla CRT (Inspector del material)
  Shaders/CrtScreen.shader       el efecto CRT, a pantalla completa
  Fonts/CASCADIAMONO SDF.asset   fuente monoespaciada (rangos 32-126 y 160-255, con tildes)
  Tests/EditMode/                Vibora.Core.Tests
  Tests/EditMode/Presentation/   Vibora.Presentation.Tests (con el golden del renderer viejo)
  TextMesh Pro/                  tercero, no tocar
docs/mapa.md                     este archivo
docs/bugs.md                     registro de bugs
docs/specs/sistema-de-menus.md   la spec de los menús, con el registro de cada tarea
docs/specs/sistema-de-niveles.md la spec de los niveles, con el registro de cada tarea
docs/specs/recoleccion-de-manzanas.md la spec de los efectos de comer, con el registro de cada tarea
docs/specs/pantalla-crt.md       la spec de la pantalla CRT, con el registro de cada tarea
docs/tecnica/                    documentación técnica: abrir `index.html`. Se regenera a mano (ver su `README.md`)
```

Seis asambleas propias: las tres del juego, las dos de tests y `Vibora.Editor`, que solo existe en el
editor y referencia a las tres del juego. Las dependencias apuntan siempre hacia adentro:

```
Vibora.Core  ←  Vibora.Presentation  ←  Vibora.Infrastructure
     ↑                                         │
     └─────────────────────────────────────────┘
```

`Core` no referencia a nadie y **no usa UnityEngine**: por eso se testea sin abrir el editor.
La lógica con tiempos de Presentation (`IntroTimeline`, `PanelTransition`, `RayEffect`,
`EatEffect`, `LevelTransition`, `MenuDirector`) también es C# puro: recibe el `deltaTime` por parámetro.

## Sistemas

| Sistema | Estado | Archivos clave | Notas |
|---|---|---|---|
| Reglas de la partida | ✅ funciona | `Core/GameLoop.cs`, `Core/SnakeModel.cs` | Víbora en buffer circular; `PeekNext` decide si come **antes** de mover |
| Grilla y posiciones | ✅ funciona | `Core/GridModel.cs`, `Core/GridPos.cs` | `GridPos` es un `struct` con `IEquatable`: cero allocations al comparar |
| Estados de la sesión | ✅ funciona | `Core/GameStateMachine.cs`, `Core/GameState.cs` | MainMenu → Playing ↔ Paused → GameOver, más LevelCompleted y CampaignCompleted. Devuelve un `StateChange` y no ejecuta efectos |
| Flujo de menús | ✅ funciona | `Core/Menus/MenuFlow.cs` | Pantalla, ítem elegido y qué pasa con cada tecla. Aparte de `GameStateMachine`, que solo sumó métodos |
| Director de menús | ✅ funciona | `Presentation/Menu/MenuDirector.cs` | Entra un `MenuInputFrame` y el tiempo, sale un `MenuStep` (comando, sonido, redibujo). Feedback, bloqueos y la intro |
| Intro | ✅ funciona | `Presentation/Menu/IntroTimeline.cs`, `AsciiNoise.cs` | Completa y corta: la misma máquina con dos calendarios. Reloj de 40 ms (25 redibujos/s como mucho) |
| Animaciones del panel | ✅ funciona | `Presentation/Menu/PanelTransition.cs`, `MenuLayout.PanelFrameAt` | Abrir, cerrar y cambiar de pantalla |
| Gracia al continuar | ✅ funciona | `Presentation/Menu/ResumeGrace.cs` | 300 ms quieta con la cabeza parpadeando antes del primer tick |
| Posiciones del menú | ✅ funciona | `Presentation/Menu/MenuLayout.cs` | Única fuente para el dibujo y para el mouse. Reemplazó a `OverlayText` (borrado) |
| Movimiento e input | ✅ funciona | `Core/DirectionBuffer.cs`, `Infrastructure/InputSystemReader.cs` | Buffer de 2 giros. Modo juego / modo menú: cambiar de modo descarta lo pendiente |
| Mouse | ✅ funciona | `Presentation/TmpGridGeometry.cs`, `AsciiGridGeometry.cs`, `CrtCurvature.cs` | Del píxel a la fila y columna del cuadro, midiendo lo que dibujó TMP. Antes corrige la curva y el margen de la pantalla CRT (`AsciiRenderer.ToImagePoint`) |
| Metrónomo | ✅ funciona | `Infrastructure/TickDriver.cs`, `Core/TickAccumulator.cs` | Tope de 4 pasos por frame contra la espiral de la muerte |
| Velocidad | ✅ funciona | `Core/SpeedCurve.cs` | Se recalcula **desde el score**, nunca se incrementa |
| Manzana | ✅ funciona | `Core/FoodSpawner.cs`, `Core/IRandom.cs` | Al azar entre las celdas transitables libres; la primera, en el `0` del mapa. Comer la del objetivo gana el nivel sin hacer aparecer otra |
| Volumen | ✅ funciona | `Core/Settings/SfxVolume.cs`, `Infrastructure/JsonSettingsRepository.cs` | 0 a 10 con curva, en `settings.json` (aparte del récord) |
| Render ASCII | ✅ funciona | `Presentation/AsciiFrame.cs`, `AsciiCanvas.cs`, `BoardLayer.cs`, `Menu/MenuLayer.cs`, `AsciiSerializer.cs`, `AsciiRenderer.cs` | Canvas de glifos y colores → capas → un solo `SetText`. D3 resuelta |
| Pantalla CRT | ✅ funciona | `Shaders/CrtScreen.shader`, `Settings/CrtScreen.mat`, el pase en `Settings/Renderer2D.asset` | Un solo pase a pantalla completa (Full Screen Pass de URP) sobre la imagen ya dibujada: curvatura, líneas, bordes, halo, aberración, ruido, flicker, margen, brillo y tono. Cada efecto tiene su casilla y todo se apaga con `Efecto CRT`. Necesita el Canvas en Screen Space - Camera y el HDR prendido: ver D16 |
| Paleta | ✅ funciona | `Presentation/AsciiPalette.cs` + `Settings/AsciiPalette.asset` | ScriptableObject. Ver D6 |
| Tiempos de los menús | ✅ funciona | `Presentation/Menu/MenuConfig.cs` + `Settings/MenuConfig.asset` | En ms; llegan en segundos a `MenuTimings`. "Ritmo de las animaciones" (120 %) las escala todas |
| Rayo | ✅ funciona | `Presentation/RayEffect.cs` | El de los menús (confirmar, intro). C# puro. El de comer ya no se usa en el juego: ver D15 |
| Efectos de comer | ✅ funciona | `Presentation/EatEffect.cs`, `EatEffectLayer.cs` | Anillos en la celda comida, bocado que baja por el cuerpo, cabeza roja, contador entre corchetes y anillo sobre la manzana nueva. `EatEffect` (C# puro) da fuerzas de 0 a 1 y la capa las pinta con los degradés de la paleta (`AsciiPalette.Shade`). El bocado descuenta el paso de la víbora con `TickDriver.StepProgress`. Siguen en la pausa y se apagan al reintentar, cambiar de nivel, celebrar o volver al menú |
| Sonido | ✅ funciona | `Presentation/SfxPlayer.cs`, `Menu/MenuSound.cs` | Clips sintetizados en código: partida, menús, intro y transiciones de nivel (arpegios de completado y del final, `SfxArpeggio`) |
| Cableado | ✅ funciona | `Infrastructure/GameBootstrap.cs` (745 líneas) | Composition root manual: el único que sabe quién usa a quién |
| Niveles | ✅ funciona | `Core/Levels/` (parser, validador, `LevelDefinition`), `Infrastructure/LevelAsset.cs`, `LevelCatalog.cs` | 8 niveles con forma propia, centrados en el cuadro de 96×27; máscara de transitables en `GridModel`. Reemplazan al modo clásico |
| Progreso | ✅ funciona | `Core/Levels/LevelProgression.cs`, `Infrastructure/JsonProgressRepository.cs` | El nivel más lejano y si se completó la campaña, en `progress.json`. Se guarda al completar, antes de festejar |
| Transiciones de nivel | ✅ funciona | `Presentation/Menu/LevelTransition.cs`, `LevelTransitionLayer.cs` | Celebración (ola), barrido diagonal entre niveles y final. Reloj de 40 ms, se saltean con Enter, Espacio o click |
| Inspector de niveles | ✅ funciona | `Editor/LevelAssetEditor.cs` (asmdef `Vibora.Editor`) | El mapa con la fuente del juego y lo que dice el validador. Solo editor |
| Obstáculos | ⬜ no existe | — | Puntos de extensión en la spec de niveles |
| Power-ups | ⬜ no existe | — | — |

**Cómo se comunican.** Inyección por constructor; nadie llama a `FindObjectOfType` ni hay
singletons. Las piezas de escena (`TickDriver`, `InputSystemReader`, `AsciiRenderer`,
`SfxPlayer`, `MenuConfig`) entran al bootstrap por `[SerializeField]`. **No hay eventos C#
entre sistemas:** cada transición devuelve un enum que nombra el efecto (`StateChange`,
`MenuCommand`, `GraceChange`, `PanelChange`) y `GameBootstrap` lo aplica en un solo lugar
(`Apply`, `ApplyMenu`). El único evento es `TickDriver.Ticked`, con suscripción en `OnEnable`
y baja en `OnDisable`. Quien dibuja ve la partida por `IBoardView` y el menú por `IMenuView`
(e `IIntroView`), de solo lectura.

**El ciclo de un frame.** `Update` del bootstrap lee el puntero una vez y rutea según la sesión:
jugando, solo la pausa y la gracia; en el fin de partida, Enter reinicia y Escape vuelve al menú;
con un menú abierto, todo va al `MenuDirector`, que devuelve un `MenuStep`. `TickDriver.Update`
dispara `Ticked` si la partida corre. `LateUpdate` dibuja **solo si hay algo nuevo o un efecto
vivo** (dirty flag), porque cada `SetText` es caro.

## Flujo de pantallas

Una sola escena. Los menús son un **panel dibujado sobre el mismo cuadro**, no escenas ni canvas
aparte. `GameStateMachine` lleva la sesión y `MenuFlow` la pantalla del menú:

```
Abrir el juego → intro completa → Menú principal ─JUGAR→ Partida ─Escape→ Pausa
                                     ↑   │ OPCIONES ↔ Opciones          │ CONTINUAR → gracia → Partida
                                     │   └ SALIR → víbora muerta → cerrar │ REINICIAR / VOLVER AL MENÚ → cartel de abandonar
                                     └──── intro corta ←── SÍ, IR AL MENÚ ┘
                                     └──── intro corta ←── Escape en el fin de partida
```

Con la pausa (y sus Opciones y el cartel) la partida congelada se ve detrás del panel. En el
menú principal solo hay marco y piso. La spec tiene las tablas de cada pantalla.

## Datos

- **Configuración del juego:** campos `[SerializeField]` de `GameBootstrap` en la escena
  (el catálogo de niveles, semilla fija, volumen por defecto y su curva).
- **Niveles:** `Assets/Levels/` — un `LevelAsset` por nivel (mapa en texto, objetivo, largo,
  dirección y velocidad) y `LevelCatalog.asset` con el orden. Solo se agregan al final. JUGAR
  arranca el primero (EL PATIO) sin progreso; con progreso pregunta CONTINUAR · NIVEL n o DESDE
  EL NIVEL 1 (`MenuScreen.PlayChoice`). Al ganar, la celebración (`LevelTransition` y
  `LevelTransitionLayer`) abre el cartel; SEGUIR y JUGAR entran al nivel con un barrido diagonal.
- **Menús:** `Assets/Settings/MenuConfig.asset` — todos los tiempos en milisegundos (también los de los efectos de comer y
  los radios de sus anillos), más el ritmo general de las animaciones.
- **Presentación:** `Assets/Settings/AsciiPalette.asset` — un glifo y un color por `CellKind`.
- **Guardado** en `Application.persistentDataPath` (en Windows,
  `%USERPROFILE%/AppData/LocalLow/JGameDev/ViboraASCII`; el editor y el build comparten la carpeta):
  - `highscore.json`: un `int` del modo clásico. **Sin uso desde el 2026-12-26** y sin código desde el 2026-12-28: el juego no lo lee, no lo escribe y no lo borra.
  - `settings.json`: el volumen de efectos. Separado para que uno roto no arrastre al otro.
  - `progress.json`: el avance de la campaña, `{"version":1,"highest":3,"completed":false}`
    (`JsonProgressRepository`; lo recorta `LevelProgression`). El juego lo usa desde la tarea 10
    de la spec de niveles.
  - No hay guardado de partida.

## Input

Input System nuevo, con `InputActionReference` asignadas en el Inspector del
`InputSystemReader`: mover y pausar (Player), y confirmar, navegar, cancelar, saltear, puntero
y click (UI). Zona muerta de 0.5 y buffer de 2 giros. El lector tiene modo juego y modo menú;
cambiar de modo descarta lo pendiente, así las flechas de la pausa no giran la víbora al
continuar. Saltear filtra Alt, Win y cualquier tecla con Alt apretado (`IsSkipKey`).

## Rendimiento medido en build (2026-12-20 y 21)

Development Build de Windows a 120 cuadros por segundo, con el Profiler del editor conectado:

- **Menú quieto:** 0 redibujos y **0 B de GC por cuadro** (criterio 21 de la spec ✅).
- **Nuestro código:** `BuildFrame` reservó menos de 1 KB en toda la intro (la compilación JIT
  de los primeros cuadros); después, 0 B.
- **Intro:** entre 16 y 23 redibujos por segundo (tope del reloj: 25).
- **TextMesh Pro:** las reservas grandes no son de `SetText` sino de TMP armando la malla después
  (`TMP.SetArraySizes`). TMP dimensiona `characterInfo` (376 bytes por elemento) por el largo del
  texto **con etiquetas**, y lo rehace entero cada vez que ese largo pasa su récord.
  `AsciiRenderer.ReserveCharacters` lo reserva una vez al cargar: 9.072 elementos, 3,3 MB,
  con el cuadro de 84×27 de entonces (hoy son 10.368, ver "Niveles"). En 4,7 s de intro, la basura bajó de **19,4 MB a 1,1 MB** y las reservas de más de 100 KB, de 16 a 1.
- **Largo del texto:** menú quieto 3.099, intro 4.387, víbora de 100 enredada 5.744, de 200 7.768,
  de 300 8.757. Si algún cuadro pasa la reserva, TMP agranda el arreglo como antes.
- El dato anterior ("`SetText` aloca ~10 KB por llamada") era del Editor y no vale para el build.

### Niveles (2026-12-27)

- **Reserva de TMP:** con el cuadro de 96×27 son **10.368** elementos (4 por carácter). El largo del
  texto se midió con el mismo `Compose` del juego (da lo mismo en el editor que en el build), en el
  peor caso de cada nivel: una víbora del largo máximo del nivel (inicial + objetivo) en damero, que
  cambia de color en cada celda, con el rayo, la ola, la onda del final, el cartel, el barrido a
  mitad y la pausa. El más denso es **DOS SALAS durante el barrido: 5.654** (el 55 % de la reserva);
  los demás, de 4.251 (LA ESCUADRA) a 5.102 (LA FORTALEZA). Pasado por un TMP real con la reserva,
  el arreglo no se rehízo en ningún cuadro.
- **Nuestro código:** `Compose` no reserva memoria con un nivel en L, en la celebración, el final ni
  el barrido (`AsciiFrameTests`, criterio 13).
- **Builds del 2026-12-27:** release en `builds/windows/` (105 MB) y Development en
  `builds/windows-dev/` (172 MB), sin errores ni avisos. `Vibora.Editor` no entra en el build.
- **GC en el Development Build (2026-12-28, criterio 26 ✅):** captura de 2000 cuadros a 120 por
  segundo que cubre el final de LA CELDA, el barrido a DOS SALAS (el momento más denso) y una partida
  ahí. **1995 cuadros con 0 B.** Los otros 5 son eventos, no cuadros de juego: completar el nivel
  (2,8 KB, casi todo el `Debug.Log` con su stack trace), cambiar de nivel (6 KB: el `GameLoop` y el
  fondo del nivel nuevo), TMP una vez (3 KB en `GenerateText`), la compilación JIT de un camino de
  `BuildFrame` (228 B) y cerrar el juego (8,6 KB). `TMP.SetArraySizes` corre con 0 B: la reserva
  alcanza.

### Efectos de comer (2026-12-29)

- **Largo del texto:** el cuadro más largo fue de **5.056** caracteres de los 10.368 reservados, simulando
  EL PATIO (9 comidas) y LA CELDA (18) a 60 cuadros por segundo con los assets reales.
- **Costo por cuadro, en el editor:** unos 0,1 ms de `Compose` y 3,5 ms de TMP. Mientras hay un efecto vivo
  se redibuja en todos los cuadros.
- **Nuestro código:** `Compose` no reserva memoria con los efectos vivos en un nivel en L (test unitario).
- **Development Build del 2026-12-29** en `builds/windows-dev/` (170 MB), sin errores ni avisos.
- **GC en el Development Build (criterio 17 ✅):** captura de 2000 cuadros a 120 por segundo, con tres
  comidas en unos 10 segundos (sin superponerse) y la pausa abierta durante la tercera. **1996 cuadros con
  0 B**, incluidos todos los de juego. Los otros 4 son del menú: TMP al abrir la pausa (1,5 KB) y al cambiar
  de pantalla (3 KB), la compilación JIT de un camino de `BuildFrame` (228 B) y cerrar el juego (2,5 KB).
- **Costo en el build:** cada comida redibuja 88 cuadros seguidos (733 ms). Por cuadro, 0,2 ms de `BuildFrame`
  y 4 ms de TMP, sobre 8,3 ms disponibles. El cuadro más largo de esos tramos fue de 9,9 ms.

### Pantalla CRT (2027-01-01)

Development Build a 2560×1377 (ventana maximizada, 1,7 veces los píxeles de 1080p) en una RTX 3050, leyendo los
contadores del motor con un medidor temporal que ya no está en el proyecto:

- **GPU:** el cuadro entero tarda 0,84 ms a 120 cuadros por segundo (máximo 0,88). Sin límite de cuadros, 0,80 ms con el
  efecto y 0,20 sin el pase: el efecto cuesta **unos 0,6 ms** (1,0 en el 5 % de cuadros más lentos). A 1080p es menos.
- **Menú quieto:** 0 redibujos en 720 cuadros, aunque el ruido y el flicker se mueven: los hace el shader, no TMP.
  719 cuadros con 0 B de GC; el otro reservó 48 B, sin identificar.
- **Partida:** 1078 cuadros con **0 B de GC** (9 segundos moviéndose y girando, sin comer).
- **Build:** 170 MB, sin errores.

## Terceros (no tocar)

- `Assets/TextMesh Pro/` — se actualiza desde el Package Manager, no se edita.
- Paquetes de Unity (URP, Input System, Recorder, AI Assistant, Visual Scripting, etc.).

## Deudas, por riesgo

| # | Deuda | Riesgo |
|---|---|---|
| ~~D1~~ | ~~Build Settings no incluía el juego.~~ **Resuelta en `8e2abcb`.** | ✅ |
| ~~D2~~ | ~~Escena de recuperación versionada.~~ **Borrada en `8e2abcb`.** | ✅ |
| ~~D3~~ | ~~`AsciiRenderer` hacía tres trabajos.~~ **Resuelta en la spec de menús (tareas 5 a 10):** el cuadro se arma en `AsciiCanvas` con capas (`BoardLayer`, `MenuLayer`) y lo escribe `AsciiSerializer`; el renderer solo ajusta la fuente, mide y llama a `SetText`. El golden del renderer viejo controla que la partida se vea igual. | ✅ |
| ~~D10~~ | ~~TMP reservaba ~1,5 MB cada vez que el texto pasaba su largo récord.~~ **Resuelta el 2026-12-21** con `AsciiRenderer.ReserveCharacters` (ver "Rendimiento medido en build"). | ✅ |
| ~~D11~~ | **No es deuda (decisión del 2026-12-21).** Fuera de la intro, el rayo de los menús se redibuja en cada cuadro, durante medio segundo, para que se vea fluido. No genera basura. | ✅ |
| **D4** | `Vibora.Core.Tests` testea **tres** capas: Core, `InputSystemReader` y los repositorios JSON. Separarlo obliga a mover tests que funcionan: es deuda elegida, no olvido. | 🟡 Bajo |
| **D5** | `IConfirmReader` está implementado por `InputSystemReader`, pero el único consumidor (`GameBootstrap`) tiene el tipo concreto: la interfaz no desacopla nada. | 🟡 Bajo |
| **D6** | Los valores por defecto de `AsciiPalette` en C# están desincronizados del `.asset`: el rayo es verde en el código y **magenta** en el asset. Cambiar el default no cambia el juego. | 🟡 Bajo, pero engaña |
| ~~D7~~ | ~~Nada medido en un build real.~~ **Medido el 2026-12-20:** ver "Rendimiento medido en build". | ✅ |
| **D8** | `unity-check` marca "método `this`" en `IRandom.cs:24`, `MenuInputFrame.cs:17` y `RayEffect.cs:42`. Es **falso positivo**: es encadenamiento de constructores (`: this(...)`), no un método. No arreglarlo. | ⚪ Ruido |
| ~~D13~~ | ~~El código del récord quedó sin uso.~~ **Borrado el 2026-12-28:** `HighScoreTracker`, `IScoreRepository`, `JsonScoreRepository`, el sonido del récord de `SfxPlayer` y sus 19 tests. | ✅ |
| **D14** | `LevelAssetEditor` no tiene tests unitarios: haría falta que un asmdef de tests referencie `Vibora.Editor`. Se comprobó por MCP con los 8 niveles y uno roto. | ⚪ Bajo |
| **D15** | El rayo de comer de `BoardLayer` (`TriggerRay`, `AdvanceRay`, `HasActiveRay`) no se usa en el juego desde el 2026-12-29. Queda porque el golden del renderer viejo lo dispara y no se regenera: es deuda elegida. Se borra el día que se decida regenerarlo. | ⚪ Bajo |
| **D16** | El efecto CRT depende de que el HDR esté prendido en la cámara y en `UniversalRP.asset`: por eso URP crea la textura intermedia que lee el pase. El Renderer 2D ignora `requiresIntermediateTexture`. Si alguien apaga el HDR para ahorrar, el efecto se rompe. | 🟡 Bajo, pero engaña |
| **D12** | `runInBackground` está apagado en Player Settings: sin el foco, el juego entero se congela (no solo la partida). Coincide con no pausar por Alt+Tab, pero al volver la partida sigue sin aviso. | ⚪ A decidir si molesta |
| ~~D9~~ | **No aplica: web descartada.** En web el récord no se persistiría sin sincronizar `persistentDataPath` (`autoSyncPersistentDataPath` o `JS_FileSystem_Sync()`). Se deja anotado por si web vuelve. | ⚪ No aplica |

## Qué falta para terminar

No hay GDD; las features viven en `docs/specs/`. Lo verificable contra el código:

- El bucle principal está **completo y jugable**, con menú principal, pausa, opciones de volumen,
  cartel de abandonar, intro y transiciones.
- El build de **PC** compila sin errores ni avisos y pasó el playtest (Salir, volumen entre sesiones,
  intro, ventana y pantalla completa).
- **Campaña de 8 niveles** con forma propia, objetivo de manzanas, progreso guardado, JUGAR con
  CONTINUAR o DESDE EL NIVEL 1, celebración, barrido entre niveles y final.
- Falta lo que la spec de niveles dejó fuera de alcance: obstáculos, enemigos, tipos de manzana,
  selección de niveles y música.
- La pantalla CRT está en la rama `feat/pantalla-crt`, sin versión propia todavía. Falta su opción en OPCIONES, que la spec dejó para más adelante.
- Versión del juego: `1.3` en Player Settings, con los efectos de comer (la `1.1` fue la de los menús y la `1.2`, la de los niveles).

## Preguntas abiertas

Ninguna.
