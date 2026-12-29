# Recolección de manzanas

- Estado: terminada el 2026-12-29 (aprobada el mismo día)
- Fecha: 2026-12-28
- Motor: Unity 6000.5.7f1

## Resumen

Comer una manzana pasa a ser un pequeño acontecimiento, hecho solo con caracteres del juego. En el paso en que come, la cabeza se pone roja un instante. Desde la celda donde comió se abren dos anillos en rombo, como una gota en el agua. La manzana baja por adentro del cuerpo, de la cabeza a la cola, y se digiere por el camino. La manzana nueva aparece con un destello y el contador del HUD destella al subir. El rayo magenta que hoy sale al comer se quita; el de los menús y la intro se queda.

## Por qué

Comer es la acción que más se repite: de 9 a 24 veces por nivel. Hoy da tres cosas:

- el sonido de comer;
- un rayo que se va por la fila y la columna;
- un número que cambia en el HUD.

En la celda donde comiste no pasa nada, la víbora crece sin que se note y la manzana nueva aparece de golpe en otro lado, así que hay que buscarla con la vista. La feature refuerza el game feel del bucle principal y hace más legible dónde está la manzana siguiente.

## Experiencia del jugador

Todo en el tiempo del juego, con la víbora a 6-12 pasos por segundo (83-166 ms por paso). Nada frena ni demora el movimiento.

| Momento | Qué se ve | Qué comunica |
|---|---|---|
| 0 ms, el paso en que come | La cabeza `@` se pone roja 100 ms. Suena el de comer, como hoy | "La tengo en la boca": feedback donde está la vista |
| 0-400 ms | Un anillo en rombo se abre desde la celda donde comió, hasta 4 celdas, a velocidad pareja. Cada celda se enciende y se apaga con un degradé, pasando por `o`, `°` y `·`, y cuanto más lejos, más débil. Un segundo anillo lo sigue 100 ms después | La gota en el agua: suavidad, el instante se expande |
| 0-500 ms | La manzana `0` roja baja por el cuerpo de la cabeza a la cola, siguiendo cada curva. A mitad de camino se vuelve una `O` verde clara. Se desliza a velocidad pareja, sin saltos | La víbora está viva y digiere; se entiende por qué crece |
| ~500 ms | El bocado llega a la cola, se ve en ella un instante y se va | "Creció" |
| 0-500 ms | La manzana nueva aparece en su celda como `·`, después `+` y a los 120 ms ya es `0`, que destella en amarillo y vuelve a su rojo. Un anillo en rombo se cierra sobre ella desde 2 celdas, al revés del que se abre donde se comió | Dónde está la próxima, sin buscarla: la vista va de un anillo al otro |
| 0-600 ms | `MANZANAS 5/12` se pone del rojo de la manzana, con el número entre corchetes (`MANZANAS[5/12]`), y vuelve al amarillo | Progreso confirmado, aunque no se mire el HUD |

Tres comidas seguidas se leen como un tren de manzanas bajando por el cuerpo, con anillos que se superponen sin taparse. Ninguna animación dura más de 0,6 segundos, con el ritmo de las animaciones al 100 %. Con el ritmo actual (120 %), todo dura 1,2 veces eso.

## Reglas

1. Todo se dispara en el paso en que `GameLoop.Step` come y el nivel no se gana. Comer la última manzana no dispara nada: manda la celebración de nivel completado, que ya existe.
2. El rayo de comer deja de dispararse. El rayo de los menús, la intro y la celebración (`CellKind.Ray`) no cambia.
3. Los anillos se centran en la celda donde comió, que es la cabeza en ese paso. La distancia es Manhattan, como la de la onda del final.
4. El frente del anillo avanza a velocidad pareja y llega al radio al 75 % de la duración. Cada celda se enciende mientras el frente viene desde la celda anterior y se apaga en el 25 % restante. La fuerza va de 1 junto al centro a 0,5 en el radio. Elige el tono (12 por degradé) y el glifo: más de 2/3 `o`, más de 1/3 `°`, el resto `·`.
5. Los anillos pintan solo piso libre: nunca la víbora, la manzana, la pared, el contorno, el negro de afuera ni el HUD.
6. Si dos anillos caen en la misma celda, gana el más fuerte, con sus colores: el de comer va en tres magentas y el de la manzana nueva, en rojo y naranja.
7. El bocado va por índice de segmento, no por celda, y con decimales: `1 + n × p`, menos la parte del paso de la víbora que ya pasó, con n el largo actual. Sin ese descuento, el cuerpo lo adelanta en cada paso y se ve ir y venir. Entre dos segmentos, el color se reparte según la cercanía y el glifo va en el que tiene más de la mitad.
8. El bocado se dibuja como la manzana (`0`, rojo) mientras `p` < 50 %, y como `O` verde claro desde ahí.
9. La cabeza roja dura 100 ms desde el paso en que come y se apaga con un degradé. Si come de nuevo antes, el tiempo vuelve a empezar.
10. La manzana nueva se dibuja `·` los primeros 60 ms y `+` los 60 siguientes. Desde ahí es la de siempre, pero destella en el amarillo del HUD hasta que termina su anillo. El anillo se cierra desde 2 celdas en 500 ms, con las mismas reglas de los de comer (4, 5 y 6) pero al revés: empieza débil lejos y llega con toda. Cada comida reinicia todo, porque la manzana es otra.
11. El contador destella 600 ms junto con la palabra MANZANAS: va del rojo de la manzana al amarillo del HUD. El número va entre corchetes, que ocupan los dos espacios que ya tenía. Cada comida lo reinicia. Al perder no se dibuja, porque el cartel ya dice otra cosa.
12. Puede haber hasta 3 pares de anillos y 4 bocados a la vez. Si se pasa, el nuevo reemplaza al más viejo.
13. Los efectos siguen corriendo en la pausa (decisión del desarrollador, como el rayo de antes), debajo del panel.
14. Al chocar, el bocado y la cabeza roja se cortan (la víbora muerta no digiere). Los anillos, el destello de la manzana y el del contador terminan solos.
15. Reintentar, REINICIAR NIVEL, cambiar de nivel, volver al menú principal y empezar la celebración apagan todos los efectos.
16. Los tiempos no dependen de la velocidad de la víbora ni de los cuadros por segundo: avanzan con el tiempo real (`Time.unscaledDeltaTime`).

## Parámetros ajustables

Los tiempos van en `MenuConfig`, en una sección nueva "Comer", en milisegundos. Llegan en segundos a `MenuTimings` y se escalan por el ritmo de las animaciones, como el resto de las animaciones. Los glifos y colores van en `AsciiPalette`.

| Parámetro | Valor inicial | Rango | Unidad | Dónde vive |
|---|---|---|---|---|
| Duración del anillo | 400 | 200-800 | ms | `MenuConfig._eatRingMs` |
| Radio del anillo | 4 | 2-8 | celdas | `MenuConfig._eatRingRadius` (no se escala) |
| Retraso del segundo anillo | 100 | 0-300 (0 = sin segundo anillo) | ms | `MenuConfig._eatRingEchoMs` |
| Viaje del bocado | 500 | 250-900 | ms | `MenuConfig._eatBiteMs` |
| Dónde se digiere | 50 | 0-100 | % del viaje | `MenuConfig._eatDigestPercent` (no se escala) |
| Cabeza roja | 100 | 0-200 (0 = apagado) | ms | `MenuConfig._eatHeadFlashMs` |
| Cada paso del destello de la manzana nueva | 60 | 0-120 (0 = apagado) | ms | `MenuConfig._eatFoodPopStepMs` |
| Anillo y destello de la manzana nueva | 500 | 0-1000 (0 = apagado) | ms | `MenuConfig._eatFoodRingMs` |
| Radio del anillo de la manzana nueva | 2 | 2-8 | celdas | `MenuConfig._eatFoodRingRadius` (no se escala) |
| Destello del contador | 600 | 0-1000 (0 = apagado) | ms | `MenuConfig._eatCounterFlashMs` |
| Anillo de comer, cerca | `o`, magenta claro (1, 0.3, 1) | — | glifo y color | `AsciiPalette._eatRingNear` |
| Anillo de comer, medio | `°`, fucsia (1, 0, 0.8) | — | glifo y color | `AsciiPalette._eatRingMid` |
| Anillo de comer, lejos | `·`, magenta violeta (0.72, 0.2, 0.85) | — | glifo y color | `AsciiPalette._eatRingFar` |
| Anillo de la manzana nueva | `o` rojo (1, 0.05, 0), `°` naranja (1, 0.45, 0.2), `·` rojo (0.85, 0.25, 0.12) | — | glifo y color | `AsciiPalette._foodRingNear`, `_foodRingMid`, `_foodRingFar` |
| Bocado digerido | `O`, verde claro (0.7, 1, 0.5) | — | glifo y color | `AsciiPalette._eatDigest` |
| Cabeza que come | `@`, rojo (1, 0.05, 0) | — | glifo y color | `AsciiPalette._eatHead` |
| Manzana naciendo, paso 1 | `·`, rojo (1, 0.05, 0) | — | glifo y color | `AsciiPalette._foodSeed` |
| Manzana naciendo, paso 2 | `+`, rojo (1, 0.05, 0) | — | glifo y color | `AsciiPalette._foodSprout` |

El bocado sin digerir usa el estilo de la manzana (`CellKind.Food`). El contador y la manzana nueva destellan con los colores del otro (`CellKind.Food` y `CellKind.Hud`): si cambian en la paleta, cambian también acá.

Fijos en código, con su motivo:
- 3 pares de anillos y 4 bocados a la vez: arreglos fijos sin basura, y en LA CELDA, el nivel con más manzanas seguidas, no se juntan más de 2 o 3.
- Las curvas: velocidad pareja en el anillo y en el bocado, porque frenar en una grilla tan gruesa se ve como un tirón; el anillo reparte 75 % de viaje y 25 % de estela (con más estela, los dos anillos se funden en una mancha).

## Controles

No hay controles nuevos.

## Feedback

- **Visual:** lo de la tabla de "Experiencia del jugador", todo con glifos del juego y colores de `AsciiPalette`.
- **Sonido:** el de comer de siempre, sin cambios. Subir el tono con cada manzana queda fuera de alcance.
- **Lo que se quita:** el rayo magenta al comer.

## Casos límite

- **Comer dos veces seguidas** (manzana pegada a la anterior): segundo par de anillos y segundo bocado; la cabeza, el contador y la manzana nueva reinician su destello (reglas 9 a 12).
- **Comer cerca de una pared o del borde:** el anillo se recorta (regla 5); la duración no cambia.
- **Víbora corta:** después de comer mide al menos 4, porque el largo inicial mínimo es 3. Con n = 2 el bocado va solo al segmento 1; con n = 1 no hay bocado.
- **Comer la última manzana:** nada de esto; arranca la celebración (regla 1).
- **Chocar justo después de comer:** regla 14. El golpe de la muerte no se ensucia con un bocado sobre la víbora muerta.
- **Pausa:** siguen corriendo debajo del panel (regla 13). Al continuar, la gracia de 300 ms no los afecta.
- **Volver al menú, reintentar o cambiar de nivel:** se apagan (regla 15). No queda un anillo del nivel anterior en el nuevo.
- **Un cuadro largo** (carga, Alt+Tab): `Advance` con un delta grande termina los efectos de una vez, sin estados intermedios raros.
- **La manzana nueva aparece dentro de un anillo:** gana la manzana; el anillo no la tapa (regla 5).
- **Velocidad máxima** (12 pasos por segundo): en 500 ms la víbora avanza 6 celdas, y el bocado igual llega a la cola porque va por índice.

## Fuera de alcance

- Cambiar el sonido de comer o variar su tono con el progreso.
- Barra o indicador de progreso aparte del contador.
- Efectos al chocar, al pausar o en los menús.
- Cambiar el rayo de los menús, la intro o la celebración.
- Borrar el código del rayo de `BoardLayer`: lo fija el golden (ver Diseño técnico).
- Manzanas de otros tipos u otros efectos por nivel.

## Diseño técnico

Sigue el patrón de las transiciones de nivel: una clase pura que lleva el tiempo, una capa que dibuja y `GameBootstrap` que conecta todo en un solo lugar.

**Escenas y assets.** Ninguna escena ni prefab nuevo. Se tocan:
- `AsciiPalette.asset`: 10 estilos nuevos;
- `MenuConfig.asset`: la sección "Comer".

Los dos se guardan con la API del editor.

**Scripts**

| Script | Asamblea | Qué hace |
|---|---|---|
| `Presentation/EatEffect.cs` (nuevo) | Presentation, C# puro | El tiempo de los efectos de una comida. `Trigger(GridPos origin, int snakeLength)`, `Advance(float deltaTime)` (devuelve true mientras haya que redibujar), `Clear()`, `IsActive`. Consultas para la capa: `RingAt(GridPos)`, `BiteAt(int segment, out bool digested)`, `HeadFlash`, `CounterFlash`, `FoodFlash`, `FoodRingAt(int distance)` (fuerzas de 0 a 1), `StepProgress` (cuánto del paso de la víbora ya pasó), `FoodStage` (semilla, brote o normal). Lleva 3 anillos y 4 bocados en arreglos fijos de structs. Recibe `MenuTimings` en el constructor. No lee `Time` |
| `Presentation/EatEffectLayer.cs` (nuevo) | Presentation, C# puro | Pinta sobre el `AsciiCanvas`, después del tablero y antes del menú. Los anillos solo en piso libre (`Grid.IsWalkable`, sin víbora ni manzana). El bocado en `SnakeSegment(i)`, la cabeza en `SnakeHead`, la manzana en `TryGetFood`, el contador en `HudStateColumn`..`HudCounterEnd` de `BoardLayer`. Usa la posición del nivel en el cuadro (`LevelColumn`, `LevelRow`) |
| `AsciiPalette` | Presentation | 10 `CellKind` nuevos al final del enum (no cambia ningún valor existente): `EatRingNear`, `EatRingMid`, `EatRingFar`, `EatDigest`, `EatHead`, `FoodSeed`, `FoodSprout`, `FoodRingNear`, `FoodRingMid`, `FoodRingFar`. `Shade(ColorRamp, fuerza)` da los tonos de los degradés, precalculados |
| `MenuConfig` / `MenuTimings` | Presentation | La sección "Comer" de la tabla de parámetros |
| `AsciiFrame` | Presentation | Tiene un `EatEffectLayer`. `Compose(..., LevelTransition? transition = null, EatEffect? eat = null)` lo dibuja en `DrawBackground`, solo cuando se dibuja el tablero |
| `AsciiRenderer` | Presentation | `Render(..., eat)` lo pasa al frame. Se borra `TriggerRayEffect`, que queda sin uso |
| `GameBootstrap` | Infrastructure | Ver abajo |

**Conexión** (sin eventos C#, como manda el proyecto):
- `OnTick`: si comió y el nivel no se ganó, `_eat.Trigger(_loop.SnakeHead, _loop.SnakeLength)` en lugar de `_renderer.TriggerRayEffect(...)`. Si chocó, `_eat.StopBites()` (regla 14).
- `Update`: `if (_eat.Advance(Time.unscaledDeltaTime)) _needsRedraw = true;`. Corre también en la pausa (regla 13).
- `BuildNewGame`, `ShowCurrentLevel`, `StartCelebration` y la vuelta al menú principal llaman a `_eat.Clear()`.
- `LateUpdate`: deja de mirar `HasActiveRayEffect`; redibuja solo con `_needsRedraw`.

**El rayo de comer en `BoardLayer`.** `TriggerRay`, `AdvanceRay` y `HasActiveRay` se quedan sin uso en el juego, porque el golden (`frames-golden.txt`, que no se regenera) dispara el rayo al comer y fija sus huellas. Es la misma situación que la víbora ganada pintada como muerta y que `HudInfo.Classic`. Se anota en el mapa como deuda elegida.

**Datos.** No se guarda nada; no cambia ningún archivo de guardado.

**Rendimiento.** Por cuadro, con efectos vivos:
- anillos: se recorre el piso (como mucho 46×25 celdas), igual que la onda del final, mirando la distancia a hasta 3 centros;
- bocados: hasta 4 segmentos;
- el resto, unas pocas celdas.

Todo con aritmética sobre structs y sin basura (🔴GC). Con efectos vivos se redibuja en todos los cuadros, como hacía el rayo: es lo que los hace fluidos. El rayo redibujaba hasta 1,1 s; los efectos duran a lo sumo 0,72 s. Medido en el editor: 0,1 ms de armar el cuadro y 3,5 ms de TMP.

**Plataformas.** Solo PC (`.gamedev/config.json`). Nada específico.

## Criterios de aceptación

1. Dado un `EatEffect` recién disparado, cuando pasa el tiempo, entonces el anillo se abre hasta R y se apaga desde adentro; ninguna celda cambia más de un tercio de su fuerza de un cuadro al otro, a 60 por segundo. *(unitario)*
2. Dado un anillo, cuando una celda se va apagando, entonces pasa por `o`, `°` y `·`. *(unitario)*
3. Dados dos anillos superpuestos, cuando una celda está en los dos, entonces gana el más fuerte. *(unitario)*
4. Dado el retraso del segundo anillo en 0, cuando se come, entonces hay un solo anillo. *(unitario)*
5. Dada una víbora de largo n, cuando el bocado viaja, entonces va del segmento 1 a la cola y nunca retrocede sobre el tablero; antes del 50 % se dibuja como la manzana y desde el 50 %, digerido. *(unitario)*
6. Dadas 5 comidas seguidas, cuando se miran los efectos, entonces hay 3 pares de anillos y 4 bocados, los más nuevos. *(unitario)*
7. Dado un efecto vivo, `Advance` devuelve true en cada cuadro y una vez más al apagarse; después, false. *(unitario)*
8. Dado un nivel con paredes, cuando se dibuja un anillo junto a la pared, entonces no pinta la pared, el contorno, el negro de afuera, la víbora, la manzana ni el HUD. *(unitario, `EatEffectLayer`)*
9. Dada una comida recién hecha, cuando se dibuja el primer cuadro, entonces la cabeza está roja, la manzana nueva es `FoodSeed` y el HUD dice `MANZANAS[n/m]` en rojo; a los 60 ms la manzana es `FoodSprout` y a los 120 ms, la de siempre destellando. El anillo de la manzana llega a las celdas pegadas a ella sin taparla. *(unitario)*
10. Dada una víbora que acaba de chocar, cuando se dibuja, entonces no hay bocado ni cabeza roja. *(unitario)*
11. Dado `Clear`, cuando se dibuja, entonces el cuadro es idéntico al de un tablero sin efectos. *(unitario)*
12. Dados efectos vivos en un nivel en L, cuando se llama a `Compose`, entonces no se reserva memoria. *(unitario, como el criterio 13 de niveles)*
13. Dado el golden del renderer viejo, cuando corren los tests, entonces pasa sin regenerarlo. *(unitario)*
14. Dada una partida, cuando se come una manzana que no es la última, entonces no aparece el rayo magenta y sí los anillos, el bocado, la cabeza roja y los dos destellos. *(playtest)*
15. Dada una comida con la víbora a velocidad máxima, cuando se juega, entonces la víbora no se frena ni salta un paso. *(playtest)*
16. Dada la última manzana del nivel, cuando se come, entonces arranca la celebración de siempre y no hay anillos ni bocado. *(playtest: `GameBootstrap` no tiene tests)*
17. Dado un Development Build con el Profiler, cuando se comen varias manzanas seguidas, entonces no hay GC propio por cuadro. *(build)*
18. Dados el menú principal, la intro y la confirmación de un ítem, cuando se usan, entonces el rayo de los menús se ve como antes. *(playtest y los tests del menú sin cambios)*

## Plan de tests

- **Unitarios** (`Vibora.Presentation.Tests`):
  - `EatEffectTests`: radios y glifos, eco, superposición, bocado por segmento y digestión, límites de 3 y 4, `Advance` que avisa solo cambios visibles, `Clear`, `StopBites`, delta grande, duraciones en 0.
  - `EatEffectLayerTests`: con un nivel de 14×9 en el cuadro de 96×27, como `LevelTransitionLayerTests`, qué pinta y qué no en cada celda.
  - `AsciiFrameTests`: `Compose` sin basura con efectos.
  - `MenuConfigTests`: la sección "Comer" se escala por el ritmo, salvo el radio y el porcentaje.
  - `AsciiPaletteTests` o `FontAssetTests`: los 7 glifos nuevos existen en la fuente (Latin-1).
- **El golden** sigue verde sin regenerarlo.
- **Fuera de Play, por MCP:** una secuencia de cuadros con los assets reales en EL PATIO, comiendo dos veces seguidas, para mirar la animación cuadro a cuadro.
- **Playtest:**
  - ¿Se nota dónde está la manzana nueva sin buscarla?
  - ¿El bocado se ve en LA CELDA, con la víbora larga y enroscada?
  - ¿Tres comidas seguidas se ven limpias o amontonadas?
  - ¿Los 500 ms del bocado se sienten largos?

## Tareas

1. **Paleta:** los 7 `CellKind` y sus estilos en `AsciiPalette`, con los valores de la tabla. El asset se guarda con el editor. Test de glifos en la fuente. El golden sigue verde.
   **Hecha (2026-12-29):** los 7 tipos van al final de `CellKind` (9 a 15) y sus estilos, en la sección "Comer una manzana" del Inspector de la paleta. Todavía no los dibuja nadie: el juego se ve igual. 8 tests nuevos en `AsciiPaletteTests`: el glifo de cada tipo, y que todos los glifos del asset del juego existan en la fuente. 1095 de 1095, golden idéntico.
2. **Tiempos:** la sección "Comer" en `MenuConfig` y `MenuTimings`, más el test de escala. El asset se guarda con el editor.
   **Hecha (2026-12-29):** los 8 valores están en la sección "Comer (ms)" del Inspector de `MenuConfig`, con los rangos de la tabla, y llegan a `MenuTimings` con el prefijo `Eat`. Todavía no los usa nadie. 1096 de 1096, golden idéntico.
3. **`EatEffect`, anillos:** `Trigger`, `Advance` con aviso de cambios, `RingAt`, eco y límite de 3. Criterios 1 a 4, 6 y 7.
   **Hecha (2026-12-29):** `RingAt` devuelve `EatRingCell` (ninguno, cerca, medio o lejos) y la capa lo traduce a `CellKind`. Cada par de anillos es un struct, con el eco calculado a partir de la misma edad. Los pares se pisan en ronda: como duran todos lo mismo, el siguiente lugar es siempre uno libre o el más viejo. 27 tests nuevos en `EatEffectTests`. Todavía no lo usa nadie. 1123 de 1123, golden idéntico.
4. **`EatEffect`, el resto:** bocados con su límite de 4, cabeza, contador, manzana nueva, `StopBites` y `Clear`. Criterios 5 a 7.
   **Hecha (2026-12-29):** `Trigger` recibe también el largo de la víbora, que solo cambia al comer: así `Advance` sabe cuándo un bocado pasa de segmento, y `BiteAt` no lo necesita. La cabeza, el contador y la manzana nueva comparten un solo reloj, porque empiezan juntos y cada comida los reinicia. Si dos bocados caen en el mismo segmento, se ve el que todavía es manzana. 28 tests nuevos (55 en `EatEffectTests`). Todavía no lo usa nadie. 1151 de 1151, golden idéntico.
5. **`EatEffectLayer` y `AsciiFrame`:** la capa, `Compose(..., eat)` y `Render(..., eat)`. Criterios 8 a 13.
   **Hecha (2026-12-29):** la capa va entre el tablero y las transiciones. Pintar una celda del nivel pasó a `BoardLayer.PutLevelCell`, que ahora comparten esta capa y `LevelTransitionLayer`. Con la cabeza apagada en su parpadeo (la pausa) tampoco se ve roja. La foto del barrido se saca sin efectos. 23 tests nuevos: 21 en `EatEffectLayerTests` y 2 de memoria en `AsciiFrameTests`. `GameBootstrap` todavía no pasa el efecto: el juego se ve igual. 1174 de 1174, golden idéntico.
6. **`GameBootstrap`:** disparar al comer en lugar del rayo, apagar en los casos de la regla 15, cortar el bocado al chocar, `Advance` en `Update` y redibujo por cambios. Se borra `AsciiRenderer.TriggerRayEffect`. Secuencia de cuadros por MCP con los assets reales.
   **Hecha (2026-12-29), falta el playtest:** `Trigger` en `OnTick`, salvo en la última manzana; `Advance` al principio de `Update`, en cualquier estado; `Clear` en `BuildNewGame` (reintentar, reiniciar y cambiar de nivel), `StartCelebration` y la vuelta al menú; `StopBites` al chocar. `AsciiRenderer` ya no sabe nada del rayo. Secuencia con los assets reales, simulada fuera de Play a 60 cuadros por segundo: EL PATIO (9 comidas) y LA CELDA (18, dos de ellas a 284 ms), sin ninguna celda magenta y con textos de hasta 4.251 caracteres de los 10.368 reservados. 1174 de 1174, golden idéntico.
   **Ajuste tras el playtest (2026-12-29):** se sentía trabado. El anillo cambiaba solo 4 veces en 480 ms y el bocado retrocedía en 56 de 179 movimientos. Ahora los efectos van con degradés, que cambian en todos los cuadros, y el bocado descuenta el paso de la víbora (`TickDriver.StepProgress`): 0 retrocesos. También se aclaró el rojo lejano. Textos de hasta 4.458 caracteres. 1180 de 1180, golden idéntico.
   **Segundo ajuste (2026-12-29):** el destello del contador (amarillo a blanco, 150 ms) y el de la manzana nueva (`·` y `+`, 120 ms) no se percibían. El contador ahora cambia de color junto con su texto y lleva corchetes, 600 ms; sobre la manzana nueva se cierra un anillo y ella destella en amarillo, 500 ms. Textos de hasta 5.056 caracteres. 1191 de 1191, golden idéntico.
   **Tercer ajuste (2026-12-29), a pedido:** el anillo de comer pasa a tres magentas distintos y el de la manzana nueva, que conserva sus rojos con colores propios en la paleta, baja de 4 a 2 celdas. 1195 de 1195, golden idéntico.
7. **Build y cierre:** Development Build con el Profiler (criterio 17), playtest (14 a 16 y 18), y actualizar `docs/mapa.md`, la deuda del rayo en `BoardLayer` y las decisiones de `CLAUDE.md`: la del rayo de comer en la pausa pasa a ser la de los efectos de comer.
   **Hecha (2026-12-29):** Development Build sin errores ni avisos (170 MB) y documentos al día. Criterio 17 cumplido con la captura del Profiler: tres comidas y 0 B en todos los cuadros de juego (detalle en `docs/mapa.md`). Playtest de cierre aprobado por el desarrollador (14 a 16 y 18).

## Riesgos

- **Que se vea amontonado** en niveles chicos o con comidas seguidas. Se detecta en la secuencia de cuadros de la tarea 6 y en el playtest; se baja con el radio, el eco o la duración, sin tocar código.
- **El bocado poco visible** si `O` verde claro se parece demasiado a `o` verde. Se ajusta el color en la paleta.
- **El `·` de los anillos con el `.` del piso:** en la fuente se distinguen, pero con un color poco distinto se pueden confundir. El primer `·`, rojo oscuro, casi no se veía y se aclaró en la tarea 6.
- **`CellKind` nuevos y el serializador:** agregar al final del enum no cambia los existentes. Lo controlan el golden y el test de la paleta.
- **El rayo sin uso en `BoardLayer`:** es código muerto en el juego. Está a la vista en el mapa y se borra el día que se decida regenerar el golden.

## Preguntas abiertas

Ninguna. Ya se decidieron:
- B + C con los dos destellos;
- el rayo de comer se quita y el de los menús se queda;
- los efectos siguen corriendo en la pausa.
