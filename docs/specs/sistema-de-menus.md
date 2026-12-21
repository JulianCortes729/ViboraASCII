# Sistema de menús ASCII

- Estado: borrador
- Fecha: 2026-12-15
- Motor: Unity 6000.5.7f1 (solo PC)
- Origen: propuesta de experiencia (`gamedev:game-designer`) y diseño técnico (`gamedev:architect`), conciliados.

## Resumen

Reemplaza los carteles de 3 líneas de hoy (`ENTER PARA JUGAR`, `P A U S A`) por un sistema de menús
completo, dibujado dentro del mismo cuadro ASCII de 84×27 que el juego: menú principal (Jugar,
Opciones, Salir), menú de pausa (Continuar, Reiniciar partida, Opciones, Volver al menú), pantalla de
Opciones (volumen de efectos), cartel de confirmación para abandonar, y una **intro de unos 4 segundos
en la que el juego construye su propia interfaz**. Resuelve además que hoy no hay forma de salir del
juego salvo Alt+F4.

## Por qué

- **Hueco del bucle:** después de morir solo se puede reiniciar, no hay forma de salir ni de volver al
  menú, y el volumen no se puede cambiar. Es lo único que falta para que el build de PC sea publicable.
- **Pilar que refuerza: "todo es el mundo del juego".** La idea rectora es **la interfaz la arma la
  víbora**: el marco lo construyen víboras, el piso lo pinta el rayo, el cursor es una víbora chica y
  elegir una opción es comérsela. No aparece ni un glifo ni un color que no exista ya en la partida.

## Experiencia del jugador

1. **Abre el juego.** Pantalla negra un instante. Una `@` parpadea en la esquina. Salen dos víboras que
   construyen el marco del tablero, acelerando. Un barrido magenta pinta el piso. Una línea de `#` se
   abre como una ventana en el centro. El título se tipea letra por letra con interferencia. Una
   víbora sale de la pared del panel, se come una manzana, y **el rayo de comer enciende** los ítems,
   el récord y la ayuda, uno por uno. A los 3,8 s el menú responde.
2. **La segunda vez** no quiere esperar: cualquier tecla lo muestra armado en el cuadro siguiente, y esa
   tecla no activa nada.
3. **Navega.** La víbora-cursor `o o @` sale de la pared en el ítem nuevo, el texto se pone amarillo y
   suena un tic. Elegir es comer: destello magenta, sale el rayo desde el cursor, suena el de comer.
4. **Juega.** Igual que hoy. Escape congela la partida y abre el panel de pausa encima; la cabeza de
   la víbora real parpadea lento para que se sepa dónde está.
5. **Continúa.** El panel se cierra, la cabeza parpadea dos veces y recién después la víbora se mueve.
   Si en ese momento apretó un giro, el giro cuenta.
6. **Quiere abandonar.** El cartel tiene borde de `x` rojo oscuro (el glifo de la víbora muerta), dice
   cuántos puntos pierde, y viene con NO elegido: aporrear Enter nunca abandona por accidente.
7. **Sale.** La víbora del título muere (`x`), suena el de morir y el juego se cierra.

## Identidad visual (referencia obligatoria)

Todo sale de lo que ya existe. Colores del asset `Assets/Settings/AsciiPalette.asset` (no de los
valores por defecto en C#, que están desincronizados: deuda D6).

| Uso en los menús | Glifo | Color | De dónde viene |
|---|---|---|---|
| Marco del tablero y borde del panel | `#` | #FFFFFF | Marco (`Wall`) |
| Piso | `.` | #FFFFFF | Piso (`Empty`) |
| Interior del panel | espacio | — | El piso se borra para que el texto se lea |
| Texto de ítem no seleccionado | letras | #FFFFFF | **Nuevo `MenuText`** (mismo blanco) |
| Ítem seleccionado, títulos, HUD, ayuda | letras | #FFE666 | HUD (`Hud`) |
| Cursor | `o o @` | `o` #2ECC70, `@` #99FF99 | Cuerpo y cabeza de la víbora |
| Borde del cartel de abandonar, tope de volumen | `x` | #8C2424 | Víbora muerta (`SnakeDead`) |
| Destellos, interferencia, barridos | `.` y glifos sueltos | #FF00FF | Rayo (`Ray`) |
| Manzana de la intro | `0` | #FF0D00 | Manzana (`Food`) |

- Cuadro fijo de **84 columnas × 27 filas**. Cada celda del tablero son 2 caracteres: glifo en columna
  par, relleno en la impar. El panel respeta esa grilla: sus bordes caen en columnas pares.
- Títulos con letras separadas por espacios, como el `V I B O R A S C I I` actual.
- **Fuente: Cascadia Mono con los caracteres 32-126 y 160-255** (ASCII + Latin-1). Hoy el atlas solo
  tiene 32-126; la tarea 9 lo regenera para que entren tildes, Ñ, `¿` y `¡` (`MENÚ`, `SÍ`,
  `RÉCORD`, `¿ABANDONAR LA PARTIDA?`). Los glifos del juego y los bordes siguen siendo ASCII: no se
  usan caracteres de caja (`┌─┐`).
- **No se usa `<` en ningún texto**: TMP tiene rich text activado y podría leerlo como el inicio de un
  tag. Por eso las flechas de volumen son `-` y `+`.
- La selección se marca **por forma** (el cursor-víbora), no solo por color: blanco y amarillo tienen
  casi la misma luminancia. El amarillo es un refuerzo.

## Pantallas

Fila 0 es el HUD (sobre el marco de arriba) y fila 26 la ayuda de controles (sobre el marco de abajo).
Las tablas de posiciones son las que mandan; los mockups ilustran.

**Panel (común a todas las pantallas):** borde de `#` en las columnas pares 26 a 56 (16 celdas de
ancho). Interior en las columnas 27 a 55 (29 caracteres), vacío. Ítems: texto desde la columna 36.
Cursor: `o` en 30 y 32, `@` en 34.

### Menú principal

```
# # # # # # # # # # # # # # # # # # # BEST 12 # # # # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . # # # # # # # # # # # # # # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #     V I B O R A S C I I     # . . . . . . . . . . . . #
# . . . . . . . . . . . . #     o o o o o o o o o @     # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #   o o @ JUGAR               # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #         OPCIONES            # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #         SALIR               # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . # # # # # # # # # # # # # # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # FLECHAS MOVER  ENTER ELEGIR # # # # # # # # # # # # # #
```

| Fila | Contenido |
|---|---|
| 0 | HUD: solo `BEST n` (no hay partida) |
| 7 y 18 | Bordes del panel |
| 9 | Título, columnas 32-50 |
| 10 | Víbora del título (9 `o` + `@`), columnas 32-50 |
| 12, 14, 16 | JUGAR, OPCIONES, SALIR |
| 26 | Ayuda |

### Menú de pausa (sobre la partida congelada)

```
# # # # # # # # # # # # # # # # # SCORE 5  BEST 12  # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . o . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . o o o o o o @ . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . # # # # # # # # # # # # # # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #          P A U S A          # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #   o o @ CONTINUAR           # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #         REINICIAR PARTIDA   # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #         OPCIONES            # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #         VOLVER AL MENÚ      # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . # # # # # # # # # # # # # # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . 0 . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # ENTER ELEGIR  ESC CONTINUAR # # # # # # # # # # # # # #
```

Panel en las filas 7 a 19, título en las columnas 37-45, ítems en las filas 11, 13, 15 y 17. Fuera del
panel se ve la partida tal como quedó (víbora, manzana, rayo si estaba vivo). Lo único que se mueve en
el tablero es la `@` de la víbora real, que parpadea lento.

### Opciones

```
# # # # # # # # # # # # # # # # # # # BEST 12 # # # # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . # # # # # # # # # # # # # # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #       O P C I O N E S       # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #   o o @ VOLUMEN         7   # . . . . . . . . . . . . #
# . . . . . . . . . . . . #   - o o o o o o @ . . . +   # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . #         VOLVER              # . . . . . . . . . . . . #
# . . . . . . . . . . . . #                             # . . . . . . . . . . . . #
# . . . . . . . . . . . . # # # # # # # # # # # # # # # # . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # IZQ/DER CAMBIAR  ESC VOLVER # # # # # # # # # # # # # #
```

- La barra es un tablero chico: el nivel 7 es una víbora de 7 segmentos (6 `o` y la `@`).
- `-` en la columna 30, ranuras 1 a 10 en las columnas 32 a 50, `+` en la 52. Número en la columna 52
  (o 51-52 si es `10`), fila 12.
- Nivel 0: las 10 ranuras en `.` y el número `0`. Nivel 1: solo la `@` en la ranura 1.
- `-` y `+` en amarillo si VOLUMEN está seleccionado, blanco si no.
- Abierta desde la pausa: mismo panel, con la partida congelada detrás.

### Cartel de abandonar

```
# # # # # # # # # # # # # # # # # SCORE 5  BEST 12  # # # # # # # # # # # # # # # #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . o . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . o o o o o o @ . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . x x x x x x x x x x x x x x x x . . . . . . . . . . . . #
# . . . . . . . . . . . . x                             x . . . . . . . . . . . . #
# . . . . . . . . . . . . x   ¿ABANDONAR LA PARTIDA?    x . . . . . . . . . . . . #
# . . . . . . . . . . . . x     SE PIERDEN 5 PUNTOS     x . . . . . . . . . . . . #
# . . . . . . . . . . . . x                             x . . . . . . . . . . . . #
# . . . . . . . . . . . . x   o o @ NO, SEGUIR          x . . . . . . . . . . . . #
# . . . . . . . . . . . . x                             x . . . . . . . . . . . . #
# . . . . . . . . . . . . x         SÍ, REINICIAR       x . . . . . . . . . . . . #
# . . . . . . . . . . . . x                             x . . . . . . . . . . . . #
# . . . . . . . . . . . . x x x x x x x x x x x x x x x x . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . 0 . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . #
# # # # # # # # # # # # # # ENTER ELEGIR  ESC CANCELAR  # # # # # # # # # # # # # #
```

- Borde de `x` #8C2424 (víbora muerta). Texto en amarillo. NO viene elegido.
- Abierto desde "Volver al menú", la opción de abajo dice `SÍ, IR AL MENÚ`.
- Segunda línea según el puntaje: `SE PIERDE 1 PUNTO`, `SE PIERDEN n PUNTOS`, o
  `SE PIERDE TU RÉCORD: n` si el puntaje actual supera al BEST.

## Intro

### Completa (al abrir el juego, ~4 s)

| Etapa | Desde-hasta (ms) | Qué pasa | Sonido |
|---|---|---|---|
| Negro | 0-200 | Pantalla negra: margen para la ventana y el ajuste de fuente | — |
| Anticipación | 200-440 | Una `@` #99FF99 en la esquina superior izquierda (fila 0, columna 0) parpadea: 80 ms prendida, 80 apagada, 80 prendida | — |
| E1 Marco | 440-1240 | Salen dos **víboras constructoras** (`@` + 3 `o`) que dejan `#` detrás. A: fila de arriba hacia la derecha y baja por el lado derecho (67 celdas). B: baja por la izquierda y recorre la fila de abajo (66 celdas). Arrancan al 60% de la velocidad y aceleran al 140% (ease-in). Se frenan 40 ms en cada esquina | Tic 1760 Hz, 0,012 s, vol 0,25, cada 4 celdas |
| P1 Cierre | 1240-1390 | Las cabezas se juntan abajo a la derecha. Ese `#` se ve magenta 80 ms y queda blanco | 330 Hz, 0,04 s |
| E2 Piso | 1390-1790 | Barrido diagonal desde arriba a la izquierda: la celda (x,y) aparece en (x+y)×6,3 ms. Frente de 2 diagonales en `.` magenta; detrás queda `.` blanco | — |
| P2 | 1790-1890 | Pausa | — |
| E3 Panel | 1890-2240 | Una línea de `#` en la fila 12 crece desde el centro hasta el ancho del panel (7 pasos de 21 ms). Se parte en dos: el borde de arriba sube a la fila 7 y el de abajo baja a la 18 (6 pasos de 33 ms). El interior se vacía y aparecen las paredes laterales | 440 Hz, 0,04 s al partirse |
| P3 | 2240-2340 | Pausa | — |
| E4 Título | 2340-2940 | Una letra cada 60 ms. En la posición que se escribe pasan 2 glifos de interferencia magenta al azar entre `# o 0 x @` (20 ms cada uno); después queda la letra en amarillo | Blip por letra: 660 + 44×i Hz, 0,015 s, vol 0,4 |
| P4 Respiro | 2940-3140 | A los 3040 ms un solo glitch: la fila del título se corre 1 celda (2 columnas) a la derecha 40 ms y vuelve | 110 Hz, 0,03 s |
| E5 Víbora | 3140-3640 | Aparece la manzana `0` en la fila 10, columna 50. La víbora del título sale de la pared izquierda del panel (cabeza en la columna 28) y avanza 11 pasos de 45 ms hasta ocupar las columnas 32-50 con 10 segmentos | — |
| E6 Come y revela | 3640-3960 | **Se come la manzana** y dispara el rayo del juego desde la cabeza (50 celdas/s, grosor 10). JUGAR aparece a +40 ms, OPCIONES a +80, SALIR a +120. El cursor entra en JUGAR a +160 (**menú usable: 3800 ms**). El HUD `BEST n` aparece a +200 y la ayuda a +320. Cada elemento se ve magenta 60 ms al aparecer y después toma su color | Comer: 880 Hz, 0,06 s |

El menú queda completo a los 3960 ms. El rayo se termina de apagar solo, hacia los 4300 ms: es
decoración y no retiene nada.

### Corta (al volver al menú desde la pausa o el fin de partida, 600 ms)

| Desde-hasta (ms) | Qué pasa |
|---|---|
| 0-100 | El panel se cierra al revés de E3: los bordes se juntan en la línea central y la línea se encoge al medio |
| 100-300 | Barrido diagonal magenta 3 veces más rápido que E2: borra la víbora y la manzana y deja piso limpio. El HUD pasa a `BEST n` en el primer cuadro |
| 300-450 | El panel se abre rápido: 50 ms de línea y 100 ms de apertura |
| 450-600 | Título y víbora del título aparecen de una. Los ítems aparecen uno por fila cada 30 ms. El cursor entra en JUGAR a los 540 ms |

El input está activo desde los 450 ms. Sin otro sonido que el de confirmar que la disparó.

### Saltear

- La saltea cualquier tecla que **se apriete** (no una que ya venía apretada) o un click. Mover el
  mouse, Alt, Win y Alt+Tab no la saltean.
- Al saltear, el menú completo aparece en el cuadro siguiente, sin rayo ni sonido.
- **La tecla que saltea se consume**: el Enter que salteó no activa JUGAR.
- Después de saltear, se ignora la confirmación durante 150 ms.
- Una vez que el cursor apareció (3800 ms), las teclas ya no saltean: son input normal del menú.
- El volumen guardado se carga **antes** del primer sonido de la intro.

## Reglas

1. Al abrir el juego se reproduce la intro completa. Es la única vez.
2. Al volver al menú principal desde la pausa o desde el fin de partida se reproduce la intro corta.
3. Menú principal: JUGAR, OPCIONES, SALIR. Arranca con JUGAR elegido.
4. Pausa: CONTINUAR, REINICIAR PARTIDA, OPCIONES, VOLVER AL MENÚ. Arranca con CONTINUAR elegido.
5. Opciones: VOLUMEN y VOLVER. Arranca con VOLUMEN elegido. VOLVER regresa a la pantalla que la abrió,
   con el cursor en OPCIONES.
6. Arriba y abajo mueven la selección de a un ítem; en los extremos da la vuelta. En las 4 pantallas.
7. En VOLUMEN, izquierda y derecha cambian el nivel de a 1, de 0 a 10, sin dar la vuelta.
8. Enter, Espacio o click confirman el ítem elegido.
9. REINICIAR PARTIDA y VOLVER AL MENÚ abren el cartel de abandonar, con NO elegido.
10. En el cartel, izquierda/derecha y arriba/abajo alternan entre NO y SÍ.
11. **Abandonar no cuenta como récord**: ni Reiniciar ni Volver al menú envían el puntaje. Solo morir o
    ganar lo hacen.
12. Escape según la pantalla:

    | Pantalla | Escape |
    |---|---|
    | Intro | La saltea (no cierra el juego) |
    | Menú principal | Mueve el cursor a SALIR. No sale: para salir hay que confirmar |
    | Opciones | Vuelve a la pantalla de origen, con el cursor en OPCIONES |
    | Pausa | Continuar |
    | Cartel de abandonar | Equivale a NO: vuelve a la pausa con el cursor en el ítem que lo abrió |
    | Jugando | Pausa |
    | Fin de partida | Vuelve al menú principal con la intro corta, sin cartel (el récord ya se guardó) |

13. Fin de partida: Enter reinicia, como hoy.
14. Al abrir la pausa el juego se congela en el mismo cuadro: no avanza ningún tick más.
15. La pausa no cambia el estado de ningún sistema del juego: ni la víbora, ni el puntaje, ni la
    velocidad, ni el récord. Al continuar, la partida sigue exactamente donde quedó.
16. Al continuar, después de cerrar el panel hay una **gracia** de 300 ms antes del primer tick, con la
    cabeza parpadeando 2 veces. Un giro apretado durante la gracia se aplica en el primer tick.
17. Al empezar una partida (JUGAR o SÍ, REINICIAR) también hay 300 ms de gracia antes del primer tick.
18. Mientras haya un menú abierto, las flechas no encolan giros de la víbora.
19. El rayo que estaba vivo al pausar termina su recorrido aunque el juego esté congelado (decisión
    vigente del proyecto).
20. SALIR cierra la aplicación. En el editor no hace nada (solo registra un log).
21. El puntero del sistema se oculta mientras se juega y se muestra en los menús.

## Parámetros ajustables

Todos viven en un ScriptableObject nuevo `MenuConfig` (`Assets/Settings/MenuConfig.asset`) salvo donde
se indica. "0" apaga el efecto donde tiene sentido.

| Parámetro | Inicial | Rango | Unidad | Dónde vive |
|---|---|---|---|---|
| **Ritmo de las animaciones** (escala todas las de esta tabla; ver Decisión 4) | 120 | 50-200 | % | `MenuConfig` |
| Negro inicial | 200 | 0-600 | ms | `MenuConfig` |
| Parpadeos de anticipación | 2 | 0-4 | veces | `MenuConfig` |
| Duración de un parpadeo de anticipación | 80 | 40-150 | ms | `MenuConfig` |
| Velocidad media de los constructores | 84 | 40-200 | celdas/s | `MenuConfig` |
| Ease-in de los constructores (inicio → fin) | 0,6 → 1,4 | 0,3-2,0 | × velocidad | `MenuConfig` |
| Largo de la víbora constructora | 4 | 1-8 | celdas | `MenuConfig` |
| Freno en esquina | 40 | 0-100 | ms | `MenuConfig` |
| Tic del marco cada | 4 | 0-10 | celdas | `MenuConfig` |
| Destello de cierre del marco | 80 | 0-200 | ms | `MenuConfig` |
| Barrido del piso: duración | 400 | 150-1000 | ms | `MenuConfig` |
| Barrido del piso: grosor del frente | 2 | 1-6 | diagonales | `MenuConfig` |
| Panel: línea / apertura | 150 / 200 | 50-300 / 80-400 | ms | `MenuConfig` |
| Pausas P1 / P2 / P3 / P4 | 150 / 100 / 100 / 200 | 0-600 | ms | `MenuConfig` |
| Tiempo por letra del título | 60 | 20-150 | ms | `MenuConfig` |
| Glifos de interferencia por letra | 2 | 0-4 | glifos | `MenuConfig` |
| Duración de cada glifo de interferencia | 20 | 10-40 | ms | `MenuConfig` |
| Glitches del título | 1 | 0-3 | veces | `MenuConfig` |
| Duración del glitch | 40 | 20-80 | ms | `MenuConfig` |
| Paso de la víbora del título | 45 | 25-90 | ms | `MenuConfig` |
| Rayo de los menús: velocidad / grosor | 50 / 10 | 30-100 / 4-16 | celdas/s / celdas | `MenuConfig` |
| Revelado de ítems después de comer | 40 / 80 / 120 | 0-400 | ms | `MenuConfig` |
| Cursor después de comer | 160 | 0-400 | ms | `MenuConfig` |
| HUD / ayuda después de comer | 200 / 320 | 0-600 | ms | `MenuConfig` |
| Destello magenta al revelar | 60 | 0-150 | ms | `MenuConfig` |
| Intro corta: duración total | 600 | 300-1000 | ms | `MenuConfig` |
| Bloqueo de confirmar tras saltear | 150 | 0-300 | ms | `MenuConfig` |
| Paso del cursor-víbora | 25 | 0-60 | ms | `MenuConfig` |
| Destello al confirmar | 60 | 30-150 | ms | `MenuConfig` |
| Demora de la acción tras confirmar | 100 | 0-200 | ms | `MenuConfig` |
| Flecha roja al chocar con el tope de volumen | 120 | 0-300 | ms | `MenuConfig` |
| Abrir pausa / cerrar pausa | 120 / 100 | 0-150 | ms | `MenuConfig` |
| Cambio de pantalla dentro del panel | 150 | 0-250 | ms | `MenuConfig` |
| Gracia al continuar o empezar | 300 | 0-800 | ms | `MenuConfig` |
| Parpadeo de la cabeza en pausa: período / % prendida | 1000 / 70 | 500-2000 / 50-100 | ms / % | `MenuConfig` |
| Escape ignorado tras volver de un subpanel | 200 | 0-400 | ms | `MenuConfig` |
| Escape ignorado tras morir | 300 | 0-800 | ms | `MenuConfig` |
| Intervalo mínimo entre dos veces el mismo sonido | 35 | 20-80 | ms | `MenuConfig` |
| Prueba de volumen: intervalo mínimo | 60 | 30-200 | ms | `MenuConfig` |
| Volumen por defecto | 7 | 0-10 | nivel | `[SerializeField]` en `GameBootstrap` |
| Exponente de la curva de volumen | 2 | 1-3 | — | `[SerializeField]` en `GameBootstrap` |
| Frecuencias y duraciones de los sonidos | ver Feedback | — | Hz / s | `[SerializeField]` en `SfxPlayer` |

## Controles

| Acción | Teclado | Mouse | Gamepad | Acción del Input System |
|---|---|---|---|---|
| Mover selección | Flechas, WASD | Pasar por encima | Stick izquierdo, cruceta | `UI/Navigate` |
| Cambiar volumen | Izquierda/derecha, A/D | Click en una ranura, en `-` o en `+` | Stick, cruceta | `UI/Navigate` |
| Confirmar | Enter, Espacio | Click (al soltar sobre el mismo ítem) | Botón sur | `UI/Submit`, `UI/Click` |
| Volver / cancelar | Escape | — | Botón este | `UI/Cancel` (**agregar** `<Gamepad>/buttonEast`) |
| Pausar | Escape (configurable) | — | Start | `Player/Pause` (**nueva**: Escape + `<Gamepad>/start`) |
| Saltear la intro | Cualquier tecla | Click | Sur o Start | `UI/Skip` (**nueva**, Button: `<Keyboard>/anyKey`, `<Mouse>/leftButton`, `<Gamepad>/buttonSouth`, `<Gamepad>/start`) |
| Posición del puntero | — | Movimiento | — | `UI/Point` |

"Configurable" significa que la tecla de pausa se asigna en el Inspector vía `InputActionReference`.
Remapear desde el juego queda fuera de alcance.

## Feedback

| Evento | Visual | Sonido (onda cuadrada de `SfxPlayer`) |
|---|---|---|
| Mover selección | El cursor-víbora sale de la pared en 3 pasos de 25 ms (`@`, `o @`, `o o @`); el texto pasa a amarillo. En el ítem viejo el cursor desaparece y el texto vuelve a blanco en el acto | 660 Hz, 0,02 s, vol 0,5 |
| Confirmar | El texto se ve magenta 60 ms. Sale el rayo desde la `@` del cursor, que solo pinta celdas vacías (nunca texto ni bordes). La acción arranca 100 ms después | El de comer: 880 Hz, 0,06 s |
| Volver / cancelar | Cambio de pantalla | 440 Hz, 0,05 s, vol 0,8 |
| Abrir pausa | La línea central se abre a lo ancho (40 ms) y los bordes se separan (80 ms) | 330 Hz, 0,05 s, vol 0,8 |
| Cerrar pausa | El panel se cierra (100 ms) y la cabeza parpadea 2 veces durante la gracia | — |
| Cambiar de pantalla en el panel | El contenido se borra, el borde estira o encoge su alto 1 fila cada 20 ms, el título se tipea a 10 ms por letra | — |
| Abrir el cartel de abandonar | Igual que cambiar de pantalla, con borde `x` | 260 Hz, 0,10 s, vol 0,8 |
| Volumen en el tope (0 o 10) | La flecha de ese lado se ve #8C2424 durante 120 ms | 220 Hz, 0,03 s, vol 0,6 (en 0 no suena: queda solo la señal visual) |
| Prueba de volumen | — | El de comer, al volumen nuevo. Una prueba nueva corta la anterior |
| Salir | La víbora del título pasa a `x` #8C2424 | El de morir: 160 Hz, 0,35 s. La app se cierra cuando termina el sonido |

## Casos límite

- **Spam de Enter tras la intro o tras saltear:** la tecla que saltea se consume, hay 150 ms de bloqueo
  y después la ventana de 100 ms de la confirmación. Una sola acción.
- **Spam de Enter sobre REINICIAR:** el cartel abre con NO elegido, así que el segundo Enter vuelve a la
  pausa. Para abandonar hay que moverse hasta SÍ.
- **Spam de flechas:** cada tecla mueve exactamente un ítem; la animación del cursor se reinicia sin
  encolarse. El sonido se limita a uno cada 35 ms.
- **Saltear en medio de cualquier etapa:** salta al estado final completo.
- **Mouse y teclado a la vez:** gana el último evento. En el mismo cuadro, una flecha gana a un
  movimiento del mouse; Enter y click juntos son una sola confirmación. Un mouse quieto sobre un ítem
  no le roba la selección al teclado: el hover solo selecciona si el puntero se movió.
- **Click fuera del panel:** no hace nada; no cierra el panel. Las filas vacías entre ítems no cambian
  la selección.
- **Spam de Escape saliendo de un subpanel:** un Escape dentro de los 200 ms posteriores a volver a la
  pausa no la cierra.
- **Pausar en el mismo cuadro del tick fatal:** gana la pausa, el tick no se procesa y el jugador sigue
  vivo. Requiere que `TickDriver` corra después de `GameBootstrap` (ver Diseño técnico).
- **Escape justo después de morir:** se ignora 300 ms, para que se vea la muerte.
- **Pausar en el mismo tick en que come:** suena el de comer y el rayo termina su recorrido aunque el
  juego esté congelado.
- **Flechas para navegar la pausa:** no llegan a la víbora. El buffer de giros se vacía al abrir y al
  cerrar la pausa. Durante la gracia sí se acepta un giro, a propósito.
- **Continuar con una flecha todavía apretada:** no gira la víbora sola al reanudar.
- **La cabeza tapada por el panel:** se resuelve con la gracia y el parpadeo al cerrar. No se dibuja la
  cabeza encima del panel.
- **`settings.json` faltante, vacío, corrupto o con un nivel fuera de 0-10:** se usa el volumen por
  defecto (o se corrige al rango) y se avisa en el log. Nunca rompe el arranque.
- **Volumen en 0:** la prueba no suena, pero el número y la barra cambian igual.

## Fuera de alcance

- Remapear teclas desde el juego (la pausa se configura en el Inspector).
- Repetición automática al mantener una tecla apretada.
- Rueda del mouse, click derecho como Volver, arrastrar para cancelar, ocultar el puntero quieto.
- Pausa automática al perder el foco (Alt+Tab) (decisión de Julián).
- Más opciones: pantalla completa, controles, música.
- Víbora que se materializa segmento a segmento al empezar la partida (solo hay gracia).
- Borrado animado de la pantalla al salir.
- Saltear el cartel de abandonar con puntaje 0: se pide confirmación siempre (decisión de Julián).
- Localización.

## Diseño técnico

### Decisión central

`GameStateMachine` **no se extiende con pantallas**. Sus 15 tests fijan que `Confirm()` en MainMenu
devuelve `GameStarted`; con menú, Enter activa el ítem elegido. Opciones se abre desde dos lugares y
tiene que recordar a dónde vuelve, que es historia de navegación y no estado de sesión. Se agrega una
máquina aparte, `MenuFlow`, y `GameStateMachine` solo **suma** métodos: los 15 tests quedan intactos.

### Piezas

**Core** (C# puro, `Assets/Scripts/Core/Menus/` y `Assets/Scripts/Core/Settings/` (volumen y configuración), namespace `Vibora.Core`)

| Pieza | Responsabilidad |
|---|---|
| `GameStateMachine` (se agrega) | `StartGame()`, `Resume()`, `Restart()` (devuelve `GameStarted`, **nunca** `Ended`: así abandonar no envía el récord por construcción), `QuitToMainMenu()` (desde Paused y GameOver). `StateChange.ReturnedToMenu` nuevo |
| `MenuScreen`, `MenuItem`, `MenuCommand` | Vocabulario de pantallas, ítems y efectos |
| `MenuFlow` | Pantalla actual, ítem elegido, a dónde vuelve Opciones, cartel de confirmación. `Navigate`, `SelectAt`, `Submit`, `Cancel` devuelven un `MenuCommand` que nombra el efecto, igual que `StateChange`. Hecho en la tarea 7: recibe el `SfxVolume` por constructor y cambia el nivel él mismo (`VolumeChanged` / `VolumeAtLimit`); el cartel son dos pantallas, `ConfirmRestart` y `ConfirmQuitToMenu`; las acciones de partida (`StartGame`, `Resume`, `Restart`, `QuitToMainMenu`, `Quit`) no cierran el menú: lo cierra `Apply` con `Close()` |
| `SfxVolume` | Nivel 0-10 con clamp, `Gain = (Level/10)^exponente`, `Step(delta)` guarda solo si cambió. Calca `HighScoreTracker` |
| `ISettingsRepository`, `GameSettings` | Puerto de configuración: `GameSettings { int SfxVolume; }` |

**Presentation, C# puro** (testeable en `Vibora.Presentation.Tests`)

| Pieza | Responsabilidad |
|---|---|
| `AsciiCanvas` | Back-buffer de 84×27: `char[]` + `byte[]` de color. `Put`, `PutText`, `PutInt`, `FillRect`, `DrawBox`, con recorte silencioso |
| `AsciiSerializer` | Canvas → `StringBuilder` con `<color>` solo al cambiar de color (el truco actual del color arrastrado, ahora comparando bytes) |
| `AsciiGridGeometry` | Origen y tamaño de celda en coordenadas del rect; `TryHit(x, y, out row, out col)` |
| `AsciiNoise` | Hash entero determinista `(fila, columna, cuadro)` para la interferencia, sin `System.Random` |
| `MenuLayout` | Posición de cada cosa en el cuadro y `TryItemAt(pantalla, fila, columna, out índice)`. Única fuente para el dibujo y para el mouse. **Reemplaza a `OverlayText`** |
| `IntroTimeline` | La intro como función pura del tiempo transcurrido (completa y corta), con `Skip()`. `Advance` devuelve `true` solo si cambió algo visible |
| `PanelTransition` | Apertura y cierre del panel, `Openness` 0..1, avisa `Opened`/`Closed` |
| `ResumeGrace` | Cuenta los 300 ms de gracia y el parpadeo de la cabeza |
| `MenuDirector` (implementa `IMenuView`) | Orquesta `MenuFlow`, intro, transiciones, destellos, cursor y bloqueos. Entra `MenuInputFrame` + `deltaTime`, sale `MenuStep` (comando + sonido + redibujo) |
| `IMenuView` | Vista de solo lectura del menú para quien dibuja, como `IBoardView` |

**Presentation, con Unity**

| Pieza | Cambio |
|---|---|
| `AsciiRenderer` | **Se adelgaza** de 446 a 132 líneas (tarea 5): dueño del TMP y del `AsciiFrame`; le pasa `Time.deltaTime` al rayo, ajusta la fuente y, más adelante, la geometría para el mouse. Paga la deuda D3 |
| `AsciiFrame` | Nueva en la tarea 5, C# puro: dueña del canvas, del `StringBuilder` y de las capas. `Compose(board, best, state)` arma el cuadro entero sin alocar; es lo que mide el marcador `BuildFrame`. Existe para que el cuadro completo se pueda testear en EditMode |
| `BoardLayer` | **Se extrae** de `AsciiRenderer` (tarea 5), C# puro: tablero, marco, HUD y rayo (`TriggerRay`, `AdvanceRay`), escribiendo en el canvas |
| `MenuLayer` | Nueva: dibuja `IMenuView` en el canvas |
| `AsciiPalette` | Se agrega `CellKind.MenuText` (#FFFFFF). `KindCount` pasa a calcularse desde el enum |
| `MenuConfig` | ScriptableObject nuevo con los parámetros (tiempos en ms en el Inspector); se lee una vez a un struct `MenuTimings` con `ToTimings()`. Hecho en la tarea 6, en `Presentation/Menu/` |
| `MenuTimings` | Struct puro con los mismos valores, tiempos en **segundos**. Los tests lo arman con `new MenuTimings { ... }`: lo que no ponen queda en 0, apagado. Los valores iniciales viven solo en `MenuConfig` |
| `SfxPlayer` | `SetVolume(gain)` y los sonidos nuevos. Los clips se generan una vez en `Awake`, incluidos los 10 blips del título |

**Infrastructure**

| Pieza | Cambio |
|---|---|
| `InputSystemReader` | Modo juego/menú, Navigate por flanco, Cancel, Skip, Point, Click. `TryNavigateEdge` público y estático, testeable como `TryToDirection`. Hecho en la tarea 8: `SetMode(InputMode)`, `TryConsumeNavigate`, `ConsumeCancel`, `ConsumeSkip`, `ReadPointer` (con `PointerMotion`: la primera lectura no cuenta) y `ClickPressedThisFrame`/`ClickReleasedThisFrame`. La pausa pasó de `UI/Cancel` a `Player/Pause` |
| `JsonSettingsRepository` | Nueva: `settings.json` en `persistentDataPath`, con las mismas tolerancias que el de récord |
| `GameBootstrap` | Cableado, ruteo por modo, `Apply` extendido, `ApplyMenu(MenuStep)`, `Application.Quit`, puntero visible u oculto |
| `TickDriver` | `[DefaultExecutionOrder]` para correr **después** de `GameBootstrap` (regla "gana la pausa") |
| `InputSystem_Actions.inputactions` | `Player/Pause` y `UI/Skip` nuevas; `<Gamepad>/buttonEast` en `UI/Cancel` |

### Composición del cuadro

```
// AsciiFrame.Compose
canvas.Fill(' ', Empty)
si no hay menú, o el menú muestra el tablero:  BoardLayer.Draw(canvas, board, best)
si hay menú visible:                           MenuLayer.Draw(canvas, menu)   // pisa celdas
AsciiSerializer.Write(canvas, paleta, buffer)
// AsciiRenderer.Render
_label.SetText(buffer)
```

Hasta la tarea 10, en lugar del `MenuLayer` está la capa provisoria `OverlayText.Draw`, que reproduce los
carteles viejos de menú y pausa.

- **Menú principal y su intro:** marco, piso y panel, sin víbora ni manzana.
- **Pausa, y Opciones o cartel abiertos desde la pausa:** panel encima del tablero congelado. El
  tablero no necesita caché: el modelo no avanza porque el tick está frenado.
- **Cero allocations por frame:** arrays creados en `Initialize`, hex de la paleta indexados por byte,
  textos `const`, `PutInt` con buffer fijo, `MenuInputFrame` es un struct. Capacidad del
  `StringBuilder` reservada para el peor caso (84×27×24 + 27).

### Input

- **Modo juego / modo menú dentro del mismo lector**, en vez de `Disable()`/`Enable()` de acciones: en
  modo menú `Move` solo actualiza el último vector sin encolar; en modo juego Navigate, Cancel y Skip no
  hacen nada. Cada cambio de modo limpia todos los pendientes. Con `Disable`/`Enable`, `Move` dispararía
  al rehabilitarse con la flecha que esté apretada, y el asset de acciones es compartido.
- **Escape doble:** está en `Player/Pause` y en `UI/Cancel`. En juego Cancel está apagado; en menú se
  consumen los dos (`back = ConsumeCancel() | ConsumePause()`, con `|`).
- **Navigate por flanco:** solo avisa cuando cambia la dirección activa. Un solo pendiente.
- **Point y Click** se consultan en `Update` en modo menú. `PointerMoved` solo es verdadero si la
  posición cambió; la primera lectura no cuenta como movimiento (evita que al terminar la intro se
  elija lo que está bajo el cursor).
- **Ítem bajo el mouse: fila y columna a mano.**
  `RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, pantalla, null, ...)` (canvas Overlay,
  sin cámara) → `AsciiGridGeometry.TryHit` → `MenuLayout.TryItemAt`. La geometría se lee de
  `_label.textInfo` después del primer `SetText` (origen del primer carácter, avance entre columnas,
  ascender de las líneas), porque TMP centra con ascender/descender y no con `filas × alto de línea`.
  Descartado `<link>` + `FindIntersectingLink`: mezcla tags de link con los de color, la zona de impacto
  son solo las letras y no se puede testear en EditMode.
- **Saltear la intro:** acción `UI/Skip` con un pendiente, como confirmar. Mientras corre la intro,
  cualquier entrada solo la saltea y **el resto de los pendientes de ese cuadro se descartan**.

### Datos

- Colores y glifos: en `AsciiPalette` (solo se agrega `MenuText`).
- Tiempos y comportamiento: `MenuConfig` (no se mezcla con la estética).
- Volumen guardado: repositorio propio `settings.json` → `{"sfxVolume":7}`. No se mezcla con
  `highscore.json`: ciclos de vida distintos, y un archivo corrupto no debe arrastrar al otro. Se guarda
  en cada cambio de nivel. No cambia el formato de `highscore.json`.

### Comunicación

Sin eventos nuevos: todo son retornos que nombran el efecto, como ya hace el proyecto.

```
Update (GameBootstrap)
  Playing:          ConsumePause()   → Apply(TogglePause())
  GameOver:         ConsumeConfirm() → Apply(Confirm());  ConsumePause() → Apply(QuitToMainMenu())
  MainMenu, Paused: ReadMenuFrame + hit-test del mouse → ApplyMenu(_menu.Update(frame, unscaledDeltaTime))

ApplyMenu: sonido → SfxPlayer; comando → StartGame / Resume / Restart / QuitToMainMenu / volumen / Quit

Apply(StateChange)  ← único punto que sincroniza sesión, menú e input
  GameStarted    → BuildNewGame, cerrar menú, modo juego, gracia → TickDriver.Resume
  Paused         → TickDriver.Pause, abrir pausa, modo menú
  Resumed        → cerrar menú, modo juego, gracia → TickDriver.Resume
  ReturnedToMenu → abrir menú principal con intro corta (no se envía el puntaje)
```

- `TickDriver.Pause()` ya descarta el tiempo acumulado y `Resume()` arranca de cero: al continuar no hay
  ráfaga de ticks. No se usa `Time.timeScale`; los menús usan `unscaledDeltaTime`.
- Chequeo solo en el editor en `LateUpdate`: si la sesión y el menú no coinciden (por ejemplo, Paused
  sin menú abierto), se registra un error.

### Rendimiento

| Pantalla | Cada frame | Redibujo |
|---|---|---|
| Jugando | Igual que hoy | Por tick o rayo, como hoy |
| Menú o pausa quietos | Leer el puntero y actualizar el director | Solo si cambia algo, o el rayo vive, o hay parpadeo (2 por segundo en pausa) |
| Intro | `Advance` cuantizado | 20-25 por segundo, no 60 |
| Abrir o cerrar la pausa | 100-120 ms | Cada frame |

El costo por redibujo es del orden de los 0,11 ms medidos hoy, con 0 B de GC propio. Lo que pesa es
`SetText` (~10 KB por llamada, medido): en la intro son ~250 KB/s durante 4 s, una sola vez.

### Plataformas

Solo PC (Windows). Nada específico de web ni móvil.

## Criterios de aceptación

1. Dado el juego recién abierto, cuando pasan 3,8 s sin input, entonces el menú principal está completo
   con JUGAR elegido y responde a las flechas. (playtest + test de `IntroTimeline`)
2. Dada la intro en curso, cuando se aprieta Enter, entonces en el cuadro siguiente se ve el menú
   completo y **no** empieza una partida. (test de `MenuDirector`)
3. Dada la intro en curso, cuando se mueve el mouse, entonces la intro sigue. (test de `MenuDirector`)
4. Dado el menú principal, cuando se aprieta abajo dos veces y Enter, entonces la app se cierra en el
   build (en el editor, un log). (test de `MenuFlow` + playtest en build)
5. Dado el menú principal, cuando se aprieta arriba con JUGAR elegido, entonces queda elegido SALIR.
   (test de `MenuFlow`)
6. Dado el menú principal, cuando se aprieta Escape, entonces queda elegido SALIR y la app no se cierra.
   (test de `MenuFlow`)
7. Dada una partida en curso, cuando se aprieta Escape, entonces ningún tick avanza mientras la pausa
   está abierta y el panel muestra CONTINUAR elegido. (test de `GameStateMachine` + playtest)
8. Dada la pausa, cuando se elige CONTINUAR, entonces la víbora retoma con la misma posición, dirección,
   largo, puntaje y velocidad, y el primer tick llega después de la gracia. (playtest)
9. Dada la pausa, cuando se navega con las flechas y se continúa, entonces la víbora no gira por esas
   flechas. (playtest + test del modo del lector)
10. Dada la pausa con más puntos que el récord, cuando se elige REINICIAR PARTIDA y después SÍ, entonces
    el récord no cambia y empieza una partida nueva. (test de `GameStateMachine`: `Restart` nunca
    devuelve `Ended`)
11. Dado el cartel de abandonar, cuando se aprieta Enter sin moverse, entonces se vuelve a la pausa.
    (test de `MenuFlow`)
12. Dado el cartel de abandonar con puntaje mayor al récord, cuando se abre, entonces dice
    `SE PIERDE TU RÉCORD: n`. (test de `MenuLayout`/`MenuLayer`)
13. Dada la pausa, cuando se elige VOLVER AL MENÚ y SÍ, entonces se ve la intro corta y el menú
    principal es usable a los 450 ms. (test de `IntroTimeline` + playtest)
14. Dadas las Opciones, cuando se aprieta derecha en volumen 10, entonces el nivel sigue en 10, no se
    guarda nada y la flecha `+` se ve #8C2424. (test de `SfxVolume` y `MenuFlow`)
15. Dado el volumen en 3, cuando se cierra y se vuelve a abrir el juego, entonces el volumen es 3.
    (test de `JsonSettingsRepository` + playtest en build)
16. Dado un `settings.json` con `{"sfxVolume":50}`, cuando arranca el juego, entonces el volumen es 10.
    (test de `SfxVolume`)
17. Dado un menú, cuando el puntero se mueve sobre la fila de un ítem, entonces ese ítem queda elegido;
    cuando el puntero queda quieto y se aprieta una flecha, entonces la selección la decide la flecha.
    (test de `MenuDirector` + playtest de alineación)
18. Dada la pausa, cuando se abre Opciones y se aprieta Escape varias veces seguidas, entonces se vuelve
    a la pausa y la pausa sigue abierta. (test de `MenuDirector`)
19. Dado el fin de partida, cuando se aprieta Escape después de 300 ms, entonces se vuelve al menú
    principal con la intro corta y el récord queda guardado. (playtest)
20. Dado cualquier texto de los menús, entonces todos sus caracteres están entre 32-126 o 160-255 y
    ninguno es `<`. (test de `MenuLayout`)
21. Dado el juego en cualquier pantalla de menú quieta, entonces el GC propio por frame es 0 B y la intro
    redibuja 25 veces por segundo o menos. (Profiler en build)
22. Dado el renderer adelgazado, con semilla fija, entonces el texto de una partida es idéntico
    carácter por carácter al de antes de la refactorización. (comparación de volcados)

## Plan de tests

**Unitarios, `Vibora.Core.Tests`**
- `GameStateMachine`: los métodos nuevos desde cada estado; `Restart` devuelve `GameStarted` y nunca
  `Ended`. Los 15 existentes no se tocan.
- `MenuFlowTests`: tablas de Submit y Cancel por pantalla, vuelta en los extremos, Opciones vuelve a su
  origen, cartel con NO por defecto, volumen con tope en 0 y 10, `SelectAt` fuera de rango.
- `SfxVolumeTests`: default sin archivo, corrección de valores fuera de rango, `Step` guarda solo si cambió.
- `JsonSettingsRepositoryTests`: faltante, vacío, corrupto, fuera de rango, ida y vuelta. Archivo temporal
  en `Path.GetTempPath()`, nunca en `Assets/`.
- `TryNavigateEdge`.

**Unitarios, `Vibora.Presentation.Tests`**
- `AsciiCanvasTests` y `AsciiSerializerTests` (un tag por cambio de color, string exacto en un canvas
  chico, sin allocations).
- `IntroTimelineTests` (valores a tiempos fijos, `Skip`, `Advance` devuelve `true` solo en cambios, la
  corta dura 600 ms o menos).
- `PanelTransitionTests`, `ResumeGraceTests`.
- `MenuLayoutTests`: zonas de impacto sin solapes, grilla chica no explota (migrado de `OverlayText`),
  literales dentro de 32-126 y 160-255, sin `<`.
- `MenuDirectorTests`: la tecla que saltea no confirma, Escape tras volver de un subpanel, mouse quieto no
  pisa al teclado, click fuera no hace nada, mapeo de sonidos.
- `AsciiNoise` determinista; `BoardLayer` sobre una grilla de 3×3.

**Playtest** (build de Windows)
- Alineación del mouse en 1920×1080 y en otra resolución.
- Sensación de la intro: ¿la esperaste la segunda vez, o la salteaste y en qué momento? (observar, no
  preguntar).
- Mostrar el menú 1 segundo: ¿qué opción estaba elegida?
- Cuando la víbora del título se comió la manzana, ¿qué sentiste que pasó?
- Después de pausar y continuar, ¿ubicaste la cabeza antes de que se moviera?
- Escape repetido durante las animaciones; gamepad; Salir; volumen entre sesiones; Profiler de GC.

## Tareas

Cada una de medio día o menos, en orden, y verificable.

1. **`GameStateMachine`**: 4 métodos y `ReturnedToMenu`, con tests. *Verifica:* los 15 tests viejos y los
   nuevos en verde.
2. **`SfxVolume` + `ISettingsRepository` + `GameSettings`**, con un repositorio falso. *Verifica:* tests.
3. **`JsonSettingsRepository`** + tests + cableado en `Start` + `SfxPlayer.SetVolume`. *Verifica:* editar
   `settings.json` a mano en 2 y oír comer más bajo.
4. **`AsciiCanvas` + `AsciiSerializer`** puros, con tests. Sin cablear todavía.
5. **Adelgazar `AsciiRenderer`**: extraer `BoardLayer`, usar canvas y serializer, `OverlayText` como capa
   provisoria. *Verifica:* volcado idéntico con semilla fija (criterio 22) y 0 B en el marcador
   `BuildFrame`. **Hecho:** el criterio 22 quedó como test permanente (`AsciiFrameGoldenTests`: 6756
   cuadros con semilla 12345 contra huellas que generó el renderer viejo, en `Golden/frames-golden.txt`),
   y los 0 B como `AsciiFrameTests.Compose_NoAlocaMemoria`. Diferencia aceptada: si el score no entra en
   un tablero muy angosto (ancho 8 con números de 2 cifras), el canvas recorta la fila en vez de alargarla.
   En la tarea 10 hay que sacar del guion los cuadros de menú y pausa, no regenerar el golden.
6. **Datos**: `CellKind.MenuText` (revisar el `.asset` en el Inspector), `MenuConfig` y `MenuTimings`.
   *Verifica:* compila y el asset muestra los campos con los valores iniciales.
7. **`MenuFlow`** con los tests completos de sus tablas.
8. **Input**: acciones nuevas en el asset, modo juego/menú, Navigate por flanco, Cancel, Skip, Point,
   Click. `[DefaultExecutionOrder]` en `TickDriver`. *Verifica:* en modo menú las flechas no suben
   `PendingCount`; tests de `TryNavigateEdge`.
9. **Fuente con Latin-1**: regenerar `CASCADIAMONO SDF.asset` desde `CASCADIAMONO.TTF` con el Font
   Asset Creator de TMP (rangos 32-126 y 160-255, mismo tamaño de muestreo y padding). *Verifica:*
   `ÁÉÍÓÚÑ¿¡` se ven en Play Mode y el tablero se dibuja igual que antes (volcado de la tarea 5). **Hecho:** se regeneró en el mismo
   archivo (mismo GUID) con la API de TMP: 191 caracteres, 69 pt, padding 5, SDFAA, atlas de **1024×1024**
   (a 69 pt los 95 viejos ya llenaban el de 512). Métricas de `FitFontSize` idénticas. `FontAssetTests`
   falla si alguien la regenera sin Latin-1.
10. **`MenuLayout` + `MenuLayer` estático + `MenuDirector` v0** (sin animaciones ni mouse) + cableado del
   bootstrap. Se borra `OverlayText`. *Verifica:* playtest con teclado del flujo completo, incluido Salir
   en build y Volver al menú sin récord.
   **Hecho (código y tests; falta el playtest):** `MenuLayout` (posiciones de las tablas; corrimiento par
   en cuadros más grandes), `MenuLayer` (panel, título, cursor-víbora, barra de volumen, cartel con
   lo que se pierde), `MenuDirector` v0 (una acción por cuadro: Volver > Elegir > flecha),
   `BoardLayer.DrawEmpty` (fondo del menú principal) y `AsciiFrame.Compose(board, best, IMenuView?)`.
   Del golden se sacaron solo los 6 cuadros `*/menu` y `*/pausa` (quedan 6750); el guion sigue
   avanzando el rayo en esos lugares para que el resto dé idéntico. `GameBootstrap` rutea el input
   según el estado: jugando solo Pausa; en el fin de partida Enter reinicia y Escape vuelve al menú;
   con menú, todo al director. Mientras no haya sonidos de menú (tarea 14), cambiar el volumen suena
   con el efecto de comer. El cartel de abandonar usa el centrado de las tablas (el mockup estaba
   corrido una columna).
11. **`ResumeGrace`** y parpadeo de la cabeza en pausa. *Verifica:* tests + playtest (criterio 8).
    **Hecho (código y tests; falta el playtest):** `ResumeGrace` cuenta la gracia y la parte en 2
    parpadeos (cada uno: mitad apagada, mitad prendida; termina prendida) y devuelve `GraceChange`
    (`HeadChanged` / `Ended`). `GameBootstrap.BeginGrace` frena el metrónomo y lo reanuda recién con
    `Ended`; cualquier cambio de estado corta la gracia (si no, pausar durante la gracia dejaba que su
    final reanudara el metrónomo con la pausa abierta). El parpadeo de la pausa lo cuenta el
    `MenuDirector` (`HeadVisible`, `IsHeadOn`), también en Opciones y en el cartel abiertos desde la
    pausa, y pide redibujar solo cuando cambia: 2 veces por segundo. La cabeza apagada se dibuja como
    piso (`BoardLayer.Draw(..., headVisible)`). `GameBootstrap` recibe el `MenuConfig` por Inspector
    (conectado en `Game.unity`); sin él, no hay gracia ni parpadeo y se avisa en el log.
12. **Mouse**: geometría desde `textInfo`, `TryGetCellAt` y un marcador de depuración que dibuja `+` en la
    celda bajo el puntero. *Verifica:* alineación en dos resoluciones.
    **Hecho (código y tests; falta ver la alineación en dos resoluciones):** `AsciiGridGeometry` (C# puro:
    borde, ancho de columna, alto de fila y `TryHit`) y `TmpGridGeometry.TryRead`, que la saca de
    `textInfo`: ancho por el largo de la línea 0, alto por la distancia entre líneas base y cada fila
    centrada en la caja de sus letras. `AsciiRenderer.TryGetCellAt(pantalla)` convierte con
    `ScreenPointToLocalPointInRectangle` y cachea la geometría; la vuelve a medir (y reajusta la fuente)
    cuando cambia el tamaño del rect. Marcador de depuración: `_showPointerCell` en el `AsciiRenderer`
    dibuja un `+` amarillo en el carácter bajo el puntero, en cualquier pantalla. `TmpGridGeometryTests`
    usa TMP real con la fuente del juego en tres tamaños y comprueba los 2268 caracteres de un cuadro de
    pausa. Con esta fuente, ascendente + descendente mide igual que la distancia entre líneas, así que el
    centrado de la fila coincide con "la fila empieza en la ascendente"; se dejó el centrado igual, por si
    cambia la fuente.
    **Arreglo del playtest:** con el `+` sobre el `#` del borde derecho, la fila se corría medio carácter.
    TMP con `Center` centra cada línea sin contar los espacios del final, y todas las filas terminan en
    `"# "`. Ahora el texto va alineado a la izquierda y `AsciiRenderer.FitToRect` lo centra con un margen;
    ninguna fila se puede correr por su contenido (`UnaFilaConAlgoEnLaUltimaColumna_NoSeCorre`).
13. **Mouse en el director**: hover, click y barra de volumen, con tests.
    **Hecho (código y tests; falta el playtest):** `MenuInputFrame` suma un `MenuPointer` (se movió, celda,
    apretó, soltó). En el director la prioridad es Volver > Confirmar > Flecha > click > hover. Hover: solo
    si el puntero se movió; elige el ítem de esa fila (interior del panel) o VOLUMEN si está sobre la
    barra. Click: cuenta al soltar sobre lo mismo que se apretó y en la misma pantalla; abrir o cerrar un
    menú olvida el click a medias. En la barra, cada control ocupa su glifo y el espacio de después
    (`MenuLayout.VolumeControlAt`): `-` y `+` mueven de a 1 (con tope), una ranura pone ese nivel
    (`MenuFlow.SetVolume`), y cualquiera de ellos elige VOLUMEN. `GameBootstrap` lee el puntero una sola
    vez por cuadro (lo usan el menú y el marcador de depuración) y el director usa el mismo `MenuLayout`
    con el que se dibuja.
    **Cambio por el playtest:** la zona de un ítem ya no es la fila entera de borde a borde del panel (un
    click en el vacío a la derecha de JUGAR empezaba la partida). Ahora va del cursor-víbora (columna 30)
    a la última letra del texto; en VOLUMEN, hasta el número (columna 52). Vale para el hover y para el
    click (`MenuLayout.TryItemAt`, `ItemLastColumn`).
14. **Sonidos y feedback**: clips nuevos, cursor que sale de la pared, destello y rayo al confirmar,
    tope de volumen. *Verifica:* tests de mapeo + oído.
    **Hecho (código y tests; falta el oído):** el director decide el sonido de cada cuadro
    (`MenuStep.Sound`, enum `MenuSound`) y el `SfxPlayer` lo toca (`Play(MenuSound)`, tonos
    editables con `SfxTone`). Confirmar ya no ejecuta en el acto: destello magenta, rayo desde la
    `@` del cursor (`RayEffect` con velocidad y grosor del `MenuConfig`; solo pinta celdas vacías y
    columnas de glifo) y el de comer; `MenuFlow.Submit` se llama 100 ms después, y mientras tanto la
    entrada se descarta. Sonidos: flecha, hover y Escape en el menú principal → tic; Escape que
    vuelve → 440 Hz; Escape en la pausa → nada; Enter en VOLVER o NO → el de comer (es una
    confirmación); abrir el cartel → 260 Hz (pisa al de comer); abrir la pausa → 330 Hz (lo toca el
    bootstrap). El mismo sonido no se repite antes de 35 ms; la prueba de volumen, antes de 60 ms, y
    suena en una `AudioSource` propia para que una prueba corte a la anterior. El cursor sale de la
    pared también al abrir un menú y al cambiar de pantalla. SALIR: la víbora del título pasa a `x`,
    suena el de morir, el menú deja de responder y la app se cierra cuando termina el sonido (en el
    editor, el menú vuelve a la vida). Nuevo parámetro: la flecha roja del tope dura 120 ms.
15. **`PanelTransition`** y cambios de pantalla dentro del panel. *Verifica:* tests + Escape repetido.
    **Hecho (código y tests; falta el playtest de Escape repetido):** `PanelTransition` (C# puro) lleva
    el tiempo: `Openness` de 0 a 1 para abrir y cerrar (cerrar a mitad de una apertura arranca desde
    donde estaba) y `SwitchProgress` para los cambios de pantalla. La forma la calcula
    `MenuLayout.PanelFrameAt` (struct `PanelFrame`) y la dibuja `MenuLayer`. Abrir la pausa: el
    primer tercio (40 ms) es la línea del medio creciendo desde el centro de a una celda por lado, y
    el resto (80 ms) los bordes separándose; cerrar es lo mismo al revés (100 ms), y recién al
    terminar el director avisa `Resume` (CONTINUAR, o Escape en la pausa). Cambio de pantalla
    (150 ms): el contenido se borra; en el primer tercio el borde cambia de alto hasta el de la
    pantalla nueva y en el resto se tipea el título; los ítems aparecen al final. **Desvío de la
    spec:** en vez de "1 fila cada 20 ms" y "10 ms por letra", las dos partes se reparten la duración
    del `MenuConfig`, para que el cambio dure siempre 150 ms (el título del cartel tiene 22
    caracteres). Mientras el panel se mueve el menú no responde (como mucho 150 ms): lo que no se ve
    no se puede elegir, y un Escape no cierra una pausa que se está abriendo. El cursor sale de la
    pared cuando aparece el contenido. Bloqueos: Escape se ignora 200 ms después de volver de un
    subpanel (las flechas no), y en el fin de partida Escape se ignora 300 ms (`GameBootstrap`). El
    menú principal sigue apareciendo armado hasta la intro (tareas 16 a 18).
16. **Intro completa, parte 1**: `IntroTimeline` con negro, anticipación, marco y piso, + `AsciiNoise`.
    *Verifica:* tests de tiempos + verla.
    **Hecho (código y tests; falta verla):** `IntroTimeline` (C# puro) calcula qué se ve en cada
    celda (`IntroCell`) en el instante mostrado, y `MenuLayer` la dibuja con los glifos y colores de
    la partida (el frente del piso y el destello del cierre van del color del rayo). El reloj avanza
    de a 40 ms (`IntroTimeline.FrameStep`): como mucho 25 redibujos por segundo, y `Advance` devuelve
    `true` solo si algo cambió. Las víboras constructoras salen de la esquina donde parpadeaba la
    `@`; A recorre 67 celdas y B 66. En cada tramo la velocidad sube en línea recta de 0,6× a 1,4×
    (la media es la del `MenuConfig`) y en la esquina se frenan; con el freno, el marco tarda ~840
    ms en vez de 800, y el piso termina a los ~1830 ms. El tic suena cada 4 celdas de la víbora más
    adelantada (si en un salto de 40 ms pasa dos múltiplos, suena uno) y el cierre a 330 Hz; los
    sonidos de la intro no pasan por el límite de repetición. El barrido del piso llega hasta la
    última diagonal más el grosor del frente, así que termina sin magenta y el último cuadro es
    idéntico al fondo del menú (test). `AsciiNoise` (hash entero de fila, columna y cuadro) queda
    listo para la interferencia del título. Mientras corre la intro el menú no se ve ni responde
    (saltear llega en la tarea 17); al terminar el piso, el menú aparece armado. Volver al menú
    desde la partida sigue sin intro hasta la tarea 18. Medir la geometría del mouse sobre el cuadro
    en negro da lo mismo que sobre uno lleno (test con TMP).
17. **Intro completa, parte 2**: panel, título con interferencia y glitch, víbora que come y revelado por
    el rayo, + salteo. *Verifica:* criterios 1-3 + Profiler (25 redibujos/s o menos).
    **Hecho (código y tests; falta verla y el Profiler en build):** `IntroTimeline` suma el panel, el
    título, la víbora del título y el revelado (`IntroPart`, `IntroReveal`), y `MenuLayer` los dibuja
    con las mismas piezas del menú. Criterios 1-3 y el límite de 25 redibujos por segundo quedaron
    como tests de `MenuDirector`. Con los valores del `MenuConfig` el cursor entra a los ~3830 ms y la
    intro termina a los ~4050. Decisiones y desvíos:
    - **Panel:** la misma forma que la apertura de la pausa (`MenuLayout.PanelFrameAt`): la línea crece
      de a una celda por lado (8 pasos en vez de 7) durante `PanelLine` y los bordes se separan durante
      `PanelOpen`. El sonido de 440 Hz suena al partirse.
    - **Interferencia:** con el reloj de 40 ms, de los 2 glifos de 20 ms de cada letra se llega a ver
      uno (siempre uno). Los glifos son los de la partida (marco, cuerpo, manzana, víbora muerta,
      cabeza) en magenta, elegidos con `AsciiNoise`. Un blip por letra, de 660 a 1056 Hz.
    - **Glitch:** se corren solo las letras del título, no las paredes del panel. Dura al menos un
      salto del reloj (40 ms) para que siempre se vea.
    - **Revelado:** cada ítem, el HUD y la ayuda destellan en magenta al aparecer; el cursor no
      destella: sale de la pared como siempre. JUGAR se ve blanco hasta que entra el cursor. La intro
      termina cuando se apaga el destello de la ayuda (+380 ms, no +320). El rayo de comer es el
      rayo de los menús, disparado desde la cabeza de la víbora del título; mientras dura la intro se
      redibuja con su reloj (25 por segundo) y sigue solo después.
    - **Desde que entra el cursor** el menú responde; si el jugador hace algo antes de que aparezcan el
      HUD y la ayuda, la intro se completa de golpe (sin cortar el rayo).
    - **Saltear:** cualquier tecla o click antes del cursor. Además de `UI/Skip` cuentan Enter, Escape,
      las flechas y el click, por si `anyKey` no se disparó (ya había otra tecla apretada).
      `<Keyboard>/anyKey` también se dispara con Alt y Win: el lector mira qué tecla está apretada y
      descarta Alt, Win, la tecla de menú y cualquier tecla con Alt apretado (Alt+Tab, Alt+Enter)
      (`InputSystemReader.IsSkipKey`). Al saltear, el cursor aparece ya afuera.
18. **Intro corta**. *Verifica:* criterio 13.
    **Hecho (código y tests; falta verla jugando):** `IntroTimeline.StartShort(pantalla que se cierra)`
    usa la misma máquina que la completa con otro calendario: reusa las etapas `Floor`, `Panel`,
    `Reveal` y `Done` y suma `PanelClose`. `MenuDirector.OpenMain(IntroKind)` reemplaza al `bool`;
    el bootstrap pide `Full` al arrancar y `Short` en `ReturnedToMenu`. Decisiones y desvíos:
    - **Tiempos:** el `MenuConfig` ajusta solo el total (600 ms); las fases son las proporciones de
      la tabla (100/300/350/450/540 de 600). Con el reloj de 40 ms cada cosa se ve en el primer
      salto después de su hora: el menú responde a los **480 ms** (no 450), OPCIONES aparece junto
      con JUGAR y el cursor entra a los 560.
    - **La partida detrás:** `IIntroView.ShowsBoard` hace que `MenuLayout.ShowsBoard` dibuje el
      tablero hasta que termina el barrido; la intro pinta encima solo el marco y lo ya barrido
      (`IntroCell.Game` = no tocar). El marco de arriba se repinta, así que el HUD pasa a `BEST n`
      en el primer cuadro.
    - **El panel que se cierra** es el que estaba abierto (el cartel de abandonar, con su borde de
      `x`), sin título ni contenido mientras se cierra. Desde el fin de partida no hay panel: los
      primeros 100 ms se ve la partida terminada tal cual.
    - **El barrido** llena su ventana de 200 ms (2 veces más rápido que el del piso, no 3: con 3
      quedaría un hueco de 67 ms que la tabla no tiene). Frente magenta de 2 diagonales, igual que E2.
    - **Sin destellos ni sonido:** no hay rayo que revele. La ayuda aparece a los 450, cuando el
      menú empieza a responder. El cursor sale de la pared cuando entra, no cuando el menú responde.
    - Cualquier tecla o click antes de los 450 la saltea, como la completa (y Enter queda bloqueado
      150 ms). Una acción entre 450 y 600 la completa de golpe.
19. **Build de PC y cierre**: persistencia del volumen, Salir, GC en build; actualizar `docs/mapa.md`
    (sistemas nuevos, D3 resuelta, `OverlayText` borrado).
    **Hecho (playtest en build aprobado el 2026-12-21, con Salir y el volumen):** build de release en
    `builds/windows/` (103 MB, 0 errores y 0 avisos) y un Development Build en `builds/windows-dev/`.
    `docs/mapa.md` reescrito. Medido en build con el Profiler del editor conectado (detalle en el
    mapa, "Rendimiento medido en build"):
    - **Criterio 21:** menú quieto con 0 redibujos y 0 B de GC por cuadro ✅. La intro redibuja
      entre 16 y 23 veces por segundo (medido de nuevo el 2026-12-21, con la intro entera).
    - **Hallazgo:** TMP reserva ~1 MB cada vez que el texto con etiquetas pasa su largo récord
      (`TMP.SetArraySizes`, fuera de `SetText`): ~26 MB durante la intro y nada después (D10). El
      "~10 KB por `SetText`" medido en el Editor no vale para el build. **Resuelto el 2026-12-21**
      reservando el arreglo al cargar: de 19,4 MB a 1,1 MB en 4,7 s de intro.
    - Al terminar la intro, el rayo sigue a un redibujo por cuadro (~100 por segundo a 120 Hz, medio
      segundo), como se decidió en la tarea 17. Se deja así: a 25 por segundo se vería a saltos (D11).
    - **Volumen:** el build cargó el volumen guardado desde el editor (5/10), así que la lectura
      funciona en build; guardar desde el build lo comprobó el playtest.
    - **Salir:** las teclas simuladas no llegaron al juego; lo comprobó el playtest.

## Riesgos

| Riesgo | Cómo se detecta temprano |
|---|---|
| La refactorización del renderer cambia el dibujo de la partida | Volcado con semilla fija antes y después (tarea 5) |
| El mouse queda corrido por cómo TMP mide las líneas | Marcador de depuración (tarea 12) antes de cablear el hover |
| ⚠️ APIs sin confirmar en esta versión: `characterInfo[i].origin`, `lineInfo[i].ascender`, `InputAction.WasPressedThisFrame()` | Cada una se verifica en la tarea que la usa, antes de construir encima. **Confirmadas en la tarea 4:** `Is.Not.AllocatingGCMemory()` funciona en EditMode (es un método de extensión: requiere `using UnityEngine.TestTools.Constraints;`, y una mutación que reserva memoria lo hace fallar) y `StringBuilder.Clear()` conserva la capacidad. **Confirmadas en la tarea 8:** `InputAction.WasPressedThisFrame()` y `WasReleasedThisFrame()` existen en Input System 1.20; las acciones PassThrough (Navigate) disparan `performed` también al volver a cero, así que el flanco se sigue solo con `performed` |
| Escape abre y cierra la pausa en el mismo cuadro | Modo del lector + limpieza al cambiar de modo; test + playtest de Escape repetido |
| La intro cansa al tercer arranque | Playtest: si más de la mitad la saltea antes de los 2 s en el segundo arranque, achicar E1 y E2. La víbora que come y el rayo no se tocan |
| Demasiados sonidos en la intro | Si alguien baja el volumen durante la intro, sacar primero el tic del marco (parámetro en 0) |
| El cursor-víbora se confunde con la víbora real en la pausa | Playtest de la pregunta "¿qué opción estaba elegida?" |
| La intro densa dispara el GC o el tiempo de `SetText` | Profiler en la tarea 17; bajar la densidad de interferencia en `MenuConfig` |
| `MenuFlow` y `GameStateMachine` se desincronizan | Chequeo en el editor en `LateUpdate` |

## Decisiones tomadas

1. **Cartel de abandonar con puntaje 0:** se muestra igual. Siempre se pide confirmación.
2. **Tildes:** sí. Se regenera la fuente con Latin-1 (tarea 9) y los textos llevan tildes.
3. **Pausa al perder el foco:** no. Queda fuera de alcance.
4. **Animaciones un 20 % más lentas** (playtest del 2026-12-20, después de la tarea 18). En vez de
   cambiar cada valor, `MenuConfig` suma "Ritmo de las animaciones" (120 %): multiplica las duraciones
   y divide las velocidades (víboras constructoras y rayo). Los valores de esta spec siguen siendo
   los de ritmo 100. No escala lo que no es animación: el negro inicial, los bloqueos (Enter tras
   saltear, Escape tras un subpanel o tras morir), los intervalos de sonido, la gracia ni el parpadeo
   de la cabeza en la pausa. Con 120: la intro completa responde a los ~4,6 s y termina a los ~4,9;
   la corta dura 720 ms y responde a los ~560.

## Preguntas abiertas

Ninguna por ahora.
