---
id: menus
tipo: sistema
orden: 10
titulo: Menús
capa: Presentation
clases: MenuFlow, MenuScreen, MenuItem, MenuCommand, MenuDirector, MenuDirector.PointerTargetKind, MenuDirector.PointerTarget, MenuLayout, VolumeControl, MenuLayer, PanelFrame, PanelTransition, PanelChange, MenuInputFrame, MenuPointer, MenuStep, IMenuView
palabras: interfaz ui pausa opciones pantalla navegación panel cartel mouse
resumen: Ocho pantallas dibujadas en texto, con teclado, gamepad y mouse.
recibe: Un {{MenuInputFrame}} por cuadro, con todo lo que hizo el jugador, y el tiempo.
entrega: Un {{MenuStep}} con el comando, el sonido y si hay que redibujar.
---
## Qué es

Los menús no son objetos de Unity: son un panel de letras pintado sobre el tablero. La lógica está partida en tres para poder probar cada parte.

## Responsabilidades

| Parte | Pregunta que responde |
|---|---|
| {{MenuFlow}} | ¿En qué pantalla estoy y qué hace esta tecla? |
| {{MenuDirector}} | ¿Qué se anima, qué suena y cuándo se ejecuta? |
| {{MenuLayout}} | ¿Dónde está cada cosa? |
| {{MenuLayer}} | ¿Cómo se pinta? |

## Cómo funciona

### Las pantallas

::grafo Pantallas de MenuFlow y qué ítem lleva a cada una
nodo Main | 0 | 1 | Main | JUGAR, OPCIONES, SALIR | MenuScreen.Main
nodo PlayChoice | 0 | 0 | PlayChoice | continuar o nivel 1 | MenuScreen.PlayChoice
nodo Options | 1.2 | 1 | Options | volumen | MenuScreen.Options
nodo Pause | 2.4 | 1 | Pause | cuatro ítems | MenuScreen.Pause
nodo CR | 2 | 0 | ConfirmRestart | no / sí | MenuScreen.ConfirmRestart
nodo CQ | 3.1 | 0 | ConfirmQuitToMenu | no / sí | MenuScreen.ConfirmQuitToMenu
nodo LC | 0.6 | 1.9 | LevelComplete | SEGUIR o menú | MenuScreen.LevelComplete
nodo CC | 1.8 | 1.9 | CampaignComplete | volver al menú | MenuScreen.CampaignComplete
Main -> PlayChoice | con progreso | MenuFlow.Submit
Main -> Options | OPCIONES | MenuFlow.Submit
Pause -> Options | OPCIONES | MenuFlow.Submit
Pause -> CR | REINICIAR | MenuFlow.Submit
Pause -> CQ | VOLVER AL MENÚ | MenuFlow.Submit
::fin

Volver atrás deja el cursor en el ítem que abrió la pantalla. `Main`, `Pause`, `LevelComplete` y `CampaignComplete` las abre `GameBootstrap`, no otro menú. En el menú principal, Escape no sale: {{MenuFlow.Cancel|lleva el cursor a SALIR}}.

### Un cuadro de menú

{{MenuDirector.Update}} avanza las animaciones, atiende **una sola acción** y devuelve qué pasó. La prioridad es volver, confirmar, flecha, clic y por último pasar el mouse:

::codigo MenuDirector.HandleInput desde="bool back = input.Back" hasta="command = Effect(Hover(under), ref sound);"

Confirmar tiene una demora breve: primero se ve el destello sobre el ítem y después se ejecuta. Por eso {{MenuDirector.BeginConfirm}} no llama a `Submit`; lo hace {{MenuDirector.FinishConfirm}}.

### El mouse

El menú no tiene botones de Unity. {{TmpGridGeometry}} mide dónde quedó cada letra, y `MenuLayout` responde qué ítem hay en esa fila y columna ({{MenuLayout.TryItemAt}}). El dibujo usa las mismas posiciones, así que no se pueden desfasar. Antes de buscar la letra se corrige la curva del vidrio: ver [[pantalla-crt]].

## Flujo de ejecución

[[flujo-nueva-partida]] · [[flujo-pausa]] · [[flujo-volumen]]

## Decisiones

- **La entrada se descarta mientras el panel se mueve.** Lo que no se ve no se puede elegir.
- **En los carteles de abandonar, NO viene elegido.** Un Enter de más no pierde la partida.
- **Tras completar un nivel, Enter se bloquea un momento**, para no saltar al siguiente sin querer.

## Puntos de extensión

Ver [[mantenimiento#agregar-una-opcion-de-menu]].

---
id: intro
tipo: sistema
orden: 11
titulo: Introducción animada
capa: Presentation
clases: IntroTimeline, IntroTimeline.BuilderPath, IIntroView, IntroKind, IntroStage, IntroCell, IntroPart, IntroReveal, AsciiNoise
palabras: animación título presentación timeline secuencia inicio
resumen: La construcción del menú principal, en versión completa y corta.
recibe: Los tiempos configurados y el tiempo de cada cuadro.
entrega: Qué se ve en cada instante, por {{IIntroView}}, y qué suena.
---
## Qué es

Al abrir el juego el menú se arma solo: dos víboras dibujan el marco, se pinta el piso, se abre el panel y se escribe el título. Al volver al menú desde la pausa o tras perder hay una versión corta.

## Responsabilidades

{{IntroTimeline}} responde «¿cómo se ve el instante T?». No dibuja: eso lo hace {{MenuLayer}}. No escucha teclas: eso lo hace {{MenuDirector}}.

## Cómo funciona

Al arrancar se calcula un **calendario**: cuándo empieza y termina cada etapa ({{IntroStage}}). En cada cuadro, {{IntroTimeline.Evaluate}} calcula todo a partir del tiempo transcurrido, sin acumular pasos. La completa ({{IntroTimeline.UseFull}}) y la corta ({{IntroTimeline.UseShort}}) son el mismo código con dos calendarios.

El reloj avanza de a {{IntroTimeline.FrameStep|40 ms}}, lo que limita los redibujos a 25 por segundo.

El título aparece con letras de interferencia. Las elige {{AsciiNoise}}, que da siempre el mismo resultado para la misma posición y momento, así que se puede probar.

## Decisiones

- **Durante la intro, un cuadro cuenta como mucho un salto de 40 ms.** En el build, el primer cuadro incluye la carga y dura segundos; sin ese tope la intro se salteaba sola. Es el bug B01 de {{archivo:docs/bugs.md#B01|docs/bugs.md}}.
- **Cualquier tecla la saltea**, excepto Alt, Windows y la del menú contextual, y ninguna mientras Alt está apretado: {{InputSystemReader.IsSkipKey}}.

## Puntos de extensión

- Los tiempos se cambian en `MenuConfig.asset`.
- Una etapa nueva entra en `IntroStage`, en los dos calendarios y en {{IntroTimeline.StageAt}}. Los tests de `IntroTimelineTests` fijan el orden.

---
id: transiciones
tipo: sistema
orden: 12
titulo: Transiciones de nivel
capa: Presentation
clases: LevelTransition, LevelTransitionLayer, LevelTransitionKind, LevelTransitionChange, LevelTransitionStage, LevelWaveCell, LevelSweepCell
palabras: celebración barrido ola final animación cambio de nivel
resumen: La celebración al ganar, el barrido que trae el nivel nuevo y el final de la campaña.
recibe: El largo de la víbora o el pedido de barrido, y el tiempo.
entrega: Eventos en orden: redibujar, cambiar de nivel, abrir el cartel o terminar.
---
## Qué es

Tres animaciones que ocurren entre niveles. Mientras corre una, `GameBootstrap` no atiende menús ni partida.

| Animación | Cuándo | Qué se ve | Termina con |
|---|---|---|---|
| Celebración | Se completa un nivel | Una ola recorre la víbora | `OpenPanel` |
| Final | Se completa el último | La ola y una onda por el piso | `OpenPanel` |
| Barrido | Se entra a un nivel desde un menú o cartel | Una diagonal reemplaza lo anterior | `SwapLevel` y luego `Done` |

## Responsabilidades

- {{LevelTransition}} calcula tiempos y avisa eventos. Es C# puro.
- {{LevelTransitionLayer}} pinta cada celda según el momento.

## Cómo funciona

Igual que la intro, hay un calendario y un reloj de 40 ms. {{LevelTransition.Advance}} devuelve un {{LevelTransitionChange}} y `GameBootstrap` lo ejecuta en {{GameBootstrap.ApplyTransition}}:

::codigo GameBootstrap.ApplyTransition

En el barrido conviven dos niveles en pantalla. Antes de empezar se guarda una copia de lo que se veía ({{LevelTransitionLayer.CaptureOld}}); delante del frente se dibuja la copia y detrás, el nivel nuevo.

## Flujo de ejecución

[[flujo-fin-nivel]] · [[flujo-siguiente-nivel]]

## Decisiones

- **El cambio de nivel nunca se pierde.** Si el jugador saltea o hay un cuadro muy largo, los eventos pendientes salen de a uno, en orden.
- **Se saltean con Enter, Espacio o clic.** Las demás teclas se descartan, para que ninguna llegue al cartel ni al nivel nuevo. Ver {{GameBootstrap.UpdateTransition}}.
- **Reintentar no usa barrido.** Después de chocar se vuelve a jugar enseguida.

## Puntos de extensión

Los tiempos están en `MenuConfig.asset`, bajo «Niveles». Una animación nueva suma un valor en {{LevelTransitionKind}} y su calendario en {{LevelTransition.Begin}}.

---
id: render
tipo: sistema
orden: 13
titulo: Dibujo en texto
capa: Presentation
clases: AsciiRenderer, AsciiFrame, AsciiCanvas, AsciiSerializer, BoardLayer, LevelBackdrop, BackdropCell, HudInfo, TmpGridGeometry, AsciiGridGeometry
palabras: render ascii textmeshpro pantalla hud canvas capas color fuente
resumen: Convierte el estado del juego en un único texto con colores.
recibe: Vistas de solo lectura de la partida, el menú, la transición y los efectos.
entrega: Un texto para TextMesh Pro, y la posición de cada letra para el mouse.
---
## Qué es

Todo lo que se ve es un solo texto. Este sistema lo arma en una grilla de letras, pintando por capas, y lo convierte en una cadena con etiquetas de color.

## Responsabilidades

::grafo Del estado del juego a la pantalla
nodo view | 0 | 0 | Vistas | IBoardView, IMenuView | IBoardView
nodo frame | 1 | 0 | AsciiFrame | ordena las capas | AsciiFrame.Compose
nodo canvas | 2 | 0 | AsciiCanvas | letra y tipo por lugar | AsciiCanvas
nodo ser | 2 | 1 | AsciiSerializer | agrega los colores | AsciiSerializer.Write
nodo ren | 1 | 1 | AsciiRenderer | habla con TextMesh Pro | AsciiRenderer.Render
nodo tmp | 0 | 1 | TextMesh Pro | malla en pantalla |  | externo
view -> frame | se lee
frame -> canvas | pinta
canvas -> ser | se recorre
ser -> ren | texto
ren -> tmp | SetText
::fin

## Cómo funciona

### Capas, de atrás hacia adelante

1. Fondo vacío.
2. {{BoardLayer}}: piso, paredes, víbora, manzana y textos de arriba y abajo.
3. {{EatEffectLayer}}: los efectos al comer, si hay alguno.
4. {{LevelTransitionLayer}}: la celebración o el barrido.
5. {{MenuLayer}}: el panel, si hay un menú abierto.

En el menú principal no hay partida que mostrar: se dibujan solo marco y piso. El orden está en {{AsciiFrame.DrawBackground}} y {{AsciiFrame.Compose}}.

### Los colores

Cada lugar guarda una letra y un {{CellKind}}, no un color. El color se busca en la paleta al final. {{AsciiSerializer.Write}} escribe una etiqueta solo cuando el color **cambia**:

::codigo AsciiSerializer.Write desde="string hex = hexByKind" hasta="output.Append(canvas.GlyphAt(column, row));"

### El tamaño

{{AsciiRenderer.FitToRect}} calcula la letra más grande con la que entra el cuadro. El cuadro mide siempre lo mismo, así que cambiar de nivel no mueve nada más.

## Flujo de ejecución

[[flujo-dibujo]]

## Decisiones

- **Memoria reservada al arrancar.** {{AsciiRenderer.ReserveCharacters}} pide de una vez lo que TextMesh Pro necesitaría de a poco. {D} El proyecto midió 0 bytes de basura por cuadro en 1995 de 2000 cuadros de un build de desarrollo.
- **Pintar fuera del canvas no falla**: se recorta en silencio.
- **El contorno de cada nivel se calcula** ({{LevelBackdrop}}) mirando qué celdas tocan el piso.

## Puntos de extensión

- Una capa nueva se agrega en `AsciiFrame`, en el orden que corresponda.
- Un tipo de celda nuevo: [[mantenimiento#cambiar-un-color-o-un-glifo]].

---
id: pantalla-crt
tipo: sistema
orden: 13.5
titulo: Pantalla CRT
capa: Presentation
clases: CrtCurvature
recursos: Assets/Shaders/CrtScreen.shader, Assets/Settings/CrtScreen.mat, Assets/Settings/Renderer2D.asset
palabras: crt shader arcade curvatura líneas halo bordes ruido flicker mouse urp
resumen: Hace que todo el juego se vea como en un monitor de arcade, sin tocar el dibujo.
recibe: La imagen ya dibujada por la cámara y los ajustes del material.
entrega: La imagen con el efecto, y el punto de la imagen que hay debajo del mouse.
---
## Qué es

Un filtro sobre la pantalla entera. El juego se dibuja igual que siempre y al final un shader le agrega la curva del vidrio, las líneas de barrido, el halo de las letras y el marco negro. Las reglas y los menús no saben que existe.

## Cómo funciona

### El pase

URP corre {{archivo:Assets/Shaders/CrtScreen.shader}} una vez por cuadro, con un pase a pantalla completa agregado en {{archivo:Assets/Settings/Renderer2D.asset}}. Para que el texto llegue hasta ahí, el canvas se dibuja con la cámara y no superpuesto.

El ruido y el flicker los mueve el shader con su propio reloj. Por eso siguen vivos en la pausa y no obligan a redibujar el texto.

### Los ajustes

Están todos en {{archivo:Assets/Settings/CrtScreen.mat}}, con rangos. Cada efecto tiene su casilla, `Efecto CRT` apaga todo e `Intensidad general` los debilita a la vez. Los tamaños se miden en píxeles de una pantalla de 1080 de alto, así que se ven igual en otras resoluciones.

### El mouse

Con el vidrio curvo, lo que se ve debajo del puntero no está en ese lugar de la imagen. {{AsciiRenderer.ToImagePoint}} lee el material y corrige el punto antes de buscar la letra, con la misma cuenta que hace el shader:

::codigo CrtCurvature.ToImage

## Decisiones

- **La cuenta de la curva está escrita dos veces**, en el shader y en {{CrtCurvature}}. Un shader no puede llamar a C#; `CrtShaderTests` dibuja una imagen y compara las dos punto por punto.
- **El material se lee en cada consulta del mouse.** Mover la curvatura en Play mueve también el mouse, y no reserva memoria.
- **La curva va de la pantalla a la imagen.** Es lo que pregunta cada píxel, y el puntero también está en la pantalla: no hay que invertir nada.
- {D} En un build de desarrollo a 2560×1377 el efecto cuesta unos 0,6 ms de placa de video, con 0 redibujos en el menú quieto.

## Puntos de extensión

[[mantenimiento#ajustar-o-apagar-la-pantalla-crt]]

---
id: efectos
tipo: sistema
orden: 14
titulo: Efectos al comer y rayo
capa: Presentation
clases: EatEffect, EatEffect.RingPair, EatEffect.Bite, EatEffectLayer, EatFoodStage, RayEffect
palabras: animación feedback partículas anillos bocado juice destello
resumen: Los anillos, el bocado y los destellos que acompañan a cada manzana.
recibe: Dónde se comió, el largo de la víbora y el avance dentro del paso.
entrega: Con qué fuerza se ve cada efecto en cada celda, de 0 a 1.
---
## Qué es

Al comer se abren anillos desde la celda, un bulto baja por el cuerpo, la cabeza se pone roja y destellan el contador y la manzana nueva. Es solo visual: no cambia ninguna regla.

El **rayo** es otro efecto, más viejo: una onda en cruz que hoy se usa al confirmar en los menús y en la intro.

## Responsabilidades

- {{EatEffect}} calcula fuerzas a partir del tiempo. Es C# puro.
- {{EatEffectLayer}} las convierte en letras y tonos.
- {{RayEffect}} calcula qué celdas toca la onda.

## Cómo funciona

{{EatEffect.Trigger}} arranca todo. Hay lugar para {{EatEffect.MaxRingPairs|3 pares de anillos}} y {{EatEffect.MaxBites|4 bocados}} a la vez, en arreglos fijos que se usan en ronda:

::codigo EatEffect.Trigger

Trabajar con fuerzas y no con prendido o apagado permite un degradé, que disimula lo gruesas que son las celdas.

El bocado se desliza entre paso y paso: `GameBootstrap` le pasa {{TickDriver.StepProgress}} antes de dibujar.

## Flujo de ejecución

[[flujo-comer]]

## Decisiones

- **La última manzana no dispara efectos**: ahí manda la celebración.
- **Siguen durante la pausa** y se apagan al cambiar de partida, de nivel o al volver al menú.
- **Con un efecto vivo se redibuja en cada cuadro.** {D} El proyecto midió unos 4 ms por redibujo en TextMesh Pro.

## Puntos de extensión

Duraciones y radios están en `MenuConfig.asset`. Los colores, en la paleta, con los degradés de {{ColorRamp}}.

---
id: sonido
tipo: sistema
orden: 15
titulo: Sonido y volumen
capa: Presentation
clases: SfxPlayer, SfxTone, SfxArpeggio, MenuSound, SfxVolume
palabras: audio efectos música onda cuadrada clip volumen
resumen: Todos los sonidos se fabrican por código al arrancar; no hay archivos de audio.
recibe: Qué sonido tocar y la ganancia actual.
entrega: Audio por dos `AudioSource`.
---
## Qué es

Cada sonido es una onda cuadrada de una o varias notas. {{SfxPlayer}} las genera una vez y después solo las reproduce. No hay música.

## Responsabilidades

- `SfxPlayer`: fabricar y reproducir.
- {{MenuSound}}: la lista de sonidos que puede pedir un menú, la intro o una transición.
- {{SfxVolume}}: el nivel de 0 a 10, su curva y cuándo se guarda.

## Cómo funciona

{{SfxPlayer.Awake}} crea todos los clips. {{SfxPlayer.SquareWave}} calcula las muestras; los últimos 10 ms de cada nota se apagan de a poco para que no haga un chasquido.

Quien decide que algo suena no toca el reproductor: devuelve un `MenuSound` y `GameBootstrap` lo reproduce. Las excepciones son comer y morir, que `GameBootstrap` llama directo.

La ganancia no es lineal: {{SfxVolume.Gain}} eleva el nivel a un exponente (2 en la escena), porque el oído no percibe el volumen en línea recta.

## Flujo de ejecución

[[flujo-volumen]]

## Decisiones

- **Un segundo `AudioSource`** para probar el volumen: corta la prueba anterior en vez de superponerlas.
- **El volumen nuevo se aplica antes de sonar**, para que la prueba se oiga al nivel recién elegido.
- **Se guarda en cada cambio**, así un cierre forzado no lo pierde.

## Puntos de extensión

Ver [[mantenimiento#agregar-un-sonido]]. Frecuencias y duraciones se ajustan en el Inspector del objeto `Sfx`.

---
id: configuracion
tipo: sistema
orden: 16
titulo: Paleta y tiempos
capa: Presentation
clases: MenuConfig, MenuTimings, AsciiPalette, CellKind, ColorRamp, GlyphStyle
recursos: Assets/Settings/AsciiPalette.asset, Assets/Settings/MenuConfig.asset
palabras: configuración scriptableobject colores glifos ajustes inspector
resumen: Los colores, los glifos y las duraciones que se ajustan sin programar.
recibe: Lo que se edita en el Inspector.
entrega: Tiempos en segundos para las animaciones, y glifo y color para cada tipo de celda.
---
## Qué es

Dos assets concentran lo que se ajusta a ojo: {{AsciiPalette}} (cómo se ve) y {{MenuConfig}} (cuánto dura).

## Cómo funciona

### Los tiempos

`MenuConfig` está en milisegundos, cómodo para editar. {{MenuConfig.ToTimings}} lo convierte una vez, al arrancar, en {{MenuTimings}}: un struct en segundos que no cambia. El campo {{archivo:Assets/Settings/MenuConfig.asset#_animationPacePercent|ritmo de las animaciones}} las estira o acorta a todas juntas.

Un tiempo en 0 apaga esa animación, y el juego funciona igual sin el asset.

### La paleta

Cada {{CellKind}} tiene un glifo y un color. Los degradés de {{ColorRamp}} no tienen campo propio: se calculan en {{AsciiPalette.Shade}} como valores que siguen después del último `CellKind`. Así el canvas y el serializador los tratan como un color más.

::auto paleta

## Decisiones

- **`MenuConfig` se lee una sola vez.** Cambiar un tiempo en Play no se ve hasta reiniciar. {I}
- **La paleta se consulta en cada dibujo** y rearma su caché al tocarla en el Inspector ({{AsciiPalette.OnValidate}}). El cambio se ve en el próximo redibujo. {I}
- **Los valores de C# no son los del juego.** Ver [[mejora-paleta]].

## Puntos de extensión

[[mantenimiento#cambiar-un-tiempo-o-una-animacion]] · [[mantenimiento#cambiar-un-color-o-un-glifo]]
