---
id: flujo-arranque
tipo: flujo
orden: 1
titulo: Arranque del juego
palabras: inicio inicialización start awake carga
resumen: Desde que Unity carga la escena hasta que empieza la intro.
---
::secuencia Arranque
*Unity -> GameBootstrap.Awake : Comprueba que estén las referencias obligatorias.
GameBootstrap.Awake -> LevelCatalog.TryGetDefinitions : Convierte los ocho niveles. Si uno tiene errores, el juego se apaga.
LevelCatalog.TryGetDefinitions -> LevelAsset.ToDefinition : Lee y valida cada mapa.
*Unity -> GameBootstrap.OnEnable : Se suscribe al reloj.
*Unity -> GameBootstrap.Start : Ya corrieron todos los `Awake`.
GameBootstrap.Start -> LevelProgression.LevelProgression : Carga el avance guardado y se para en el nivel más lejano.
GameBootstrap.Start -> AsciiRenderer.Initialize : Crea el cuadro, ajusta la letra y reserva memoria.
GameBootstrap.Start -> SfxVolume.SfxVolume : Carga el volumen, antes de que suene nada.
GameBootstrap.Start -> MenuConfig.ToTimings : Pasa los tiempos a segundos.
GameBootstrap.Start -> GameBootstrap.BuildNewGame : Arma una partida que queda detrás del menú.
GameBootstrap.Start -> TickDriver.Pause : La partida no avanza todavía.
GameBootstrap.OpenMenu -> MenuDirector.OpenMain : Abre el menú con la intro completa.
::fin

**Para tener en cuenta.** Si falta una referencia o hay un nivel roto, `Awake` desactiva el componente y `Start` no corre: queda la pantalla vacía y el motivo en la consola.

---
id: flujo-nueva-partida
tipo: flujo
orden: 2
titulo: Del menú a la partida
palabras: jugar empezar nueva partida comenzar
resumen: Qué pasa al confirmar JUGAR o CONTINUAR en el menú principal.
---
::secuencia Empezar a jugar desde el menú
GameBootstrap.Update -> InputSystemReader.ConsumeConfirm : Lee el Enter pendiente.
GameBootstrap.Update -> MenuDirector.Update : Le pasa la entrada del cuadro.
MenuDirector.Update -> MenuDirector.FinishConfirm : Pasada la demora del destello, ejecuta.
MenuDirector.FinishConfirm -> MenuFlow.Submit : Devuelve `StartGame`. Con progreso y JUGAR elegido, abre antes la pregunta.
GameBootstrap.ApplyMenu -> LevelProgression.Select : Elige el nivel más lejano, o el primero.
GameBootstrap.ApplyMenu -> GameStateMachine.StartGame : Pasa a `Playing` y devuelve `GameStarted`.
GameBootstrap.Apply -> GameBootstrap.BeginSweep : El tablero no estaba a la vista, así que entra con barrido.
GameBootstrap.BeginSweep -> LevelTransition.StartSweep : Empieza la animación.
GameBootstrap.UpdateTransition -> LevelTransition.Advance : Un cuadro por vez.
-- al cerrarse el panel: SwapLevel
GameBootstrap.ApplyTransition -> GameBootstrap.BuildNewGame : Crea víbora, manzanas y partida del nivel.
-- al terminar: Done
GameBootstrap.ApplyTransition -> GameBootstrap.BeginGrace : La víbora espera un instante.
GameBootstrap.AdvanceGrace -> TickDriver.Resume : Empieza a moverse.
::fin

**Para tener en cuenta.** Reintentar tras chocar o reiniciar desde la pausa saltea el barrido: `Apply` arma la partida y va directo a la espera.

---
id: flujo-paso
tipo: flujo
orden: 3
titulo: Un paso de la partida
palabras: movimiento tick gameplay avanzar
resumen: El camino más recorrido del juego: de la cuenta del tiempo al cuerpo movido.
---
::secuencia Un paso sin comer
*Unity -> TickDriver.Update : Una vez por cuadro.
TickDriver.Update -> TickAccumulator.Advance : ¿Cuántos pasos tocan? Puede ser cero.
TickDriver.Update ~> GameBootstrap.OnTick : Por el evento `Ticked`, una vez por paso.
GameBootstrap.OnTick -> GameLoop.Step : Avanza la partida.
GameLoop.Step -> IInputReader.TryConsumeDirection : Toma un giro, si hay.
GameLoop.Step -> SnakeModel.PeekNext : ¿La próxima celda tiene la manzana?
GameLoop.Step -> SnakeModel.TryAdvance : Mueve el cuerpo o informa un choque.
SnakeModel.TryAdvance -> GridModel.IsWalkable : ¿Se puede pisar?
GameBootstrap.OnTick -> SpeedCurve.For : Recalcula la velocidad desde el puntaje.
GameBootstrap.OnTick -> TickDriver.TicksPerSecond : La aplica.
::fin

Qué pasa si come está en [[flujo-comer]]; si choca, en [[flujo-choque]].

---
id: flujo-giro
tipo: flujo
orden: 4
titulo: De la tecla al giro
palabras: input dirección teclado buffer
resumen: Cómo una flecha se convierte en un cambio de dirección, uno o varios cuadros después.
---
::secuencia Un giro
*Input_System ~> InputSystemReader.OnMovePerformed : Cambió el valor de la acción `Move`.
InputSystemReader.OnMovePerformed -> InputSystemReader.TryToDirection : Descarta lo que no pasa la zona muerta y desempata diagonales.
InputSystemReader.OnMovePerformed -> DirectionBuffer.TryEnqueue : Entra en la cola, solo en modo juego.
-- en el próximo paso
GameLoop.Step -> IInputReader.TryConsumeDirection : Pide una dirección.
InputSystemReader.TryConsumeDirection -> DirectionBuffer.TryDequeue : Sale el giro más antiguo.
GameLoop.Step -> SnakeModel.TryAdvance : Lo aplica.
SnakeModel.TryAdvance -> SnakeModel.Resolve : Si es una vuelta en U, sigue derecho.
::fin

**Para tener en cuenta.** Se consume un giro por paso. Una vuelta en U ocupa lugar en la cola aunque después se ignore. {I}

---
id: flujo-comer
tipo: flujo
orden: 5
titulo: Comer una manzana
palabras: manzana puntaje crecer efecto sonido
resumen: Puntaje, crecimiento, manzana nueva, sonido y efectos.
---
::secuencia Comer
GameBootstrap.OnTick -> GameLoop.Step : La próxima celda es la de la manzana.
GameLoop.Step -> SnakeModel.TryAdvance : Avanza con `grow`: la cola no se libera.
GameLoop.Step -> GameLoop.Score : Suma uno.
GameLoop.Step -> GameLoop.SpawnFood : Solo si no llegó al objetivo.
GameLoop.SpawnFood -> IFoodSpawner.TryPlace : Elige una celda libre.
FoodSpawner.TryPlace -> IRandom.Next : Sortea entre las libres.
GameBootstrap.OnTick -> SfxPlayer.PlayEat : Suena.
GameBootstrap.OnTick -> EatEffect.Trigger : Arrancan los efectos, salvo en la última manzana.
-- en los cuadros siguientes
GameBootstrap.Update -> EatEffect.Advance : Mientras haya algo vivo, pide redibujar.
::fin

`GameBootstrap` se entera de que comió comparando el puntaje antes y después del paso.

---
id: flujo-choque
tipo: flujo
orden: 6
titulo: Choque y fin de partida
palabras: colisión morir game over perder reintentar
resumen: Del choque a la posibilidad de reintentar.
---
::secuencia Choque
GameLoop.Step -> SnakeModel.TryAdvance : Devuelve `HitWall` o `HitSelf`. El cuerpo no se mueve.
GameLoop.Step -> GameLoop.IsOver : La partida terminó.
GameBootstrap.OnTick -> GameStateMachine.NotifyGameOver : Pasa a `GameOver` y devuelve `Ended`.
GameBootstrap.Apply -> TickDriver.Pause : No hay más pasos.
GameBootstrap.Apply -> EatEffect.StopBites : Se corta el bocado.
GameBootstrap.Apply -> DeathLock.Begin : Bloquea las teclas un instante.
GameBootstrap.OnTick -> SfxPlayer.PlayDead : Suena.
-- en los cuadros siguientes
GameBootstrap.Update -> DeathLock.Advance : Pasado el bloqueo, atiende Enter o Escape.
GameBootstrap.Update -> GameStateMachine.Confirm : Enter reintenta el mismo nivel.
GameBootstrap.Update -> GameStateMachine.QuitToMainMenu : Escape vuelve al menú, sin preguntar.
::fin

Al perder no se guarda ni se borra nada. El dibujo pinta toda la víbora con el color de muerta porque `IsOver` es verdadero ({{BoardLayer.KindAt}}).

---
id: flujo-pausa
tipo: flujo
orden: 7
titulo: Pausar y continuar
palabras: pausa escape resume gracia
resumen: Congelar la partida, abrir el panel y volver con una espera breve.
---
::secuencia Pausa
GameBootstrap.Update -> InputSystemReader.ConsumePause : Hay un Escape pendiente.
GameBootstrap.Update -> GameStateMachine.TogglePause : Pasa a `Paused`.
GameBootstrap.Apply -> TickDriver.Pause : Se frena el reloj.
GameBootstrap.OpenMenu -> MenuDirector.OpenPause : Se abre el panel sobre la partida.
GameBootstrap.EnterMenuMode -> InputSystemReader.SetMode : Las teclas pasan al menú y se descarta lo pendiente.
-- al elegir CONTINUAR o apretar Escape
MenuDirector.Update -> MenuDirector.BeginClose : Primero se cierra el panel.
GameBootstrap.ApplyMenu -> GameStateMachine.Resume : Vuelve a `Playing`.
GameBootstrap.CloseMenu -> InputSystemReader.SetMode : Las teclas vuelven al juego.
GameBootstrap.BeginGrace -> ResumeGrace.Begin : La víbora espera con la cabeza parpadeando.
GameBootstrap.AdvanceGrace -> TickDriver.Resume : El reloj arranca de cero.
::fin

**Para tener en cuenta.** Pausar durante la espera la cancela. Si no, su final reanudaría el reloj con la pausa abierta: por eso {{GameBootstrap.Apply}} llama a {{ResumeGrace.Stop}} en todo cambio de estado.

---
id: flujo-fin-nivel
tipo: flujo
orden: 8
titulo: Completar un nivel
palabras: ganar victoria nivel completado celebración campaña
resumen: De la última manzana al cartel, con el avance ya guardado.
---
::secuencia Nivel completado
GameBootstrap.OnTick -> GameLoop.IsWon : Se llegó al objetivo.
GameBootstrap.OnTick -> GameBootstrap.CompleteLevel : Atiende la victoria.
GameBootstrap.CompleteLevel -> LevelProgression.CompleteCurrent : Decide qué sigue.
LevelProgression.CompleteCurrent -> LevelProgression.SaveIfChanged : Guarda si hubo avance.
LevelProgression.SaveIfChanged -> IProgressRepository.Save : Escribe el archivo.
GameBootstrap.CompleteLevel -> GameStateMachine.NotifyLevelCompleted : O `NotifyCampaignCompleted`, si era el último.
GameBootstrap.StartCelebration -> LevelTransition.StartCelebrate : La ola recorre la víbora.
-- al terminar la ola: OpenPanel
GameBootstrap.ApplyTransition -> GameBootstrap.OpenLevelEndPanel : Se abre el cartel.
GameBootstrap.OpenLevelEndPanel -> MenuDirector.OpenLevelComplete : Con SEGUIR elegido.
::fin

En el último nivel la celebración es {{LevelTransition.StartFinale}} y el cartel, {{MenuDirector.OpenCampaignComplete}}.

---
id: flujo-siguiente-nivel
tipo: flujo
orden: 9
titulo: Pasar al nivel siguiente
palabras: cambio de nivel seguir barrido escena
resumen: Del cartel al nivel nuevo. No hay cambio de escena de Unity.
---
::secuencia SEGUIR
MenuDirector.FinishConfirm -> MenuFlow.Submit : Devuelve `NextLevel`.
GameBootstrap.ApplyMenu -> GameStateMachine.StartNextLevel : Pasa a `Playing` y devuelve `LevelStarted`.
GameBootstrap.Apply -> GameBootstrap.BeginSweep : Con el índice del nivel nuevo.
GameBootstrap.BeginSweep -> AsciiRenderer.CaptureSweepBackground : Guarda lo que se ve ahora.
GameBootstrap.BeginSweep -> LevelProgression.Select : Recién acá cambia el nivel actual.
GameBootstrap.BeginSweep -> LevelTransition.StartSweep : Empieza el barrido.
-- SwapLevel
GameBootstrap.ApplyTransition -> GameBootstrap.ShowCurrentLevel : Le pasa el tablero nuevo al dibujo.
GameBootstrap.ShowCurrentLevel -> AsciiRenderer.ShowLevel : Centra el nivel y calcula su contorno.
GameBootstrap.ApplyTransition -> GameBootstrap.BuildNewGame : Partida nueva.
-- Done
GameBootstrap.ApplyTransition -> GameBootstrap.BeginGrace : Espera y arranca.
::fin

---
id: flujo-dibujo
tipo: flujo
orden: 10
titulo: Dibujar un cuadro
palabras: render dibujo pantalla settext compose
resumen: Del aviso «hay algo nuevo» al texto en pantalla.
---
::secuencia Dibujo
*Unity -> GameBootstrap.LateUpdate : Después de todos los `Update`.
GameBootstrap.LateUpdate -> GameBootstrap._needsRedraw : Si no hay nada nuevo, termina acá.
GameBootstrap.LateUpdate -> EatEffect.StepProgress : Recibe el avance dentro del paso.
GameBootstrap.Draw -> AsciiRenderer.Render : Le pasa partida, menú, transición y efectos.
AsciiRenderer.Render -> AsciiFrame.Compose : Pinta las capas.
AsciiFrame.DrawBackground -> BoardLayer.Draw : Tablero y textos.
AsciiFrame.DrawBackground -> EatEffectLayer.Draw : Si hay efectos vivos.
AsciiFrame.DrawBackground -> LevelTransitionLayer.Draw : Si hay una transición.
AsciiFrame.Compose -> MenuLayer.Draw : Si hay un menú abierto.
AsciiFrame.Compose -> AsciiSerializer.Write : Pasa la grilla a texto con colores.
AsciiRenderer.Render -> *TextMesh_Pro : `SetText` con el resultado.
::fin

---
id: flujo-guardado
tipo: flujo
orden: 11
titulo: Cargar y guardar
palabras: save load persistencia json archivo
resumen: Cuándo se toca el disco y qué pasa si falla.
---
::secuencia Disco
GameBootstrap.Start -> JsonProgressRepository.JsonProgressRepository : Con la ruta de `progress.json`.
LevelProgression.LevelProgression -> IProgressRepository.TryLoad : Lee una vez, al arrancar.
JsonProgressRepository.TryLoad -> *Disco : Si falta o está roto, avisa y dice que no hay datos.
GameBootstrap.Start -> JsonSettingsRepository.JsonSettingsRepository : Con la ruta de `settings.json`.
SfxVolume.SfxVolume -> ISettingsRepository.TryLoad : Lee el volumen.
-- al completar un nivel con avance
LevelProgression.SaveIfChanged -> IProgressRepository.Save : Solo si cambió algo.
JsonProgressRepository.Save -> *Disco : Un error se avisa en la consola y el juego sigue.
-- al cambiar el volumen
SfxVolume.SetLevel -> ISettingsRepository.Save : En cada cambio.
::fin

---
id: flujo-volumen
tipo: flujo
orden: 12
titulo: Cambiar el volumen
palabras: opciones sonido audio
resumen: De la flecha en Opciones al sonido de prueba.
---
::secuencia Volumen
GameBootstrap.Update -> InputSystemReader.TryConsumeNavigate : Una flecha a la derecha.
MenuDirector.HandleInput -> MenuFlow.Navigate : Con VOLUMEN elegido.
MenuFlow.Navigate -> SfxVolume.Step : Sube uno, o avisa que está en el tope.
SfxVolume.Step -> SfxVolume.SetLevel : Recorta y guarda.
GameBootstrap.ApplyMenu -> SfxPlayer.SetVolume : Aplica la ganancia nueva.
GameBootstrap.ApplyMenu -> SfxPlayer.Play : Suena la prueba, ya al nivel nuevo.
::fin

El `MenuDirector` limita cuántas pruebas suenan seguidas ({{MenuDirector.Limit}}).
