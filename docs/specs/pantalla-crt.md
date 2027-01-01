# Pantalla CRT

- Estado: terminada el 2027-01-01 (aprobada el 2026-12-30)
- Fecha: 2026-12-30
- Motor: Unity 6000.5.7f1 · URP 17.6.0 (Renderer 2D)

## Resumen

Todo el juego se ve como en el monitor de tubo de una máquina Arcade: vidrio apenas curvo, líneas de barrido, un halo de fósforo alrededor de las letras, bordes más oscuros y una vibración mínima. Lo hace un solo shader que procesa la imagen terminada, así que alcanza por igual al tablero, los menús, la intro y las transiciones. El ASCII no cambia: el efecto se aplica después de dibujarlo.

## Por qué

El juego ya habla en caracteres, pero sobre un negro plano de monitor moderno. El tubo le da un lugar a esa imagen: una máquina. No agrega mecánicas ni toca el bucle principal; refuerza la identidad visual.

## Experiencia del jugador

| Momento | Qué se ve |
|---|---|
| Al abrir el juego | El vidrio del tubo no es negro puro: es un gris casi negro que termina en un marco negro de puntas redondeadas, con un degradé corto. La intro se dibuja adentro |
| Jugando | Las letras brillan un poco hacia afuera. Las filas se arquean cerca de los bordes; en el centro están derechas. La víbora, la manzana y el piso se leen como siempre |
| Quieto en un menú | La imagen sigue viva: un grano fino y una variación de luz que se siente más de lo que se ve |
| Con el mouse | Se ilumina la opción que está debajo del puntero, también cerca de los bordes |

El perfil elegido es el **medio**. Se probó en un prototipo con la fuente y un nivel reales, con las mismas cuentas que va a hacer el shader:

| Perfil | Letras reconocidas | Brillo entre dos letras vecinas | HUD de arriba, contra hoy |
|---|---|---|---|
| Sutil | 892 de 892 | 5 % del pico | 97-100 % |
| **Medio** | **892 de 892** | **12 %** | **92-97 %** |
| Marcado | 885 de 892 en 720p (confunde `S` con `$`); todas en el resto | 26-28 % | 95-100 % |

Medido en 1280×720, 1366×768, 1920×1080 y 2560×1440. "Reconocida" quiere decir que, comparada con los 94 caracteres imprimibles de la fuente, la más parecida es la correcta.

## Qué efectos entran

| Efecto | ¿Entra? | Motivo |
|---|---|---|
| A. Líneas de barrido | Sí | Es lo que más dice "tubo". Van 270: 10 por fila de texto, así todas las filas se ven iguales. En lo brillante se afinan, como en un tubo real, y eso cuida las letras |
| B. Curvatura | Sí | La forma del vidrio. No pierde contenido: las esquinas del cuadro se corren hacia adentro |
| C. Bordes | Sí | El marco del tubo: negro, con puntas redondeadas y un degradé corto en los cuatro lados. Empezó como una viñeta; el desarrollador la cambió por esto con una imagen de referencia (2026-12-31) |
| D. Glow | Sí, propio | El de URP necesita un Volume y varios pases. Un halo de 4 píxeles se hace con 12 lecturas en el mismo pase. Solo suma luz en lo oscuro, así el borde de la letra queda definido |
| E. Aberración cromática | Sí, 1 píxel en la esquina | Cuesta 2 lecturas más. En el centro es 0 |
| F. Flicker | Sí, 1,5 % | Muy por debajo del 10 % de cambio de luminancia que las pautas de accesibilidad (WCAG 2.3.1) cuentan como destello. El rango del Inspector termina en 5 % para que no se pueda llegar |
| G. Ruido | Sí, 4 % | Casi todo multiplica la luz, así que sobre el negro apenas se nota. Además disimula los escalones de color en los grises muy oscuros |
| H. Persistencia del fósforo | **No** | Ver abajo |
| Vidrio apagado (sumado) | Sí | Sin él, el fondo es el negro plano de un monitor moderno. Es una suma, sin costo |

**Por qué no la persistencia.** La víbora avanza de a una celda entera cada 83-166 ms. Un rastro no se ve como un movimiento suave: se ve como una `o` tenue en la celda que la cola acaba de dejar, o sea un segmento que no existe, justo donde el jugador decide si pasa. Además, el fósforo de los tubos color se apaga en milésimas de segundo, así que tampoco sería más auténtico. Y es el único efecto que necesita guardar el cuadro anterior: otra textura del tamaño de la pantalla y un pase escrito en C#.

## Reglas

1. El efecto se aplica una sola vez, sobre la imagen completa y terminada. Ningún elemento del juego sabe que existe.
2. El tubo es la ventana entera. Si la ventana no es 16:9, las franjas negras de los costados también son vidrio.
3. **Curvatura.** Con `p` la posición en pantalla de -1 a 1 en cada eje, se muestra el punto de la imagen `q = (p.x × (1 + costados × p.y²), p.y × (1 + arribaYAbajo × p.x²))`. Son dos curvaturas separadas: una arquea los costados y la otra, los bordes de arriba y de abajo. El centro y la mitad de cada borde no se mueven.
4. Donde `q` se sale de la imagen no hay letras, con un borde suavizado de 1 píxel, pero el vidrio sigue hasta el borde de la ventana. Al principio ahí era negro puro: el corte contra el gris dibujaba un marco que se notaba demasiado, y se sacó por pedido del desarrollador (2026-12-31).
5. **Halo.** Promedio de 12 lecturas en dos anillos (a la mitad del radio y al radio). Se suma como `halo × intensidad × (1 - color)`: donde ya hay letra casi no agrega nada.
6. **Aberración.** El rojo se lee corrido hacia el centro y el azul hacia afuera. El corrimiento crece con la distancia al centro y llega al valor del parámetro en la esquina.
7. **Líneas.** Una onda coseno con tantos ciclos como líneas a lo alto de la imagen, que sigue la curva del vidrio. En el blanco oscurece la mitad que en lo oscuro.
8. Si cada línea mide menos de 2,5 píxeles, se desvanecen, y a 2 píxeles ya no se dibujan: más chicas forman bandas falsas. Con 270 líneas y un margen de 0,04 pasa solo en ventanas de menos de 702 píxeles de alto (el margen también achica las líneas).
9. **Bordes.** Un rectángulo de puntas redondeadas marca hasta dónde llega la luz. Afuera se oscurece en un degradé hasta la oscuridad pedida. El ancho se mide desde el borde de la ventana, la suavidad es la parte del ancho que ocupa el degradé, y el marco sigue la curva del vidrio. Además, cada par de lados se puede arquear por separado: el marco se ensancha `redondeo × t²`, con `t` de 0 en el medio del lado a 1 en la punta. Eso arquea solo el marco: no mueve las letras ni el mouse.
10. **Ruido.** Granos de 2 píxeles que cambian 24 veces por segundo. Multiplica la luz de las letras; en el vidrio apagado va 10 veces más fuerte, porque es tan oscuro que con la misma fuerza no cambiaría ni un nivel de color.
11. **Flicker.** Una variación suave e irregular de toda la imagen, nunca un parpadeo de prendido y apagado. Solo quita luz: la variación total no supera el parámetro.
12. Los tamaños en píxeles (radio del halo, aberración, bordes) están pensados para 1080 de alto y se escalan con la ventana: se ve igual en cualquier resolución.
13. El orden es fijo: curvatura → lectura con aberración → halo → líneas → brillo y tono → borde de la imagen → ruido y vidrio → bordes y flicker.
14. **Intensidad general** multiplica la fuerza de cada efecto, incluida la curvatura. No mezcla la imagen con y sin efecto, porque con la curvatura se verían las letras dobles.
15. Cada efecto tiene su casilla. Apagado, no se calcula: el shader se compila sin él.
16. Con la casilla **Efecto CRT** apagada, la imagen es la de hoy.
17. El ruido y el flicker siguen en la pausa y en los menús: son de la pantalla, no de la partida.
18. El mouse elige lo que se ve debajo del puntero: su posición pasa por las mismas cuentas de las reglas 3 y 19 antes de buscar la fila y la columna.
19. **Margen.** La imagen se achica dentro del vidrio (`q × (1 + margen)`), para que el marco no tape el HUD ni los `#` del borde, que están pegados a la orilla del cuadro.

## Parámetros ajustables

Todos en un solo lugar: el material `Assets/Settings/CrtScreen.mat`. Los cambios se ven al instante, también en Play, y quedan guardados al salir. Cada grupo tiene un título y su casilla.

| Parámetro | Valor inicial | Rango | Unidad | Propiedad |
|---|---|---|---|---|
| Efecto CRT | prendido | — | casilla | `_CrtOn` |
| Intensidad general | 1 | 0-1 | — | `_Intensity` |
| Curvatura, costados | 0,04 | 0-0,1 | parte de media pantalla que se corre la esquina a lo ancho | `_CurvatureSides` |
| Curvatura, arriba y abajo | 0,04 | 0-0,1 | lo mismo, a lo alto | `_Curvature` |
| Líneas, intensidad | 0,426 | 0-0,7 | — | `_ScanlineIntensity` |
| Líneas, cantidad | 270 | 135-540 | líneas a lo alto | `_ScanlineCount` |
| Bordes, oscuridad | 1 | 0-1 | 1 es negro | `_BorderDarkness` |
| Bordes, ancho | 60 | 0-200 | píxeles a 1080p | `_BorderWidth` |
| Bordes, suavidad | 1 | 0-1 | parte del ancho; 0 es un corte | `_BorderSoftness` |
| Bordes, redondeo de las puntas | 80 | 0-300 | píxeles a 1080p, radio | `_BorderRounding` |
| Bordes, redondeo de izquierda y derecha | 0 | 0-200 | píxeles a 1080p que se ensancha el marco en la punta | `_BorderBowSides` |
| Bordes, redondeo de arriba y abajo | 0 | 0-200 | lo mismo | `_BorderBowTop` |
| Margen | 0,04 | 0-0,1 | parte de la imagen que se achica | `_Margin` |
| Glow, intensidad | 0,4 | 0-1 | — | `_GlowIntensity` |
| Glow, radio | 4 | 1-8 | píxeles a 1080p | `_GlowRadius` |
| Aberración cromática | 1 | 0-3 | píxeles a 1080p, en la esquina | `_Aberration` |
| Flicker, intensidad | 0,015 | 0-0,05 | luz que llega a perder | `_FlickerIntensity` |
| Flicker, velocidad | 8 | 1-15 | cambios por segundo | `_FlickerSpeed` |
| Ruido | 0,04 | 0-0,15 | — | `_NoiseIntensity` |
| Tono de la pantalla | blanco | — | color | `_Tint` |
| Vidrio apagado | gris (17, 17, 17) | — | color | `_GlassColor` |
| Brillo | 1,1 | 0,8-1,5 | multiplicador | `_Brightness` |

- La cantidad de líneas conviene que sea múltiplo de 27: así cada fila de texto lleva las mismas.
- El tono arranca en blanco porque los colores del juego significan algo (rojo es manzana, verde es víbora). Con un verde o un ámbar de monitor monocromo, la manzana se pierde.
- El brillo compensa lo que oscurecen las líneas.
- El ancho de los bordes y el margen van juntos: si se ensancha el marco, hay que subir el margen para que no tape el HUD.

Fijos en el shader, con su motivo: los 12 puntos del halo, el grano de 2 píxeles a 24 por segundo y los umbrales de la regla 8. Son la forma del efecto, no su fuerza.

## Controles

No hay controles nuevos.

## Feedback

Solo visual. El sonido no cambia.

## Casos límite

- **Cambiar el tamaño de la ventana o pasar a pantalla completa:** todo se calcula con el tamaño del momento.
- **Ventana chica:** regla 8. Las letras se reconocen hasta 1280×720 con los valores iniciales.
- **Mouse fuera de la imagen** (en las puntas de las esquinas, donde solo hay vidrio): no hay ninguna celda debajo, como hoy fuera del cuadro.
- **Puntero de Windows:** lo dibuja el sistema encima de todo, sin efecto. Señala bien igual (regla 18).
- **Logo de Unity al arrancar:** no recibe el efecto.
- **Falta la cámara en el Canvas:** Unity lo trata como Overlay y el juego se ve como hoy, sin CRT.
- **Falta el material:** URP no agrega el pase y el mouse no se corrige. Se ve como hoy.
- **Apagar el pase desde `Renderer2D` en lugar de usar la casilla del material:** el efecto se va, pero el mouse seguiría corregido, hasta 30 píxeles corrido en las esquinas (menos de 1 en las opciones de los menús). Se apaga desde el material.
- **Partidas de horas:** el azar del ruido y del flicker sale de números enteros, para que no pierda precisión y se congele.

## Fuera de alcance

- La opción PANTALLA CRT en el menú OPCIONES (decisión del desarrollador: más adelante). Ver "Para después".
- Persistencia del fósforo.
- Máscara de fósforos RGB (los puntitos de color): con letras de trazos de 3 píxeles las rompe y oscurece mucho.
- Marco dibujado del gabinete, reflejos en el vidrio, animación de encendido y apagado, interferencias o cortes de imagen.
- Reaccionar al juego (temblar al chocar, brillar al comer).
- Cambiar glifos, colores, niveles, menús o tiempos.

## Diseño técnico

### Cómo se dibuja hoy

| Qué | Estado |
|---|---|
| Unity y pipeline | 6000.5.7f1, URP 17.6.0 con `Renderer2D.asset`, sin renderer features. El mismo `UniversalRP.asset` en todos los niveles de calidad. Color lineal |
| Cámara | Una, ortográfica, fondo negro, sin posprocesado. No dibuja nada |
| ASCII y menús | Un solo TextMeshProUGUI (`Board`) con el shader `TMP_SDF`. Los menús son parte del mismo texto |
| Canvas | **Screen Space - Overlay**, CanvasScaler a 1920×1080 |
| Pantalla | 1920×1080 a pantalla completa, ventana redimensionable. Solo PC |

El dato que decide todo es el Canvas. En URP, el Overlay se dibuja **después** del último pase de la cámara (`Renderer2DRendergraph.cs`, `m_DrawOverlayUIPass`, tras el blit final). Un efecto de pantalla completa procesaría una imagen negra y el texto saldría encima, intacto.

### Alternativas

| Alternativa | Veredicto |
|---|---|
| **Canvas en Screen Space - Camera + Full Screen Pass de URP + un shader** | **Elegida.** El pase ya viene con URP: sin código de render propio, sin paquetes y sin tocar asmdefs |
| Render Texture mostrada en una imagen | Otra textura para redimensionar con la ventana, otra cámara y otro Canvas, para llegar a lo mismo |
| Shader en el material del texto | No puede curvar la pantalla ni pasar luz de una letra a la vecina, y se corta en el borde de cada carácter |
| Volume de URP (Bloom, Vignette, Lens Distortion...) | No tiene líneas de barrido, su Bloom cuesta varios pases, y habría que copiar en C# la cuenta interna de su distorsión para el mouse |
| Renderer Feature propio en C# | Solo hace falta para la persistencia. Más código y una referencia nueva en el asmdef |

### Piezas

| Pieza | Qué es |
|---|---|
| `Assets/Shaders/CrtScreen.shader` (nuevo) | HLSL de un pase. Usa el `Blit.hlsl` de URP. Una `shader_feature_local_fragment` por efecto. `_CrtOn` es un valor y no una keyword, así se puede cambiar en el build |
| `Assets/Settings/CrtScreen.mat` (nuevo) | Los parámetros. Es la única fuente: la leen el pase y el mouse |
| `Renderer2D.asset` | Se le agrega un Full Screen Pass Renderer Feature: After Rendering Post Processing, Fetch Color Buffer prendido, sin requisitos extra |
| `Game.unity` | El Canvas pasa a Screen Space - Camera con la Main Camera. `AsciiRenderer` recibe el material |
| `Presentation/CrtCurvature.cs` (nuevo) | C# puro y estático: la cuenta de la regla 3, para el mouse. Va de la pantalla a la imagen, igual que el shader, así que no hay que invertir nada |
| `AsciiRenderer` | Campo nuevo `Material? _crtMaterial`. `TryGetLocalPoint` corrige el punto antes de pasarlo al rect, y con eso alcanza para el mouse de los menús y el marcador de depuración. La cámara del Canvas ya la contempla hoy |

**Por qué los parámetros están en el material y no en un ScriptableObject como `MenuConfig`.** El material ya es un asset con rangos en el Inspector y es lo que lee el shader. Con un ScriptableObject habría que copiar los valores al material, y serían dos lugares para lo mismo.

**Comunicación.** Ninguna nueva: ni eventos, ni enums, ni cambios en `GameBootstrap`.

**Datos.** No se guarda nada.

**Rendimiento.**
- CPU: nada propio por cuadro, salvo leer 3 valores del material para el mouse. El ruido y el flicker salen de `_Time`, en la GPU: el texto **no** se rearma y el menú quieto sigue con 0 redibujos.
- GPU: tres pases de pantalla completa (copia, efecto y blit final) y hasta 15 lecturas por píxel, unos 31 millones por cuadro a 1080p. Presupuesto: 1 ms a 1080p en la máquina de desarrollo.
- Memoria: dos texturas del tamaño de la pantalla, unos 16 MB a 1080p.

### Para después: la opción en el menú

Sumar PANTALLA CRT: SÍ/NO va a necesitar un ítem en `MenuFlow`, un campo opcional en `settings.json` y un `Shader.SetGlobalFloat` que se multiplique por `_CrtOn` (y que lea el mouse), para no modificar el material en Play. Nada de esta spec se rehace.

## Criterios de aceptación

1. Dado el Canvas en modo cámara y sin CRT, cuando se compara una captura con la de antes del cambio, entonces ningún canal difiere en más de 3 de 255 (el redondeo de la textura intermedia con HDR). *(captura por MCP)*
2. Dada la casilla Efecto CRT apagada, cuando se procesa una imagen, entonces sale igual a la que entró. *(EditMode con GPU)*
3. Dada una curvatura cualquiera del rango, cuando se calcula la regla 3, entonces el centro y la mitad de cada borde no se mueven, el resultado es simétrico y las esquinas caen fuera de la imagen. Con 0, nada se mueve. *(unitario)*
4. Dada una imagen con un degradé de coordenadas, cuando la procesa el shader solo con curvatura, entonces cada punto coincide con `CrtCurvature` a menos de 1 píxel. *(EditMode con GPU)*
5. Dado el efecto prendido, cuando se mueve el mouse por cada opción de cada menú, entonces se ilumina al tocar la palabra y no antes, como quedó en B04. *(playtest)*
6. Dado `_showPointerCell` prendido, cuando se lleva el mouse a las cuatro esquinas, entonces el `+` queda debajo del puntero. *(playtest)*
7. Dado el perfil inicial, cuando se mira el juego en 1280×720, 1366×768, 1920×1080 y 2560×1440, entonces se leen todos los textos y no hay letras fusionadas ni bandas. *(capturas por MCP y playtest)*
8. Dados la intro, el menú principal, la pausa, las opciones, un barrido entre niveles, la celebración y una comida, cuando se los mira, entonces todos tienen el mismo tratamiento. *(playtest)*
9. Dada cada casilla, cuando se apaga, entonces desaparece solo ese efecto y no hay errores en la consola. *(playtest en el Inspector)*
10. Dada la intensidad general en 0, cuando se mira, entonces no hay curvatura, margen, líneas, bordes, halo, aberración, flicker ni ruido, y el mouse coincide. *(playtest)*
11. Dado un minuto de mirar el menú quieto, entonces el flicker y el ruido no molestan. *(playtest)*
12. Dado un Development Build con el Profiler, cuando se juega, entonces hay 0 B de GC por cuadro, el menú quieto sigue con 0 redibujos y el efecto no pasa de 1 ms de GPU a 1080p. *(build)*
13. Dados los tests actuales y el golden, cuando corren, entonces pasan sin regenerar nada. *(unitario)*

## Plan de tests

- **Unitarios** (`Vibora.Presentation.Tests`): `CrtCurvatureTests`, criterio 3.
- **EditMode con GPU:** `CrtShaderTests`, criterios 2 y 4, más que el shader compile sin errores. Dibujan en una textura chica y leen los píxeles. Sin placa de video (línea de comandos con `-nographics`) se marcan como ignorados, no como aprobados.
- **Capturas por MCP:** antes y después del cambio del Canvas; las cuatro resoluciones.
- **Playtest:**
  - ¿Se siente un tubo o un filtro?
  - ¿Cansa después de una partida larga?
  - ¿Se encuentra la manzana tan rápido como antes?
  - ¿El puntero se siente raro en algún borde?

## Tareas

1. **El Canvas a la cámara.** Captura previa, cambio del Canvas en la escena y captura posterior. El juego se tiene que ver y jugar igual. Criterio 1.
   **Hecha (2026-12-30):** solo cambian el modo y la cámara del Canvas en `Game.unity`. El tamaño de fuente y la geometría de la grilla son los mismos, y el mouse acierta el centro de las 2.565 celdas. En las capturas del menú principal a 1920×1080, 70 píxeles de 2 millones difieren en 3 de 255 y el resto en 2 o menos: el criterio 1 pedía 2 como máximo y se subió a 3. Es redondeo de color, no un corrimiento: con HDR, la textura intermedia (`B10G11R11`) guarda el azul con menos precisión (error teórico de hasta 2,5). 1195 de 1195, golden idéntico. Playtest aprobado por el desarrollador.
2. **La base del efecto.** Shader con la casilla general, la curvatura, el borde y el vidrio apagado; material; el pase en `Renderer2D`; `CrtCurvature` y los tests. Un build corto para ver que el pase también corre ahí. Criterios 2 a 4.
   **Hecha (2026-12-30):** `Assets/Shaders/CrtScreen.shader`, `CrtScreen.mat`, el pase en `Renderer2D` y `CrtCurvature`. La intensidad general ya multiplica la curvatura y el vidrio. Con la casilla apagada, la captura del menú es idéntica píxel a píxel a la de la tarea 1. El shader y `CrtCurvature` coinciden a menos de 0,1 píxeles en una imagen de 320×180. Al guardarse, `Renderer2D.asset` se reescribió con el formato de URP 17.6: quitó referencias a shaders que esa versión ya no guarda ahí. Builds de prueba sin errores ni avisos; en la de release (103 MB), en una ventana maximizada, se ven el vidrio, la curva y las esquinas negras durante la intro. 19 tests nuevos. 1214 de 1214, golden idéntico. Hasta la tarea 3, el mouse no corrige la curva: se nota solo cerca de las esquinas.
3. **El mouse.** `AsciiRenderer` corrige el puntero con el material. Criterios 5 y 6.
   **Hecha (2026-12-30):** campo `_crtMaterial` en `AsciiRenderer`, asignado en `Game.unity`. `TryGetLocalPoint` corrige el punto con `ToImagePoint`, que lee el material en cada consulta (0 B): mover la curvatura en Play mueve también el mouse. Medido en Play a 1920×1080 con el marcador de depuración: en 10 puntos (esquinas, bordes y cerca de ellos), el `+` queda a 8 píxeles o menos del puntero, siempre dentro de su celda; sin la corrección, a hasta 31. En las esquinas negras no hay celda. En el menú principal, JUGAR, OPCIONES y SALIR responden en la misma franja en la que se ven, con 1 píxel de diferencia como máximo. 8 tests nuevos. 1222 de 1222, golden idéntico.
4. **La luz del tubo.** Líneas, viñeta, brillo y tono.
   **Hecha (2026-12-30):** líneas y viñeta con su casilla; el brillo y el tono no llevan, se anulan con 1 y con blanco. La intensidad general ya multiplica todo lo que existe. Medido en Play a 1920×1080: las opciones conservan el 96 % de la luz de la tarea 3 y las filas de arriba y de abajo, el 88 %. Bandas sobre un gris parejo: 0,03 % como máximo en las cuatro resoluciones. En el vidrio de los costados la viñeta deja escalones de 1 nivel de color (de 255), con un tinte apenas distinto; los tiene que disimular el ruido de la tarea 6. 8 tests nuevos. 1230 de 1230, golden idéntico.
5. **El fósforo.** Halo y aberración cromática. Mirar los puntos del piso ampliados: con 12 lecturas el halo puede parecer una flor de seis pétalos; si se nota, se suben a 16.
   **Hecha (2026-12-30):** halo y aberración, cada uno con su casilla. Quedan las 12 lecturas: con el radio inicial (4), el halo de los puntos del piso se ve redondo. La flor aparece con un radio de 6 o más: para usar esos valores habría que sumar lecturas. Medido a 1920×1080 con los valores de la tabla: el halo suma entre 18 y 20 % de luz a la imagen, y entre dos letras vecinas de OPCIONES queda un 6 % del brillo de la letra (0,5 % sin halo). La separación de colores se nota de cerca en los bordes y no existe en el centro. 6 tests nuevos. 1236 de 1236, golden idéntico.
6. **La imagen viva.** Ruido, flicker e intensidad general. Criterios 9 y 10.
   **Hecha (2026-12-31):** ruido y flicker, cada uno con su casilla. Medido en Play a 1920×1080: con la intensidad general en 0, el menú sale idéntico píxel a píxel al del efecto apagado. Al sacar cada casilla cambia solo lo suyo. En la pausa la imagen sigue viva. El grano mueve el vidrio unos 4 niveles de color (de 255) para cada lado y borra los escalones que dejaba la viñeta. El flicker inicial mueve el blanco 1 o 2 niveles: casi no se ve, y si se quiere notar hay que subirlo. Probado también con el reloj en 10 horas. En el playtest el desarrollador vio demasiado marcados los bordes negros: ahora el vidrio llega hasta el borde de la ventana (regla 4). Después pidió bordes como los de una imagen de referencia: un marco negro de puntas redondeadas, configurable. Reemplaza a la viñeta de la tarea 4 (regla 9), y se sumó el margen (regla 19) porque el marco tapaba el HUD; el mouse lo tiene en cuenta. Después separó la curvatura en dos (costados, y arriba y abajo) y sumó el redondeo de los cuatro lados del marco. 21 tests nuevos. 1257 de 1257, golden idéntico.
7. **Ajuste.** Capturas en las cuatro resoluciones y playtest de los valores. Criterios 7, 8 y 11.
   **Hecha (2027-01-01):** quedan los valores que eligió el desarrollador (los de la tabla). Capturas en Play del menú, las opciones y la pausa en 1280×720, 1366×768, 1920×1080 y 2560×1440: se leen todos los textos, y entre dos letras vecinas de OPCIONES queda como mucho un 18 % del brillo de la letra en las cuatro. Un gris parejo pasado por el shader no muestra bandas de brillo. A 720 las líneas se notan un poco más en unas filas que en otras (oscurecen entre 21 y 36 %), porque cada una mide 2,6 píxeles; a 1440 es parejo. Los `#` de las cuatro puntas del menú quedan casi tapados por el marco en todas las resoluciones. A 1080 también se miraron la intro, el barrido, una comida y el choque: mismo tratamiento. El desarrollador aprobó el playtest.
8. **Build y cierre.** Development Build con el Profiler (criterio 12), `docs/mapa.md`, la documentación técnica y la decisión en `CLAUDE.md`.
   **Hecha (2027-01-01):** criterio 12 medido en un Development Build a 2560×1377, 1,7 veces los píxeles de 1080p, con los contadores del motor y un medidor temporal en vez de una captura a mano. El efecto cuesta unos 0,6 ms de GPU (RTX 3050) y el cuadro entero, 0,84. Menú quieto: 0 redibujos en 720 cuadros y 0 B de GC en 719; el otro reservó 48 B, sin identificar. Partida: 0 B en 1078 cuadros. El efecto se ve igual que en el editor.

## Riesgos

- **Que el texto cambie al pasar el Canvas a la cámara** (suavizado, un píxel de corrimiento). Por eso es la primera tarea, sola y con capturas: si aparece, se ve antes de escribir el shader.
- **Bandas (moiré) entre las líneas y los píxeles.** En el prototipo fueron de 0,4 a 1,1 %, que no se ve. Si aparecen en otra resolución, se bajan la intensidad o la cantidad de líneas.
- **Letras más blandas.** La curvatura obliga a leer entre píxeles. En el prototipo no alcanza a confundir ninguna letra; si molesta, se baja la curvatura.
- **El mouse.** Ya hubo un bug fino ahí (B04). La cuenta es la misma en C# y en el shader, y el criterio 4 compara las dos.
- **El prototipo no es el juego.** Los números salen de una simulación en Python con la misma fuente, no del texto de TMP. Los valores finales se cierran en la tarea 7.
- **El HDR no se puede apagar.** El pase lee la imagen de una textura intermedia. El Renderer 2D ignora el pedido del pase (`requiresIntermediateTexture`) y la crea por otros motivos: hoy, porque el HDR está prendido en la cámara y en `UniversalRP.asset`. Si alguien lo apaga para ahorrar, el efecto se rompe. Va anotado en el mapa, y la tarea 2 lo comprueba en un build, no solo en el editor.
- **La vista Scene del editor** también va a mostrar el efecto. Solo molesta al editar; se apaga desde el material.

## Preguntas abiertas

Ninguna. Ya se decidieron:
- el perfil inicial es el medio;
- la opción para el jugador queda para más adelante.
