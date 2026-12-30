---
id: arranque
tipo: sistema
orden: 1
titulo: Arranque y armado
capa: Infrastructure
clases: GameBootstrap
palabras: bootstrap composition root inicialización inicio wiring cableado
resumen: Crea todas las piezas, las conecta y decide a quién le toca cada cuadro.
recibe: Referencias del Inspector, avisos de paso de `TickDriver` y entradas de `InputSystemReader`.
entrega: Órdenes a todos los sistemas: iniciar, pausar, dibujar, sonar y guardar.
---
## Qué es

{{GameBootstrap}} es el punto donde el juego se arma. Las demás clases no se buscan entre sí: reciben lo que necesitan de acá. En la escena es un componente del objeto `Systems`.

## Responsabilidades

- Validar que la escena esté bien configurada y apagarse con un error claro si no.
- Crear los modelos de cada partida.
- Llevar la entrada a quien corresponda según el estado de la sesión.
- Ejecutar los efectos de cada cambio de estado.
- Pedir el dibujo solo cuando algo cambió.

## Cómo funciona

El arranque se reparte en dos momentos. {{GameBootstrap.Awake}} solo valida, porque Unity no garantiza el orden de los `Awake` entre objetos. {{GameBootstrap.Start}} conecta, cuando ya corrieron todos.

Después, cada cuadro pasa por {{GameBootstrap.Update}}. Primero avanza los efectos y lee el puntero. Si hay una transición de nivel en curso, le cede el cuadro. Si no, decide según el estado:

| Estado | Qué atiende |
|---|---|
| `Playing` | Solo la pausa y la espera inicial. El giro lo consume `GameLoop` en cada paso |
| `GameOver` | Enter reintenta y Escape vuelve al menú, después de un bloqueo corto |
| Los demás | Todo va a `MenuDirector` |

Los pasos de la partida no salen de `Update` sino de {{GameBootstrap.OnTick}}, que escucha al reloj.

### El punto único de sincronización

Todo cambio de estado termina en {{GameBootstrap.Apply}}. Ahí se decide, en un solo `switch`, qué pasa con el reloj, el menú, la entrada y los efectos:

::codigo GameBootstrap.Apply desde="private void Apply" hasta="BeginGrace();"

El dibujo se pide marcando {{GameBootstrap._needsRedraw}}, y {{GameBootstrap.LateUpdate}} lo hace una vez al final del cuadro.

## Flujo de ejecución

[[flujo-arranque]] · [[flujo-nueva-partida]] · [[flujo-paso]] · [[flujo-fin-nivel]]

## Decisiones

- **Los modelos se recrean** en cada partida ({{GameBootstrap.BuildNewGame}}) en lugar de reiniciarse. Se acepta reservar memoria una vez por muerte para no mantener un `Reset` en cada clase.
- **La velocidad se recalcula** desde el puntaje en cada paso. Mismo puntaje, misma velocidad: no hay un acumulado que se pueda desajustar.
- **Un nivel roto apaga el juego** en vez de saltearse, para que el error no pase inadvertido.
- **Aviso de desajuste solo en el editor**: {{GameBootstrap.CheckMenuMatchesSession}} registra un error si el estado y el menú no coinciden.

## Puntos de extensión

- Una pieza nueva se crea en `Start` y se guarda en un campo, o en `BuildNewGame` si vive lo que dura una partida.
- Un efecto nuevo entra como caso de `Apply` o de {{GameBootstrap.ApplyMenu}}.

---
id: reloj
tipo: sistema
orden: 2
titulo: Reloj de pasos
capa: Infrastructure
clases: TickDriver, TickAccumulator, SpeedCurve
palabras: tick velocidad tiempo metrónomo fixed timestep dificultad aceleración delta
resumen: Convierte el tiempo real en pasos parejos, sin depender de los cuadros por segundo.
recibe: El tiempo de cada cuadro y los pasos por segundo.
entrega: El evento `Ticked`, una vez por paso, y qué parte del paso ya transcurrió.
---
## Qué es

La víbora no avanza en cada cuadro sino en **pasos**: entre 6 y 15 por segundo según el nivel y el puntaje. {C} Si avanzara por cuadro, iría más rápido en una máquina mejor.

## Responsabilidades

- {{TickAccumulator}} hace la cuenta: junta tiempo y dice cuántos pasos tocan. Es C# puro.
- {{TickDriver}} le pasa el tiempo de Unity y dispara el evento.
- {{SpeedCurve}} dice qué velocidad corresponde a cada puntaje.

## Cómo funciona

Cada cuadro suma su duración a un acumulado. Mientras alcance para un intervalo, se descuenta uno y se cuenta un paso. Lo que sobra queda para el cuadro siguiente.

::codigo TickAccumulator.Advance desde="_accumulated += deltaTime;" hasta="return steps;"

El tope de pasos evita un problema conocido: si el juego se traba y luego intenta recuperar todos los pasos juntos, ese cuadro tarda más y acumula aún más atraso. Acá el atraso se descarta.

La velocidad es {{SpeedCurve.For}}: base más un incremento por manzana, con un tope por nivel.

## Flujo de ejecución

[[flujo-paso]] · [[flujo-pausa]]

## Decisiones

- **`TickDriver` corre después de `GameBootstrap`.** Si llegan juntas la pausa y un paso, se procesa primero la pausa.
- **Vuelve a mirar si está frenado entre paso y paso.** Si el primero termina la partida, los que quedaban en ese cuadro no corren. Ver {{TickDriver.Update}}.
- **Pausar y reanudar vacían el acumulado**, así que no hay un paso de golpe al volver.
- **Usa `Time.deltaTime`**, mientras menús y efectos usan tiempo sin escalar. {I} Si algún día se cambia `Time.timeScale`, solo la partida se vería afectada.

## Puntos de extensión

- {{TickDriver.StepProgress}} da el avance dentro del paso, de 0 a 1. Lo usa el bocado para deslizarse y sirve para cualquier animación entre pasos.
- Otra curva de dificultad se cambia en `SpeedCurve`, sin tocar el reloj.

---
id: entrada
tipo: sistema
orden: 3
titulo: Entrada del jugador
capa: Infrastructure
clases: InputSystemReader, InputMode, PointerMotion, DirectionBuffer, IInputReader, IConfirmReader
recursos: Assets/Settings/InputSystem_Actions.inputactions
palabras: input teclado gamepad mouse controles teclas buffer giro
resumen: Traduce teclas, gamepad y mouse a pedidos simples que el juego consume cuando puede.
recibe: Las acciones del Input System asignadas en el Inspector.
entrega: Giros en cola para `GameLoop`, y confirmaciones, pausa, navegación y puntero para `GameBootstrap`.
---
## Qué es

La entrada llega en cualquier momento, pero la víbora solo puede girar en cada paso. Este sistema **guarda lo que se apretó** hasta que alguien lo consume.

## Responsabilidades

- {{InputSystemReader}} es el adaptador entre Unity y el juego. Es la única clase del juego que conoce el Input System.
- {{DirectionBuffer}} es la cola de giros.
- {{IInputReader}} es lo que Core pide: la próxima dirección, si hay.
- {{PointerMotion}} distingue un mouse que se movió de uno quieto.

## Cómo funciona

### Los giros van en cola

Con dos teclas rápidas se dobla una esquina en L. Sin cola, la segunda pisaría a la primera. La cola guarda dos giros, descarta los repetidos y, si está llena, descarta el nuevo:

::codigo DirectionBuffer.TryEnqueue

### El resto son avisos de un bit

Confirmar, pausar, volver y saltear quedan pendientes hasta que se consumen, una vez cada uno. Leerlos los borra.

### Dos modos

{{InputMode}} decide a quién le llegan las teclas. Cambiar de modo descarta lo pendiente, así la flecha usada para navegar la pausa no gira la víbora al volver:

::codigo InputSystemReader.SetMode

### De un vector a una dirección

{{InputSystemReader.TryToDirection}} resuelve la zona muerta del stick y las diagonales. Es estática y pública para poder probarla sola.

## Las acciones asignadas

El Inspector pide estas acciones, según las ayudas de cada campo. {I} La escena guarda un identificador interno, no el nombre, así que la asignación real solo se confirma abriendo Unity.

::auto acciones Player/Move Player/Pause UI/Submit UI/Navigate UI/Cancel UI/Skip UI/Point UI/Click

El asset tiene más acciones, de la plantilla de Unity (`Jump`, `Attack`, `Sprint` y otras). El código no las usa. {C}

## Flujo de ejecución

[[flujo-giro]] · [[flujo-pausa]]

## Decisiones

- **Escape está en dos acciones**, pausa y volver. En los menús se consumen las dos para que ninguna quede pendiente.
- **Alt+Enter no confirma**: es el atajo de pantalla completa. Ver {{InputSystemReader.OnConfirmPerformed}}.
- **{{IConfirmReader}} no desacopla nada hoy**: ver [[mejora-iconfirmreader]].

## Puntos de extensión

- Otra fuente de entrada (una repetición, un jugador automático) solo tiene que implementar `IInputReader`. Los tests ya lo hacen.
- Una tecla nueva para una acción existente se agrega en el asset, sin código.
