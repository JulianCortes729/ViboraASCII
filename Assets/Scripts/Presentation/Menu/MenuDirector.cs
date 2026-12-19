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
    /// subpanel. Tarea 16: la primera parte de la intro (<see cref="IntroTimeline"/>).
    /// Las tareas 17 y 18 le van sumando cosas sin cambiar su forma: entra un
    /// <see cref="MenuInputFrame"/> y el tiempo, sale un <see cref="MenuStep"/>.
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

        // 📖 La intro al abrir el juego. Mientras corre, el menú no se ve ni responde.
        private readonly IntroTimeline _intro;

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
            _intro = new IntroTimeline(timings, layout.Columns / BoardLayer.CharsPerCell, layout.Rows);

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
        public bool HeadVisible => !ShowsBoard || IsHeadOn(_pauseElapsed, _timings.HeadBlinkPeriod, _timings.HeadBlinkOnFraction);

        public int CursorParts => CursorPartsAt(_cursorElapsed, _timings.CursorStep);

        public bool ConfirmFlashing => _confirmFlashLeft > 0f;

        public VolumeControl VolumeLimitFlash => _limitFlashLeft > 0f ? _limitFlash : VolumeControl.None;

        public bool TitleSnakeDead => _quitting;

        public float PanelOpenness => _panel.Openness;

        public float ScreenSwitchProgress => _panel.SwitchProgress;

        public MenuScreen SwitchedFrom => _panel.IsSwitching ? _switchFrom : MenuScreen.None;

        public IIntroView? Intro => _intro.IsPlaying ? _intro : null;

        /// <summary>Se está reproduciendo la intro: el menú todavía no se ve.</summary>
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

        /// <param name="withIntro">
        /// true = el juego recién se abrió: primero la intro, y el menú aparece cuando termina.
        /// Si el <see cref="MenuConfig"/> apaga todos sus tiempos, aparece armado igual.
        /// </param>
        public void OpenMain(bool withIntro = false)
        {
            _flow.OpenMain();
            ResetFeedback();

            if (withIntro)
                _intro.Start();

            // 📖 Sin intro aparece armado. Al volver desde la pausa va a haber una intro corta
            //    (tarea 18); hasta entonces, también aparece armado.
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

            if (_intro.IsPlaying)
                return AdvanceIntro(deltaTime);

            bool visualChanged = AdvanceHeadBlink(deltaTime);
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

            return new MenuStep(command, visualChanged, Limit(sound));
        }

        // ---------------- intro ----------------

        /// <summary>
        /// Un cuadro de la intro. La entrada se descarta: saltearla con cualquier tecla llega
        /// en la tarea 17. Cuando termina, el menú aparece armado y el cursor sale de la pared.
        /// </summary>
        private MenuStep AdvanceIntro(float deltaTime)
        {
            bool visualChanged = _intro.Advance(deltaTime, out MenuSound sound);

            if (!_intro.IsPlaying)
            {
                _panel.ShowOpen();
                RestartCursor();
                visualChanged = true;
            }

            // 📖 Sin Limit: los sonidos de la intro van con el reloj de la intro, no con lo que
            //    aprieta el jugador. Ya vienen espaciados (como mucho uno cada 40 ms).
            return new MenuStep(MenuCommand.None, visualChanged, sound);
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

            // 📖 Un Escape bloqueado no cuenta: sigue la prioridad con lo demás del cuadro.
            bool back = input.Back && _escapeLockLeft <= 0f;

            if (back)
                command = Effect(_flow.Cancel(), ref sound);
            else if (input.Submit)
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

            // 📖 El bloqueo de Escape no se ve: no pide redibujar.
            CountDown(ref _escapeLockLeft, deltaTime);

            // 📖 Mientras el rayo viaja, cada cuadro se ve distinto.
            if (_ray != null && _ray.IsActive)
            {
                _ray.Advance(deltaTime);
                changed = true;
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

            if (_layout.TryItemAt(screen, row, column, out int index))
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
