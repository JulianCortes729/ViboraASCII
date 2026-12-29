using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Orquesta el menú: recibe la entrada de cada cuadro, se la pasa a <see cref="MenuFlow"/>
    /// y devuelve un <see cref="MenuStep"/> que dice qué pasó y qué suena. También es la
    /// vista que usa el <see cref="MenuLayer"/> para dibujar.
    /// </summary>
    /// <remarks>
    /// 📖 Tarea 10: navegación con teclado. Tarea 11: parpadeo de la cabeza en la pausa.
    /// Tarea 13: mouse (hover, click y barra de volumen). Tarea 14: sonidos y feedback
    /// (cursor que sale de la pared, destello y rayo al confirmar, tope de volumen, SALIR).
    /// Tarea 15: el panel se abre, se cierra y cambia de pantalla con animación
    /// (<see cref="PanelTransition"/>), y Escape se ignora un rato después de volver de un
    /// subpanel. Tareas 16 y 17: la intro completa (<see cref="IntroTimeline"/>), que se
    /// saltea con cualquier tecla. Tarea 18: la intro corta al volver al menú, por el mismo
    /// camino. La forma no cambia: entra un <see cref="MenuInputFrame"/> y el tiempo, sale un
    /// <see cref="MenuStep"/>.
    /// 🔴GC Todo lo que usa se crea en el constructor: <see cref="Update"/> no aloca.
    /// </remarks>
    public sealed class MenuDirector : IMenuView
    {
        private const int CursorPartCount = MenuLayout.CursorSegments + 1;

        private static readonly int SoundCount = Enum.GetValues(typeof(MenuSound)).Length;

        private readonly MenuFlow _flow;
        private readonly MenuTimings _timings;
        private readonly MenuLayout _layout;

        // 📖 null si el MenuConfig apaga el rayo (velocidad o grosor en 0).
        private readonly RayEffect? _ray;

        // 📖 Tiempo desde que se abrió la pausa. Sigue corriendo en Opciones y en el cartel
        //    abiertos desde la pausa: la partida se sigue viendo detrás.
        private float _pauseElapsed;

        // 📖 Lo que había bajo el puntero al apretar el botón, y en qué pantalla. El click
        //    cuenta al SOLTAR sobre lo mismo: si el jugador se arrepiente, se corre y suelta.
        private PointerTarget _pressed;
        private MenuScreen _pressedScreen;

        // 📖 El cursor sale de la pared cada vez que cambia el ítem (o la pantalla).
        private float _cursorElapsed;
        private MenuScreen _cursorScreen;
        private int _cursorSelected;

        // 📖 Confirmar es comer: destello, rayo y sonido YA, y la acción un rato después.
        private bool _confirmPending;
        private float _confirmElapsed;
        private float _confirmFlashLeft;

        private VolumeControl _limitFlash;
        private float _limitFlashLeft;

        // 📖 Se eligió SALIR: la víbora del título muere y el menú ya no responde.
        private bool _quitting;

        // 📖 Las animaciones del panel. Mientras se mueve, el menú no responde.
        private readonly PanelTransition _panel = new PanelTransition();

        // 📖 La pantalla que se está mostrando: si MenuFlow cambia a otra, el panel anima el cambio.
        private MenuScreen _shownScreen;
        private MenuScreen _switchFrom;

        // 📖 CONTINUAR (o Escape) en la pausa: el panel se cierra y recién después se avisa Resume.
        private bool _closing;

        // 📖 Caso límite "Spam de Escape saliendo de un subpanel": Escape no hace nada un rato.
        private float _escapeLockLeft;

        // 📖 La intro al abrir el juego (completa) o al volver al menú (corta). Hasta que se vuelve
        //    interactiva, el menú no responde: cualquier tecla o click la saltea. Desde ahí
        //    responde, mientras aparece lo que falta.
        private readonly IntroTimeline _intro;

        // 📖 Si en este cuadro el reloj de la intro dio un salto: mientras corre la intro, el rayo
        //    se redibuja a ese ritmo (25 por segundo) y no en cada cuadro.
        private bool _introStepped;

        // 📖 Después de saltear la intro, confirmar no responde un rato (spam de Enter).
        private float _confirmLockLeft;

        // 📖 Reloj propio del director, en double: en float, después de muchas horas abierto,
        //    sumar 16 ms dejaría de mover el número.
        private double _clock;
        private readonly double[] _lastSoundAt;

        /// <param name="layout">Las posiciones del menú en el cuadro: las mismas con las que se dibuja.</param>
        public MenuDirector(MenuFlow flow, MenuTimings timings, MenuLayout layout)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _timings = timings;
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));

            if (timings.MenuRaySpeed > 0f && timings.MenuRayThickness > 0)
                _ray = new RayEffect(timings.MenuRaySpeed, timings.MenuRayThickness);

            // 📖 La intro cubre el cuadro entero, en celdas del tablero (42×27).
            _intro = new IntroTimeline(timings, layout);

            _lastSoundAt = new double[SoundCount];
            Array.Fill(_lastSoundAt, double.NegativeInfinity);
        }

        public MenuScreen Screen => _flow.Screen;

        public int Selected => _flow.Selected;

        public MenuScreen OptionsOrigin => _flow.OptionsOrigin;

        public int VolumeLevel => _flow.Volume.Level;

        public bool IsOpen => _flow.IsOpen;

        /// <summary>
        /// Si se dibuja la cabeza de la víbora real. Con la partida detrás del menú, parpadea
        /// lento (prendida el 70 % de cada segundo, por defecto) para que se sepa dónde está.
        /// </summary>
        /// <remarks>
        /// 📖 En los carteles de nivel no parpadea: la víbora ya terminó y no hay que buscarla.
        /// </remarks>
        public bool HeadVisible => _intro.IsPlaying || !ShowsBoard || MenuFlow.IsLevelEnd(_flow.Screen)
                                   || IsHeadOn(_pauseElapsed, _timings.HeadBlinkPeriod, _timings.HeadBlinkOnFraction);

        public int CursorParts => CursorPartsAt(_cursorElapsed, _timings.CursorStep);

        public bool ConfirmFlashing => _confirmFlashLeft > 0f;

        public VolumeControl VolumeLimitFlash => _limitFlashLeft > 0f ? _limitFlash : VolumeControl.None;

        public bool TitleSnakeDead => _quitting;

        public float PanelOpenness => _panel.Openness;

        public float ScreenSwitchProgress => _panel.SwitchProgress;

        public MenuScreen SwitchedFrom => _panel.IsSwitching ? _switchFrom : MenuScreen.None;

        public IIntroView? Intro => _intro.IsPlaying ? _intro : null;

        public int CompletedLevel { get; private set; }

        public int LevelCount { get; private set; }

        public string NextLevelName { get; private set; } = "";

        public int ContinueLevel => _flow.ContinueLevel;

        /// <summary>Se está reproduciendo una intro (el menú responde recién cuando se vuelve interactiva).</summary>
        public bool IsIntroPlaying => _intro.IsPlaying;

        /// <summary>El panel está abierto y quieto: el menú responde a la entrada.</summary>
        public bool IsSettled => _panel.IsSettled;

        /// <summary>Se eligió continuar y el panel se está cerrando: al terminar llega Resume.</summary>
        public bool IsClosing => _closing;

        /// <summary>Si hay una confirmación esperando para ejecutarse.</summary>
        public bool IsConfirming => _confirmPending;

        public bool RayCovers(int row, int column)
        {
            // 📖 El rayo vive en celdas de 2 caracteres, como el del tablero: solo pinta la
            //    columna del glifo (la par), nunca la de relleno.
            if (_ray == null || !_ray.IsActive || column % BoardLayer.CharsPerCell != 0)
                return false;

            return _ray.Covers(new GridPos(column / BoardLayer.CharsPerCell, row));
        }

        private bool ShowsBoard => _flow.IsOpen && MenuLayout.ShowsBoard(this);

        /// <param name="intro">
        /// La completa al abrir el juego; la corta al volver desde la pausa o el fin de partida.
        /// Si el <see cref="MenuConfig"/> apaga sus tiempos, el menú aparece armado igual.
        /// </param>
        public void OpenMain(IntroKind intro = IntroKind.None)
        {
            // 📖 La corta cierra el panel que estaba abierto (el cartel de abandonar). Desde el
            //    fin de partida no había menú: None.
            MenuScreen previous = _flow.Screen;

            _flow.OpenMain();
            ResetFeedback();

            if (intro == IntroKind.Full)
                _intro.Start();
            else if (intro == IntroKind.Short)
                _intro.StartShort(previous);

            // 📖 Sin intro aparece armado; con intro, el panel lo dibuja ella hasta que responde.
            if (_intro.IsPlaying)
                _panel.Hide();
            else
                _panel.ShowOpen();
        }

        public void OpenPause()
        {
            _flow.OpenPause();
            ResetFeedback();

            // 📖 La línea central se abre a lo ancho y los bordes se separan (120 ms).
            _panel.Hide();
            _panel.Open(_timings.PauseOpen);

            // 📖 Arranca prendida: lo primero que se ve al pausar es la partida tal cual quedó.
            _pauseElapsed = 0f;
        }

        /// <summary>El cartel de nivel completado, con SEGUIR elegido.</summary>
        /// <param name="completedLevel">El número del nivel completado, contando desde 1.</param>
        /// <param name="nextLevelName">El nombre del nivel que arranca SEGUIR.</param>
        public void OpenLevelComplete(int completedLevel, string nextLevelName)
        {
            _flow.OpenLevelComplete();
            CompletedLevel = completedLevel;
            NextLevelName = nextLevelName ?? throw new ArgumentNullException(nameof(nextLevelName));
            OpenLevelEndPanel();
        }

        /// <summary>El cartel del final, después del último nivel.</summary>
        public void OpenCampaignComplete(int levelCount)
        {
            _flow.OpenCampaignComplete();
            CompletedLevel = levelCount;
            LevelCount = levelCount;
            NextLevelName = "";
            OpenLevelEndPanel();
        }

        /// <summary>Los carteles de nivel se abren como la pausa, con Enter bloqueado un rato.</summary>
        private void OpenLevelEndPanel()
        {
            ResetFeedback();
            _panel.Hide();
            _panel.Open(_timings.PauseOpen);
            _pauseElapsed = 0f;

            // 📖 Se gana jugando con las flechas, no con Enter, pero un Enter o un click
            //    apretado sin querer justo al ganar no tiene que saltar al nivel siguiente.
            _confirmLockLeft = _timings.LevelEndConfirmLock;
        }

        public void Close()
        {
            _flow.Close();

            // 📖 Un click que se apretó en un menú y se suelta en otro (por ejemplo, después
            //    de jugar una partida) no tiene que activar nada. Tampoco una confirmación a medias.
            ResetFeedback();
            _panel.Hide();
        }

        /// <summary>Procesa la entrada de un cuadro.</summary>
        /// <param name="deltaTime">Tiempo real del cuadro (sin escalar), en segundos.</param>
        public MenuStep Update(in MenuInputFrame input, float deltaTime)
        {
            if (!_flow.IsOpen)
                return new MenuStep(MenuCommand.None);

            deltaTime = Math.Max(0f, deltaTime);
            _clock += deltaTime;

            // 📖 Durante la intro, un cuadro cuenta como mucho un salto de la animación. En el
            //    build, el primer cuadro dura lo que tardó en cargar el juego (casi 3 s): sin
            //    este tope la intro lo daba por mostrado y arrancaba por el título (B01).
            if (_intro.IsPlaying)
                deltaTime = Math.Min(deltaTime, IntroTimeline.FrameStep);

            // 📖 Antes de que entre el cursor la intro es lo único que pasa, y cualquier tecla
            //    o click la saltea.
            if (_intro.IsPlaying && !_intro.IsInteractive)
                return AdvanceIntro(input, deltaTime);

            bool visualChanged = AdvanceIntroTail(deltaTime, out MenuSound introSound, out int introVariant);
            visualChanged |= AdvanceHeadBlink(deltaTime);
            visualChanged |= AdvanceFeedback(deltaTime);
            visualChanged |= AdvancePanel(deltaTime);

            MenuCommand command = MenuCommand.None;
            MenuSound sound = MenuSound.None;

            // 📖 La entrada se descarta mientras se espera la acción de una confirmación (una
            //    sola acción por confirmación), mientras la app se cierra, y mientras el panel se
            //    mueve: lo que no se ve no se puede elegir, y un Escape no cierra una pausa que
            //    todavía se está abriendo. Son 150 ms como mucho.
            if (!_confirmPending && !_quitting && !_closing && _panel.IsSettled)
                command = HandleInput(input, ref sound, ref visualChanged);

            if (_confirmPending && _confirmElapsed >= _timings.ConfirmDelay)
                command = FinishConfirm(ref sound);

            // 📖 CONTINUAR o Escape en la pausa: primero se cierra el panel.
            if (command == MenuCommand.Resume)
            {
                command = BeginClose();
                visualChanged = true;
            }

            if (_closing && _panel.Openness <= 0f)
            {
                _closing = false;
                command = MenuCommand.Resume;
            }

            if (command == MenuCommand.WentBack)
                _escapeLockLeft = _timings.EscapeIgnoreAfterSubpanel;

            if (_flow.IsOpen && _flow.Screen != _shownScreen)
                visualChanged |= BeginSwitch();

            // 📖 Cambió el ítem o la pantalla: el cursor vuelve a salir de la pared.
            if (_flow.IsOpen && (_flow.Screen != _cursorScreen || _flow.Selected != _cursorSelected))
                RestartCursor();

            // 📖 Si el jugador hace algo mientras todavía aparecen el HUD y la ayuda, la intro
            //    se completa de golpe (sin cortar el rayo): no hay nada más que esperar, y las
            //    otras pantallas se dibujan sin la intro.
            if (_intro.IsPlaying && (command != MenuCommand.None || _confirmPending || _flow.Screen != MenuScreen.Main))
            {
                _intro.Skip();
                visualChanged = true;
            }

            MenuSound finalSound = Limit(sound);
            int variant = 0;

            // 📖 Lo del jugador le gana a la intro: si los dos suenan en el mismo cuadro, suena el suyo.
            if (finalSound == MenuSound.None)
            {
                finalSound = introSound;
                variant = introVariant;
            }

            return new MenuStep(command, visualChanged, finalSound, variant);
        }

        // ---------------- intro ----------------

        /// <summary>
        /// Un cuadro de la intro antes de que responda. Cualquier tecla o click la saltea
        /// y se consume: el Enter que salteó no elige JUGAR. Lo demás del cuadro se descarta.
        /// </summary>
        private MenuStep AdvanceIntro(in MenuInputFrame input, float deltaTime)
        {
            if (input.SkipsIntro)
            {
                SkipIntro();
                return new MenuStep(MenuCommand.None, visualChanged: true);
            }

            float shownBefore = _intro.ShownTime;
            bool visualChanged = _intro.Advance(deltaTime, out MenuSound sound);
            int variant = _intro.SoundVariant;
            _introStepped = _intro.ShownTime != shownBefore;

            visualChanged |= AfterIntroAdvance();
            visualChanged |= AdvanceIntroRay(deltaTime);

            // 📖 Sin Limit: los sonidos de la intro van con el reloj de la intro, no con lo que
            //    aprieta el jugador. Ya vienen espaciados (como mucho uno cada 40 ms).
            return new MenuStep(MenuCommand.None, visualChanged, sound, variant);
        }

        /// <summary>El final de la intro (en la completa, HUD y ayuda), con el menú ya respondiendo.</summary>
        /// <returns>true si algo de la intro cambió a la vista.</returns>
        private bool AdvanceIntroTail(float deltaTime, out MenuSound sound, out int variant)
        {
            sound = MenuSound.None;
            variant = 0;
            _introStepped = false;

            if (!_intro.IsPlaying)
                return false;

            float shownBefore = _intro.ShownTime;
            bool changed = _intro.Advance(deltaTime, out sound);
            variant = _intro.SoundVariant;
            _introStepped = _intro.ShownTime != shownBefore;

            return changed | AfterIntroAdvance();
        }

        /// <summary>Lo que el director hace por la intro: el rayo al comer y abrir el menú cuando entra el cursor.</summary>
        /// <returns>true si hay que redibujar.</returns>
        private bool AfterIntroAdvance()
        {
            // 📖 Elegir es comer, y la intro lo anuncia: la víbora del título se come la
            //    manzana y sale el rayo de la partida desde su cabeza.
            if (_intro.JustAte && _ray != null)
                TriggerRay(_layout.TitleSnakeRow, _layout.TitleSnakeHeadColumn);

            bool changed = false;

            // 📖 La intro se volvió interactiva (o terminó de golpe): desde acá el menú responde.
            if ((!_intro.IsPlaying || _intro.IsInteractive) && _panel.Openness < 1f)
            {
                _panel.ShowOpen();
                RestartCursor();
                changed = true;
            }

            // 📖 En la corta el cursor entra después de que el menú ya responde: sale de la
            //    pared recién ahora, no mientras no se veía.
            if (_intro.CursorJustEntered)
                RestartCursor();

            return changed;
        }

        /// <summary>El rayo de comer viaja solo; durante la intro se redibuja con su reloj.</summary>
        private bool AdvanceIntroRay(float deltaTime)
        {
            if (_ray == null || !_ray.IsActive)
                return false;

            _ray.Advance(deltaTime);
            return _introStepped;
        }

        /// <summary>
        /// Cualquier tecla o click antes de que la intro responda: el menú completo en el acto,
        /// sin rayo ni sonido, y confirmar bloqueado un rato.
        /// </summary>
        private void SkipIntro()
        {
            _intro.Skip();
            _ray?.Stop();
            _panel.ShowOpen();
            RestartCursor();
            ForgetPress();

            // 📖 "Aparece armado": el cursor ya afuera, sin salir de la pared.
            _cursorElapsed = CursorPartCount * _timings.CursorStep;
            _confirmLockLeft = _timings.ConfirmLockAfterSkip;
        }

        // ---------------- panel ----------------

        /// <returns>true si el panel se movió en este cuadro.</returns>
        private bool AdvancePanel(float deltaTime)
        {
            PanelChange change = _panel.Advance(deltaTime);

            // 📖 El contenido recién aparece: el cursor sale de la pared ahora, no mientras
            //    estaba escondido.
            if (change == PanelChange.Opened || change == PanelChange.Switched)
                _cursorElapsed = 0f;

            return change != PanelChange.None;
        }

        /// <summary>El panel empieza a cerrarse. Con duración 0 queda cerrado en el acto.</summary>
        private MenuCommand BeginClose()
        {
            _closing = true;
            _panel.Close(_timings.PauseClose);
            return MenuCommand.None;
        }

        /// <summary>MenuFlow cambió de pantalla: el panel lo anima (borde, título, contenido).</summary>
        private bool BeginSwitch()
        {
            _switchFrom = _shownScreen;
            _shownScreen = _flow.Screen;
            _panel.Switch(_timings.ScreenChange);
            return true;
        }

        // ---------------- entrada ----------------

        private MenuCommand HandleInput(in MenuInputFrame input, ref MenuSound sound, ref bool visualChanged)
        {
            MenuPointer pointer = input.Pointer;
            PointerTarget under = pointer.HasCell ? TargetAt(pointer.Row, pointer.Column) : PointerTarget.Nothing;

            if (pointer.Pressed)
            {
                _pressed = under;
                _pressedScreen = _flow.Screen;
            }

            // 📖 Una sola acción por cuadro, con prioridad Volver > Confirmar > Flecha >
            //    click > hover. Si llegaran Enter y Escape juntos, procesar los dos aplicaría
            //    el Escape a la pantalla que acaba de abrir el Enter. Enter y click juntos son
            //    una sola confirmación, y una flecha le gana al movimiento del mouse.
            MenuCommand command = MenuCommand.None;

            // 📖 Un Escape bloqueado no cuenta: sigue la prioridad con lo demás del cuadro. Lo
            //    mismo un Enter justo después de saltear la intro.
            bool back = input.Back && _escapeLockLeft <= 0f;
            bool submit = input.Submit && _confirmLockLeft <= 0f;

            if (back)
                command = Effect(_flow.Cancel(), ref sound);
            else if (submit)
                BeginConfirm(ref sound, ref visualChanged);
            else if (input.HasDirection)
                command = Effect(_flow.Navigate(input.Direction), ref sound);
            else if (pointer.Released)
                command = Release(under, ref sound, ref visualChanged);
            else if (pointer.Moved)
                command = Effect(Hover(under), ref sound);

            // 📖 Al soltar, el click termina siempre, haya hecho algo o no.
            if (pointer.Released)
                ForgetPress();

            return command;
        }

        /// <summary>El sonido y el destello de un comando que se ejecuta en el acto (no es una confirmación).</summary>
        private MenuCommand Effect(MenuCommand command, ref MenuSound sound)
        {
            switch (command)
            {
                case MenuCommand.SelectionChanged:
                    sound = MenuSound.Move;
                    break;
                case MenuCommand.WentBack:
                    sound = MenuSound.Back;
                    break;
                case MenuCommand.VolumeChanged:
                    sound = MenuSound.VolumeTest;
                    break;
                case MenuCommand.VolumeAtLimit:
                    sound = MenuSound.VolumeLimit;
                    FlashVolumeLimit();
                    break;

                // 📖 Escape en la pausa continúa: cerrar la pausa no tiene sonido.
            }

            return command;
        }

        // ---------------- confirmar ----------------

        /// <summary>
        /// Enter o click sobre un ítem: destello magenta, rayo desde la '@' del cursor y el
        /// sonido de comer. La acción se ejecuta en <see cref="FinishConfirm"/>, un rato después.
        /// </summary>
        /// <remarks>
        /// 📖 Submit todavía no se llama: MenuFlow cambia de pantalla en el acto, y el
        /// destello tiene que verse sobre el ítem que se eligió.
        /// </remarks>
        private void BeginConfirm(ref MenuSound sound, ref bool visualChanged)
        {
            // 📖 Enter sobre VOLUMEN no hace nada: ni destello ni sonido.
            if (!_flow.CanSubmit)
                return;

            _confirmPending = true;
            _confirmElapsed = 0f;
            _confirmFlashLeft = _timings.ConfirmFlash;
            ForgetPress();

            if (_ray != null)
                TriggerRay(_layout.ItemRow(_flow.Screen, _flow.Selected), _layout.CursorHeadColumnShifted);

            sound = MenuSound.Confirm;
            visualChanged = true;
        }

        /// <summary>Pasó la demora: ahora sí se ejecuta lo que se confirmó.</summary>
        private MenuCommand FinishConfirm(ref MenuSound sound)
        {
            _confirmPending = false;
            _confirmFlashLeft = 0f;

            MenuCommand command = _flow.Submit();

            switch (command)
            {
                case MenuCommand.OpenedConfirm:
                    sound = MenuSound.OpenConfirm;
                    break;
                case MenuCommand.Quit:
                    // 📖 La víbora del título muere y suena el de morir. La app la cierra el
                    //    bootstrap cuando termina el sonido.
                    _quitting = true;
                    sound = MenuSound.Quit;
                    break;
            }

            return command;
        }

        private void TriggerRay(int row, int column)
        {
            int cellColumn = column / BoardLayer.CharsPerCell;
            int lastCellColumn = (_layout.Columns - 1) / BoardLayer.CharsPerCell;

            // 📖 El rayo se apaga cuando su frente pasa el borde más lejano del cuadro.
            int horizontal = Math.Max(cellColumn, lastCellColumn - cellColumn);
            int vertical = Math.Max(row, _layout.Rows - 1 - row);

            _ray!.Trigger(new GridPos(cellColumn, row), Math.Max(horizontal, vertical));
        }

        // ---------------- tiempo ----------------

        /// <returns>true si algo cambió a la vista en este cuadro.</returns>
        private bool AdvanceFeedback(float deltaTime)
        {
            int partsBefore = CursorParts;

            // 📖 Se deja de sumar cuando el cursor ya salió entero: el número no crece para siempre.
            if (partsBefore < CursorPartCount)
                _cursorElapsed += deltaTime;

            bool changed = CursorParts != partsBefore;

            if (_confirmPending)
                _confirmElapsed += deltaTime;

            changed |= CountDown(ref _confirmFlashLeft, deltaTime);
            changed |= CountDown(ref _limitFlashLeft, deltaTime);

            // 📖 Los bloqueos no se ven: no piden redibujar.
            CountDown(ref _escapeLockLeft, deltaTime);
            CountDown(ref _confirmLockLeft, deltaTime);

            // 📖 Mientras el rayo viaja, cada cuadro se ve distinto. Si todavía corre la intro,
            //    se redibuja con su reloj (25 por segundo).
            if (_ray != null && _ray.IsActive)
            {
                _ray.Advance(deltaTime);
                changed |= !_intro.IsPlaying || _introStepped;
            }

            return changed;
        }

        /// <returns>true si llegó a 0 en este cuadro (el destello se apagó).</returns>
        private static bool CountDown(ref float timeLeft, float deltaTime)
        {
            if (timeLeft <= 0f)
                return false;

            timeLeft -= deltaTime;
            return timeLeft <= 0f;
        }

        /// <summary>Cuántas partes del cursor se ven: una más cada paso, hasta las 3.</summary>
        public static int CursorPartsAt(float elapsed, float step)
        {
            if (step <= 0f)
                return CursorPartCount;

            int parts = 1 + (int)(elapsed / step);
            return Math.Min(CursorPartCount, parts);
        }

        private void RestartCursor()
        {
            _cursorScreen = _flow.Screen;
            _cursorSelected = _flow.Selected;
            _cursorElapsed = 0f;
        }

        private void FlashVolumeLimit()
        {
            _limitFlash = _flow.Volume.Level <= SfxVolume.MinLevel ? VolumeControl.Minus : VolumeControl.Plus;
            _limitFlashLeft = _timings.VolumeLimitFlash;
        }

        /// <summary>Abrir o cerrar un menú olvida todo lo que estaba a medias.</summary>
        private void ResetFeedback()
        {
            ForgetPress();
            RestartCursor();
            _confirmPending = false;
            _confirmFlashLeft = 0f;
            _limitFlashLeft = 0f;
            _quitting = false;
            _closing = false;
            _escapeLockLeft = 0f;
            _shownScreen = _flow.Screen;
            _switchFrom = MenuScreen.None;
            _ray?.Stop();
            _intro.Stop();
            _introStepped = false;
            _confirmLockLeft = 0f;
        }

        // ---------------- sonido ----------------

        /// <summary>
        /// Descarta el sonido si el mismo sonó hace muy poco: spam de flechas, o el mouse
        /// cruzando varios ítems. La prueba de volumen tiene su propio intervalo.
        /// </summary>
        private MenuSound Limit(MenuSound sound)
        {
            if (sound == MenuSound.None)
                return MenuSound.None;

            float interval = sound == MenuSound.VolumeTest ? _timings.VolumeTestMinInterval : _timings.SameSoundMinInterval;

            if (_clock - _lastSoundAt[(int)sound] < interval)
                return MenuSound.None;

            _lastSoundAt[(int)sound] = _clock;
            return sound;
        }

        // ---------------- mouse ----------------

        /// <summary>
        /// El puntero se movió: elige lo que tiene debajo. Quieto no elige nada, así no le
        /// roba la selección al teclado (criterio 17). Las filas vacías no cambian nada.
        /// </summary>
        private MenuCommand Hover(PointerTarget under) => under.Kind switch
        {
            PointerTargetKind.Item => _flow.SelectAt(under.Index),
            PointerTargetKind.Volume => SelectVolumeItem(),
            _ => MenuCommand.None,
        };

        /// <summary>Se soltó el botón: si es sobre lo mismo que se apretó, se activa.</summary>
        private MenuCommand Release(PointerTarget under, ref MenuSound sound, ref bool visualChanged)
        {
            if (under.Kind == PointerTargetKind.None || !under.Equals(_pressed) || _pressedScreen != _flow.Screen)
                return MenuCommand.None;

            if (under.Kind == PointerTargetKind.Item)
            {
                MenuCommand selection = Effect(_flow.SelectAt(under.Index), ref sound);

                // 📖 Click en VOLUMEN: no hay nada que confirmar, pero el cursor sí pudo moverse.
                if (_confirmLockLeft <= 0f)
                    BeginConfirm(ref sound, ref visualChanged);

                return selection;
            }

            MenuCommand selected = Effect(SelectVolumeItem(), ref sound);
            MenuCommand volume = under.Volume switch
            {
                VolumeControl.Minus => _flow.Navigate(Direction.Left),
                VolumeControl.Plus => _flow.Navigate(Direction.Right),
                _ => _flow.SetVolume(under.Index),
            };

            return volume != MenuCommand.None ? Effect(volume, ref sound) : selected;
        }

        /// <summary>La barra de volumen es parte de VOLUMEN: tocarla lo elige.</summary>
        private MenuCommand SelectVolumeItem()
        {
            for (int i = 0; i < _flow.ItemCount; i++)
            {
                if (MenuFlow.ItemAt(_flow.Screen, i) == MenuItem.Volume)
                    return _flow.SelectAt(i);
            }

            return MenuCommand.None;
        }

        private PointerTarget TargetAt(int row, int column)
        {
            MenuScreen screen = _flow.Screen;

            if (_layout.TryItemAt(screen, row, column, out int index, _flow.ContinueLevel))
                return new PointerTarget(PointerTargetKind.Item, index, VolumeControl.None);

            if (screen == MenuScreen.Options)
            {
                VolumeControl control = _layout.VolumeControlAt(row, column, out int slot);

                if (control != VolumeControl.None)
                    return new PointerTarget(PointerTargetKind.Volume, slot, control);
            }

            return PointerTarget.Nothing;
        }

        private void ForgetPress()
        {
            _pressed = PointerTarget.Nothing;
            _pressedScreen = MenuScreen.None;
        }

        private enum PointerTargetKind : byte
        {
            None,
            Item,
            Volume,
        }

        /// <summary>Qué hay bajo el puntero: un ítem, una parte de la barra de volumen o nada.</summary>
        private readonly struct PointerTarget : IEquatable<PointerTarget>
        {
            public static PointerTarget Nothing => default;

            public PointerTarget(PointerTargetKind kind, int index, VolumeControl volume)
            {
                Kind = kind;
                Index = index;
                Volume = volume;
            }

            public PointerTargetKind Kind { get; }

            /// <summary>El índice del ítem, o la ranura de la barra de volumen.</summary>
            public int Index { get; }

            public VolumeControl Volume { get; }

            public bool Equals(PointerTarget other) => Kind == other.Kind && Index == other.Index && Volume == other.Volume;

            public override bool Equals(object? obj) => obj is PointerTarget other && Equals(other);

            public override int GetHashCode() => ((int)Kind * 397) ^ (Index * 31) ^ (int)Volume;
        }

        // ---------------- parpadeo de la cabeza ----------------

        /// <returns>true si la cabeza se prendió o se apagó en este cuadro.</returns>
        private bool AdvanceHeadBlink(float deltaTime)
        {
            if (!ShowsBoard)
                return false;

            bool before = HeadVisible;
            _pauseElapsed += deltaTime;

            // 📖 Se recorta a un período para que el float no pierda precisión en una pausa
            //    de horas. El resto de la división da el mismo punto del ciclo.
            float period = _timings.HeadBlinkPeriod;
            if (period > 0f && _pauseElapsed >= period)
                _pauseElapsed %= period;

            return HeadVisible != before;
        }

        /// <summary>Prendida al principio de cada período, apagada al final.</summary>
        /// <param name="onFraction">Parte del período prendida, de 0 a 1.</param>
        public static bool IsHeadOn(float elapsed, float period, float onFraction)
        {
            // 📖 Período 0 o 100 % prendida = no parpadea.
            if (period <= 0f || onFraction >= 1f)
                return true;

            float phase = elapsed % period;
            return phase < period * onFraction;
        }
    }
}
