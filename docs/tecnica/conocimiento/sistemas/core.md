---
id: partida
tipo: sistema
orden: 4
titulo: Reglas de la partida
capa: Core
clases: GameLoop, IBoardView
palabras: gameplay puntaje score ganar perder comer reglas mecánica gameloop
resumen: Un paso de la partida: girar, mover, comer, ganar o perder.
recibe: Una víbora, un lector de entrada, un generador de manzanas y el objetivo del nivel.
entrega: El resultado del paso y una vista de solo lectura del tablero.
---
## Qué es

{{GameLoop}} es una partida. Tiene una sola operación, {{GameLoop.Step}}, que avanza un paso. No sabe cuánto tiempo pasó ni cómo se dibuja.

## Responsabilidades

- Consumir un giro, si lo hay.
- Decidir si la víbora come en este paso.
- Contar las manzanas y pedir la siguiente.
- Marcar el final y si fue victoria.

## Cómo funciona

::codigo GameLoop.Step

El orden importa en dos lugares:

1. **Se mira si va a comer antes de mover.** Crecer se decide antes del paso, porque al crecer la cola no se libera.
2. **La manzana nueva aparece después de crecer.** Si apareciera antes, podría caer en la celda que la cabeza acaba de ocupar.

### Cómo termina

| Final | Condición |
|---|---|
| Derrota | El paso da `HitWall` o `HitSelf` |
| Victoria | Se llega a {{GameLoop.FoodTarget}} |
| Victoria | No queda una celda libre para la próxima manzana |

Después del final, `Step` no hace nada.

## Flujo de ejecución

[[flujo-paso]] · [[flujo-comer]] · [[flujo-choque]]

## Decisiones

- **Quien dibuja recibe {{IBoardView}}**, sin acceso a `Step`. El dibujo no puede alterar la partida.
- **La primera manzana puede venir del mapa**, para que el arranque de cada nivel no dependa de la suerte.

## Puntos de extensión

- Las dependencias entran por constructor: otro generador de manzanas u otra entrada no obligan a cambiar esta clase.
- Puntos distintos por manzana u otro tipo de comida sí la cambian: hoy el puntaje **es** la cantidad de manzanas. {I}

---
id: vibora
tipo: sistema
orden: 5
titulo: Tablero y víbora
capa: Core
clases: SnakeModel, StepOutcome, GridModel, GridPos, Direction, DirectionExtensions
palabras: movimiento colisión colisiones grilla snake cuerpo posición pared
resumen: Dónde está el cuerpo, qué celdas se pisan y qué pasa al avanzar.
recibe: El mapa de celdas transitables, la posición inicial y una dirección en cada paso.
entrega: `Moved`, `HitWall` o `HitSelf`, y consultas instantáneas de ocupación.
---
## Qué es

El tablero ({{GridModel}}) sabe qué celdas se pisan. La víbora ({{SnakeModel}}) sabe dónde está cada segmento y cómo avanza. Ninguno sabe de manzanas ni de puntaje.

## Responsabilidades

- {{GridModel}}: forma del nivel. Lo que no se pisa es pared.
- {{SnakeModel}}: mover el cuerpo y detectar choques.
- {{GridPos}} y {{Direction}}: el vocabulario. La fila 0 es la de arriba, así que «arriba» resta en Y.

## Cómo funciona

### El cuerpo no se desplaza

El cuerpo vive en un arreglo de tamaño fijo usado como anillo. Avanzar escribe la cabeza nueva y corre un índice; no mueve el resto. Al lado, un arreglo de sí o no por celda responde «¿está ocupada?» sin recorrer el cuerpo. Más en [[buffer-circular]].

### El choque

::codigo SnakeModel.TryAdvance desde="Direction direction = Resolve" hasta="return StepOutcome.Moved;"

El detalle fino está en la cola: se libera **antes** de comprobar el choque, porque en ese mismo paso deja su celda. Entrar justo ahí es válido. Si igual hay choque, se deshace, y la víbora queda como estaba.

### Girar en U

Una vuelta de 180 grados se ignora: metería la cabeza en el cuello. La regla está en {{SnakeModel.Resolve}} y la comparten `TryAdvance` y {{SnakeModel.PeekNext}}, para que «a dónde iría» y «a dónde va» coincidan siempre.

## Flujo de ejecución

[[flujo-paso]] · [[flujo-choque]]

## Decisiones

- **Todo contorno es pared.** No hay modo de atravesar bordes.
- **`GridPos` es un struct que se compara sin reservar memoria**, porque se compara miles de veces por cuadro.
- **Los errores de armado lanzan excepción** en el constructor. Los niveles ya pasaron por el validador, así que llegar ahí es un error de programación.

## Puntos de extensión

- Una forma nueva de tablero no necesita código: es un mapa. Ver [[niveles]].
- Celdas que cambian durante la partida no están previstas: `GridModel` no se modifica después de crearse. {C}

---
id: comida
tipo: sistema
orden: 6
titulo: Aparición de manzanas
capa: Core
clases: IFoodSpawner, FoodSpawner, IRandom, SystemRandom
palabras: spawner azar random semilla manzana food
resumen: Elige al azar una celda libre, siempre con el mismo costo.
recibe: El tablero, una fuente de azar y la víbora.
entrega: Una posición libre, o el aviso de que no queda ninguna.
---
## Qué es

{{FoodSpawner}} pone la próxima manzana en cualquier celda que se pueda pisar y no tenga víbora. Todas tienen la misma probabilidad.

## Cómo funciona

Cuenta las celdas libres, sortea un número entre ellas y recorre hasta llegar a esa. Son dos pasadas, siempre:

::codigo FoodSpawner.TryPlace desde="int freeCells = 0;" hasta="target--;"

La alternativa simple es probar celdas al azar hasta acertar una libre. Con el tablero casi lleno tardaría cada vez más, y con costo impredecible.

El azar llega por {{IRandom}}. En el juego es {{SystemRandom}}; en los tests, una secuencia fija.

## Flujo de ejecución

[[flujo-comer]]

## Decisiones

- **La semilla se puede fijar** desde el Inspector de `GameBootstrap`, para repetir una partida al depurar. En la escena está apagado.
- **Se cuentan las libres** en vez de restar el largo de la víbora, para que la cuenta siga bien si otra cosa llegara a ocupar celdas.

## Puntos de extensión

- Otra regla de aparición (lejos de la cabeza, por zonas) es otra implementación de {{IFoodSpawner}}, y se elige en {{GameBootstrap.BuildNewGame}}.

---
id: estados
tipo: sistema
orden: 7
titulo: Estados de la sesión y esperas
capa: Core
clases: GameState, StateChange, GameStateMachine, DeathLock, DeathCommand, ResumeGrace, GraceChange
palabras: máquina de estados pausa game over gracia bloqueo transición
resumen: En qué momento está el juego, qué cambios son válidos y las pausas breves entre ellos.
recibe: Pedidos de cambio desde `GameBootstrap` y el tiempo de cada cuadro.
entrega: Un valor que nombra el efecto que hay que ejecutar.
---
## Qué es

{{GameStateMachine}} guarda si se está en el menú, jugando, en pausa, etcétera. Cada método es un cambio posible: si el estado actual no lo permite, no pasa nada. El diagrama está en [[datos#los-estados-de-la-sesion]].

## Responsabilidades

- `GameStateMachine`: decidir si un cambio es válido.
- {{ResumeGrace}}: la espera antes de que la víbora arranque, con la cabeza parpadeando.
- {{DeathLock}}: el bloqueo corto tras chocar, para que una tecla apretada de más no reinicie.

Las dos esperas están en Presentation; la máquina, en Core. Se explican juntas porque `GameBootstrap` las usa en los mismos cambios.

## Cómo funciona

Un método de la máquina no pausa el reloj ni abre menús. Solo cambia el estado y **devuelve qué pasó**:

::codigo GameStateMachine.TogglePause

`GameBootstrap` recibe ese valor y ejecuta los efectos. Más en [[resultado-enum]].

### Las esperas

| Espera | Duración en el asset | Qué pasa con las teclas |
|---|---|---|
| Gracia | {{archivo:Assets/Settings/MenuConfig.asset#_resumeGraceMs|300 ms}} | Las flechas cuentan: se puede elegir el primer giro |
| Bloqueo al morir | {{archivo:Assets/Settings/MenuConfig.asset#_deathInputLockMs|300 ms}} | Enter y Escape se descartan |

## Flujo de ejecución

[[flujo-pausa]] · [[flujo-choque]] · [[flujo-fin-nivel]]

## Decisiones

- **La sesión y el menú son dos máquinas.** «En pausa» es de la sesión; «en Opciones» es de {{MenuFlow}}. Así Opciones se abre desde la pausa o desde el menú principal sin duplicar estados.
- **El juego cambia de estado antes de festejar.** Durante la celebración la sesión ya está en `LevelCompleted`, aunque el cartel todavía no se abrió.

## Puntos de extensión

Ver [[mantenimiento#agregar-un-estado-de-la-sesion]].

---
id: niveles
tipo: sistema
orden: 8
titulo: Niveles
capa: Core
clases: LevelAsset, LevelCatalog, LevelDefinition, LevelMap, LevelMapParser, LevelValidator, LevelAssetEditor
recursos: Assets/Levels/LevelCatalog.asset
palabras: mapa campaña parser validador scriptableobject diseño escenario
resumen: Mapas dibujados en texto que se leen, se validan y se convierten en datos del juego.
recibe: Un asset con el mapa en texto y sus números.
entrega: Una lista de {{LevelDefinition}} listas para jugar, o todos los errores juntos.
---
## Qué es

Un nivel es un texto donde cada letra es una celda, más un puñado de números. Se edita en el Inspector y no requiere programar.

::auto niveles

## Responsabilidades

| Clase | Qué hace |
|---|---|
| {{LevelAsset}} | Guarda lo que se edita en Unity |
| {{LevelMapParser}} | Convierte el texto en celdas |
| {{LevelValidator}} | Comprueba que se pueda jugar |
| {{LevelDefinition}} | El nivel ya validado, que no cambia |
| {{LevelCatalog}} | El orden de la campaña |
| {{LevelAssetEditor}} | Muestra el mapa y los errores en el Inspector |

## Cómo funciona

{{LevelMapParser.TryParse}} recorre el texto, encuentra la cabeza y la primera manzana, y recorta el tablero a la zona que se pisa. Los `#` y los espacios valen lo mismo: el contorno se calcula al dibujar.

{{LevelValidator.Validate}} revisa que:

- el nombre entre en pantalla ({{LevelValidator.MaxNameLength|14 letras}} como máximo);
- el mapa entre en el cuadro;
- todo el piso esté conectado;
- el cuerpo inicial entre, con al menos {{LevelValidator.MinFreeAhead|6 celdas}} libres delante;
- el objetivo de manzanas sea posible;
- la primera manzana no caiga sobre la víbora.

Tanto el lector como el validador **juntan todos los errores** en vez de cortar en el primero, y los explican en español con fila y columna.

{{LevelAsset.ToDefinition}} une todo:

::codigo LevelAsset.ToDefinition

## Flujo de ejecución

La conversión ocurre una vez, en {{GameBootstrap.Awake}}. Mientras se juega, nadie lee los assets. Ver [[flujo-arranque]].

## Decisiones

- **Texto y no una imagen o un tilemap**: se dibuja en el Inspector, se ve en un diff y se prueba sin escena. {D}
- **El tamaño máximo lo pone Presentation**, que conoce el cuadro, y Core lo recibe como parámetro. Por eso `LevelAsset` está en Infrastructure.
- **Los niveles nuevos van al final**: el progreso guarda una posición, no un nombre.

## Puntos de extensión

- Un nivel más: [[mantenimiento#agregar-un-nivel]].
- Un símbolo nuevo en el mapa: `LevelMapParser` lo lee, {{LevelMap}} lo lleva y `LevelDefinition` lo expone.

---
id: progreso
tipo: sistema
orden: 9
titulo: Progreso y guardado
capa: Core
clases: LevelProgression, LevelAdvance, LevelProgress, IProgressRepository, JsonProgressRepository, JsonProgressRepository.Data, GameSettings, ISettingsRepository, JsonSettingsRepository, JsonSettingsRepository.Data
palabras: save persistencia json disco campaña repositorio continuar
resumen: Hasta qué nivel llegó el jugador y qué se escribe en disco.
recibe: Los niveles en orden, un lugar donde guardar y el aviso de nivel completado.
entrega: El nivel actual, el más lejano y qué sigue.
---
## Qué es

{{LevelProgression}} lleva la campaña: nivel actual, nivel más lejano y si se terminó. Los repositorios lo leen y lo escriben en un archivo JSON.

## Responsabilidades

- `LevelProgression` pone las reglas: qué niveles se pueden elegir y cuándo hay algo para guardar.
- {{JsonProgressRepository}} y {{JsonSettingsRepository}} solo leen y escriben. No conocen los rangos válidos.

## Cómo funciona

Al completar un nivel se guarda en el acto, antes de la celebración. Cerrar el juego en el cartel no pierde nada:

::codigo LevelProgression.CompleteCurrent

Rejugar un nivel ya pasado no escribe el disco: {{LevelProgression.SaveIfChanged}} compara antes. Perder tampoco toca nada.

### Lo que viene del disco no es de confianza

El archivo se puede editar o romper. Hay tres defensas:

1. El repositorio atrapa cualquier error de lectura, avisa en la consola y dice que no hay datos.
2. Si falta el campo principal, lo trata igual que un archivo ausente.
3. `LevelProgression` recorta un nivel fuera de rango en vez de fallar.

Guardar también atrapa los errores: un progreso que no se pudo escribir se avisa, pero no corta el juego.

## Flujo de ejecución

[[flujo-guardado]] · [[flujo-fin-nivel]]

## Decisiones

- **Progreso y configuración en archivos separados.** Si uno se rompe, el otro sigue.
- **`version` se escribe pero no se lee.** {C} Sirve para una migración futura; hoy no cambia nada. Ver [[mejora-guardado]].

## Puntos de extensión

- Guardar en otro lugar (la nube, por ejemplo) es otra implementación de {{IProgressRepository}}, elegida en {{GameBootstrap.Start}}.
