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
