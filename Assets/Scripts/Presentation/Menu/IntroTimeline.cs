using System;

namespace Vibora.Presentation
{
    /// <summary>Las etapas de la intro completa, en orden (tabla "Intro" de la spec de menús).</summary>
    public enum IntroStage : byte
    {
        /// <summary>Pantalla negra: margen para que la ventana y la fuente se acomoden.</summary>
        Black,

        /// <summary>Una '@' parpadea en la esquina de arriba a la izquierda.</summary>
        Anticipation,

        /// <summary>E1: dos víboras constructoras dejan el marco detrás.</summary>
        Frame,

        /// <summary>P1: las cabezas se juntaron abajo a la derecha y ese '#' destella.</summary>
        FrameClose,

        /// <summary>E2: un barrido diagonal pinta el piso.</summary>
        Floor,

        /// <summary>Terminó: se ve el menú.</summary>
        Done,
    }

    /// <summary>Qué muestra la intro en una celda del cuadro.</summary>
    /// <remarks>📖 El orden importa: si dos víboras pasan por la misma celda, gana el valor más alto.</remarks>
    public enum IntroCell : byte
    {
        /// <summary>Negro: todavía no se construyó nada ahí.</summary>
        Blank,

        Floor,

        /// <summary>El frente del barrido del piso: '.' magenta.</summary>
        FloorFront,

        Wall,

        /// <summary>El '#' donde se juntaron las dos víboras, magenta un instante.</summary>
        WallFlash,

        BuilderBody,

        BuilderHead,
    }

    /// <summary>La intro vista por quien solo la dibuja.</summary>
    public interface IIntroView
    {
        IntroStage Stage { get; }

        /// <summary>Qué se ve en la celda (x, y) del cuadro, en celdas del tablero (marco incluido).</summary>
        IntroCell CellAt(int x, int y);
    }

    /// <summary>
    /// La intro completa como función del tiempo transcurrido: negro, '@' que parpadea en la
    /// esquina, dos víboras que construyen el marco y un barrido que pinta el piso.
    /// </summary>
    /// <remarks>
    /// 📖 Tarea 16 de la spec. Lo que sigue (panel, título, víbora que come y revelado) llega
    /// en la tarea 17; hasta entonces, al terminar el piso el menú aparece armado.
    /// C# puro, como <see cref="PanelTransition"/>: se testea pasándole tiempos.
    /// El reloj avanza a saltos de <see cref="FrameStep"/> (25 por segundo, "Rendimiento" en
    /// la spec): cada redibujo cuesta un SetText de ~10 KB, y la intro no necesita 60.
    /// Por eso <see cref="Advance"/> devuelve true solo cuando cambia algo que se ve.
    /// 🔴GC No crea nada después del constructor.
    /// </remarks>
    public sealed class IntroTimeline : IIntroView
    {
        /// <summary>El reloj de la intro avanza de a 40 ms: como mucho 25 redibujos por segundo.</summary>
        public const float FrameStep = 0.04f;

        // 📖 Los tiempos vienen de milisegundos en float (0.2f es 0.200000003). Sin este margen,
        //    el salto de 0.2 s caería una milésima antes de que termine el negro y se perdería
        //    un cuadro entero. Una décima de milisegundo no se ve.
        private const double TimeEpsilon = 0.0001;

        private readonly MenuTimings _timings;
        private readonly int _columns;
        private readonly int _rows;

        // 📖 A: fila de arriba hacia la derecha y baja por el lado derecho. B: baja por la
        //    izquierda y recorre la fila de abajo. Las dos salen de la esquina (0, 0), donde
        //    parpadeaba la '@', y se juntan abajo a la derecha.
        private readonly BuilderPath _pathA;
        private readonly BuilderPath _pathB;

        // 📖 Cuándo empieza cada etapa, en segundos desde Start.
        private readonly float _frameStart;
        private readonly float _closeStart;
        private readonly float _floorStart;

        private readonly int _floorDiagonals;
        private readonly int _floorThickness;

        private double _elapsed;
        private int _shownStep;

        // 📖 Lo que se ve en el instante mostrado. Se calcula una vez por salto del reloj
        //    (no una vez por celda) y CellAt solo compara números.
        private bool _cornerOn;
        private int _headA;
        private int _headB;
        private bool _flashOn;
        private int _floorFront;

        /// <param name="columns">Ancho del cuadro en celdas del tablero, marco incluido (42 en el de 84×27).</param>
        /// <param name="rows">Alto del cuadro, marco incluido (27).</param>
        public IntroTimeline(MenuTimings timings, int columns, int rows)
        {
            if (columns <= 0 || rows <= 0)
                throw new ArgumentOutOfRangeException(nameof(columns), "El cuadro tiene que tener tamaño positivo.");

            _timings = timings;
            _columns = columns;
            _rows = rows;

            // 📖 Con el cuadro de 42×27: A recorre 41 + 26 = 67 celdas y B 26 + 40 = 66, como
            //    dice la spec. La esquina (0, 0) es de las dos y no cuenta.
            _pathA = new BuilderPath(Math.Max(0, columns - 1), Math.Max(0, rows - 1), timings);
            _pathB = new BuilderPath(Math.Max(0, rows - 1), Math.Max(0, columns - 2), timings);

            _frameStart = timings.Black + AnticipationDuration(timings);
            _closeStart = _frameStart + Math.Max(_pathA.Duration, _pathB.Duration);
            _floorStart = _closeStart + Math.Max(0f, timings.Pause1);
            Duration = _floorStart + Math.Max(0f, timings.FloorSweep);

            // 📖 El piso se barre en diagonales: la celda (x, y) del interior está en la
            //    diagonal x + y. Con el interior de 40×25 son 64 diagonales.
            _floorDiagonals = Math.Max(0, (columns - 2) + (rows - 2) - 1);
            _floorThickness = Math.Max(1, timings.FloorSweepThickness);
        }

        /// <summary>Cuánto dura la intro entera, en segundos. 0 = no hay intro (los tiempos están apagados).</summary>
        public float Duration { get; }

        public bool IsPlaying { get; private set; }

        public IntroStage Stage { get; private set; } = IntroStage.Done;

        /// <summary>El instante que se está mostrando: el tiempo real redondeado hacia abajo a un salto del reloj.</summary>
        public float ShownTime => _shownStep * FrameStep;

        /// <summary>Empieza desde el negro. Si la intro dura 0, ni empieza.</summary>
        public void Start()
        {
            _elapsed = 0.0;
            _shownStep = 0;
            IsPlaying = Duration > 0f;
            Evaluate(IsPlaying ? 0.0 : Duration);
        }

        /// <summary>Corta la intro donde esté (se cerró el menú).</summary>
        public void Stop() => IsPlaying = false;

        /// <summary>Salta al final: todo construido.</summary>
        public void Skip()
        {
            IsPlaying = false;
            Evaluate(Duration);
        }

        /// <summary>Le pasa el tiempo a la intro.</summary>
        /// <param name="deltaTime">Segundos de este cuadro.</param>
        /// <param name="sound">Lo que tiene que sonar: el tic del marco o el cierre.</param>
        /// <returns>true solo si cambió algo que se ve (como mucho 25 veces por segundo).</returns>
        public bool Advance(float deltaTime, out MenuSound sound)
        {
            sound = MenuSound.None;

            if (!IsPlaying)
                return false;

            _elapsed += Math.Max(0f, deltaTime);

            // 📖 El margen es para que 5 saltos de 0.04f sumados en double (0.19999999...)
            //    cuenten como 5 y no como 4.
            int step = (int)Math.Floor(_elapsed / FrameStep + 0.001);

            if (step == _shownStep)
                return false;

            double previous = _shownStep * (double)FrameStep;
            double now = step * (double)FrameStep;
            _shownStep = step;

            sound = SoundBetween(previous, now);

            if (now + TimeEpsilon >= Duration)
            {
                IsPlaying = false;
                Evaluate(Duration);
                return true;
            }

            return Evaluate(now);
        }

        public IntroCell CellAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= _columns || y >= _rows)
                return IntroCell.Blank;

            bool border = x == 0 || y == 0 || x == _columns - 1 || y == _rows - 1;

            switch (Stage)
            {
                case IntroStage.Black:
                    return IntroCell.Blank;

                case IntroStage.Anticipation:
                    return x == 0 && y == 0 && _cornerOn ? IntroCell.BuilderHead : IntroCell.Blank;

                case IntroStage.Frame:
                    if (!border)
                        return IntroCell.Blank;

                    IntroCell a = BuilderCell(IndexOnA(x, y), _headA);
                    IntroCell b = BuilderCell(IndexOnB(x, y), _headB);
                    return a > b ? a : b;

                case IntroStage.FrameClose:
                    if (!border)
                        return IntroCell.Blank;

                    return _flashOn && x == _columns - 1 && y == _rows - 1 ? IntroCell.WallFlash : IntroCell.Wall;

                case IntroStage.Floor:
                    return border ? IntroCell.Wall : FloorCell(x, y);

                default:
                    return border ? IntroCell.Wall : IntroCell.Floor;
            }
        }

        // ---------------- tiempo ----------------

        /// <summary>"Prendida, apagada, prendida": con 2 parpadeos de 80 ms son 240 ms.</summary>
        private static float AnticipationDuration(in MenuTimings timings)
        {
            if (timings.AnticipationBlinks <= 0 || timings.AnticipationBlink <= 0f)
                return 0f;

            return (2 * timings.AnticipationBlinks - 1) * timings.AnticipationBlink;
        }

        /// <summary>Calcula lo que se ve en el instante <paramref name="time"/>.</summary>
        /// <returns>true si algo cambió respecto de lo que se veía.</returns>
        private bool Evaluate(double time)
        {
            IntroStage oldStage = Stage;
            bool oldCorner = _cornerOn;
            int oldA = _headA;
            int oldB = _headB;
            bool oldFlash = _flashOn;
            int oldFront = _floorFront;

            float t = (float)(time + TimeEpsilon);
            Stage = StageAt(t);

            _cornerOn = Stage == IntroStage.Anticipation
                && (int)((t - _timings.Black) / _timings.AnticipationBlink) % 2 == 0;

            float building = Math.Clamp(t - _frameStart, 0f, _closeStart - _frameStart);
            _headA = _pathA.HeadAt(building);
            _headB = _pathB.HeadAt(building);

            _flashOn = Stage == IntroStage.FrameClose && t - _closeStart < _timings.FrameCloseFlash;
            _floorFront = Stage == IntroStage.Floor ? FloorFrontAt(t - _floorStart) : 0;

            return Stage != oldStage || _cornerOn != oldCorner || _headA != oldA || _headB != oldB
                || _flashOn != oldFlash || _floorFront != oldFront;
        }

        private IntroStage StageAt(float t)
        {
            if (t < _timings.Black)
                return IntroStage.Black;
            if (t < _frameStart)
                return IntroStage.Anticipation;
            if (t < _closeStart)
                return IntroStage.Frame;
            if (t < _floorStart)
                return IntroStage.FrameClose;
            if (t < Duration)
                return IntroStage.Floor;

            return IntroStage.Done;
        }

        /// <summary>Hasta qué diagonal llegó el barrido (sin incluirla).</summary>
        private int FloorFrontAt(float t)
        {
            // 📖 El frente llega hasta la última diagonal más su grosor: así, al terminar, ya
            //    no queda ninguna en magenta y el piso es todo del color normal.
            float progress = Math.Clamp(t / _timings.FloorSweep, 0f, 1f);
            return (int)Math.Ceiling(progress * (_floorDiagonals + _floorThickness));
        }

        // ---------------- sonido ----------------

        /// <summary>Lo que suena al pasar de un instante al otro. El cierre del marco le gana al tic.</summary>
        private MenuSound SoundBetween(double previous, double now)
        {
            double close = _closeStart - TimeEpsilon;

            if (previous < close && now >= close && _closeStart > _frameStart)
                return MenuSound.IntroFrameClose;

            int every = _timings.FrameTickEvery;

            if (every <= 0)
                return MenuSound.None;

            // 📖 El tic cuenta las celdas de la víbora más adelantada, cada 4: suenan las dos
            //    juntas como una sola, y no al doble de ritmo.
            int before = BuiltCells(previous) / every;
            int after = BuiltCells(now) / every;

            return after > before ? MenuSound.IntroFrameTick : MenuSound.None;
        }

        private int BuiltCells(double time)
        {
            float building = Math.Clamp((float)(time + TimeEpsilon) - _frameStart, 0f, _closeStart - _frameStart);
            return Math.Max(_pathA.HeadAt(building), _pathB.HeadAt(building));
        }

        // ---------------- celdas ----------------

        /// <summary>Posición de la celda en el recorrido de A (0 = la esquina), o -1 si no es suyo.</summary>
        private int IndexOnA(int x, int y)
        {
            if (y == 0)
                return x;

            if (x == _columns - 1)
                return (_columns - 1) + y;

            return -1;
        }

        /// <summary>Posición de la celda en el recorrido de B (0 = la esquina), o -1 si no es suyo.</summary>
        private int IndexOnB(int x, int y)
        {
            if (x == 0)
                return y;

            // 📖 La última celda de la fila de abajo es de A: ahí se juntan.
            if (y == _rows - 1 && x < _columns - 1)
                return (_rows - 1) + x;

            return -1;
        }

        /// <summary>La cabeza, el cuerpo que la sigue, el marco que dejó detrás o nada todavía.</summary>
        private IntroCell BuilderCell(int index, int head)
        {
            if (index < 0 || index > head)
                return IntroCell.Blank;

            if (index == head)
                return IntroCell.BuilderHead;

            int length = Math.Max(1, _timings.BuilderLength);
            return index > head - length ? IntroCell.BuilderBody : IntroCell.Wall;
        }

        private IntroCell FloorCell(int x, int y)
        {
            int diagonal = (x - 1) + (y - 1);

            if (diagonal < _floorFront - _floorThickness)
                return IntroCell.Floor;

            return diagonal < _floorFront ? IntroCell.FloorFront : IntroCell.Blank;
        }

        /// <summary>
        /// El recorrido de una víbora constructora: dos tramos con una esquina en el medio.
        /// En cada tramo arranca lenta y acelera (ease-in), y en la esquina se frena.
        /// </summary>
        private readonly struct BuilderPath
        {
            private readonly int _first;
            private readonly int _second;
            private readonly float _firstDuration;
            private readonly float _secondDuration;
            private readonly float _brake;
            private readonly float _easeStart;
            private readonly float _easeEnd;

            public BuilderPath(int first, int second, in MenuTimings timings)
            {
                _first = first;
                _second = second;
                _easeStart = timings.BuilderEaseStart;
                _easeEnd = timings.BuilderEaseEnd;

                // 📖 La velocidad sube en línea recta del inicio al final del tramo, así que la
                //    media es el promedio de los dos multiplicadores: con 0,6 y 1,4, la media
                //    es justo la velocidad del config. Velocidad 0 = marco instantáneo.
                float meanSpeed = timings.BuilderSpeed * (_easeStart + _easeEnd) / 2f;

                _firstDuration = meanSpeed > 0f ? first / meanSpeed : 0f;
                _secondDuration = meanSpeed > 0f ? second / meanSpeed : 0f;

                // 📖 Solo hay freno si hay esquina (los dos tramos existen).
                _brake = first > 0 && second > 0 ? Math.Max(0f, timings.CornerBrake) : 0f;
            }

            public float Duration => _firstDuration + _brake + _secondDuration;

            /// <summary>Por qué celda del recorrido va la cabeza (0 = la esquina de salida).</summary>
            public int HeadAt(float t)
            {
                float distance;

                if (t < _firstDuration)
                    distance = LegDistance(t, _firstDuration, _first);
                else if (t < _firstDuration + _brake)
                    distance = _first;
                else
                    distance = _first + LegDistance(t - _firstDuration - _brake, _secondDuration, _second);

                return Math.Clamp((int)Math.Floor(distance), 0, _first + _second);
            }

            /// <summary>Distancia recorrida en un tramo con la velocidad subiendo en línea recta.</summary>
            private float LegDistance(float t, float duration, int length)
            {
                if (duration <= 0f || t >= duration)
                    return length;

                if (t <= 0f)
                    return 0f;

                // 📖 Con la velocidad v(u) = a + (b - a)·u, la distancia es la integral:
                //    a·u + (b - a)·u²/2. Se divide por la media (a + b)/2 para que al final
                //    del tramo (u = 1) dé justo el largo.
                float u = t / duration;
                float a = _easeStart;
                float b = _easeEnd;

                return length * (a * u + (b - a) * u * u / 2f) / ((a + b) / 2f);
            }
        }
    }
}
