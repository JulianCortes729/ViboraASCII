---
id: inicio
tipo: seccion
orden: 1
titulo: Visión general
palabras: qué es resumen introducción objetivo jugabilidad tecnologías controles
resumen: El juego de la víbora, dibujado solo con caracteres de texto, en una campaña de ocho niveles.
---
## Qué es

ViboraASCII es el juego clásico de la víbora para PC. {C} No usa sprites ni tilemaps: el tablero, la víbora, la manzana y los menús son letras de una fuente monoespaciada dentro de **un solo texto** de TextMesh Pro, de {{AsciiFrame.GameColumns|96 columnas}} por {{AsciiFrame.GameRows|27 filas}}. Cada celda del tablero ocupa {{BoardLayer.CharsPerCell|dos caracteres}} para verse cuadrada.

::auto ficha

## Cómo se juega

- La víbora avanza sola. El jugador solo elige el giro.
- Comer una manzana la hace crecer una celda, suma un punto y puede acelerar el paso.
- Chocar contra una pared o contra el propio cuerpo termina la partida. Enter reintenta el mismo nivel.
- Llegar al objetivo de manzanas gana el nivel. Son ocho, cada uno con su forma, su objetivo y su velocidad.
- El avance de la campaña y el volumen se guardan en disco. La partida a medio jugar no se guarda.

Los detalles exactos de cada regla están en [[partida]] y [[niveles]].

## Lo que no hay

{C} El juego no tiene enemigos, obstáculos móviles, tipos de manzana, inventario, combate, cámara con lógica propia, física de Unity, música ni selección libre de niveles. Tampoco niveles generados al azar: los ocho mapas están dibujados a mano. Si buscás esos sistemas acá, no falta su página: no existen.

## La arquitectura en una imagen

El código se reparte en tres capas. Las dependencias van en un solo sentido, y el compilador lo hace cumplir porque cada capa es una asamblea distinta.

::grafo Las tres capas y lo que hay afuera
nodo unity | 0 | 0 | Unity | tiempo, teclado, disco |  | externo
nodo infra | 1 | 0 | Infrastructure | conecta todo | GameBootstrap
nodo pres | 1 | 1 | Presentation | dibujo, menús y sonido | AsciiRenderer
nodo core | 1 | 2 | Core | reglas, C# puro | GameLoop
nodo tmp | 0 | 1 | TextMesh Pro y audio | pantalla y parlantes |  | externo
unity -> infra | cuadros y teclas
infra -> pres | crea y dibuja
infra -> core | crea y avanza |  | -105
pres -> core | solo lee
pres -> tmp | un texto por cuadro
::fin

- **Core** tiene las reglas. No conoce Unity: {{archivo:Assets/Scripts/Core/Vibora.Core.asmdef#noEngineReferences|su asamblea lo prohíbe}}.
- **Presentation** convierte el estado en letras, colores y sonidos.
- **Infrastructure** habla con el mundo real (teclado, reloj, disco) y une las piezas en {{GameBootstrap}}.

## Por dónde seguir

| Si querés… | Andá a |
|---|---|
| Entender cómo encajan las piezas | [[arquitectura]] |
| Ver qué pasa en un paso del juego | [[flujo-paso]] |
| Agregar un nivel | [[mantenimiento#agregar-un-nivel]] |
| Saber qué se rompe si tocás una clase | [[impacto]] |
| Encontrar un archivo | [[mapa]] |

## Cómo leer las etiquetas

- {C} se comprobó leyendo el código o los assets.
- {D} lo dice la documentación del proyecto (`docs/mapa.md`, `docs/specs/`) y acá no se volvió a medir.
- {I} es una conclusión razonada que el código no dice.
- {R} es una sugerencia. No existe hoy.

Los números de línea se recalculan en cada actualización. Lo que aparece marcado como «Generado del código» no lo escribió nadie a mano.

---
id: mapa
tipo: seccion
orden: 2
titulo: Mapa del proyecto
palabras: carpetas archivos estructura explorador directorios
resumen: Todos los archivos propios, con qué hace cada uno y con quién se relaciona.
---
::auto montar mapa

---
id: arquitectura
tipo: seccion
orden: 3
titulo: Arquitectura
palabras: capas componentes relaciones responsabilidades comunicación asambleas diagrama
resumen: Quién hace qué, quién conoce a quién y por qué está separado así.
---
## Mapa de sistemas

Elegí un sistema para ver qué hace, qué usa y quién lo usa. Las flechas no están dibujadas a mano: salen de las menciones reales entre clases.

::auto montar arquitectura

## Las capas

::auto asambleas

{C} Que Core no use Unity tiene una consecuencia práctica: una partida entera se puede simular en un test con teclas y azar de mentira. Que Presentation no conozca a Infrastructure significa que el dibujo no sabe de dónde salen el tiempo ni las teclas.

## Cómo se comunican

Hay cuatro formas, y cada una tiene su lugar:

| Forma | Dónde | Para qué |
|---|---|---|
| Llamada directa | `GameBootstrap` hacia todos | Es el único que conoce a todos |
| Interfaz | {{IInputReader}}, {{IFoodSpawner}}, {{IRandom}}, {{IProgressRepository}}, {{ISettingsRepository}} | Core pide algo sin saber quién se lo da |
| Vista de solo lectura | {{IBoardView}}, {{IMenuView}}, {{IIntroView}} | Quien dibuja mira y no puede modificar |
| Valor de retorno que nombra el efecto | {{StateChange}}, {{MenuCommand}}, {{LevelTransitionChange}} | La regla decide qué pasó; otro lo ejecuta |

{C} Entre sistemas hay un único evento de C#: {{TickDriver.Ticked}}. `GameBootstrap` se suscribe en {{GameBootstrap.OnEnable}} y se desuscribe en {{GameBootstrap.OnDisable}}.

## Los contratos

::auto contratos

## Un cuadro, de punta a punta

::grafo Qué corre en cada cuadro y en qué orden
nodo up | 0 | 0 | GameBootstrap.Update | lee la entrada y rutea | GameBootstrap.Update
nodo td | 1 | 0 | TickDriver.Update | cuántos pasos tocan | TickDriver.Update
nodo ot | 2 | 0 | GameBootstrap.OnTick | un paso de la partida | GameBootstrap.OnTick
nodo lu | 3 | 0 | GameBootstrap.LateUpdate | dibuja si hace falta | GameBootstrap.LateUpdate
up -> td | luego
td -> ot | Ticked
ot -> lu | luego
::fin

{C} El orden entre los dos `Update` está fijado: `TickDriver` lleva `DefaultExecutionOrder(100)`, así que corre después. Si la pausa y un paso llegan en el mismo cuadro, gana la pausa. El dibujo va en `LateUpdate` para ver el estado final del cuadro.

## La escena

Hay una sola escena, `Assets/Scenes/Game.unity`. Los menús no son pantallas aparte: se dibujan en el mismo texto que el tablero.

::auto escena

## Por qué está hecho así

- **Reglas fáciles de probar.** Lo que se puede equivocar (movimiento, tiempos, transiciones) vive en clases que reciben el tiempo como parámetro y no tocan Unity. Ver [[logica-pura]].
- **Un solo lugar que sincroniza.** Todo cambio de estado de la sesión pasa por {{GameBootstrap.Apply}}. El costo es que `GameBootstrap` concentra muchas responsabilidades: ver [[mejora-bootstrap]].
- **Un solo texto.** Dibujar todo con un `SetText` evita coordinar objetos en pantalla, pero obliga a rehacer el cuadro entero cuando algo cambia. Por eso solo se redibuja cuando hace falta: ver [[dirty-flag]].

---
id: sistemas
tipo: seccion
orden: 4
titulo: Sistemas
palabras: funcionalidades módulos componentes
resumen: Dieciséis sistemas. Cada página va de la idea general al código.
---
Cada clase de producción pertenece a un solo sistema. La agrupación es de esta documentación: en el código no hay carpetas con estos nombres. {I}

::auto sistemas

---
id: codigo
tipo: seccion
orden: 5
titulo: Explorador de código
palabras: clases métodos fragmentos fuente
resumen: Todas las clases de producción, con sus miembros, sus líneas y sus relaciones.
---
Cada página de clase se genera del código. Los fragmentos se incluyen solo para los miembros que alguna explicación cita; el resto se indica con archivo y línea.

::auto montar codigo

---
id: patrones
tipo: seccion
orden: 6
titulo: Patrones y decisiones de diseño
palabras: arquitectura principios solid convenciones deuda
resumen: Qué soluciones usa el código, dónde, qué resuelven y qué cuestan.
---
Un patrón figura como implementado solo si se encontró su estructura en el código, no porque un nombre lo sugiera. {C} No hay Singleton, Service Locator, contenedor de inyección, ni el patrón State de clases polimórficas.

## Patrones implementados

::auto patrones patron

## Principios de diseño

::auto patrones principio

## Convenciones del proyecto

::auto patrones convencion

## Oportunidades de mejora

Son observaciones de esta auditoría o deudas que el proyecto ya tiene anotadas. Ninguna impide que el juego funcione.

::auto patrones mejora

---
id: flujos
tipo: seccion
orden: 7
titulo: Flujos de ejecución
palabras: secuencia proceso eventos
resumen: Qué método llama a cuál, en orden, en los momentos importantes del juego.
---
Cada paso cita el método que llama y el llamado. Al actualizar, el generador comprueba que el primero siga nombrando al segundo; si no, avisa. Eso prueba que la llamada existe, no el orden: el orden se verificó leyendo el código.

::auto flujos

---
id: datos
tipo: seccion
orden: 8
titulo: Datos y estados
palabras: persistencia guardado variables progreso json estado global configuración
resumen: Dónde vive cada dato, quién lo cambia, quién lo lee y qué sobrevive al cerrar.
---
## Quién es dueño de cada dato

| Dato | Dueño | Quién lo cambia | Quién lo lee |
|---|---|---|---|
| Estado de la sesión | {{GameStateMachine.Current}} | Los métodos de `GameStateMachine`, llamados por `GameBootstrap` | `GameBootstrap` |
| Cuerpo y dirección de la víbora | {{SnakeModel}} | {{SnakeModel.TryAdvance}} | El dibujo, por `IBoardView` |
| Puntaje, manzana, fin y victoria | {{GameLoop}} | {{GameLoop.Step}} | `GameBootstrap` y el dibujo |
| Giros pendientes | {{DirectionBuffer}} | `InputSystemReader` encola, `GameLoop` consume | `GameLoop` |
| Pasos por segundo | {{TickDriver.TicksPerSecond}} | `GameBootstrap`, recalculado desde el puntaje | `TickDriver` |
| Nivel actual y más lejano | {{LevelProgression}} | {{LevelProgression.Select}} y {{LevelProgression.CompleteCurrent}} | `GameBootstrap`, `MenuFlow`, el HUD |
| Volumen | {{SfxVolume.Level}} | {{SfxVolume.Step}} y {{SfxVolume.SetLevel}}, desde `MenuFlow` | `GameBootstrap`, el menú |
| Pantalla e ítem del menú | {{MenuFlow}} | `MenuFlow`, con lo que le pasa `MenuDirector` | `MenuDirector` y, por `IMenuView`, el dibujo |
| Hace falta redibujar | {{GameBootstrap._needsRedraw}} | `GameBootstrap` | {{GameBootstrap.LateUpdate}} |

## Los estados de la sesión

::grafo Estados de GameStateMachine y el método que hace cada cambio
nodo MainMenu | 0 | 0 | MainMenu | menú principal | GameState.MainMenu
nodo Playing | 1.5 | 0 | Playing | jugando | GameState.Playing
nodo Paused | 3 | 0 | Paused | partida congelada | GameState.Paused
nodo GameOver | 3 | 1.35 | GameOver | chocó | GameState.GameOver
nodo LevelCompleted | 1.5 | 1.6 | LevelCompleted | pasó el nivel | GameState.LevelCompleted
nodo CampaignCompleted | 0 | 1.35 | CampaignCompleted | pasó el último | GameState.CampaignCompleted
MainMenu -> Playing | StartGame | GameStateMachine.StartGame
Playing -> Paused | TogglePause | GameStateMachine.TogglePause
Paused -> Playing | Resume, Restart | GameStateMachine.Resume
Playing -> GameOver | NotifyGameOver | GameStateMachine.NotifyGameOver
GameOver -> Playing | Confirm | GameStateMachine.Confirm
Playing -> LevelCompleted | NotifyLevel\nCompleted | GameStateMachine.NotifyLevelCompleted
LevelCompleted -> Playing | StartNextLevel | GameStateMachine.StartNextLevel
Playing -> CampaignCompleted | NotifyCampaign\nCompleted | GameStateMachine.NotifyCampaignCompleted
::fin

Para no cargar el diagrama falta un grupo de flechas: {{GameStateMachine.QuitToMainMenu}} vuelve a `MainMenu` desde `Paused`, `GameOver`, `LevelCompleted` y `CampaignCompleted`. Una transición pedida desde un estado que no corresponde no hace nada y devuelve `None`.

## Qué dura cuánto

| Alcance | Qué | Cuándo se crea |
|---|---|---|
| Una partida | {{SnakeModel}}, {{FoodSpawner}}, {{GameLoop}} | En cada {{GameBootstrap.BuildNewGame}}: se recrean, no se reinician |
| La ejecución | `LevelProgression`, `SfxVolume`, `MenuDirector`, `LevelTransition`, `EatEffect` | Una vez, en {{GameBootstrap.Start}} |
| Entre ejecuciones | El avance y el volumen | Archivos JSON |
| Fijo en el proyecto | Niveles, paleta y tiempos | Assets que se editan en el Inspector |

## Los archivos guardados

Están en `Application.persistentDataPath`. En Windows es `%USERPROFILE%/AppData/LocalLow/JGameDev/ViboraASCII`, compartida entre el editor y el build. {D}

| Archivo | Contenido | Cuándo se escribe | Si falta o está roto |
|---|---|---|---|
| `progress.json` | `version`, `highest` (índice desde 0) y `completed` | Al completar un nivel que suma avance, antes de festejar | Se empieza desde el nivel 1 |
| `settings.json` | `sfxVolume`, de 0 a 10 | En cada cambio de volumen | Se usa el volumen por defecto de la escena |
| `highscore.json` | Un entero de una versión anterior {D} | Nunca | El código actual no lo nombra {C} |

Los dos están separados para que uno roto no arrastre al otro. Los valores fuera de rango se recortan al cargar: ver {{LevelProgression.LevelProgression|LevelProgression}} y {{SfxVolume.SfxVolume|SfxVolume}}.

## Configuración fija

Se edita en Unity y el juego no la cambia al correr. El detalle está en [[configuracion]] y [[niveles]].

::auto ajustes Assets/Settings/MenuConfig.asset

---
id: dependencias
tipo: seccion
orden: 9
titulo: Dependencias e integraciones
palabras: paquetes librerías acoplamiento unity input system textmesh urp
resumen: De qué depende el proyecto por fuera y qué clases concentran el acoplamiento.
---
## Paquetes

La columna «Lo referencian» sale de los `.asmdef`. Que ninguna asamblea propia referencie un paquete no prueba que sobre: puede usarlo el editor, una configuración u otro paquete.

::auto paquetes

## Qué se usa de Unity

| Integración | Dónde | Notas |
|---|---|---|
| Input System | {{InputSystemReader}} | Es la única clase del juego que lee teclado, mouse y gamepad {C} |
| TextMesh Pro | {{AsciiRenderer}}, {{TmpGridGeometry}} | Un `TextMeshProUGUI` con texto enriquecido; se mide la malla para ubicar el mouse |
| Audio | {{SfxPlayer}} | Dos `AudioSource`; los clips se fabrican en `Awake` |
| Disco | {{JsonProgressRepository}}, {{JsonSettingsRepository}} | `File` y `JsonUtility` |
| URP | La cámara de la escena y un pase a pantalla completa | El canvas se dibuja con la cámara para que el pase de {{archivo:Assets/Settings/Renderer2D.asset}} le aplique el efecto CRT. Ver [[pantalla-crt]] {C} |

No hay servicios de red, analíticas propias ni SDK de terceros en el código del juego. {C}

## Dónde está el acoplamiento

::auto acoplamiento

- **`GameBootstrap`** es el que más tipos conoce. Es esperable en un punto de armado, pero también hace que casi todo cambio de interfaz pública lo toque.
- **{{GridPos}}, {{GridModel}} y {{CellKind}}** son los más usados. Cambiar su forma repercute en reglas, dibujo y tests.
- **{{MenuLayout}}** une el dibujo y el mouse a propósito: es la única fuente de posiciones del menú.

## Relaciones que el compilador no ve

{C} Hay vínculos que solo existen en los datos. Si se rompen, no hay error de compilación:

- Los campos del Inspector de `GameBootstrap` y `SfxPlayer`, guardados en la escena. `Awake` avisa si falta uno de los obligatorios.
- Las ocho acciones de {{archivo:Assets/Settings/InputSystem_Actions.inputactions}}, asignadas a mano en `InputSystemReader`.
- El orden de {{archivo:Assets/Levels/LevelCatalog.asset}}: el progreso guarda una posición en esa lista.
- Los nombres de los campos serializados. Renombrar uno pierde su valor en la escena o el asset, salvo que se use `FormerlySerializedAs`.
- El material {{archivo:Assets/Settings/CrtScreen.mat}} se asigna dos veces: en el pase de `Renderer2D` y en `AsciiRenderer`. Tiene que ser el mismo, o el mouse no coincide con lo que se ve.
- Los nombres de las propiedades de {{archivo:Assets/Shaders/CrtScreen.shader}}, que `AsciiRenderer` lee como texto.
- El HDR de la cámara y de {{archivo:Assets/Settings/UniversalRP.asset}}: sin él, URP no crea la textura que lee el efecto CRT. {D}
- El orden de los enums que se guardan como número en assets, como {{Direction}} en cada nivel.

---
id: mantenimiento
tipo: seccion
orden: 10
titulo: Mantenimiento y ampliación
palabras: agregar modificar extender guía tests cómo hacer actualizar documentación convenciones
resumen: Pasos concretos para los cambios más probables, y qué revisar antes y después.
---
## Antes de tocar código

- Abrí el proyecto con la versión de Unity que figura en [[inicio#que-es]].
- Mirá el [[impacto|análisis de impacto]] de la clase.
- `Assets/TextMesh Pro/` es de terceros y no se edita. {D}
- Las reglas van en Core. Si una clase de Core necesita `UnityEngine`, no compila: es una señal de que esa parte va en otra capa.

## Agregar un nivel

{C} No requiere código:

1. En la ventana Project, dentro de `Assets/Levels`, usá **Create → Vibora → Nivel**.
2. Dibujá el mapa: `.` piso, `#` pared, `@` cabeza (una sola), `0` primera manzana (opcional) y espacio para afuera. Máximo {{AsciiFrame.MaxLevelWidth|46}} por {{AsciiFrame.MaxLevelHeight|25}} celdas de piso.
3. Completá nombre, dirección, largo, objetivo y velocidades. El Inspector muestra los errores mientras escribís.
4. Agregalo **al final** de `LevelCatalog.asset`. Reordenar cambia qué niveles tiene pasados cada jugador.
5. Corré los tests: `LevelCatalogTests` revisa el catálogo real.

{I} Quien ya completó la campaña tiene guardado el último nivel como el más lejano. Si agregás uno después, tiene que volver a pasar el que era último para habilitarlo.

## Cambiar un tiempo o una animación

1. Buscá el campo en {{MenuConfig}} (está en milisegundos) y cambialo en `Assets/Settings/MenuConfig.asset`.
2. Si es un tiempo nuevo, agregá el campo en `MenuConfig`, su versión en segundos en {{MenuTimings}} y la conversión en {{MenuConfig.ToTimings}}.
3. Un tiempo en 0 apaga esa animación. Conservá esa regla en lo que agregues.

## Cambiar un color o un glifo

Editá `Assets/Settings/AsciiPalette.asset`. Los valores por defecto escritos en C# no son los que se ven: el asset manda. Para un tipo de celda nuevo hay que sumar un valor en {{CellKind}}, su campo en {{AsciiPalette}} y su caso en {{AsciiPalette.StyleOf}}. {{AsciiPalette.KindCount}} se calcula solo desde el enum; lo que hay que actualizar es la cantidad que espera el test `KindCount_SaleDelEnum`, en `AsciiPaletteTests`.

## Ajustar o apagar la pantalla CRT

1. Elegí `Assets/Settings/CrtScreen.mat` y mové los controles en el Inspector. Se ve al instante, también en Play, y el cambio queda guardado en el material.
2. `Efecto CRT` apaga todo. Cada grupo tiene su casilla.
3. Si ensanchás el marco, subí el margen: si no, tapa los textos de arriba y de abajo.
4. Si cambiás la cuenta de la curva en el shader, cambiá también {{CrtCurvature.ToImage}}. `CrtShaderTests` compara las dos.

## Agregar una opción de menú

1. Sumá el ítem en {{MenuItem}} y en el arreglo de su pantalla en {{MenuFlow}}.
2. Resolvé qué hace en {{MenuFlow.Submit}}. Si dispara algo fuera del menú, agregá un {{MenuCommand}}.
3. Dale texto en {{MenuLayout.LabelOf}} y fila en {{MenuLayout.RowsOf}}. El dibujo y el mouse la toman de ahí.
4. Si hay comando nuevo, tratalo en {{GameBootstrap.ApplyMenu}}.
5. Cubrí la tabla en `MenuFlowTests` y las posiciones en `MenuLayoutTests`.

La intro está calculada para {{IntroPart|tres ítems}} en el menú principal. Un cuarto obliga a revisarla.

## Agregar un estado de la sesión

1. Valor en {{GameState}} y, si trae un efecto nuevo, en {{StateChange}}.
2. Método de transición en {{GameStateMachine}}: solo cambia desde los estados válidos y devuelve el efecto.
3. Efecto en {{GameBootstrap.Apply}} y ruteo de la entrada en {{GameBootstrap.Update}}.
4. Revisá {{GameBootstrap.CheckMenuMatchesSession}}: decide en qué estados debe haber un menú abierto.

## Agregar un sonido

1. Valor en {{MenuSound}}.
2. Un campo {{SfxTone}} o {{SfxArpeggio}} en {{SfxPlayer}}, su clip en {{SfxPlayer.Awake}} y su caso en {{SfxPlayer.Play}}.
3. Quien decide el momento lo devuelve en su resultado, como hace `MenuDirector`. No llames al reproductor desde una clase de lógica.

## Agregar obstáculos u otro elemento del tablero

{R} No existe hoy. Estos son los lugares que habría que revisar:

- {{GridModel.IsWalkable}} decide qué se pisa y es fijo por nivel.
- {{FoodSpawner.TryPlace}} solo excluye las celdas de la víbora.
- {{IBoardView}} es lo que ve el dibujo: tendría que exponer el elemento nuevo.
- {{BoardLayer.KindAt}} decide qué se pinta en cada celda.
- {{LevelMapParser}} rechaza cualquier carácter que no conoce.

## Agregar otro dato guardado

Seguí el camino de {{ISettingsRepository}}: la interfaz en Core, el JSON en Infrastructure, y quien aplica las reglas (recortar valores, decidir cuándo guardar) en Core. Los repositorios no deben lanzar excepciones: un guardado que falla se avisa en la consola y el juego sigue.

## Pruebas

{C} Son tests de EditMode. En Unity: **Window → General → Test Runner → EditMode → Run All**. La cifra de casos cuenta los `[Test]` y `[TestCase]` escritos en el código; esta documentación no los ejecuta.

- Si cambia el dibujo de la partida, `AsciiFrameGoldenTests` lo compara con un archivo de referencia. Un fallo ahí puede ser un error o un cambio buscado: miralo antes de decidir. {D} El proyecto eligió no regenerar ese archivo.
- `LevelCatalogTests` valida los niveles reales.

::auto tests

## Convenciones para código nuevo

Están en [[convencion-codigo]] y [[convencion-comentarios]]. Las más importantes: dependencias por constructor, tiempo por parámetro, nada de reservar memoria en cada cuadro y errores de datos explicados en español.

## Actualizar esta documentación

Es manual: **nada la actualiza sola**. Hay que correr un comando después de cambiar el código.

| Comando | Qué hace |
|---|---|
| `node docs/tecnica/herramientas/doc.mjs revisar` | Dice qué quedó desactualizado. No escribe nada |
| `node docs/tecnica/herramientas/doc.mjs generar` | Rehace este HTML con el código actual |
| `node docs/tecnica/herramientas/doc.mjs confirmar <id>` | Da por revisada una explicación |
| `node docs/tecnica/herramientas/doc.mjs validar` | Comprueba enlaces, referencias y diagramas |

El procedimiento completo, también para pedírselo a Claude Code, está en `docs/tecnica/README.md`. El estado actual, en [[sincronia]].

---
id: impacto
tipo: seccion
orden: 11
titulo: Análisis de impacto
palabras: qué se rompe cambio afecta dependientes consecuencias
resumen: Elegí un sistema o una clase y mirá qué podría verse afectado si cambia.
---
::auto montar impacto

## Cómo interpretarlo

- **Directo** es quien nombra a la clase en su código. Si cambiás una firma pública, ahí aparecen los errores de compilación.
- **Indirecto** es quien depende de un afectado directo. Suele alcanzar con correr los tests.
- Casi todo llega a `GameBootstrap` porque arma el juego. Que aparezca no significa que haya que tocarlo.

{C} El análisis busca nombres de clases en el código. No ve lo que solo está en los datos (escena, assets), ni distingue un cambio interno de uno de interfaz, ni conoce el comportamiento. Es un punto de partida para revisar, no una garantía.

---
id: glosario
tipo: seccion
orden: 12
titulo: Glosario
palabras: términos conceptos definiciones vocabulario
resumen: Los términos que el código usa con un sentido propio.
---
### Asamblea
Una unidad de compilación de Unity, definida por un `.asmdef`. Acá separa las capas.

### Barrido
La transición que construye el nivel nuevo en diagonal. Ver [[transiciones]].

### Bocado
El bulto que baja por el cuerpo de la víbora después de comer. Ver [[efectos]].

### Canvas
{{AsciiCanvas}}, la grilla de letras y tipos de celda donde se pinta. No es el Canvas de Unity.

### Capa
Dos sentidos: una asamblea (Core, Presentation, Infrastructure) o una clase que pinta sobre el canvas ({{BoardLayer}}, {{MenuLayer}}).

### Celda y carácter
Una celda del tablero son dos caracteres de ancho por uno de alto. Los menús trabajan en caracteres; el tablero, en celdas.

### Cuadro
El texto completo de 96×27, o un fotograma de Unity, según el contexto.

### Golden
Un resultado de referencia guardado en un archivo, contra el que un test compara el dibujo.

### Gracia
Los milisegundos en que la víbora espera quieta antes de moverse, con la cabeza parpadeando. Ver {{ResumeGrace}}.

### Paso o tick
Un avance de la víbora de una celda. No depende de los cuadros por segundo. Ver [[reloj]].

### Rayo
Una onda en cruz de color magenta, usada en los menús. Ver {{RayEffect}}.

### Regla N
En los comentarios del código, el número de regla de una spec en `docs/specs/`.

---
id: notas
tipo: seccion
orden: 13
titulo: Notas manuales
palabras: decisiones anotaciones auditoría
resumen: Lo que escribe el equipo. El generador lo muestra y nunca lo modifica.
---
Cada nota es una unidad en `docs/tecnica/notas/`. Para agregar una, seguí `docs/tecnica/README.md`.

::auto notas

---
id: sincronia
tipo: seccion
orden: 14
titulo: Estado de la documentación
palabras: versión actualización cambios commit pendientes desactualizado historial
resumen: Sobre qué versión del código se generó y qué quedó pendiente de revisar.
---
::auto sincronia

## Qué es automático y qué no

| Tipo de contenido | Quién lo escribe | Qué pasa al actualizar |
|---|---|---|
| Clases, miembros, líneas, relaciones, tablas marcadas | El generador | Se rehace entero |
| Explicaciones, diagramas y flujos | Una persona, en `conocimiento/` | Se conserva. Si cambió el código que cita, se marca para revisar |
| Notas y decisiones | Una persona, en `notas/` | Se conserva y no se marca |

## Límites conocidos

- El lector de C# es léxico, no un compilador. No resuelve sobrecargas ni sabe qué clase concreta hay detrás de una interfaz.
- Una explicación se marca cuando cambia el código que **cita**. Un cambio de comportamiento en una clase que no nombra no la marca.
- Cambiar solo comentarios o espacios no marca explicaciones, aunque el archivo figure como modificado.
- Los comportamientos se verificaron leyendo el código. No se corrió el juego ni los tests para escribir esto.
- Las mediciones de rendimiento son del proyecto y llevan la etiqueta {D}.
