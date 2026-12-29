# Sistema de niveles

- Estado: terminada (2026-12-28): implementada, medida en build y con el playtest completo de la campaña
- Fecha: 2026-12-21 (cuadro de 96×27: 2026-12-22; niveles a cuadro completo: 2026-12-23)
- Motor: Unity 6000.5.7f1 (C#, URP 2D, Input System)
- Base: `docs/mapa.md` (2026-12-21) y `docs/specs/sistema-de-menus.md` (terminada)

## Resumen

El juego deja de ser un tablero infinito y pasa a ser una campaña de 8 niveles diseñados a mano.

Cada nivel tiene:
- su propia forma (cruz, L, dona, peine...) y tamaño, dibujado centrado en el cuadro fijo de 96×27, que llena una pantalla de 1920×1080;
- una cantidad de manzanas para pasarlo;
- su velocidad, el largo inicial y el punto de partida de la víbora.

Al comer la última manzana el nivel se celebra, aparece un cartel y el escenario siguiente se construye con un barrido ASCII. Al morir se reintenta el mismo nivel. El progreso se guarda, y JUGAR permite seguir desde el nivel más lejano o empezar desde el 1.

Cada nivel es un ScriptableObject con el mapa dibujado en ASCII en el Inspector. Crear uno no obliga a tocar scripts.

## Por qué

- **Llena el hueco que dejó el mapa** ("falta todo lo que agregue variedad"): cada forma tiene su propio peligro (esquinas hacia adentro, rodear, pasillos, poco lugar, callejones). La dificultad no depende solo de más manzanas.
- **Refuerza la tensión de los bordes**, el motivo por el que se descartó el modo wrap (decisión del 2026-08-14): ahora el borde cambia de forma en cada nivel.
- **Refuerza "todo es el mundo del juego"**: transiciones, carteles y HUD usan solo los glifos, colores y animaciones que ya existen.

## Decisiones

| # | Decisión | Quién | Motivo |
|---|---|---|---|
| 1 | Al morir se reintenta el mismo nivel | Julián | Con niveles diseñados, repetir los ya superados aburre |
| 2 | Se guarda el progreso; JUGAR permite seguir desde el nivel más lejano | Julián | — |
| 3 | Los niveles reemplazan al modo clásico | Julián | Lo pedido: pasar del Snake tradicional a niveles |
| 4 | El cuadro queda fijo en 96×27 (48×27 celdas, tarea 0). El nivel se dibuja centrado, con hasta 46×25 celdas transitables | Julián y spec | 96×27 es la proporción de 16:9: llena 1920×1080 (hoy, con 84×27, sobran 113 px negros de cada lado). Las letras miden lo mismo que hoy. Fijo porque la fuente, los menús, la intro, el mouse y la reserva de TMP dependen del tamaño del cuadro |
| 4b | Cada nivel usa el cuadro: toca todo el ancho (46) o todo el alto (25), con la forma en su proporción. Ancho par y alto impar | Julián (2026-12-23) | Con los mapas del primer borrador (de 14×9 a 40×25) los niveles se veían chicos. Los anchos que son la lección (pasillos de 5, de 2 y de 1, callejones de 3) no se escalan. Par e impar dejan el negro igual a los dos lados |
| 5 | Cada nivel es un ScriptableObject con el mapa en un `TextArea`, más un catálogo ordenado | Spec | Se dibuja en el Inspector, se valida con tests EditMode y no cuesta nada al jugar. Comparación abajo |
| 6 | Con progreso, JUGAR abre una pantalla: CONTINUAR o DESDE EL NIVEL 1 | Spec | No cambia el menú principal ni la intro (calculados para 3 ítems). No borra nada, así que no hace falta cartel |
| 7 | El nivel completado espera a SEGUIR en un cartel | Spec | Es el corte natural de la sesión: invita a "un nivel más" y deja respirar |
| 8 | Las manzanas siguen la regla de hoy (al azar entre celdas libres), más una primera manzana fija por nivel | Spec | Lo pedido: respetar las reglas de generación existentes. Un arranque diseñado no depende de la suerte |
| 9 | BEST y `highscore.json` dejan de usarse. El archivo no se borra | Spec | Con objetivos por nivel, el récord de manzanas pierde sentido. Son datos del jugador |

### Cómo guardar los niveles

| Opción | Autoría en el Inspector | Diff en git | Test EditMode | Veredicto |
|---|---|---|---|---|
| **SO + mapa ASCII en `[TextArea]`** | Sí: se dibuja la forma con los glifos del juego | Aceptable (string multilínea) | Excelente: el parser recibe un `string` | **Elegida** |
| SO + `bool[]` con editor de grilla | Muy buena para pintar | Mala: listas largas de 0 y 1 | Buena | Requiere un editor grande |
| Texture2D pintada | No: se pinta afuera | Binario | Pobre | Colores mágicos |
| Tilemap | En la Scene view | YAML ruidoso | Necesita una escena | Va contra "sin sprites ni tilemaps" |
| `.txt` (TextAsset) | No: se edita afuera | Excelente | Excelente | Plan B si el diff del SO molesta |

## Experiencia del jugador

1. **Menú.** El HUD de arriba dice `NIVEL 4/8`. JUGAR, si hay progreso, ofrece `CONTINUAR · NIVEL 4` o `DESDE EL NIVEL 1`.
2. **Entrada al nivel.**
   - El panel se cierra.
   - Un barrido diagonal con frente magenta borra el fondo del menú y deja el nivel: su contorno `#`, el piso `.` y negro alrededor.
   - La `@` parpadea dos veces y aparece el cuerpo.
   - La primera manzana destella.
   - Arranca la gracia de 300 ms de siempre.
3. **Jugando.** Arriba: `NIVEL 3/8  LA DONA  MANZANAS 4/12`. Abajo: `FLECHAS MOVER  ESC PAUSA`. Cada manzana suma al contador y acelera un poco, con los números del nivel.
4. **Última manzana.**
   - En ese mismo paso el juego se frena: no se puede morir después de ganar.
   - El contador destella y el progreso queda guardado. (Hasta el 2026-12-29 también salía el rayo; ver `recoleccion-de-manzanas.md`.)
   - 200 ms quieto.
   - Una ola recorre la víbora de la cabeza a la cola con un arpegio.
   - Se abre el cartel `NIVEL 3 / COMPLETO / SIGUE: LA ESCUADRA` con `SEGUIR` y `VOLVER AL MENÚ`.
5. **SEGUIR.** El barrido construye el nivel siguiente y vuelve la gracia.
6. **Muerte.**
   - Como hoy: la víbora se pone `x` en rojo oscuro y suena la muerte.
   - El HUD dice `CHOCASTE 7/12`; la ayuda, `ENTER REINTENTAR  ESC MENÚ`.
   - Después de 300 ms, Enter reinicia el nivel al instante: víbora corta, contador en 0, primera manzana en su lugar y gracia. Meta: menos de 1 s entre el choque y el paso siguiente.
7. **Último nivel completado.**
   - La celebración de siempre, más una onda magenta que recorre el piso desde la cabeza.
   - Cartel `G A N A S T E / 8 DE 8 NIVELES / GRACIAS POR JUGAR` con `VOLVER AL MENÚ`.
   - El menú dice `JUEGO COMPLETO`.

## Reglas

### El mapa
1. Un nivel es un mapa de texto, una fila por línea:
   - `.` es transitable;
   - `@` es la cabeza, sobre una celda transitable;
   - `0` es la primera manzana, sobre una celda transitable (opcional);
   - `#` y el espacio son no transitables.

   Cualquier otro carácter es un error, que se informa con su fila y su columna.
2. Las líneas vacías del principio y del final se ignoran, igual que los `\r`. Las filas más cortas se completan con no transitable.
3. El área del nivel es la caja que encierra las celdas transitables, y mide como mucho 46×25 celdas. Los niveles del juego tocan todo el ancho o todo el alto (decisión 4b; lo controla `LevelCatalogTests`, no el validador: un nivel de prueba puede ser chico).
4. El contorno no se dibuja a mano: sale solo.
   - Una celda no transitable que toca una transitable (8 vecinos) se ve `#`.
   - El resto se ve negro.

   Dibujar los `#` en el mapa es opcional y da el mismo resultado.
5. El nivel se centra en el cuadro: su caja más el anillo del contorno, con origen `floor((48 − ancho)/2)` y `floor((27 − alto)/2)` en celdas. La columna en caracteres es siempre par.

### Validación (un nivel inválido no llega al build)
6. Exactamente una `@`, y como mucho un `0`.
7. Todas las celdas transitables están conectadas (4 vecinos) con la `@`.
8. El cuerpo inicial (`InitialLength` celdas hacia atrás de la dirección) cae en celdas transitables. Hay al menos 6 celdas libres en línea recta delante de la cabeza.
9. `1 ≤ FoodTarget ≤ celdas transitables − InitialLength`. El `0` no cae sobre el cuerpo inicial.
10. Se informan todos los errores juntos, en español, con el nombre del nivel. El parser y el validador dan los errores con la fila y la columna del texto; el nombre lo antepone `LevelAsset` (tarea 7), que sabe de qué asset vienen. El validador también revisa el nombre: no vacío, hasta 14 caracteres, Latin-1 y sin `<`.

### El juego
11. La víbora choca (`HitWall`) al entrar en una celda no transitable, igual que hoy con el borde. El movimiento no cambia.
12. La primera manzana va en el `0` del mapa. Si no hay `0`, sale al azar. Las siguientes salen al azar, con probabilidad uniforme entre las celdas transitables libres: es la regla de `FoodSpawner` de hoy.
13. Se gana el nivel cuando las manzanas comidas llegan a `FoodTarget`. Ese paso no hace aparecer otra manzana y frena el metrónomo en el mismo tick.
14. Si se llena el área transitable antes del objetivo, también se gana. No pasa con los niveles de esta spec, pero cierra el caso.
15. La velocidad es `min(base + por manzana × comidas en el nivel, tope)`, con los tres valores del nivel (la misma fórmula que `SpeedCurve`).
16. Cada nivel arranca con la víbora del largo y en el lugar del nivel. El largo no se arrastra de un nivel a otro.
17. Al morir no se guarda nada. Enter, pasados 300 ms, reinicia el mismo nivel. Escape, pasados 300 ms, va al menú con la intro corta.
18. REINICIAR NIVEL (la pausa, antes REINICIAR PARTIDA) hace lo mismo que el reintento, después del cartel de siempre.

### Progresión y guardado
19. El progreso es `highest`: el índice del nivel más lejano habilitado. También se guarda si alguna vez se completó la campaña.
20. Al completar el nivel `i`, `highest = max(highest, i + 1)`, sin pasar del último. Se guarda en ese mismo instante, antes de la celebración: cerrar con Alt+F4 en el cartel no pierde nada.
21. Al completar el último nivel, `completed = true` y `highest` queda en el último.
22. JUGAR:
    - con `highest = 0`, arranca el nivel 1 directamente;
    - si no, abre una pantalla con `CONTINUAR · NIVEL n` (n = highest + 1) y `DESDE EL NIVEL 1`. Ninguna borra el progreso.
23. Un `progress.json` faltante, vacío o roto equivale a nivel 1 sin completar. Un `highest` fuera de rango se recorta al último nivel.
24. Solo se agregan niveles al final del catálogo: el progreso guarda una posición, no un nombre.

## Parámetros ajustables

### Por nivel (`LevelAsset`)

| Parámetro | Valor inicial | Rango | Unidad | Dónde vive |
|---|---|---|---|---|
| Nombre | "NIVEL" | ≤ 14 caracteres, Latin-1 sin `<` | texto | `LevelAsset._displayName` |
| Mapa | rectángulo de 46×25 | rectángulo de hasta 46×25 transitables | texto | `LevelAsset._map` (`[TextArea]`) |
| Dirección inicial | Right | Up, Down, Left o Right | enum | `LevelAsset._startDirection` |
| Largo inicial | 3 | 1-10 | celdas | `LevelAsset._initialLength` |
| Manzanas objetivo | 10 | 1 a (transitables − largo) | manzanas | `LevelAsset._foodTarget` |
| Velocidad base | 8 | 4-14 | pasos/s | `LevelAsset._baseTicksPerSecond` |
| Aceleración por manzana | 0,25 | 0-1 | pasos/s | `LevelAsset._speedPerFood` |
| Tope de velocidad | 18 | base-20 | pasos/s | `LevelAsset._maxTicksPerSecond` |

El orden de los niveles es la lista de `LevelCatalog` (`Assets/Levels/LevelCatalog.asset`), asignado en el `GameBootstrap` de la escena.

### Globales (`MenuConfig`, encabezado "Niveles", en ms)

Salvo los bloqueos, todos se escalan por el ritmo de las animaciones (120 %).

| Parámetro | Valor inicial | Rango | Unidad | Qué cambia al subirlo |
|---|---|---|---|---|
| Congelamiento al completar | 200 | 0-400 | ms | Más peso en el momento de ganar |
| Ola: por segmento | 40 | 20-60 | ms | Festejo más lento |
| Ola: total como mucho | 600 | 300-1000 | ms | Tope para víboras largas |
| Barrido entre niveles | 400 | 200-800 | ms | Más "construcción", más espera |
| Parpadeos de la cabeza al aparecer | 2 | 0-4 | veces | Más anticipación |
| Duración de cada parpadeo | 80 | 40-150 | ms | — |
| Onda final por celda | 15 | 8-30 | ms | Final más lento |
| Bloqueo de Enter en el cartel (sin escalar) | 250 | 0-500 | ms | Menos saltos por apretar sin querer |
| Bloqueo tras morir, Enter y Escape (sin escalar) | 300 | 0-800 | ms | La muerte se ve más; el reintento tarda más |

Reemplaza a "Ignorar Escape al morir" (`EscapeIgnoreAfterDeath`), que hoy bloquea solo Escape.

## El primer set: 8 niveles

| # | Nombre | Caja | Transitables | Manzanas | Base | + por manzana | Tope | Largo | Mira | Qué enseña |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | EL PATIO | 42×25 | 1050 | 9 | 7,0 | 0,10 | 8 | 3 | derecha | El objetivo y el contador. La 1ª manzana está 16 pasos en línea recta delante |
| 2 | LA CRUZ | 38×25 | 502 | 14 | 8,0 | 0,15 | 10 | 3 | arriba | El borde no es un rectángulo: las esquinas hacia adentro matan |
| 3 | LA DONA | 40×25 | 780 | 16 | 8,0 | 0,20 | 11 | 3 | derecha | Rodear un hueco: elegir por qué lado ir |
| 4 | LA ESCUADRA | 42×25 | 310 | 14 | 7,5 | 0,20 | 10 | 3 | abajo | Pasillos de 5: dar la vuelta en U cuesta lugar |
| 5 | LA CELDA | 10×25 | 250 | 24 | 6,0 | 0,10 | 7,5 | 8 | abajo | Poco lugar y víbora larga: el peligro es uno mismo |
| 6 | DOS SALAS | 46×21 | 558 | 18 | 9,0 | 0,20 | 12 | 3 | derecha | Un pasillo seguro de 2 o un atajo arriesgado de 1, que ahorra unos 10 pasos |
| 7 | EL PEINE | 46×25 | 724 | 20 | 9,0 | 0,25 | 13 | 4 | derecha | Callejones de 3 de ancho: decidir antes de entrar |
| 8 | LA FORTALEZA | 40×25 | 820 | 24 | 10,0 | 0,25 | 15 | 6 | derecha | Todo junto, a velocidad alta |

**La curva.** La velocidad base sube en dientes de sierra: 7, 8, 8, 7,5, 6, 9, 9, 10. Cada forma nueva llega con aire, y en los niveles 6 a 8 se aprieta.

**Los números con los mapas grandes (2026-12-23, con el agente game-designer).** La velocidad no cambió: lo que se camina de más lo compensan las manzanas. Cuenta: entre manzanas, t = 1,25 × distancia media ÷ velocidad media (el 1,25 es el margen por giros); por nivel, T = manzanas × t. Distancia media medida por el piso entre dos celdas al azar.

| # | Distancia media | Entre manzanas | Nivel | Ocupación final |
|---|---|---|---|---|
| 1 | 22,2 | 3,75 s | 34 s | 1,1 % |
| 2 | 16,5 | 2,30 s | 32 s | 3,4 % |
| 3 | 22,6 | 2,97 s | 48 s | 2,4 % |
| 4 | 19,7 | 2,80 s | 39 s | 5,5 % |
| 5 | 11,3 | 2,02 s | 48 s | 12,8 % |
| 6 | 23,6 | 2,77 s | 50 s | 3,8 % |
| 7 | 24,4 | 2,70 s | 54 s | 3,3 % |
| 8 | 24,5 | 2,39 s | 57 s | 3,9 % |

LA CELDA pasa a largo 8: con 6 arrancaría con la mitad de la ocupación del diseño viejo y dejaría de ser una celda. Mira hacia abajo porque con 10 de ancho no entran 6 de largo y 6 libres delante a lo ancho.

Los 8 mapas se validaron con el parser y el validador reales: medidas, celdas, conexión, cuerpo inicial, 6 libres delante y primera manzana. Son los que tienen los assets de `Assets/Levels/`.

**1 · EL PATIO** (mira derecha, largo 3)

```
############################################
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#.............@...............0............#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
#..........................................#
############################################
```

**2 · LA CRUZ** (mira arriba, largo 3)

```
              ############
              #..........#
              #..........#
              #..........#
              #..........#
              #..........#
              #..........#
              #..........#
###############..........###############
#......................................#
#......................................#
#......................................#
#......................................#
#..0...................................#
#......................................#
#......................................#
#......................................#
#......................................#
###############..........###############
              #..........#
              #..........#
              #..........#
              #..........#
              #....@.....#
              #..........#
              #..........#
              ############
```

**3 · LA DONA** (mira derecha, largo 3)

```
##########################################
#........................................#
#........................................#
#........................................#
#.....@..................................#
#........................................#
#........................................#
#........................................#
#..........####################..........#
#..........#                  #..........#
#..........#                  #..........#
#..........#                  #..........#
#..........#                  #..........#
#..........#                  #..........#
#..........#                  #..........#
#..........#                  #..........#
#..........#                  #..........#
#..........#                  #..........#
#..........####################..........#
#........................................#
#........................................#
#.................................0......#
#........................................#
#........................................#
#........................................#
#........................................#
##########################################
```

**4 · LA ESCUADRA** (mira abajo, largo 3)

```
#######
#.....#
#.....#
#.....#
#..@..#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....#
#.....######################################
#..........................................#
#..........................................#
#.....................................0....#
#..........................................#
#..........................................#
############################################
```

**5 · LA CELDA** (mira abajo, largo 8)

```
############
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#.....@....#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..........#
#..0.......#
#..........#
#..........#
#..........#
#..........#
############
```

**6 · DOS SALAS** (mira derecha, largo 3)

```
                                ################
                                #..............#
                                #..............#
################                #..............#
#..............##################..............#
#..............................................#
#..............................................#
#..............##################..............#
#..............#                #..............#
#..............#                #..............#
#..............#                #..............#
#....@.........#                #..............#
#..............#                #..............#
#..............##################..............#
#......................................0.......#
#..............##################..............#
#..............#                #..............#
#..............#                #..............#
#..............#                #..............#
################                #..............#
                                #..............#
                                #..............#
                                ################
```

**7 · EL PEINE** (mira derecha, largo 4)

```
################################################
#..............................................#
#..............................................#
#..............................................#
#..............................................#
#......................@.......................#
#..............................................#
#..............................................#
#..............................................#
#..............................................#
#..............................................#
#...###...###...###...###...###...###...###...##
#...# #...# #...# #...# #...# #...# #...# #...#
#...# #...# #...# #...# #...# #...# #...# #...#
#...# #...# #...# #...# #...# #...# #...# #...#
#...# #...# #...# #...# #...# #...# #...# #...#
#...# #...# #...# ##### #...# #...# #...# #...#
#...# #...# #...#       #...# #...# #...# #####
#...# #...# #...#       #...# #...# #...#
#...# ##### #...#       #...# #...# #...#
#...#       #...#       #...# #...# #...#
#...#       #...#       #...# ##### #...#
#...#       #...#       #...#       #...#
#...#       #...#       #...#       #...#
#...#       #...#       #.0.#       #...#
#...#       #####       #...#       #...#
#####                   #####       #####
```

**8 · LA FORTALEZA** (mira derecha, largo 6)

```
##########################################
#.....................##.................#
#.....................##.................#
#.....................##.................#
#.....................##.................#
#.....##########......##.................#
#.....#        #......##.................#
#.....#        #......##.................#
#.....##########......##.................#
#.....................##.................#
#.....................##.................#
#........................................#
#.........@..............................#
#........................................#
#...........................##########...#
#...........................#        #...#
#############...............#        #...#
#############...............#        #.0.#
#.................##........#        #...#
#.................##........#        #...#
#.................##........#        #...#
#.................##........##########...#
#.................##.....................#
#.................##.....................#
#.................##.....................#
#.................##.....................#
##########################################
```

## Controles

No hay acciones de input nuevas.
- Jugando: Move (flechas o WASD) y Pause (Escape).
- En los carteles nuevos: los de los menús, es decir Navigate, Submit, Cancel, Point y Click.
- En el fin de partida: Enter reintenta y Escape va al menú.
- Las transiciones se saltean con Enter, Espacio o click, igual que la intro.

## Feedback

### HUD (fila 0, centrado, amarillo)

| Momento | Texto | Largo máximo |
|---|---|---|
| Jugando | `NIVEL 3/8  LA DONA  MANZANAS 4/12` | 39 |
| Muerte | `NIVEL 3/8  LA DONA  CHOCASTE  7/12` | 40 |
| Completado | `NIVEL 3/8  LA DONA  ¡COMPLETO!  12/12` | 41 |
| Menú | `NIVEL 4/8`, o `JUEGO COMPLETO` | — |

El HUD del menú reemplaza a `BEST n`.

### Ayuda (fila 26)

| Momento | Texto |
|---|---|
| Jugando | `FLECHAS MOVER  ESC PAUSA` |
| Muerte | `ENTER REINTENTAR  ESC MENÚ` |
| Carteles | La de los menús |

### Carteles

Los carteles usan el panel de la pausa, con su apertura, el cursor-víbora y el mouse.

| Cartel | Contenido | Ítems |
|---|---|---|
| Completado | `N I V E L   3` / `C O M P L E T O` / `SIGUE: LA ESCUADRA` | `SEGUIR`, `VOLVER AL MENÚ` |
| Final | `G A N A S T E` / `8 DE 8 NIVELES` / `GRACIAS POR JUGAR` | `VOLVER AL MENÚ` |
| JUGAR con progreso | — | `CONTINUAR · NIVEL n`, `DESDE EL NIVEL 1` |
| Reiniciar | `¿REINICIAR EL NIVEL?` / `SE PIERDEN 4 MANZANAS` | Los de hoy |

El cartel de reiniciar usa `SE PIERDE 1 MANZANA` en singular.

### Celebración (tiempos a ritmo 100)

| ms | Qué pasa | Sonido |
|---|---|---|
| 0 | Frena y el contador destella | El de comer |
| 0-200 | Quieto | — |
| 200-800 | Ola: cada segmento destella magenta y queda en verde claro | Arpegio de 660, 880 y 1320 Hz |
| 800 | Se abre el cartel | El de abrir la pausa |

### Barrido entre niveles (después de SEGUIR o de JUGAR)

| ms | Qué pasa | Sonido |
|---|---|---|
| 0-100 | Se cierra el panel | — |
| 100-500 | Barrido diagonal con frente magenta: delante queda lo viejo, detrás el nivel nuevo | Tic de 1760 Hz cada 4 diagonales |
| 500-660 | Parpadea la `@` y aparece el cuerpo | — |
| 660 | Destella la primera manzana | Blip de 660 Hz |

Redibuja con el reloj de 40 ms de la intro, como mucho 25 veces por segundo.

### Final

A la celebración se suma una onda que hace destellar cada `.` según su distancia a la cabeza, con un arpegio de 523, 659, 784, 1047 y 1319 Hz.

## Casos límite

- **Pausa durante la celebración o el barrido:** no se puede, porque Escape no hace nada hasta el cartel. En el cartel, Escape va al menú (el progreso ya está guardado).
- **Morir en el mismo paso en que se come la última manzana:** imposible. Comer la última frena antes del paso siguiente, y la regla de la cola (`SnakeModel.TryAdvance`) no cambia.
- **Teclas apretadas durante la transición:** se descartan. El lector se vacía al terminar el nivel y al empezar el siguiente; las que se aprietan en la gracia cuentan, como hoy.
- **Enter apretado justo al morir:** el bloqueo de 300 ms lo descarta.
- **`progress.json` roto, o un nivel borrado del catálogo:** reglas 23 y 24.
- **Catálogo vacío o con un nivel inválido en el editor:** `LogError` con el nombre y los errores, y el bootstrap se apaga (como con referencias faltantes). El test del catálogo impide que llegue al build.
- **Intro corta desde un nivel chico:** hoy pinta el marco de 48×27 desde el primer cuadro, encima del negro del nivel. Se revisa en el playtest.
- **El rayo** solo pinta celdas transitables, nunca el negro.
- **Pausa en LA CELDA:** el panel tapa casi todo el nivel. La gracia y el parpadeo lo resuelven; se mira en el playtest.
- **Texto más largo que la reserva de TMP:** un nivel con muchos pilares alterna pared y piso y genera más etiquetas. Se mide el nivel más denso en build; si se pasa de 10.368 (4 por carácter del cuadro de 96×27), TMP agranda el arreglo como antes.
- **Alt+F4 en cualquier momento:** se guarda al completar, nunca durante el juego, así que no se pierde ni se corrompe nada.

## Fuera de alcance

- Obstáculos (estáticos o dinámicos), enemigos, tipos de manzana, objetivos especiales y mecánicas exclusivas de un nivel.
- Selección de niveles: `highest` ya la habilita, pero no hay pantalla.
- Reglas nuevas para la manzana (distancia mínima a la cabeza, evitar rincones, `,` para celdas prohibidas). Se evalúan después del playtest.
- Récord por nivel (tiempo o pasos).
- Borrar `HighScoreTracker`, `JsonScoreRepository` y sus tests: commit aparte, con el sí de Julián. **Hecho el 2026-12-28**, junto con `IScoreRepository` y el sonido del récord de `SfxPlayer`.
- Editor de mapas pintable con el mouse.
- Música.

## Diseño técnico

Sigue las convenciones del proyecto:
- Core sigue siendo C# puro.
- Las transiciones devuelven enums de efecto y `GameBootstrap` los aplica en un solo lugar.
- La lógica con tiempos recibe el `deltaTime`.
- Los tiempos están en ms en `MenuConfig`.
- Los estados y las pantallas nuevas solo se suman.

### Core (`Assets/Scripts/Core/`, lo nuevo en `Core/Levels/`)

| Pieza | Cambio o responsabilidad |
|---|---|
| `GridModel` | Suma una máscara `bool[]` con un segundo constructor: `GridModel(w, h, bool[] walkable)`. Suma `IsWalkable(p)`, `WalkableCount` y `WalkableAt(i)` (índices precalculados, en orden de filas). El constructor de hoy deja todo transitable. Una máscara y no un enum de terreno: un obstáculo estático ya es "no transitable", y un enemigo no es terreno |
| `SnakeModel` | `TryAdvance` choca con `!IsWalkable` (`SnakeModel.cs:112`). El constructor valida con `IsWalkable`. `Capacity` pasa a `WalkableCount` y `_occupied` sigue en `CellCount` |
| `FoodSpawner` | Recorre `WalkableAt` en las dos pasadas, con un solo `Next(libres)`. En un rectángulo elige las mismas celdas que hoy (el golden no cambia). Sigue contando las libres en vez de restar el largo: el día que un obstáculo dinámico ocupe celdas, la cuenta sigue bien |
| `GameLoop` | Constructor con `int foodTarget = 0` y `GridPos? firstFood = null`. Con 0 se gana llenando el tablero, como hoy. Expone `FoodTarget` |
| `IBoardView` | Suma `FoodTarget`. `IsWon` pasa a significar "cumplió el nivel" |
| `LevelDefinition` | Inmutable: `Name`, `Map` (y de él `Grid`, `Start`, `FirstFood?`), `StartDirection`, `InitialLength`, `FoodTarget`, `Speed` (`SpeedCurve`). Sin lógica |
| `LevelMap` | Lo que sale del texto: `Grid` (la caja de lo que se pisa), `Start` y `FirstFood?` |
| `LevelMapParser` | Estática: `TryParse(texto, out LevelMap, errores)`. Reglas 1, 2, 3 (recorte a la caja) y 6, porque es el único que ve los caracteres: un mapa con dos `@` no tiene una cabeza que entregar. Errores con fila y columna del texto tal como se escribió, contando desde 1 |
| `LevelValidator` | Estática: `Validate(nivel, ancho máx., alto máx., errores)`. Reglas 7 a 9, el tamaño y el nombre, todos los errores juntos. El tamaño máximo (46×25) lo pasa quien conoce el cuadro |
| `LevelProgression` | `Count`, `Current`, `Highest`, `Completed`, `CurrentLevel`, `IsLast`, `HasProgress`. `Select(int)` para CONTINUAR o el nivel 1. `CompleteCurrent()` guarda y devuelve `LevelAdvance { NextLevel, CampaignCompleted }`. Al morir no se toca |
| `IProgressRepository`, `LevelProgress` | Puerto y struct, como `ISettingsRepository` y `GameSettings` |
| `GameState` y `StateChange` | Estados `LevelCompleted` y `CampaignCompleted`. Cambios `LevelCompleted`, `CampaignCompleted` y `LevelStarted` |
| `GameStateMachine` | Suma `NotifyLevelCompleted()`, `NotifyCampaignCompleted()` y `StartNextLevel()`. `QuitToMainMenu()` acepta los dos estados nuevos. Lo de hoy no cambia |
| `MenuFlow` | Recibe `LevelProgression` por constructor y solo la lee. Pantallas nuevas: `PlayChoice`, `LevelComplete`, `CampaignComplete`. Ítems nuevos: `ContinueLevel`, `FromFirstLevel`, `NextLevel`. Comandos nuevos: `StartFromFirstLevel`, `NextLevel`. `Restart` pasa a llamarse "REINICIAR NIVEL" (solo el texto) |

### Infrastructure

| Pieza | Cambio o responsabilidad |
|---|---|
| `LevelAsset` | ScriptableObject (Create → Vibora → Nivel) con los campos de la tabla por nivel. `ToDefinition(out errores)` convierte a `LevelDefinition`, como `MenuConfig.ToTimings()` |
| `LevelCatalog` | ScriptableObject con la lista ordenada de `LevelAsset` |
| `JsonProgressRepository` | `progress.json` = `{"version":1,"highest":3,"completed":false}`. Calcado de `JsonSettingsRepository`: tolera el archivo faltante, vacío o roto, y no recorta (recorta `LevelProgression`) |
| `GameBootstrap` | Pierde `_gridWidth/_gridHeight`, `_initialLength/_initialDirection` y los tres de velocidad: ahora son de cada nivel. Gana `[SerializeField] LevelCatalog`. `Start`: catálogo → definiciones validadas → progresión → `MenuFlow`. `BuildNewGame` arma el nivel actual. `OnTick` deriva el `IsWon` a `CompleteCurrent()` y al estado. `ApplyLevel` aplica la transición. Deja de leer y escribir `highscore.json` |
| `LevelAssetEditor` (opcional, tarea 18) | Muestra el mapa con `CASCADIAMONO.TTF` y los errores del validador en un `HelpBox`, porque el `TextArea` usa una fuente proporcional y los `.` y `#` no alinean. **Necesita un asmdef `Vibora.Editor`** (configuración: pide el sí). Plan B: `#if UNITY_EDITOR` dentro de Infrastructure |

### Presentation

| Pieza | Cambio o responsabilidad |
|---|---|
| `AsciiFrame` | Se crea por tamaño de cuadro (96×27). El constructor por grilla queda como atajo: es el helper del golden |
| `AsciiRenderer` | `Initialize()` sin grilla, con `FitToRect` y `ReserveCharacters` una sola vez. `ShowLevel(GridModel)` cambia el nivel sin reajustar nada |
| `BoardLayer` | Por tamaño de cuadro: `BoardLayer(columnas, filas, paleta, marco)`. `SetLevel(grid)` calcula el origen centrado y el fondo, y apaga el rayo; `LevelColumn` y `LevelRow` dicen dónde quedó. El constructor por grilla queda como atajo (cuadro justo y nivel elegido): lo usan el juego clásico y el golden. `Draw` recorre solo la caja del nivel más el contorno. `DrawEmpty` pinta el borde del cuadro: es el fondo del menú, igual que hoy |
| `LevelBackdrop` (pura) | Una vez por nivel: `Floor`, `Wall` (toca una transitable con 8 vecinos) u `Outside` |
| `HudInfo` (struct) | Nivel, total, nombre y estado. Reemplaza al `int highScore` de `Compose`. Con nivel 0 dibuja el HUD clásico `SCORE/BEST`, **solo para el golden**, que no se regenera |
| `LevelTransition` (pura) | Tipos `Celebrate`, `Sweep` y `Finale`. `Advance(dt)` devuelve `LevelTransitionChange { None, Redraw, SwapLevel, OpenPanel, Done }`. Usa el reloj de 40 ms (`IntroTimeline.FrameStep`). `Skip()` nunca se saltea `SwapLevel` |
| `LevelTransitionLayer` (pura) | Pinta la ola, el barrido, el parpadeo de la cabeza y la onda final sobre el canvas, entre el tablero y el menú |
| `MenuLayout` y `MenuLayer` | Filas y textos de las pantallas nuevas. `CONTINUAR · NIVEL n` mide distinto según el número, como VOLUMEN. El menú muestra `NIVEL n/8` en vez de `BEST n` |
| `MenuTimings` y `MenuConfig` | Los parámetros globales de la tabla de arriba |
| `SfxPlayer` y `MenuSound` | Arpegio de completado, tic del barrido, blip de la manzana y arpegio final. Sintetizados, como todo |

### Datos y guardado
- Archivo nuevo `progress.json`, junto a `settings.json`. Se versiona porque es el formato que va a crecer (selección, récords por nivel).
- `highscore.json` deja de leerse y escribirse, y no se borra.
- No cambia ningún formato existente.

### Rendimiento
- Al cargar un nivel: parseo, validación, fondo y lista de transitables. Una vez por nivel; la memoria del fondo es de 48×27 como mucho.
- Por paso: lo de hoy, más un `IsWalkable` (un índice en un arreglo). El spawner recorre las transitables, no toda la grilla.
- Por cuadro: `Compose` sin reservar memoria, también durante el barrido (se suma a `AsciiFrameTests`).
- La transición dibuja a 25 redibujos por segundo como mucho.

### Puntos de extensión (no se implementan)

| Futuro | Dónde entra |
|---|---|
| Obstáculo estático | Hoy ya es un `#` en el mapa. Con un glifo propio, la máscara pasa a un enum de terreno: cambian `GridModel`, el parser y `LevelBackdrop` |
| Obstáculo dinámico o enemigo | Una clase pura que se mueve en `GameLoop.Step` después de la víbora, más un `StepOutcome` nuevo. Se ubica con un carácter del mapa más campos en `LevelAsset`. El spawner ya consulta las ocupadas |
| Tipo de manzana | `_food` pasa a un struct `Food { GridPos; FoodKind }`. `IFoodSpawner` ya es interfaz. El efecto va en la rama de comer |
| Otra condición de victoria o derrota | El bloque de después del paso en `GameLoop.Step`. Con la segunda regla real se extrae un `LevelGoal` en `LevelDefinition` |
| Selección de niveles | `LevelProgression.Select(i)` con `i ≤ Highest`, más una pantalla en `MenuFlow` |

## Criterios de aceptación

**El mapa y su validación**

1. Dado un mapa en L con `@`, cuando se parsea, entonces la máscara marca transitables solo los `.`, `@` y `0`, y la cabeza queda en la `@`. *(unitario)*
2. Dado un mapa con un carácter desconocido, cero `@` o dos `@`, cuando se parsea o se valida, entonces hay un error que nombra la fila y la columna. *(unitario)*
3. Dado un nivel con dos zonas desconectadas, cuerpo inicial fuera del piso, menos de 6 celdas delante, `FoodTarget` imposible o más de 46×25 transitables, cuando se valida, entonces hay un error por cada regla rota, todos juntos. *(unitario)*
4. Dado el catálogo real, cuando corren los tests, entonces los 8 niveles son válidos y sus celdas transitables coinciden con la tabla. *(EditMode)*

**El juego en un nivel**

5. Dada una víbora junto a un hueco interior, cuando avanza hacia él, entonces el resultado es `HitWall`. *(unitario)*
6. Dado un nivel en cruz, cuando aparecen 10.000 manzanas con semillas distintas, entonces ninguna cae en una celda no transitable ni sobre la víbora. *(unitario)*
7. Dado un nivel con `0`, cuando arranca, entonces la primera manzana está en el `0`. *(unitario)*
8. Dado `FoodTarget = 3`, cuando se come la tercera, entonces `IsWon` e `IsOver` dan true, no aparece otra manzana y el paso siguiente no mueve nada. *(unitario)*
9. Dado `FoodTarget = 0` (el tablero clásico), cuando se juega, entonces todo sigue como hoy: `GameLoopTests` y el golden pasan. *(unitario y golden)*
10. Dado un nivel con base 7, +0,10 y tope 8, cuando se comen 5 manzanas, entonces la velocidad es 7,5, y a las 20 es 8. *(unitario)*

**El dibujo**

11. Dado un nivel de 14×9, cuando se dibuja, entonces queda centrado en el cuadro: columna par, contorno `#` en el anillo y negro afuera. *(unitario)*
12. Dado un nivel con un hueco interior, cuando se dibuja, entonces el hueco tiene borde `#` e interior negro. *(unitario)*
13. Dado un nivel en L durante un barrido, cuando se arma el cuadro, entonces `Compose` no reserva memoria. *(EditMode)*
14. Dado el rectángulo clásico, cuando corre el golden, entonces las huellas coinciden sin regenerar `frames-golden.txt`. *(golden)*

**Progresión y menús**

15. Dado el nivel 3 jugándose (índice 2), cuando se come la última manzana, entonces `progress.json` ya dice `highest` = 3 (el índice del nivel 4) antes de que se abra el cartel. *(unitario de `LevelProgression` + integración del repo)*
16. Dado el cartel de completado, cuando se elige SEGUIR, entonces hay un barrido y arranca el nivel siguiente con la víbora del nivel nuevo y el contador en 0. *(unitario de `LevelTransition` + playtest)*
17. Dado el último nivel, cuando se completa, entonces aparece GANASTE, `completed` es true y VOLVER AL MENÚ lleva al menú con `JUEGO COMPLETO`. *(unitario + playtest)*
18. Dado `highest = 0`, cuando se elige JUGAR, entonces arranca el nivel 1. Dado `highest = 3`, entonces se abre la pantalla con `CONTINUAR · NIVEL 4` y `DESDE EL NIVEL 1`, y Escape vuelve con JUGAR elegido. *(unitario de `MenuFlow`)*
19. Dado DESDE EL NIVEL 1 con `highest = 3`, cuando se completa el nivel 1, entonces `highest` sigue siendo 3. *(unitario)*
20. Dado `progress.json` vacío, roto, con un campo faltante o con `highest = 99`, cuando arranca el juego, entonces carga nivel 1, o el último en el caso de 99, sin excepciones. *(unitario del repositorio y de la progresión)*

**Muerte y reinicio**

21. Dada una muerte, cuando se aprieta Enter a los 100 ms, entonces no pasa nada. A los 300 ms o más, el mismo nivel reinicia al instante, con la gracia. *(unitario + playtest)*
22. Dada la pausa, cuando se elige REINICIAR NIVEL → SÍ, entonces reinicia el nivel actual, no el 1. *(unitario + playtest)*

**Transiciones y textos**

23. Dada la celebración o el barrido, cuando se aprieta Enter, entonces la transición salta al cartel o al nivel listo. El cambio de nivel nunca se saltea y la tecla se consume. *(unitario)*
24. Dada la transición, cuando se mide como la intro, entonces redibuja como mucho 25 veces por segundo. *(unitario)*
25. Todos los textos nuevos entran en Latin-1 y en sus columnas, y no tienen `<`. *(unitario, regla 20 de los menús)*
26. Dado el nivel más denso, en un Development Build con el Profiler, cuando se juega, entonces no hay reservas grandes de TMP ni GC propio por cuadro. *(build)*

## Plan de tests

- **Unitarios (Core):**
  - `GridModelTests`: máscara, `WalkableAt`.
  - `SnakeModelTests`: choque con un hueco.
  - `FoodSpawnerTests`: solo celdas transitables y el mismo orden en un rectángulo.
  - `GameLoopTests`: objetivo y primera manzana.
  - `LevelMapParserTests`, `LevelValidatorTests`, `LevelProgressionTests`.
  - `GameStateMachineTests`: los estados nuevos; los viejos intactos.
  - `MenuFlowTests`: PlayChoice, LevelComplete, CampaignComplete.
- **Unitarios (Presentation):**
  - `LevelBackdropTests`, `BoardLayerTests` (centrado y HUD de nivel), `LevelTransitionTests`, `MenuLayoutTests` y `MenuLayerTests` para los carteles.
  - `AsciiFrameTests`: sin memoria con un nivel y con el barrido.
- **EditMode con assets reales:**
  - `LevelCatalogTests`: los 8 niveles válidos y la tabla.
  - `JsonProgressRepositoryTests`, en una carpeta temporal.
- **Golden:** se corre al cerrar las tareas 1, 4, 6 y 13. El helper de test arma el cuadro del tamaño del golden; `frames-golden.txt` no se toca.
- **Playtest:** al terminar el nivel 1, preguntar sin ayuda: "¿qué había que hacer para pasar?". Además:
  - Observar cuánto tarda en apretar Enter después de morir.
  - Preguntar "¿qué nivel te costó más y por qué?". Si nombra la forma, la geometría funciona.
  - Ver si lee `SIGUE: …` en el cartel.
  - Metas:
    - de 30 a 90 s por nivel y de 2 a 5 s entre manzanas;
    - muertes (mediana): 0-1 en los niveles 1-2, 1-2 en los 3-5, 2-4 en los 6-7 y 3-6 en el 8.

## Tareas

Cada tarea deja el juego jugable y termina con los tests en verde.

0. **Cuadro de 96×27:** el tablero clásico pasa de 40×25 a 46×25 (el valor por defecto en `GameBootstrap` y el de la escena, desde el editor). El menú se corre solo 6 columnas (`MenuLayout`, desplazamiento par) y la intro arma el marco más largo a la misma velocidad: dura unos 0,1 s más. Tests nuevos en 96×27: el cuadro llena 1920×1080, el panel queda centrado, la intro termina igual que el menú armado y el mouse acierta cada carácter. Se actualizan los comentarios, `docs/mapa.md` y `CLAUDE.md`. Playtest: el menú, la intro y una partida en pantalla completa.
   **Hecha (2026-12-23, playtest aprobado, con B03 y B04 arreglados):** `_gridWidth` en 46 en el código y en la escena (con la API del editor). Tests nuevos con casos de 84 y 96: el cuadro ocupa el 99 % del ancho de 1920×1080 (el de 84, el 88 %) y el mouse acierta los cuatro rincones; el panel queda centrado; la intro completa y la corta terminan iguales al menú armado. 758 de 758 con las regresiones de B03 (franja negra a la derecha) y B04 (el mouse elegía cada ítem antes de llegar a su palabra). Build de release sin errores.
1. **Máscara en el tablero:** `GridModel` (máscara, `IsWalkable`, `WalkableAt`), `SnakeModel` (choque y validación) y `FoodSpawner` (lista de transitables). Tests nuevos, más los 736 de hoy y el golden.
   **Hecha (2026-12-23, playtest aprobado):** `GridModel(w, h, walkable)` copia la máscara y precalcula las transitables en orden de filas; `IsWalkable`, `WalkableCount` y `WalkableAt`. `SnakeModel` choca (`HitWall`) con lo que no se pisa, valida cabeza y cuerpo con `IsWalkable` y su buffer mide `WalkableCount`. `FoodSpawner` recorre solo las transitables. 22 tests nuevos (L, cruz con 10.000 semillas, hueco interior); 780 de 780, golden incluido. El juego todavía no usa formas: se ve igual que antes.
2. **`LevelMapParser` y `LevelDefinition`**, con tests de mapas literales: L, cruz, filas desparejas, `\r\n`, `0`, y errores.
   **Hecha (2026-12-23):** `LevelMap`, `LevelMapParser` y `LevelDefinition` en `Core/Levels/`. El parser también cubre la regla 6 (una `@`, como mucho un `0`). 24 tests: L, cruz sin contorno, contorno dibujado o no, recorte a la caja, filas cortas, `\r\n`, líneas vacías, EL PATIO de la tabla, y errores con fila y columna (carácter raro, tabulador, sin `@`, dos `@`, dos `0`, nada que se pise, varios juntos). 804 de 804. Todavía no lo usa el juego.
3. **`LevelValidator`**, con un test por regla.
   **Hecha (2026-12-23):** `LevelValidator.Validate`. `LevelMap` guarda `TextOffset` y `WhereInText` para que los errores nombren la fila y la columna del texto, también después del recorte. 34 tests: conexión (zonas sueltas y esquinas), cuerpo inicial en las 4 direcciones, 5 contra 6 libres delante, objetivo 0, justo e imposible, `0` sobre el cuerpo, tamaño máximo, nombre, todos los errores juntos y LA DONA. 838 de 838. Además, los 8 mapas de la tabla pasan el parser y el validador reales con sus medidas y celdas.
4. **Objetivo y primera manzana en `GameLoop`**, más `IBoardView.FoodTarget` (se actualizan los stubs). Golden verde.
   **Hecha (2026-12-23, playtest aprobado):** `GameLoop(snake, input, spawner, foodTarget = 0, firstFood = null)`. La manzana que cumple el objetivo gana el nivel en ese paso, sin hacer aparecer otra; llenar el piso antes también gana. La primera manzana va en el `0` sin gastar el azar; si no cae en una celda libre del piso, el constructor explota. `IBoardView.FoodTarget`, con los stubs de los tests al día. 12 tests nuevos; 850 de 850, golden verde. El bootstrap todavía usa los valores por defecto: el juego no cambia.
5. **`LevelBackdrop` y `BoardLayer.SetLevel`** centrado, con `AsciiFrame` por tamaño y el helper del golden. El bootstrap sigue con su rectángulo. Golden verde y `Compose` sin memoria.
   **Hecha (2026-12-23, playtest aprobado):** `LevelBackdrop` (piso, contorno con 8 vecinos y negro) y `BoardLayer` por tamaño de cuadro con `SetLevel`. `DrawEmpty` pinta el marco del cuadro entero, sin depender del nivel. `Draw` sin nivel explota. 28 tests nuevos: fondo de un rectángulo, una L y un hueco; 14×9 centrado en 96×27 (origen 16, 8), negro alrededor, el hueco con borde e interior negro, la víbora corrida, el rayo que no pinta contorno ni negro, el cambio de nivel y `Compose` sin memoria con una L centrada. 878 de 878, golden idéntico. LA CELDA dibujada en el cuadro real queda centrada con su contorno.
6. **`AsciiRenderer.Initialize()` y `ShowLevel`**, y `DrawEmpty` desde el cuadro. Los tests de geometría y de reserva de TMP sin cambios de expectativa.
   **Hecha (2026-12-23, playtest aprobado):** `Initialize()` arma el cuadro fijo de `AsciiFrame.GameColumns`×`GameRows` (96×27) y ajusta la fuente y la reserva una sola vez; `ShowLevel(grid)` elige el nivel sin reajustar nada (avisa si el tablero no entra) y `Render` sin nivel da un error en vez de dibujar. `AsciiFrame.MaxLevelWidth`/`MaxLevelHeight` (46×25) acotan el rango del tablero en el bootstrap, que ahora llama `Initialize()` + `ShowLevel`. `DrawEmpty` ya pintaba desde el cuadro (tarea 5). Los tests de geometría y de reserva no cambiaron. 2 tests nuevos: las medidas del cuadro del juego y que el cuadro fijo con 46×25 da el mismo texto que el cuadro justo (sin menú, menú principal y pausa). 880 de 880, golden idéntico. En Play: 27 líneas, layout de 96 columnas, consola sin errores.
7. **`LevelAsset` y `LevelCatalog`**, con los 8 niveles creados con la API del editor (no con YAML a mano). Test del catálogo.
   **Hecha (2026-12-23, playtest aprobado):** `LevelAsset` (Create → Vibora → Nivel) con `ToDefinition(errores)`: parsea, arma y valida contra 46×25; devuelve null con errores y antepone `NOMBRE (asset):` a cada uno. La velocidad que haría explotar a `SpeedCurve` (tope debajo de la base) es un error más, y el resto se valida igual. El mapa por defecto es el rectángulo de 46×25 con la cabeza en el centro. `LevelCatalog` con `TryGetDefinitions(niveles, errores)`: un catálogo vacío o un lugar vacío son errores, y los errores de todos los niveles salen juntos. Los 8 niveles y el catálogo, en `Assets/Levels/` (`01_ElPatio` a `08_LaFortaleza`), creados con `SerializedObject` por MCP. 22 tests nuevos en `LevelAssetTests` y `LevelCatalogTests`; este último carga el asset real y compara cada nivel con la tabla. 902 de 902, golden idéntico. El juego todavía no usa el catálogo (tarea 8).
8. **El bootstrap juega el catálogo:** siempre el nivel 1, con su velocidad; se borran los campos del tablero y de la velocidad. El catálogo se asigna en la escena desde el editor. Playtest: se juega EL PATIO.
   **Hecha (2026-12-23, playtest aprobado):** `GameBootstrap` pierde `_gridWidth/_gridHeight`, `_initialLength/_initialDirection` y los tres de velocidad, y gana `_levelCatalog`. `Awake` convierte el catálogo una vez; si falta o tiene errores, los loguea todos y el bootstrap se apaga. `BuildNewGame` arma víbora, spawner y `GameLoop` con el tablero, la salida, el objetivo y la primera manzana del nivel; la velocidad sale de su curva. El catálogo se asignó en la escena con `SerializedObject` y se guardó con el editor (la escena no tenía cambios pendientes); el diff es solo los 7 campos viejos por el nuevo. 902 de 902, golden idéntico. En Play: EL PATIO centrado (origen 11, 5 en celdas), la víbora come la primera manzana en línea recta y choca. Ganar todavía muestra `GANASTE` en el HUD y Enter reinicia el mismo nivel (los estados nuevos son la tarea 10). El HUD sigue arriba del cuadro y el récord sigue activo (se van en tareas siguientes).
   **Ajuste (2026-12-23, playtest aprobado):** Julián pidió que los niveles usen el cuadro: los 8 mapas se rehicieron a cuadro completo (decisión 4b), con las manzanas y el largo de LA CELDA recalculados con el agente game-designer y el pasillo de 2 de DOS SALAS subido a las filas 4-5 para que el atajo ahorre. `LevelCatalogTests` suma que cada nivel toque un borde y quede centrado parejo.
9. **`LevelProgression`** con un repositorio falso, y **`JsonProgressRepository`** con sus tests de archivo.
   **Hecha (2026-12-23, sin playtest: el juego todavía no la usa):** en `Core/Levels/`, `LevelProgress` (struct), `IProgressRepository` y `LevelProgression`, que recibe los niveles ya validados (así `CurrentLevel` es la definición) y el repositorio. Carga recortando `highest` al catálogo y arranca parada en el más lejano. `Select(i)` acepta de 0 a `Highest` y no guarda. `CompleteCurrent()` guarda en el acto solo si cambió algo (rejugar un nivel pasado no escribe), no cambia `Current` (el siguiente se elige con `Select(advance.NextLevel)` al SEGUIR) y en el último marca `completed`. `HasProgress` = `Highest > 0`. `JsonProgressRepository` en Infrastructure, calcado del de configuración, con centinela para `highest` faltante y la versión solo escrita. 38 tests nuevos en `LevelProgressionTests` y `JsonProgressRepositoryTests` (criterios 15 y 20). 941 de 941, golden idéntico.
10. **Estados nuevos en `GameStateMachine`**, más el cableado sin animación: ganar → cartel quieto → Enter → nivel siguiente; el último vuelve al menú. Playtest de los 8 niveles en orden.
   **Hecha (2026-12-23, falta el playtest):** `GameState.LevelCompleted` y `CampaignCompleted`; `StateChange.LevelCompleted`, `CampaignCompleted` y `LevelStarted`. `GameStateMachine` suma `NotifyLevelCompleted()`, `NotifyCampaignCompleted()` y `StartNextLevel()` (solo desde `LevelCompleted`), y `QuitToMainMenu()` acepta los dos estados nuevos; en ellos no aplican pausa, `Confirm`, reinicio ni fin de partida. `GameBootstrap` arma `LevelProgression` con `progress.json` en `Start`; al ganar llama a `CompleteCurrent()` (guarda en el acto) y pasa al cartel quieto: el cuadro congelado con `GANASTE`, Enter sigue y Escape vuelve al menú; después del último, Enter o Escape van al menú. JUGAR continúa desde el nivel más lejano hasta la tarea 14. El fondo del nivel se rearma solo al cambiar de nivel. Al ganar suena el del récord hasta la tarea 17. 14 tests nuevos en `GameStateMachineTests`. 955 de 955, golden idéntico. En Play, con un `progress.json` temporal en `highest` 4, JUGAR arrancó LA CELDA.
11. **Muerte:** bloqueo de 300 ms para Enter y Escape, reintento del mismo nivel y REINICIAR NIVEL en la pausa.
   **Hecha (2026-12-26, falta el playtest):** `DeathLock` (Presentation, puro, como `ResumeGrace`) bloquea Enter y Escape durante `MenuTimings.DeathInputLock` y devuelve `DeathCommand { None, Retry, QuitToMenu }`; `GameBootstrap` consume las dos teclas en cada cuadro, así las del bloqueo se descartan. El parámetro de `MenuConfig` pasó de `_escapeIgnoreAfterDeathMs` a `_deathInputLockMs` con `FormerlySerializedAs` (el asset conserva 300, sin escalar). El reintento y REINICIAR NIVEL ya rearmaban el nivel actual desde la tarea 10: al morir la progresión no cambia y solo JUGAR elige nivel. El ítem de la pausa dice `REINICIAR NIVEL`; el texto del cartel de reiniciar queda para la tarea 13. 9 tests nuevos en `DeathLockTests` (criterio 21). 964 de 964, golden idéntico.
12. **Pantallas `LevelComplete` y `CampaignComplete`** en `MenuFlow`, `MenuLayout` y `MenuLayer`, con el panel, el cursor y el mouse.
   **Hecha (2026-12-26, falta el playtest):** `MenuScreen.LevelComplete` (SEGUIR, VOLVER AL MENÚ) y `CampaignComplete` (VOLVER AL MENÚ), `MenuItem.NextLevel` y `MenuCommand.NextLevel`. En los carteles, VOLVER AL MENÚ y Escape devuelven `QuitToMainMenu` sin cartel de abandonar (el progreso ya se guardó); con un solo ítem las flechas no suenan. `MenuDirector.OpenLevelComplete(n, siguiente)` y `OpenCampaignComplete(total)` abren el panel como la pausa, la cabeza no parpadea y Enter y el click esperan `MenuTimings.LevelEndConfirmLock` (`MenuConfig`, encabezado "Niveles", 250 ms sin escalar). `IMenuView` suma `CompletedLevel`, `LevelCount` y `NextLevelName`. Filas en el cuadro de 84: título en 9, líneas en 10-12, ítems en 15 y 17; panel 7-19 (el del final, 7-17). El número del título va con las cifras separadas ("1 0"). `GameBootstrap` abre el cartel al aplicar `LevelCompleted`/`CampaignCompleted`, cierra el menú en `LevelStarted` y vuelve con la intro corta, que cierra el cartel. **Supuesto:** `MenuFlow` todavía no recibe `LevelProgression`: los datos del cartel los pasa quien lo abre; se suma en la tarea 14, que la necesita para `PlayChoice`. El sonido de abrir el cartel espera a la celebración (tareas 15 y 17); hoy suena el del récord al ganar. 41 tests nuevos (`MenuFlowTests`, `MenuDirectorTests`, `MenuLayoutTests`, `MenuLayerTests` y `AsciiFrameTests` sin memoria con los carteles). 1005 de 1005, golden idéntico. En Play: con el nivel completado a mano (`SendMessage`), se abrió `N I V E L   3 / C O M P L E T O / SIGUE: LA ESCUADRA` y Enter arrancó LA ESCUADRA.
13. **`HudInfo` y el HUD de nivel**, la ayuda por momento, `NIVEL n/8` en el menú y el texto del cartel de reiniciar. Se deja de usar `highscore.json`. Golden verde y regla 20.
   **Hecha (2026-12-26, falta el playtest):** `HudInfo` (Presentation, `readonly struct`: nivel, total, nombre, nivel más lejano y campaña completa) reemplaza al `int highScore` de `AsciiFrame.Compose`, `AsciiRenderer.Render`, `BoardLayer.Draw` y `MenuLayer.Draw`; `HudInfo.Classic(best)` dibuja el HUD de antes y solo lo usan el golden y los tests del HUD clásico. `BoardLayer` escribe `NIVEL 3/8  LA DONA  MANZANAS 4/12` (al morir `CHOCASTE  7/12`, al ganar `¡COMPLETO!  12/12`) y la ayuda de abajo (`FLECHAS MOVER  ESC PAUSA` o `ENTER REINTENTAR  ESC MENÚ`), que el menú pisa con la suya en la pausa y los carteles. El menú dice `NIVEL n/8` con el más lejano, o `JUEGO COMPLETO`. El cartel de reiniciar dice `¿REINICIAR EL NIVEL?` y los dos carteles de abandonar `SE PIERDEN n MANZANAS` (`SE PIERDE 1 MANZANA`); el de volver al menú conserva `¿ABANDONAR LA PARTIDA?`. Los textos nuevos viven en `MenuLayout` (los revisa la regla 20). `GameBootstrap` deja de crear `HighScoreTracker`: no lee ni escribe `highscore.json`, y al morir suena siempre el de morir. El código del récord queda para borrarlo aparte. 1013 de 1013, golden idéntico sin regenerar. En Play: el menú dijo `JUEGO COMPLETO` y LA FORTALEZA mostró `NIVEL 8/8  LA FORTALEZA  CHOCASTE  0/24` con la ayuda de reintentar; `highscore.json` no cambió.
14. **`PlayChoice`**: CONTINUAR y DESDE EL NIVEL 1, más `StartFromFirstLevel`.
   **Hecha (2026-12-26, falta el playtest):** `MenuFlow` recibe `LevelProgression` (opcional, solo la lee) y expone `ContinueLevel` (highest + 1, o 0 sin progreso). JUGAR con highest 0 devuelve `StartGame`; si no, abre `MenuScreen.PlayChoice` con `CONTINUAR · NIVEL n` elegido (`MenuItem.ContinueLevel` → `StartGame`) y `DESDE EL NIVEL 1` (`MenuItem.FromFirstLevel` → `MenuCommand.StartFromFirstLevel`), y devuelve `MenuCommand.OpenedPlayChoice`. Escape vuelve con JUGAR elegido. `GameBootstrap` aplica `StartFromFirstLevel` con `Select(0)`: no borra nada, y completar niveles ya pasados no baja ni guarda el progreso. La pantalla se abre dentro del menú principal, como Opciones: título `J U G A R` en la fila 10, ítems en 12 y 14, panel 8-16, sin partida detrás y con la ayuda `ENTER ELEGIR  ESC VOLVER`. El número de CONTINUAR lo escribe `MenuLayer` después del texto, del mismo color (también al destellar), y la zona del mouse llega hasta él (`MenuLayout.TryItemAt` con `continueLevel`); con dos cifras termina en la columna 55, adentro del panel. 24 tests nuevos (`MenuFlowTests`, criterios 18 y 19; `MenuLayoutTests`, `MenuLayerTests`, `MenuDirectorTests` y `AsciiFrameTests` sin memoria). 1037 de 1037, golden idéntico. Fuera de Play, con los assets reales y highest 3, JUGAR abrió la pantalla con `CONTINUAR · NIVEL 4`. En Play no se pudo probar: con el editor sin foco la escena no avanza.
15. **`LevelTransition` (pura)** con los tiempos en `MenuConfig` y `MenuTimings`: celebración, barrido y final, con `Skip` y el reloj de 40 ms.
   **Hecha (2026-12-26, sin playtest: el juego todavía no la usa):** `LevelTransition` (Presentation, C# puro, como `IntroTimeline`) con `StartCelebrate(largo)`, `StartSweep()`, `StartFinale(largo, distancia)`, `Stop()`, `Skip()` y `Advance(dt)` → `LevelTransitionChange`. Dice qué se ve: `WaveCellAt(segmento)` (normal, magenta o verde claro, que queda así detrás del cartel), `RippleFlashesAt(distancia)`, `SweepCellAt(x, y)` (viejo, frente o nuevo, en diagonales x + y sobre el cuadro entero de 48×27), `ClosingOpenness`, `HeadVisible`, `BodyVisible`, `FoodReveal` y `CounterFlashing`. `SwapLevel` llega al terminar de cerrarse el panel, cuando empieza el barrido; la celebración y el final terminan en `OpenPanel` y el barrido en `Done`. Si un tirón o `Skip` cruzan varios eventos, cada `Advance` informa uno, en orden: el cambio de nivel nunca se pierde. `MenuConfig` ("Niveles") suma congelamiento 200, ola 40 por segmento y 600 como mucho, barrido 400, 2 parpadeos de 80 y onda 15 por celda, todos escalados por el ritmo; el asset se guardó con el editor. **Supuestos:** se reusan `PauseClose` (los 100 ms del cierre), `RevealFlash` (destellos de la manzana y del contador) y `FloorSweepThickness` (grosor de los tres frentes); cada parpadeo es mitad prendido y mitad apagado (2 × 80 = 160 ms, como la tabla); la onda del final arranca con la ola y su distancia la calcula quien conoce el nivel (tarea 16). Los sonidos quedan para la tarea 17. 32 tests nuevos (`LevelTransitionTests`, criterios 23 y 24, y `MenuConfigTests`). 1069 de 1069, golden idéntico.
16. **`LevelTransitionLayer`** y el cableado con `ApplyLevel`, incluido el barrido desde el menú al entrar. `Compose` sin memoria durante el barrido.
   **Hecha (2026-12-27, falta el playtest):** `LevelTransitionLayer` (Presentation, pura) pinta entre el tablero y el menú: repinta la víbora segmento por segmento en la celebración (normal, magenta y verde claro, el color de la cabeza), hace destellar el contador del HUD (`BoardLayer.HudCounterColumn`/`HudCounterEnd`) y en el final cada `.` según su distancia a la cabeza (Manhattan, `FarthestFloorDistance`). En el barrido, lo de antes es una foto del cuadro sin el panel (`AsciiFrame.CaptureSweepBackground`, `AsciiCanvas.CopyFrom`, reservada una vez): mientras se cierra el panel se ve la foto con el panel cerrándose (`MenuLayer.DrawClosingPanel`, que ahora usa también la intro corta); después, la foto delante del frente, el frente de piso magenta y el nivel nuevo detrás, con la víbora y la manzana escondidas hasta su parpadeo y su destello. `IBoardView` suma `SnakeSegment(i)` (0 = la cabeza; `GameLoop` lo toma de `SnakeModel.GetSegment`) para que la ola vaya de la cabeza a la cola. `GameBootstrap`: al ganar arranca la celebración y el cartel se abre en `OpenPanel` (con el sonido de abrir la pausa); SEGUIR, y JUGAR desde el menú principal o la pantalla JUGAR, arrancan el barrido, cambian de nivel en `SwapLevel` y empiezan la gracia en `Done`. Reintentar y REINICIAR NIVEL siguen siendo instantáneos. Durante una transición solo Enter, Espacio o click hacen algo (la saltean) y el lector se vacía en cada cuadro. No hizo falta un `ApplyLevel` aparte: la transición devuelve su propio enum (`LevelTransitionChange`) y lo aplica `ApplyTransition`. **Decisión:** `BoardLayer` sigue pintando la víbora ganada como muerta (el golden lo fija); la capa la repinta. 24 tests nuevos (`LevelTransitionLayerTests` y `AsciiFrameTests`, criterio 13 con el barrido, la celebración y el final). 1093 de 1093, golden idéntico. Fuera de Play, con EL PATIO y los assets reales, se vieron el panel cerrándose sobre el fondo del menú, el frente diagonal, la `@` sola parpadeando y un único `SwapLevel`. En Play no se pudo probar (el editor sin foco no avanza).
17. **Sonidos nuevos** en `SfxPlayer`.
   **Hecha (2026-12-27, falta el playtest):** `MenuSound` suma `LevelCompleteArpeggio` (660, 880 y 1320 Hz), `LevelFirstFood` (660 Hz) y `FinaleArpeggio` (523, 659, 784, 1047 y 1319 Hz); el tic del barrido es `IntroFrameTick`, el de 1760 Hz de la intro, cada `FrameTickEvery` (4) diagonales. `LevelTransition.Advance(dt, out MenuSound)` dice qué suena, como la intro: el arpegio al terminar el congelamiento, los tics mientras barre y el blip cuando destella la primera manzana (en el primer salto del reloj desde los 660 ms, o sea a los 680). Cada uno suena una vez, aunque su momento sea el 0. `SfxPlayer` fabrica cada arpegio como un solo clip (`SfxArpeggio`: notas, duración por nota y volumen, en el Inspector) con `SquareWave`, que ahora también arma los tonos de siempre sin cambiar cómo suenan. `GameBootstrap` reproduce el sonido de la transición antes de aplicarla y deja de tocar el del récord al ganar: suena el de comer (lo pone `OnTick`) y el arpegio llega con la ola. **Supuestos:** en el final suena solo el arpegio del final (los dos juntos chocarían); saltear no suena, como en la intro; las duraciones por nota (80 ms el de completado, 120 el del final) y los volúmenes no estaban en la spec y se ajustan de oído. `SfxPlayer.PlayRecord` queda sin uso, para el commit que borra el código del récord. 13 tests nuevos (`LevelTransitionTests` y `SfxPlayerTests`). 1106 de 1106, golden idéntico.
18. **(Opcional, con el sí del asmdef)** el editor del mapa con fuente monoespaciada y errores.
   **Hecha (2026-12-27, falta mirarla en el Inspector):** asmdef `Vibora.Editor` en `Assets/Scripts/Editor/` (solo Editor; referencia Core, Presentation e Infrastructure; con su `csc.rsp` de nullable). `LevelAssetEditor` dibuja los campos de siempre y el mapa en un `TextArea` con `CASCADIAMONO.TTF` a 12 px, sin cortar líneas y con el alto justo para sus filas. Debajo, un `HelpBox` con lo que dice `LevelAsset.ToDefinition` (las mismas reglas que el juego y `LevelCatalogTests`): los errores en rojo, o "Nivel válido: 42×25 celdas, 1050 transitables, objetivo 9 manzanas, víbora de 3." Valida al abrir el asset, al cambiar un campo y al deshacer, no en cada repintado. Sin tests unitarios: para testearlo habría que sumar `Vibora.Editor` a un asmdef de tests (configuración). Se comprobó por MCP: Unity usa este Inspector para los 8 niveles, los 8 dan válido con sus medidas, un nivel roto en memoria da sus dos errores con fila y columna, y la fuente se encuentra. 1106 de 1106.
19. **Build y cierre:** medir en build el nivel más denso (reserva de TMP y GC), playtest completo, y actualizar `docs/mapa.md` y las decisiones de `CLAUDE.md`.
   **Hecha (2026-12-28):** el largo del texto se midió con el `Compose` del juego en el peor caso de cada nivel (víbora del largo máximo en damero, rayo, ola, onda, cartel, barrido y pausa): el más denso es DOS SALAS en el barrido, con 5.654 caracteres, el 55 % de la reserva de 10.368, y un TMP real no rehízo el arreglo. Builds de release (`builds/windows/`, 105 MB) y Development (`builds/windows-dev/`, 172 MB) sin errores ni avisos; `ProjectSettings` restaurados. `docs/mapa.md` y las decisiones de `CLAUDE.md`, al día. **GC (2026-12-28, criterio 26 cumplido):** en la captura del Development Build, del final de LA CELDA al barrido y una partida en DOS SALAS, 1995 de 2000 cuadros reservan 0 B; los otros 5 son eventos únicos (completar el nivel, cambiar de nivel, TMP una vez con 3 KB, una compilación JIT y el cierre del juego). `TMP.SetArraySizes` corre con 0 B. **Playtest (2026-12-28):** la campaña completa funciona en la release, según el desarrollador.

## Riesgos

| Riesgo | Cómo se detecta temprano |
|---|---|
| El golden se rompe al centrar el tablero o al cambiar el spawner | Correrlo al cerrar las tareas 1, 4, 5 y 13. El origen da 0 y el contorno de 8 vecinos de un rectángulo es el marco de hoy |
| Tests que asumen el tablero de 40×25 o el cuadro de 84 (`MenuLayerTests`, `AsciiFrameTests`, `TmpGridGeometryTests`, `TmpReserveTests`, `FrameGoldenScenario`) | Tareas 5 y 6: se adaptan con el helper, sin cambiar lo que verifican |
| El `TextArea` usa una fuente proporcional y dibujar el mapa en el Inspector es incómodo | Al crear los niveles en la tarea 7. Si molesta, la tarea 18 |
| Unity serializa el mapa como un string con `\n` y el diff de git es feo | Ver el `.asset` en la tarea 7. Plan B: `TextAsset` `.txt` |
| La intro corta pinta el marco grande sobre un nivel chico | Playtest de la tarea 16 |
| Demasiado fácil: salvo LA CELDA, la ocupación final es del 1 al 6 % y el juego se vuelve esquivar paredes | Playtest: contar muertes contra uno mismo y contra la pared en los niveles 6 a 8. Si menos del 20 % son contra uno mismo, +4 manzanas antes de tocar la velocidad |
| Caminatas largas en EL PATIO y LA DONA (3-4 s de promedio, viajes de 7 s) | Si el jugador dice "lento" o más del 20 % de los tramos pasa de 5 s: base +0,5 en ese nivel |
| LA CELDA frustra (24 manzanas y largo 8 en 10×25; es la más larga de su tramo) | Más de 5 muertes de mediana: 20 manzanas; si no alcanza, largo 6 |
| El atajo de 1 de ancho de DOS SALAS se siente injusto: a 12 pasos/s la boca deja 83 ms para doblar | Muertes en la entrada o adentro del pasillo: tope 11; si no alcanza, llevarlo a 2 |
| Sin récord no hay motivo para rejugar | Después de ganar, ¿vuelve a jugar? Un récord por nivel queda fuera de alcance |
| Un nivel denso pasa la reserva de TMP | Tarea 19, con el Profiler |

## Preguntas abiertas

Ninguna. Resueltas por Julián el 2026-12-22:
1. **El asmdef `Vibora.Editor`** para ver el mapa con fuente monoespaciada (tarea 18): aprobado.
2. **El código del récord** (`HighScoreTracker`, `JsonScoreRepository` y sus tests) se borra más adelante, en un commit aparte. Esta spec solo lo saca de la pantalla. **Borrado el 2026-12-28.**
