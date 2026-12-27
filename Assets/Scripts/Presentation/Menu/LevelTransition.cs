using System;

namespace Vibora.Presentation
{
    /// <summary>Qué transición de nivel se está mostrando.</summary>
    public enum LevelTransitionKind : byte
    {
        /// <summary>Ninguna: el tablero se dibuja como siempre.</summary>
        None,

        /// <summary>Se completó un nivel: congelamiento, ola y después el cartel.</summary>
        Celebrate,

        /// <summary>Entrada a un nivel: se cierra el panel, el barrido lo construye y aparece la víbora.</summary>
        Sweep,

        /// <summary>Se completó el último nivel: la celebración más la onda que recorre el piso.</summary>
        Finale,
    }

    /// <summary>Qué tiene que hacer quien muestra la transición después de un <see cref="LevelTransition.Advance"/>.</summary>
    /// <remarks>📖 Los tres eventos también piden redibujar.</remarks>
    public enum LevelTransitionChange : byte
    {
        /// <summary>Nada nuevo que mostrar.</summary>
        None,

        /// <summary>Cambió algo que se ve.</summary>
        Redraw,

        /// <summary>Armar el nivel nuevo: desde acá, detrás del frente del barrido se ve él.</summary>
        SwapLevel,

        /// <summary>Terminó la celebración: abrir el cartel.</summary>
        OpenPanel,

        /// <summary>Terminó el barrido: el nivel está listo y empieza la gracia.</summary>
        Done,
    }

    /// <summary>Las etapas de las transiciones, en el orden en que pasan.</summary>
    public enum LevelTransitionStage : byte
    {
        /// <summary>Celebración: todo quieto salvo el rayo, y el contador destella.</summary>
        Freeze,

        /// <summary>Celebración: la ola recorre la víbora (y en el final, la onda recorre el piso).</summary>
        Wave,

        /// <summary>Barrido: el panel que estaba abierto se cierra.</summary>
        PanelClose,

        /// <summary>Barrido: el frente diagonal deja el nivel nuevo detrás.</summary>
        Sweep,

        /// <summary>Barrido: la cabeza parpadea sola en su lugar.</summary>
        HeadBlink,

        /// <summary>Barrido: apareció el cuerpo y la primera manzana destella.</summary>
        FoodFlash,

        /// <summary>Terminó (o no hay transición).</summary>
        Done,
    }

    /// <summary>Cómo se ve un segmento de la víbora en la ola de la celebración.</summary>
    public enum LevelWaveCell : byte
    {
        /// <summary>Todavía no le llegó la ola: el color de siempre.</summary>
        Normal,

        /// <summary>La ola está ahí: magenta.</summary>
        Flashing,

        /// <summary>Ya pasó: verde claro, hasta que arranque el nivel siguiente.</summary>
        Settled,
    }

    /// <summary>Qué se ve en una celda del cuadro durante el barrido entre niveles.</summary>
    public enum LevelSweepCell : byte
    {
        /// <summary>Delante del frente: lo de antes (el nivel anterior o el fondo del menú).</summary>
        Old,

        /// <summary>El frente: magenta.</summary>
        Front,

        /// <summary>Detrás del frente: el nivel nuevo.</summary>
        New,
    }

    /// <summary>
    /// Las transiciones entre niveles como función del tiempo: la celebración al completar un
    /// nivel, el barrido que construye el siguiente y el final de la campaña. Solo dice qué se
    /// ve y cuándo pasa cada cosa; el dibujo es de <c>LevelTransitionLayer</c> (tarea 16).
    /// </summary>
    /// <remarks>
    /// 📖 Tablas "Celebración", "Barrido entre niveles" y "Final" de docs/specs/sistema-de-niveles.md.
    /// C# puro, como <see cref="IntroTimeline"/>: se testea pasándole tiempos. Con su mismo reloj
    /// de 40 ms (<see cref="IntroTimeline.FrameStep"/>): como mucho 25 redibujos por segundo.
    /// 🧩 Reusa tiempos que ya existen en vez de sumar parámetros: el panel se cierra en
    /// <see cref="MenuTimings.PauseClose"/> (los 100 ms de la tabla), la manzana y el contador
    /// destellan <see cref="MenuTimings.RevealFlash"/>, y los tres frentes (ola, barrido y onda)
    /// tienen el grosor del barrido del piso de la intro (<see cref="MenuTimings.FloorSweepThickness"/>).
    /// 📖 <see cref="LevelTransitionChange.SwapLevel"/> nunca se pierde: si un cuadro largo o
    /// <see cref="Skip"/> cruzan el cambio de nivel y el final de una vez, cada
    /// <see cref="Advance"/> informa uno, en orden. Hasta informar el último, sigue
    /// <see cref="IsPlaying"/>.
    /// 🔴GC No crea nada: todo son campos.
    /// </remarks>
    public sealed class LevelTransition
    {
        // 📖 Como en la intro: los tiempos vienen de milisegundos en float, y sin este margen
        //    un borde podría caer una milésima antes y perder un cuadro entero.
        private const double TimeEpsilon = 0.0001;

        private readonly MenuTimings _timings;

        // 📖 El barrido recorre el cuadro entero en diagonales (x + y), porque lo de antes
        //    puede ser el fondo del menú, que llega hasta el marco. Con 48×27 son 74.
        private readonly int _sweepDiagonals;
        private readonly int _thickness;

        // 📖 El calendario de la transición en curso, en segundos desde que empezó. Las etapas
        //    que el tipo no tiene duran 0.
        private float _freezeEnd;
        private float _waveDuration;
        private float _rippleDuration;
        private float _closeEnd;
        private float _sweepEnd;
        private float _blinkEnd;

        private int _segments;
        private int _rippleRings;

        private bool _swapReported;

        // 📖 Lo que ya sonó en esta transición. Con banderas y no con "cruzó el instante": así
        //    suena una vez aunque su momento sea el 0 (un congelamiento en 0 en el MenuConfig).
        private bool _arpeggioPlayed;
        private bool _foodPlayed;
        private int _ticksPlayed;
        private bool _skipped;

        private double _elapsed;
        private double _shownTime;

        // 📖 Lo que se ve en el instante mostrado. Se calcula una vez por salto del reloj y las
        //    consultas por celda solo comparan.
        private int _waveFront;
        private int _rippleFront;
        private int _sweepFront;

        /// <param name="columns">Ancho del cuadro en celdas del tablero (48 en el de 96×27).</param>
        /// <param name="rows">Alto del cuadro (27).</param>
        public LevelTransition(MenuTimings timings, int columns, int rows)
        {
            if (columns <= 0 || rows <= 0)
                throw new ArgumentOutOfRangeException(nameof(columns), "El cuadro tiene que tener al menos una celda.");

            _timings = timings;
            _sweepDiagonals = columns + rows - 1;
            _thickness = Math.Max(1, timings.FloorSweepThickness);
        }

        public LevelTransitionKind Kind { get; private set; }

        public LevelTransitionStage Stage { get; private set; } = LevelTransitionStage.Done;

        /// <summary>Hay tiempo por delante o un evento sin informar.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>Cuánto dura la transición en curso, en segundos.</summary>
        public float Duration { get; private set; }

        /// <summary>El instante que se está mostrando: el tiempo real redondeado hacia abajo a un salto del reloj.</summary>
        public float ShownTime => (float)_shownTime;

        /// <summary>Celebración: el contador de manzanas del HUD destella.</summary>
        public bool CounterFlashing { get; private set; }

        /// <summary>Barrido: cuánto le falta cerrarse al panel, 1 = abierto y 0 = ya no se ve.</summary>
        public float ClosingOpenness { get; private set; }

        /// <summary>Se ve la cabeza de la víbora (en el barrido, solo desde que parpadea).</summary>
        public bool HeadVisible { get; private set; } = true;

        /// <summary>Se ve el cuerpo de la víbora (en el barrido, después de los parpadeos).</summary>
        public bool BodyVisible { get; private set; } = true;

        /// <summary>Cómo se ve la primera manzana: en el barrido aparece con un destello.</summary>
        public IntroReveal FoodReveal { get; private set; } = IntroReveal.Shown;

        /// <summary>Se completó un nivel que no es el último.</summary>
        /// <param name="segments">Largo de la víbora: la ola va de la cabeza (0) a la cola.</param>
        public void StartCelebrate(int segments) => Begin(LevelTransitionKind.Celebrate, segments, 0);

        /// <summary>Se completó el último nivel.</summary>
        /// <param name="segments">Largo de la víbora.</param>
        /// <param name="rippleDistance">
        /// Distancia (en celdas) de la cabeza a la celda del piso más lejana: hasta ahí llega la onda.
        /// La calcula quien conoce el nivel.
        /// </param>
        public void StartFinale(int segments, int rippleDistance)
            => Begin(LevelTransitionKind.Finale, segments, rippleDistance);

        /// <summary>Entrada a un nivel, después de SEGUIR o de JUGAR.</summary>
        public void StartSweep() => Begin(LevelTransitionKind.Sweep, 0, 0);

        /// <summary>Sin transición: el tablero vuelve a dibujarse como siempre.</summary>
        public void Stop()
        {
            Kind = LevelTransitionKind.None;
            IsPlaying = false;
            Duration = 0f;
            Evaluate(0.0);
        }

        /// <summary>
        /// Salta al final: al cartel o al nivel listo. Los eventos que faltaban se informan en los
        /// <see cref="Advance"/> siguientes, en orden: el cambio de nivel nunca se saltea.
        /// </summary>
        public void Skip()
        {
            if (!IsPlaying)
                return;

            _elapsed = Duration;

            // 📖 Como al saltear la intro: lo salteado no suena, solo el cartel o el nivel listo.
            _skipped = true;
        }

        /// <summary>Le pasa el tiempo a la transición, sin sonido (los tests que solo miran el dibujo).</summary>
        public LevelTransitionChange Advance(float deltaTime) => Advance(deltaTime, out _);

        /// <summary>Le pasa el tiempo a la transición.</summary>
        /// <param name="deltaTime">Segundos de este cuadro.</param>
        /// <param name="sound">Lo que tiene que sonar en este cuadro: como mucho uno.</param>
        /// <returns>Lo que hay que hacer: un evento, redibujar (como mucho 25 veces por segundo) o nada.</returns>
        public LevelTransitionChange Advance(float deltaTime, out MenuSound sound)
        {
            sound = MenuSound.None;

            if (!IsPlaying)
                return LevelTransitionChange.None;

            _elapsed = Math.Min(Duration, _elapsed + Math.Max(0f, deltaTime));

            // 📖 El margen es para que 5 saltos de 0.04f sumados en double (0.19999999...)
            //    cuenten como 5 y no como 4. El final no espera al salto siguiente: así
            //    Skip termina en el acto.
            double now = _elapsed + TimeEpsilon >= Duration
                ? Duration
                : Math.Min(Duration, Math.Floor(_elapsed / IntroTimeline.FrameStep + 0.001) * IntroTimeline.FrameStep);

            bool changed = false;

            if (now != _shownTime)
            {
                _shownTime = now;
                changed = Evaluate(now);
            }

            sound = SoundAt(now);

            if (Kind == LevelTransitionKind.Sweep && !_swapReported && now + TimeEpsilon >= _closeEnd)
            {
                _swapReported = true;
                return LevelTransitionChange.SwapLevel;
            }

            if (now >= Duration)
            {
                IsPlaying = false;
                return Kind == LevelTransitionKind.Sweep ? LevelTransitionChange.Done : LevelTransitionChange.OpenPanel;
            }

            return changed ? LevelTransitionChange.Redraw : LevelTransitionChange.None;
        }

        /// <summary>Cómo se ve el segmento <paramref name="segment"/> de la víbora (0 = la cabeza).</summary>
        public LevelWaveCell WaveCellAt(int segment)
        {
            if (Kind != LevelTransitionKind.Celebrate && Kind != LevelTransitionKind.Finale)
                return LevelWaveCell.Normal;

            if (segment < _waveFront - _thickness)
                return LevelWaveCell.Settled;

            return segment < _waveFront ? LevelWaveCell.Flashing : LevelWaveCell.Normal;
        }

        /// <summary>Final: la celda del piso a <paramref name="distance"/> celdas de la cabeza destella.</summary>
        public bool RippleFlashesAt(int distance)
            => Kind == LevelTransitionKind.Finale && distance >= _rippleFront - _thickness && distance < _rippleFront;

        /// <summary>Qué se ve en la celda (x, y) del cuadro durante el barrido. Sin barrido, el nivel de siempre.</summary>
        public LevelSweepCell SweepCellAt(int x, int y)
        {
            if (Kind != LevelTransitionKind.Sweep)
                return LevelSweepCell.New;

            int diagonal = x + y;

            if (diagonal < _sweepFront - _thickness)
                return LevelSweepCell.New;

            return diagonal < _sweepFront ? LevelSweepCell.Front : LevelSweepCell.Old;
        }

        // ---------------- calendario ----------------

        private void Begin(LevelTransitionKind kind, int segments, int rippleDistance)
        {
            MenuTimings timings = _timings;
            Kind = kind;
            _segments = Math.Max(0, segments);
            _rippleRings = kind == LevelTransitionKind.Finale ? Math.Max(0, rippleDistance) + 1 : 0;

            bool celebrates = kind != LevelTransitionKind.Sweep;

            _freezeEnd = celebrates ? Positive(timings.LevelCompleteFreeze) : 0f;
            _waveDuration = celebrates ? Math.Min(_segments * Positive(timings.WaveSegment), Positive(timings.WaveMax)) : 0f;
            _rippleDuration = _rippleRings * Positive(timings.FinaleRippleCell);

            _closeEnd = celebrates ? 0f : Positive(timings.PauseClose);
            _sweepEnd = celebrates ? 0f : _closeEnd + Positive(timings.LevelSweep);
            _blinkEnd = celebrates ? 0f : _sweepEnd + HeadBlinkDuration(timings);

            // 📖 En el final, el cartel espera a la más larga de las dos: la ola o la onda.
            Duration = celebrates
                ? _freezeEnd + Math.Max(_waveDuration, _rippleDuration)
                : _blinkEnd + Positive(timings.RevealFlash);

            _swapReported = false;
            _arpeggioPlayed = false;
            _foodPlayed = false;
            _ticksPlayed = 0;
            _skipped = false;
            _elapsed = 0.0;
            _shownTime = 0.0;

            // 📖 Aunque dure 0 sigue "en curso": falta informar sus eventos.
            IsPlaying = true;
            Evaluate(0.0);
        }

        private static float Positive(float value) => Math.Max(0f, value);

        // ---------------- sonido ----------------

        /// <summary>
        /// Lo que suena en el instante mostrado (tablas "Celebración" y "Barrido" de la spec). El de
        /// comer y el de abrir el cartel los reproduce el bootstrap, que sabe cuándo pasan.
        /// </summary>
        private MenuSound SoundAt(double now)
        {
            if (_skipped)
                return MenuSound.None;

            float t = (float)(now + TimeEpsilon);

            switch (Kind)
            {
                // 📖 La ola arranca con su arpegio. En el final suena el del final en su lugar: los
                //    dos juntos chocarían.
                case LevelTransitionKind.Celebrate:
                case LevelTransitionKind.Finale:
                    if (_arpeggioPlayed || t < _freezeEnd)
                        return MenuSound.None;

                    _arpeggioPlayed = true;
                    return Kind == LevelTransitionKind.Finale ? MenuSound.FinaleArpeggio : MenuSound.LevelCompleteArpeggio;

                case LevelTransitionKind.Sweep:
                    if (!_foodPlayed && t >= _blinkEnd)
                    {
                        _foodPlayed = true;
                        return MenuSound.LevelFirstFood;
                    }

                    // 📖 El tic del marco de la intro, cada FrameTickEvery diagonales (4). Si en un
                    //    salto del reloj pasan dos, suena uno: como las dos víboras de la intro.
                    int every = _timings.FrameTickEvery;
                    if (every <= 0 || Stage != LevelTransitionStage.Sweep)
                        return MenuSound.None;

                    int ticks = _sweepFront / every;
                    if (ticks <= _ticksPlayed)
                        return MenuSound.None;

                    _ticksPlayed = ticks;
                    return MenuSound.IntroFrameTick;

                default:
                    return MenuSound.None;
            }
        }

        /// <summary>Con 2 parpadeos de 80 ms son 160 ms: prendida, apagada, prendida, apagada.</summary>
        private static float HeadBlinkDuration(in MenuTimings timings)
            => Math.Max(0, timings.HeadAppearBlinks) * Positive(timings.HeadAppearBlink);

        /// <summary>Calcula lo que se ve en el instante <paramref name="time"/>.</summary>
        /// <returns>true si algo cambió respecto de lo que se veía.</returns>
        private bool Evaluate(double time)
        {
            LevelTransitionStage oldStage = Stage;
            int oldWave = _waveFront;
            int oldRipple = _rippleFront;
            int oldSweep = _sweepFront;
            bool oldCounter = CounterFlashing;
            float oldClosing = ClosingOpenness;
            bool oldHead = HeadVisible;
            bool oldBody = BodyVisible;
            IntroReveal oldFood = FoodReveal;

            float t = (float)(time + TimeEpsilon);
            Stage = StageAt(t);

            bool celebrates = Kind == LevelTransitionKind.Celebrate || Kind == LevelTransitionKind.Finale;
            bool sweeps = Kind == LevelTransitionKind.Sweep;

            _waveFront = celebrates ? FrontAt(t - _freezeEnd, _waveDuration, _segments) : 0;
            _rippleFront = Kind == LevelTransitionKind.Finale ? FrontAt(t - _freezeEnd, _rippleDuration, _rippleRings) : 0;
            _sweepFront = sweeps ? FrontAt(t - _closeEnd, _sweepEnd - _closeEnd, _sweepDiagonals) : 0;

            CounterFlashing = celebrates && t < _timings.RevealFlash;

            // 📖 El panel se cierra con la misma forma con la que se abre, al revés.
            ClosingOpenness = Stage == LevelTransitionStage.PanelClose ? 1f - t / _closeEnd : 0f;

            HeadVisible = !sweeps || HeadVisibleWhileSweeping(t);
            BodyVisible = !sweeps || Stage == LevelTransitionStage.FoodFlash || Stage == LevelTransitionStage.Done;
            FoodReveal = !sweeps || Stage == LevelTransitionStage.Done
                ? IntroReveal.Shown
                : Stage == LevelTransitionStage.FoodFlash ? IntroReveal.Flashing : IntroReveal.Hidden;

            return Stage != oldStage || _waveFront != oldWave || _rippleFront != oldRipple || _sweepFront != oldSweep
                || CounterFlashing != oldCounter || ClosingOpenness != oldClosing || HeadVisible != oldHead
                || BodyVisible != oldBody || FoodReveal != oldFood;
        }

        private LevelTransitionStage StageAt(float t)
        {
            switch (Kind)
            {
                case LevelTransitionKind.Sweep:
                    if (t < _closeEnd)
                        return LevelTransitionStage.PanelClose;
                    if (t < _sweepEnd)
                        return LevelTransitionStage.Sweep;
                    if (t < _blinkEnd)
                        return LevelTransitionStage.HeadBlink;

                    return t < Duration ? LevelTransitionStage.FoodFlash : LevelTransitionStage.Done;

                case LevelTransitionKind.Celebrate:
                case LevelTransitionKind.Finale:
                    if (t < _freezeEnd)
                        return LevelTransitionStage.Freeze;

                    return t < Duration ? LevelTransitionStage.Wave : LevelTransitionStage.Done;

                default:
                    return LevelTransitionStage.Done;
            }
        }

        /// <summary>
        /// Hasta dónde llegó un frente (sin incluirlo) que recorre <paramref name="count"/> lugares
        /// en <paramref name="duration"/>. Antes de empezar, 0.
        /// </summary>
        private int FrontAt(float since, float duration, int count)
        {
            if (since < 0f)
                return 0;

            // 📖 Como el piso de la intro: el frente llega hasta el último lugar más su grosor,
            //    así al terminar ya no queda nada en magenta. Duración 0 = de una.
            float progress = duration > 0f ? Math.Clamp(since / duration, 0f, 1f) : 1f;
            return (int)Math.Ceiling(progress * (count + _thickness));
        }

        private bool HeadVisibleWhileSweeping(float t)
        {
            switch (Stage)
            {
                case LevelTransitionStage.PanelClose:
                case LevelTransitionStage.Sweep:
                    return false;

                // 📖 Cada parpadeo, mitad prendida y mitad apagada: con 80 ms y el reloj de 40,
                //    se ve prendida un salto y apagada el siguiente.
                case LevelTransitionStage.HeadBlink:
                    float half = _timings.HeadAppearBlink / 2f;
                    return (int)((t - _sweepEnd) / half) % 2 == 0;

                default:
                    return true;
            }
        }
    }
}
