# Bugs

## B01 · En el build, la intro del menú no se ve completa
- Estado: arreglado (2026-12-21)
- Gravedad / frecuencia / prioridad: S3 · siempre (solo en build) · P1
- Reproducción: abrir el `.exe`. Medido: el primer cuadro duró 2,84 s y el cuarto 0,33 s; la intro pasaba del negro al título sin mostrar el marco, el piso ni el panel.
- Causa: `MenuDirector.Update` le pasaba a la intro el `deltaTime` entero, y el del primer cuadro incluye la carga del juego.
- Arreglo: durante la intro, un cuadro cuenta como mucho un salto de 40 ms (`IntroTimeline.FrameStep`). Con menos de 25 cuadros por segundo la intro va más lenta, pero no se saltea nada.
- Test: `MenuDirectorTests.ConLaCargaEnElPrimerCuadro_LaIntroSeVeEntera` y `UnTironEnLaIntroCorta_NoLaSaltea`. Comprobado con capturas del build.

## B02 · La ventana del build no se puede estirar ni maximizar
- Estado: arreglado (2026-12-21)
- Gravedad / frecuencia / prioridad: S3 · siempre · P1
- Reproducción: abrir el `.exe` en ventana: el borde no se estira y el botón de maximizar está apagado.
- Causa: `Resizable Window` estaba apagado en Player Settings. El juego además abría en ventana porque las mediciones de la tarea 19 lo lanzaron con `-screen-fullscreen 0`, y Unity guarda el último modo en el registro de Windows.
- Arreglo: `resizableWindow: 1`. Alt+Enter pasa a pantalla completa, y `InputSystemReader.OnConfirmPerformed` ignora Enter con Alt apretado para que no elija una opción.
- Test: `WindowSettingsTests` (los ajustes). Maximizar y Alt+Enter en el menú, comprobados en el build; el filtro de Alt no tiene test automático.

## B03 · Con el cuadro de 96×27 se ve una franja negra a la derecha y el mapa parece torcido
- Estado: arreglado (2026-12-23)
- Gravedad / frecuencia / prioridad: S4 · siempre · P3
- Reproducción: pantalla completa en 16:9. Medido en el test: a 1920×1080 sobraban 1,1 px a la izquierda y 21,1 a la derecha.
- Causa: cada fila termina en "# " (el espacio es el relleno de la celda del marco) y `AsciiRenderer.FitToRect` ajustaba y centraba las 96 columnas, contando ese espacio invisible. Con el cuadro de 84 lo disimulaban las franjas de ~113 px de cada lado.
- Arreglo: `FitToRect` ajusta y centra las columnas que se ven (96 − 1); el espacio final queda fuera del rect.
- Test: `TmpGridGeometryTests.LoQueSeVe_QuedaCentradoEnElRect` (1920×1080, 2560×1440 y un rect impar), que mide lo que dibuja TMP.

## B04 · En el menú, cada ítem se ilumina antes de que el mouse llegue a su palabra
- Estado: arreglado (2026-12-23)
- Gravedad / frecuencia / prioridad: S4 · siempre · P3
- Reproducción: build en ventana maximizada de 2560×1377, mouse movido con `mouse_event` de a 3 px. Subiendo, SALIR (letras en y 889-919) se iluminaba en y=928; lo mismo en OPCIONES y JUGAR: unos 10 px antes. El mapeo de la pantalla a la celda estaba bien.
- Causa: la zona de un ítem era la fila de texto entera (51 px), pero las mayúsculas ocupan 31; el resto es aire entre líneas (`AsciiGridGeometry.TryHit`).
- Arreglo: `AsciiGridGeometry.TryHitLetters` cuenta a lo alto solo la banda de las mayúsculas (de la línea base al `capLine` de la fuente, medido en `TmpGridGeometry`); el mouse de los menús la usa con `AsciiRenderer.TryGetLetterAt`. El marcador de depuración sigue usando la celda entera. En el build, SALIR pasa a iluminarse en y=916 subiendo y en y=889 bajando.
- Test: `TmpGridGeometryTests.LaBandaDeLasLetras_TocaLasMayusculasYDejaAfueraElAire` (fuente real, 3 tamaños) y los de la banda en `AsciiGridGeometryTests`.
