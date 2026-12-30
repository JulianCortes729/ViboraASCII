---
id: composition-root
tipo: patron
clase: patron
orden: 1
titulo: Composition Root con inyección por constructor
palabras: inyección de dependencias di bootstrap wiring
resumen: Un solo lugar crea los objetos y les pasa lo que necesitan.
---
**Dónde.** {{GameBootstrap.Start}} y {{GameBootstrap.BuildNewGame}}. {C}

**Qué problema resuelve.** Si cada clase buscara a las demás, las dependencias quedarían ocultas y no se podría probar una sola.

**Cómo está implementado.** Las clases de C# puro reciben todo por constructor. Los componentes de Unity entran por campos del Inspector. No hay contenedor: el armado es código común.

::codigo GameBootstrap.BuildNewGame desde="LevelDefinition level" hasta="_loop = new GameLoop"

**Ventajas.** Se lee en un lugar qué usa cada cosa, y los tests arman las mismas clases con piezas de mentira.

**Límites.** `GameBootstrap` conoce casi todos los tipos y crece con cada sistema. Ver [[mejora-bootstrap]].

---
id: puertos
tipo: patron
clase: patron
orden: 2
titulo: Puertos y adaptadores
palabras: hexagonal interfaz inversión de dependencias ports adapters
resumen: Core define lo que necesita como interfaz; Infrastructure lo cumple con Unity.
---
**Dónde.** {C}

| Puerto, en Core | Adaptador | Dónde está el adaptador |
|---|---|---|
| {{IInputReader}} | {{InputSystemReader}} | Infrastructure |
| {{IProgressRepository}} | {{JsonProgressRepository}} | Infrastructure |
| {{ISettingsRepository}} | {{JsonSettingsRepository}} | Infrastructure |
| {{IRandom}} | {{SystemRandom}} | Core |
| {{IFoodSpawner}} | {{FoodSpawner}} | Core |

Los dos últimos no cruzan de capa: la interfaz está para poder reemplazarlos en los tests.

**Qué problema resuelve.** Core necesita teclas y disco, pero no puede conocer Unity.

**Cómo está implementado.** Interfaces chicas, de uno o dos métodos, declaradas junto a quien las usa. {{GameLoop}} recibe un `IInputReader` y no sabe si detrás hay un teclado.

**Ventajas.** Las reglas se prueban sin abrir una escena, y la dirección de las dependencias queda garantizada por las asambleas.

**Límites.** Es más indirecto de leer: para saber qué corre hay que mirar el armado. {{IConfirmReader}} tiene la forma pero no cumple la función: ver [[mejora-iconfirmreader]].

---
id: repositorio
tipo: patron
clase: patron
orden: 3
titulo: Repositorio
palabras: repository persistencia guardado
resumen: Leer y guardar detrás de una interfaz de dos métodos.
---
**Dónde.** {{IProgressRepository}} e {{ISettingsRepository}}, con sus versiones en JSON. {C}

**Qué problema resuelve.** Separa las reglas del dato (qué nivel es válido, cuándo guardar) de cómo se escribe un archivo.

**Cómo está implementado.** `TryLoad` devuelve si hay datos y `Save` escribe. El repositorio no conoce los rangos válidos: los aplica {{LevelProgression}} o {{SfxVolume}}.

**Ventajas.** Los tests usan un repositorio en memoria. Un archivo roto se resuelve en un solo lugar.

**Límites.** Es una versión mínima del patrón: guarda un único valor, no una colección. La escritura es directa y sin copia de respaldo; ver [[mejora-guardado]].

---
id: maquina-estados
tipo: patron
clase: patron
orden: 4
titulo: Máquina de estados con enum
palabras: state machine fsm estados transición switch
resumen: Un enum guarda el estado y un método por transición decide si es válida.
---
**Dónde.** {{GameStateMachine}} para la sesión y {{MenuFlow}} para las pantallas. {C}

**Qué problema resuelve.** Con varios booleanos (`enPausa`, `terminó`, `menúAbierto`) aparecen combinaciones imposibles. Un enum solo puede tener un valor.

**Cómo está implementado.** Cada cambio posible es un método. Si el estado actual no lo permite, devuelve `None`.

::codigo GameStateMachine.Resume

**No es** el patrón State clásico: no hay una clase por estado ni comportamiento polimórfico.

**Ventajas.** Pocas líneas, sin herencia, y todas las transiciones se prueban en una tabla.

**Límites.** Quien rutea la entrada tiene que repetir el `switch`: agregar un estado obliga a revisar {{GameBootstrap.Update}} y {{GameBootstrap.Apply}}. Con muchos estados se volvería difícil de seguir.

---
id: resultado-enum
tipo: patron
clase: patron
orden: 5
titulo: La decisión se devuelve, no se ejecuta
palabras: comando efecto resultado functional core imperative shell
resumen: La lógica devuelve un valor que nombra lo que pasó, y otra clase lo lleva a cabo.
---
**Dónde.** {{StateChange}}, {{MenuCommand}}, {{LevelTransitionChange}}, {{GraceChange}}, {{PanelChange}}, {{DeathCommand}} y {{StepOutcome}}. {C}

**Qué problema resuelve.** Si `GameStateMachine` pausara el reloj, tendría que conocerlo, y probarla exigiría armar medio juego.

**Cómo está implementado.** Los métodos devuelven un enum. {{GameBootstrap.Apply}}, {{GameBootstrap.ApplyMenu}} y {{GameBootstrap.ApplyTransition}} son los que actúan.

**No es** el patrón Command: el valor no lleva la acción adentro ni se puede guardar para deshacer.

**Ventajas.** La lógica se prueba comparando valores. Los efectos quedan juntos y en orden visible.

**Límites.** El compilador no obliga a tratar cada valor: un caso nuevo sin atender pasa en silencio.

---
id: observer
tipo: patron
clase: patron
orden: 6
titulo: Observer, en un solo lugar
palabras: evento event suscripción ticked
resumen: El reloj avisa que tocó un paso, sin saber quién escucha.
---
**Dónde.** {{TickDriver.Ticked}}, escuchado por {{GameBootstrap.OnTick}}. Es el único evento de C# entre sistemas. {C}

**Qué problema resuelve.** El reloj no debe conocer la partida: solo sabe de tiempo.

**Cómo está implementado.** Un `event Action`. La suscripción está en {{GameBootstrap.OnEnable}} y la baja en {{GameBootstrap.OnDisable}}, para no dejar una referencia colgada.

**Ventajas.** El reloj sirve para cualquier juego por pasos.

**Límites.** Las llamadas por evento no se ven siguiendo el código. El proyecto lo limita a este caso y usa valores de retorno para lo demás.

---
id: capas-dibujo
tipo: patron
clase: patron
orden: 7
titulo: Dibujo por capas sobre un canvas
palabras: compositing pintor layers render
resumen: Cada parte pinta sobre la misma grilla, de atrás hacia adelante.
---
**Dónde.** {{AsciiFrame.Compose}} ordena a {{BoardLayer}}, {{EatEffectLayer}}, {{LevelTransitionLayer}} y {{MenuLayer}} sobre un {{AsciiCanvas}}. {C}

**Qué problema resuelve.** Un solo método que decidiera qué letra va en cada lugar tendría que saber de tablero, menús y efectos a la vez.

**Cómo está implementado.** Cada capa tiene su método de dibujo y escribe donde quiere; la última gana. No hay una interfaz común de capa: el orden está escrito a mano.

**Ventajas.** Cada capa se prueba mirando el canvas, sin fuente ni pantalla.

**Límites.** Se pinta todo aunque quede tapado. Con este tamaño no pesa. {I}

---
id: vistas
tipo: patron
clase: patron
orden: 8
titulo: Vistas de solo lectura
palabras: interfaz segregación readonly encapsulamiento
resumen: Quien dibuja recibe una interfaz que solo permite mirar.
---
**Dónde.** {{IBoardView}} la implementa {{GameLoop}}; {{IMenuView}}, {{MenuDirector}}; {{IIntroView}}, {{IntroTimeline}}. {C}

**Qué problema resuelve.** Si el dibujo recibiera el `GameLoop` entero, podría avanzar la partida.

**Cómo está implementado.** La interfaz tiene solo propiedades de lectura y consultas. La implementa el mismo objeto: no se copian datos.

**Ventajas.** Los tests del dibujo usan un tablero de mentira con cualquier situación.

**Límites.** Mostrar un dato nuevo obliga a ampliar la interfaz y sus versiones de prueba.

---
id: paso-fijo
tipo: patron
clase: patron
orden: 9
titulo: Game loop de paso fijo
palabras: fixed timestep acumulador tick
resumen: El tiempo se junta y se gasta en pasos iguales.
---
**Dónde.** {{TickAccumulator.Advance}}, usado por {{TickDriver.Update}}. {C}

**Qué problema resuelve.** Que la velocidad del juego no dependa de los cuadros por segundo.

**Cómo está implementado.** Un acumulado de tiempo, con un tope de pasos por cuadro que descarta el atraso. El detalle está en [[reloj]].

**Ventajas.** Es determinista: la misma entrada en los mismos pasos da la misma partida, si la semilla es fija. {I}

**Límites.** Tras una traba larga, el juego pierde ese tiempo en vez de recuperarlo.

---
id: buffer-circular
tipo: patron
clase: patron
orden: 10
titulo: Buffer circular
palabras: ring buffer cola anillo memoria
resumen: Arreglos de tamaño fijo donde solo se mueve un índice.
---
**Dónde.** El cuerpo de {{SnakeModel}}, los giros de {{DirectionBuffer}} y los efectos de {{EatEffect.Trigger}}. {C}

**Qué problema resuelve.** Mover el cuerpo entero en cada paso, o pedir memoria nueva, cuesta más cuanto más larga es la víbora.

**Cómo está implementado.** El índice vuelve al principio con el resto de la división:

::codigo SnakeModel.SlotOf

**Ventajas.** Avanzar cuesta lo mismo con 3 segmentos que con 300, y no genera basura.

**Límites.** El tamaño máximo se decide al crear. En la víbora es el total de celdas que se pisan, así que alcanza siempre.

---
id: dirty-flag
tipo: patron
clase: patron
orden: 11
titulo: Redibujar solo si algo cambió
palabras: dirty flag rendimiento optimización
resumen: Una marca indica que hace falta dibujar, y se atiende una vez por cuadro.
---
**Dónde.** {{GameBootstrap._needsRedraw}} y {{GameBootstrap.LateUpdate}}. {C}

**Qué problema resuelve.** Pasarle un texto nuevo a TextMesh Pro es lo más caro del cuadro. {D} El proyecto midió unos 4 ms en el build.

**Cómo está implementado.** Quien cambia algo visible pone la marca. `LateUpdate` dibuja y la borra. {{MenuStep.NeedsRedraw}} trae la misma idea desde el menú.

**Ventajas.** Con el menú quieto solo se redibuja cuando parpadea la cabeza de la víbora del título ({{MenuDirector.AdvanceHeadBlink}}).

**Límites.** Si alguien cambia algo visible y olvida marcar, la pantalla queda vieja sin ningún error.

---
id: config-asset
tipo: patron
clase: patron
orden: 12
titulo: Asset de Unity convertido en datos fijos
palabras: scriptableobject configuración inmutable
resumen: Se edita un ScriptableObject y el juego usa una copia validada que no cambia.
---
**Dónde.** {{LevelAsset.ToDefinition}} crea {{LevelDefinition}}; {{MenuConfig.ToTimings}} crea {{MenuTimings}}. {C}

**Qué problema resuelve.** Las reglas no pueden usar un `ScriptableObject`, porque Core no conoce Unity.

**Cómo está implementado.** El asset es solo para editar. Al cargar se valida y se convierte. {{AsciiPalette}} es la excepción: se usa directo, porque vive en Presentation.

**Ventajas.** El editor trabaja en unidades cómodas y el juego recibe datos ya revisados.

**Límites.** Un dato nuevo se agrega en dos lugares, el asset y su copia.

---
id: logica-pura
tipo: patron
clase: principio
orden: 20
titulo: Lógica sin Unity, con el tiempo por parámetro
palabras: humble object testeable c# puro separación
resumen: Lo que se puede equivocar está en clases que se prueban sin abrir una escena.
---
**Dónde.** Todo Core, y en Presentation: {{IntroTimeline}}, {{LevelTransition}}, {{EatEffect}}, {{MenuDirector}}, {{PanelTransition}}, {{RayEffect}}, {{ResumeGrace}} y {{DeathLock}}. {C}

**La idea.** Estas clases no leen `Time.deltaTime`: lo reciben. Un test puede pasarles medio segundo y mirar qué dicen.

Los componentes de Unity quedan finos. {{TickDriver}} es el ejemplo más claro: la cuenta está en {{TickAccumulator}}. Es la idea del patrón Humble Object, aunque el código no lo nombra. {I}

**El costo.** Más clases y más paso de datos entre ellas.

---
id: dependencias-adentro
tipo: patron
clase: principio
orden: 21
titulo: Las dependencias apuntan hacia las reglas
palabras: arquitectura limpia capas asmdef solid
resumen: Infrastructure conoce a Core; Core no conoce a nadie.
---
**Dónde.** Los `.asmdef`. {{archivo:Assets/Scripts/Core/Vibora.Core.asmdef#noEngineReferences}} impide además que Core use Unity. {C}

**La idea.** Las reglas cambian por razones del juego, no porque cambió una librería.

**Cómo se sostiene.** Lo comprueba el compilador: una referencia al revés no compila. El diagrama está en [[arquitectura#las-capas]].

**El costo.** Un dato que solo conoce el dibujo, como el tamaño máximo de un nivel, tiene que viajar como parámetro.

---
id: validar-borde
tipo: patron
clase: principio
orden: 22
titulo: Lo que viene de afuera se valida al entrar
palabras: errores validación defensivo robustez
resumen: Archivos, assets y referencias se revisan una vez, en el borde.
---
**Dónde.** {{LevelValidator.Validate}}, {{GameBootstrap.Awake}}, {{LevelProgression.LevelProgression|LevelProgression}} y los repositorios. {C}

**La idea.** Hay dos tipos de problema con dos respuestas:

| Origen | Respuesta |
|---|---|
| Archivo del jugador | Se tolera: se avisa y se usa un valor razonable |
| Asset o escena del proyecto | Se detiene el juego con todos los errores juntos |
| Llamada incorrecta en el código | Excepción en el constructor |

**El costo.** Un nivel mal hecho impide jugar los demás. Es a propósito: el error no llega al jugador sin que alguien lo vea.

---
id: convencion-codigo
tipo: patron
clase: convencion
orden: 30
titulo: Estilo del código
palabras: nombres nullable sealed estilo
resumen: Nullable activo, clases selladas y nombres en inglés con mensajes en español.
---
- **Null explícito.** Cada asamblea activa la revisión de null con un {{archivo:Assets/Scripts/Core/csc.rsp|csc.rsp}}. {C}
- **Clases `sealed`** por defecto y campos `readonly` cuando se puede.
- **Nombres en inglés, textos en español.** Los mensajes de error, los tooltips y los tests están en español. {{SfxPlayer}} tiene algunos nombres en español ({{SfxPlayer.CrearTono}}), una excepción.
- **Campos privados con `_`** y `[SerializeField]` en lugar de campos públicos.
- **Constructores que revisan sus argumentos** y fallan con un mensaje que dice qué se esperaba.
- **Sin reservar memoria por cuadro.** Los arreglos y textos se piden al cargar.
- **Los tests se llaman por situación y resultado**, por ejemplo `ConLaCargaEnElPrimerCuadro_LaIntroSeVeEntera`.

---
id: convencion-comentarios
tipo: patron
clase: convencion
orden: 31
titulo: Marcas en los comentarios
palabras: emoji símbolos comentarios leyenda
resumen: Qué significan los símbolos que aparecen en el código.
---
Los comentarios explican el porqué y usan símbolos fijos. {C} El significado es el que se deduce de cómo se usan. {I}

| Marca | Uso |
|---|---|
| 📖 | Por qué se hizo así |
| 🧩 | El concepto o el problema que se resuelve |
| 🔴GC | Relacionado con no generar basura en memoria |
| 🟡PERF | Una consideración de rendimiento |
| ⚠️API | Depende de un comportamiento de Unity o TextMesh Pro |
| ⚠️SOLID | Una decisión sobre responsabilidades |

«Regla N» y «criterio N» remiten a las specs de `docs/specs/`. «B01» y similares, a {{archivo:docs/bugs.md}}.

---
id: mejora-bootstrap
tipo: patron
clase: mejora
orden: 40
titulo: GameBootstrap concentra mucho
palabras: deuda refactor god class acoplamiento
resumen: Arma el juego, rutea la entrada, ejecuta efectos y maneja transiciones.
---
**Observación.** {C} {{GameBootstrap}} es la clase con más dependencias. Reúne el armado, el ruteo por estado ({{GameBootstrap.Update}}), los efectos ({{GameBootstrap.Apply}}, {{GameBootstrap.ApplyMenu}}) y las transiciones ({{GameBootstrap.UpdateTransition}}).

**Consecuencia.** {I} Ningún test la cubre directamente, porque necesita la escena. El ruteo es lógica que se puede equivocar y hoy solo se comprueba jugando.

**Opción.** {R} Separar el ruteo y los efectos en una clase que reciba interfaces, y dejar el componente solo con el armado. Conviene hacerlo cuando aparezca un estado nuevo, no antes: el código actual está ordenado y comentado.

---
id: mejora-iconfirmreader
tipo: patron
clase: mejora
orden: 41
titulo: Una interfaz que nadie usa como tal
palabras: deuda d5 interfaz
resumen: IConfirmReader existe, pero quien confirma usa la clase concreta.
---
**Observación.** {C} {{IConfirmReader}} la implementa {{InputSystemReader}}, pero `GameBootstrap` guarda el tipo concreto. El proyecto la tiene anotada como deuda D5 en {{archivo:docs/mapa.md#**D5**|docs/mapa.md}}.

**Consecuencia.** Hace pensar que hay un punto de reemplazo que no existe.

**Opción.** {R} Quitarla, o usarla si se separa el ruteo de `GameBootstrap`.

---
id: mejora-rayo
tipo: patron
clase: mejora
orden: 42
titulo: El rayo del tablero quedó sin uso
palabras: deuda d15 código muerto
resumen: BoardLayer conserva un efecto que el juego ya no dispara.
---
**Observación.** {C} Ninguna clase de producción llama a {{BoardLayer.TriggerRay}} ni a {{BoardLayer.AdvanceRay}}. Los usa el test golden. Es la deuda D15.

**Consecuencia.** Quien lea `BoardLayer` puede creer que comer dispara un rayo. Lo que corre es {{EatEffect}}.

**Opción.** {R} Borrarlo el día que se regenere el golden. {D} El proyecto decidió no hacerlo por ahora.

---
id: mejora-paleta
tipo: patron
clase: mejora
orden: 43
titulo: Dos juegos de colores por defecto
palabras: deuda d6 colores paleta
resumen: Los colores escritos en C# no coinciden con los del asset.
---
**Observación.** {C} Los campos de {{AsciiPalette}} tienen valores iniciales distintos de los de {{archivo:Assets/Settings/AsciiPalette.asset}}. El que más confunde es {{AsciiPalette._ray}}. Es la deuda D6.

**Consecuencia.** Cambiar el valor en el código no cambia el juego.

**Opción.** {R} Copiar los del asset al código, o dejar un comentario junto a los campos.

---
id: mejora-guardado
tipo: patron
clase: mejora
orden: 44
titulo: El guardado puede quedar a medias
palabras: json corrupto versión migración atómico
resumen: Se escribe directo sobre el archivo y la versión no se revisa.
---
**Observación.** {C} {{JsonProgressRepository.Save}} usa `File.WriteAllText` sobre el archivo definitivo. Además escribe `version`, pero {{JsonProgressRepository.TryLoad}} no la mira.

**Consecuencia.** {I} Un corte justo durante la escritura podría dejar un archivo incompleto. El juego lo tolera, pero empezaría desde el nivel 1. Es poco probable: se escriben pocos bytes y pocas veces.

**Opción.** {R} Escribir en un archivo temporal y reemplazar al final. Revisar la versión cuando exista una segunda.

---
id: mejora-pruebas
tipo: patron
clase: mejora
orden: 45
titulo: Huecos en los tests
palabras: deuda d4 d14 cobertura tests
resumen: Falta cobertura del Inspector de niveles y del armado.
---
**Observación.** {C}

- {{LevelAssetEditor}} no tiene tests: es la deuda D14.
- `Vibora.Core.Tests` también prueba clases de Infrastructure: es la deuda D4. El nombre confunde.
- No hay tests de PlayMode, así que nada automático comprueba la escena armada.

**Opción.** {R} Un test que abra `Game.unity` y revise que las referencias del Inspector estén asignadas cubriría el vínculo más frágil con poco esfuerzo.

---
id: mejora-paquetes
tipo: patron
clase: mejora
orden: 46
titulo: Paquetes que el código no referencia
palabras: dependencias manifest limpieza
resumen: El manifiesto trae paquetes de la plantilla que ninguna asamblea propia usa.
---
**Observación.** {C} Entre ellos hay animación 2D, tilemaps, timeline y visual scripting. La lista completa está en [[dependencias#paquetes]].

**Consecuencia.** {I} Alargan la importación del proyecto. No se comprobó si alguno afecta al tamaño del build.

**Opción.** {R} Quitarlos de a uno, compilando y corriendo los tests entre medio. Que ninguna asamblea los nombre no alcanza para asegurar que sobran.
