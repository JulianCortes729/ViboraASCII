using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>Qué intro se reproduce al abrir el menú principal.</summary>
    public enum IntroKind : byte
    {
        /// <summary>El menú aparece armado.</summary>
        None,

        /// <summary>La completa (~4 s): solo al abrir el juego.</summary>
        Full,

        /// <summary>La corta (600 ms): al volver desde la pausa o el fin de partida.</summary>
        Short,
    }

    /// <summary>Las etapas de la intro, en orden (tabla "Intro" de la spec de menús).</summary>
    /// <remarks>
    /// 📖 La completa va de <see cref="Black"/> a <see cref="Done"/>. La corta usa
    /// <see cref="PanelClose"/>, <see cref="Floor"/>, <see cref="Panel"/>, <see cref="Reveal"/> y
    /// <see cref="Done"/>: el mismo orden, así que "más adelante" significa lo mismo en las dos.
    /// </remarks>
    public enum IntroStage : byte
    {
        /// <summary>Corta: el panel que estaba abierto se cierra sobre la partida.</summary>
        PanelClose,

        /// <summary>Pantalla negra: margen para que la ventana y la fuente se acomoden.</summary>
        Black,

        /// <summary>Una '@' parpadea en la esquina de arriba a la izquierda.</summary>
        Anticipation,

        /// <summary>E1: dos víboras constructoras dejan el marco detrás.</summary>
        Frame,

        /// <summary>P1: las cabezas se juntaron abajo a la derecha y ese '#' destella.</summary>
        FrameClose,

        /// <summary>E2: un barrido diagonal pinta el piso (en la corta, borra la partida).</summary>
        Floor,

        /// <summary>P2: pausa.</summary>
        FloorPause,

        /// <summary>E3: una línea de '#' crece en el centro y se parte en el panel.</summary>
        Panel,

        /// <summary>P3: pausa.</summary>
        PanelPause,

        /// <summary>E4: el título se tipea letra por letra, con interferencia.</summary>
        Title,

        /// <summary>P4: respiro, con el glitch del título.</summary>
        TitleBreath,

        /// <summary>E5: la víbora del título sale de la pared hacia la manzana.</summary>
        TitleSnake,

        /// <summary>E6: se comió la manzana y el rayo revela los ítems, el cursor, el HUD y la ayuda.</summary>
        Reveal,

        /// <summary>Terminó: el menú está completo.</summary>
        Done,
    }

    /// <summary>Qué muestra la intro en una celda del fondo (marco y piso).</summary>
    /// <remarks>📖 El orden importa: si dos víboras pasan por la misma celda, gana el valor más alto.</remarks>
    public enum IntroCell : byte
    {
        /// <summary>Negro: todavía no se construyó nada ahí.</summary>
        Blank,

        /// <summary>Intro corta: se ve la partida de detrás, tal como la dibujó el tablero.</summary>
        Game,

        Floor,

        /// <summary>El frente del barrido del piso: '.' magenta.</summary>
        FloorFront,

        Wall,

        /// <summary>El '#' donde se juntaron las dos víboras, magenta un instante.</summary>
        WallFlash,

        BuilderBody,

        BuilderHead,
    }

    /// <summary>Lo que el rayo de comer va revelando, en orden (E6).</summary>
    public enum IntroPart : byte
    {
        /// <summary>JUGAR.</summary>
        Item1,

        /// <summary>OPCIONES.</summary>
        Item2,

        /// <summary>SALIR.</summary>
        Item3,

        /// <summary>El cursor-víbora entra en JUGAR: desde acá el menú responde.</summary>
        Cursor,

        /// <summary>"NIVEL n/8" (o "JUEGO COMPLETO") sobre el marco de arriba.</summary>
        Hud,

        /// <summary>La ayuda de controles sobre el marco de abajo.</summary>
        Help,
    }

    /// <summary>Cómo se ve una parte del menú durante el revelado.</summary>
    public enum IntroReveal : byte
    {
        Hidden,

        /// <summary>Recién aparecida: se ve magenta un instante.</summary>
        Flashing,

        Shown,
    }

    /// <summary>La intro vista por quien solo la dibuja.</summary>
    public interface IIntroView
    {
        IntroStage Stage { get; }

        /// <summary>Qué se ve en la celda (x, y) del fondo, en celdas del tablero (marco incluido).</summary>
        IntroCell CellAt(int x, int y);

        /// <summary>Cuánto se abrió el panel, como <see cref="PanelTransition.Openness"/>: 0 = todavía no hay panel.</summary>
        float PanelOpenness { get; }

        /// <summary>Cuántos caracteres del título se ven (cuenta también los espacios entre letras).</summary>
        int TitleLength { get; }

        /// <summary>
        /// La interferencia: el glifo de la partida que se ve en magenta en la posición
        /// <see cref="TitleLength"/>, antes de que aparezca esa letra. <see cref="CellKind.Empty"/> = ninguna.
        /// </summary>
        CellKind TitleNoise { get; }

        /// <summary>Cuántas columnas se corre el título a la derecha (el glitch). 0 casi siempre.</summary>
        int TitleShift { get; }

        /// <summary>Columna de la cabeza de la víbora del título, o -1 si todavía no salió de la pared.</summary>
        int TitleSnakeHead { get; }

        /// <summary>La manzana que se come la víbora del título.</summary>
        bool AppleVisible { get; }

        IntroReveal RevealOf(IntroPart part);

        /// <summary>Detrás de la intro se ve la partida: la corta, hasta que el barrido la borra.</summary>
        bool ShowsBoard { get; }

        /// <summary>Intro corta: el panel que estaba abierto y se cierra al empezar. None = ninguno.</summary>
        MenuScreen ClosingScreen { get; }

        /// <summary>Cuánto le falta cerrarse a <see cref="ClosingScreen"/>: 1 = abierto, 0 = ya no se ve.</summary>
        float ClosingOpenness { get; }
    }

    /// <summary>
    /// La intro como función del tiempo transcurrido. La completa: negro, '@' que parpadea en
    /// la esquina, víboras que construyen el marco, barrido del piso, el panel que se abre, el
    /// título que se tipea con interferencia, la víbora del título que come y el revelado. La
    /// corta: el panel que había se cierra, un barrido borra la partida, el panel se abre y el
    /// menú aparece de una.
    /// </summary>
    /// <remarks>
    /// 📖 Tareas 16 (hasta el piso), 17 (desde el panel) y 18 (la corta) de la spec. Las dos son
    /// la misma máquina con otro calendario (<see cref="UseFull"/> y <see cref="UseShort"/>).
    /// C# puro, como <see cref="PanelTransition"/>: se testea pasándole tiempos.
    /// El reloj avanza a saltos de <see cref="FrameStep"/> (25 por segundo, "Rendimiento" en
    /// la spec): cada redibujo cuesta un SetText de ~10 KB, y la intro no necesita 60.
    /// Por eso <see cref="Advance"/> devuelve true solo cuando cambia algo que se ve.
    /// El rayo de comer no vive acá: lo dispara el <see cref="MenuDirector"/> cuando
    /// <see cref="JustAte"/> se prende, y sigue solo aunque la intro termine.
    /// 🔴GC No crea nada después del constructor.
    /// </remarks>
    public sealed class IntroTimeline : IIntroView
    {
        /// <summary>El reloj de la intro avanza de a 40 ms: como mucho 25 redibujos por segundo.</summary>
        public const float FrameStep = 0.04f;

        /// <summary>Cuánto se corre el título en el glitch: una celda (2 columnas).</summary>
        public const int GlitchShift = BoardLayer.CharsPerCell;

        // 📖 Los tiempos vienen de milisegundos en float (0.2f es 0.200000003). Sin este margen,
        //    el salto de 0.2 s caería una milésima antes de que termine el negro y se perdería
        //    un cuadro entero. Una décima de milisegundo no se ve.
        private const double TimeEpsilon = 0.0001;

        // 📖 La interferencia usa los glifos de la partida: marco, cuerpo, manzana, víbora
        //    muerta y cabeza ("# o 0 x @" en la spec). Nada que no exista ya en el juego.
        private static readonly CellKind[] NoiseKinds =
        {
            CellKind.Wall, CellKind.SnakeBody, CellKind.Food, CellKind.SnakeDead, CellKind.SnakeHead,
        };

        private static readonly int PartCount = Enum.GetValues(typeof(IntroPart)).Length;

        // 📖 La intro corta, como parte de su duración total (la tabla de la spec, sobre 600 ms).
        //    El MenuConfig ajusta solo el total; las proporciones son las de la spec.
        private const float ShortCloseEnd = 100f / 600f;
        private const float ShortSweepEnd = 300f / 600f;
        private const float ShortSplit = 350f / 600f;
        private const float ShortContent = 450f / 600f;
        private const float ShortItemStep = 30f / 600f;

        private readonly MenuTimings _timings;
        private readonly int _columns;
        private readonly int _rows;

        // 📖 A: fila de arriba hacia la derecha y baja por el lado derecho. B: baja por la
        //    izquierda y recorre la fila de abajo. Las dos salen de la esquina (0, 0), donde
        //    parpadeaba la '@', y se juntan abajo a la derecha.
        private readonly BuilderPath _pathA;
        private readonly BuilderPath _pathB;

        // 📖 El calendario de la intro que se reproduce: cuándo empieza cada etapa, en segundos
        //    desde que empezó. Lo arman UseFull y UseShort; en la corta, las etapas que no
        //    tiene duran 0.
        private bool _short;
        private float _panelCloseEnd;
        private float _frameStart;
        private float _closeStart;
        private float _floorStart;
        private float _floorEnd;
        private float _panelStart;
        private float _splitAt;
        private float _panelEnd;
        private float _titleStart;
        private float _titleEnd;
        private float _snakeStart;
        private float _eatAt;
        private float _revealFlash;

        private readonly int _floorDiagonals;
        private readonly int _floorThickness;

        // 📖 Dónde está cada letra en el título ("V I B O..." tiene espacios entre letras).
        private readonly int[] _letterIndexes;
        private readonly int _titleChars;

        // 📖 La víbora del título sale de la pared izquierda del panel y avanza de a una
        //    celda hasta su lugar: con el cuadro de 84, de la columna 28 a la 50 en 11 pasos.
        private readonly int _snakeStartColumn;
        private readonly int _snakeHeadColumn;
        private readonly int _snakeSteps;

        // 📖 Cuándo aparece cada parte después de comer, indexado por IntroPart.
        private readonly float[] _revealOffsets;

        private double _elapsed;
        private int _shownStep;

        // 📖 El instante mostrado (con el margen ya sumado) y lo que se ve en él. Se calcula
        //    una vez por salto del reloj (no una vez por celda) y las consultas solo comparan.
        private float _t;
        private bool _cornerOn;
        private int _headA;
        private int _headB;
        private bool _flashOn;
        private int _floorFront;
        private int _revealKey;

        /// <param name="columns">Ancho del cuadro en celdas del tablero, marco incluido (42 en el de 84×27).</param>
        /// <param name="rows">Alto del cuadro, marco incluido (27).</param>
        public IntroTimeline(MenuTimings timings, int columns, int rows)
            : this(timings, new MenuLayout(columns * BoardLayer.CharsPerCell, rows))
        {
        }

        /// <param name="layout">Las posiciones del menú: dónde termina la víbora del título y dónde está el panel.</param>
        public IntroTimeline(MenuTimings timings, MenuLayout layout)
        {
            if (layout == null)
                throw new ArgumentNullException(nameof(layout));

            _timings = timings;
            _columns = layout.Columns / BoardLayer.CharsPerCell;
            _rows = layout.Rows;

            if (_columns <= 0)
                throw new ArgumentOutOfRangeException(nameof(layout), "El cuadro tiene que tener al menos una celda de ancho.");

            // 📖 Con el cuadro de 42×27: A recorre 41 + 26 = 67 celdas y B 26 + 40 = 66, como
            //    dice la spec. La esquina (0, 0) es de las dos y no cuenta.
            _pathA = new BuilderPath(Math.Max(0, _columns - 1), Math.Max(0, _rows - 1), timings);
            _pathB = new BuilderPath(Math.Max(0, _rows - 1), Math.Max(0, _columns - 2), timings);

            // 📖 El piso se barre en diagonales: la celda (x, y) del interior está en la
            //    diagonal x + y. Con el interior de 40×25 son 64 diagonales.
            _floorDiagonals = Math.Max(0, (_columns - 2) + (_rows - 2) - 1);
            _floorThickness = Math.Max(1, timings.FloorSweepThickness);

            string title = MenuLayout.MainTitle;
            _titleChars = title.Length;
            _letterIndexes = LetterIndexes(title);

            _snakeHeadColumn = layout.TitleSnakeHeadColumn;
            _snakeStartColumn = layout.PanelLeftColumn + BoardLayer.CharsPerCell;
            _snakeSteps = Math.Max(0, (_snakeHeadColumn - _snakeStartColumn) / BoardLayer.CharsPerCell);

            _revealOffsets = new float[PartCount];
            UseFull();
        }

        /// <summary>
        /// Cuánto dura la intro, en segundos: la última que empezó (la completa, si todavía no
        /// empezó ninguna). 0 = no hay intro (los tiempos están apagados).
        /// </summary>
        public float Duration { get; private set; }

        public bool IsPlaying { get; private set; }

        public IntroStage Stage { get; private set; } = IntroStage.Done;

        /// <summary>El instante que se está mostrando: el tiempo real redondeado hacia abajo a un salto del reloj.</summary>
        public float ShownTime => _shownStep * FrameStep;

        /// <summary>
        /// Desde acá el menú responde y las teclas ya no saltean la intro. En la completa, cuando
        /// el cursor entra en JUGAR (falta que aparezcan el HUD y la ayuda); en la corta, cuando
        /// el panel terminó de abrirse (faltan los ítems de abajo y el cursor).
        /// </summary>
        public bool IsInteractive => _short
            ? Stage == IntroStage.Done || _t >= _panelEnd
            : RevealOf(IntroPart.Cursor) != IntroReveal.Hidden;

        /// <summary>En el último <see cref="Advance"/> la víbora del título se comió la manzana: sale el rayo.</summary>
        public bool JustAte { get; private set; }

        /// <summary>En el último <see cref="Advance"/> apareció el cursor: tiene que salir de la pared.</summary>
        public bool CursorJustEntered { get; private set; }

        /// <summary>Variante del sonido del último <see cref="Advance"/>: qué letra del título (0 a 9) para el blip.</summary>
        public int SoundVariant { get; private set; }

        /// <summary>Dónde nace el rayo de comer: la cabeza de la víbora del título, ya en su lugar.</summary>
        public int TitleSnakeHeadColumn => _snakeHeadColumn;

        public float PanelOpenness { get; private set; }

        public int TitleLength { get; private set; }

        public CellKind TitleNoise { get; private set; }

        public int TitleShift { get; private set; }

        public int TitleSnakeHead { get; private set; }

        public bool AppleVisible => Stage == IntroStage.TitleSnake;

        public bool ShowsBoard => _short && (Stage == IntroStage.PanelClose || Stage == IntroStage.Floor);

        public MenuScreen ClosingScreen { get; private set; }

        public float ClosingOpenness { get; private set; }

        /// <summary>La intro completa, desde el negro. Si dura 0, ni empieza.</summary>
        public void Start()
        {
            UseFull();
            Begin();
        }

        /// <summary>La intro corta. Si dura 0, ni empieza.</summary>
        /// <param name="closing">El panel que estaba abierto (el cartel de abandonar), o None si no había.</param>
        public void StartShort(MenuScreen closing)
        {
            UseShort(closing);
            Begin();
        }

        /// <summary>Corta la intro donde esté (se cerró el menú).</summary>
        public void Stop()
        {
            IsPlaying = false;
            JustAte = false;
            CursorJustEntered = false;
        }

        /// <summary>Salta al final: todo construido y revelado.</summary>
        public void Skip()
        {
            IsPlaying = false;
            JustAte = false;
            CursorJustEntered = false;
            Evaluate(Duration);
        }

        /// <summary>Le pasa el tiempo a la intro.</summary>
        /// <param name="deltaTime">Segundos de este cuadro.</param>
        /// <param name="sound">Lo que tiene que sonar (con <see cref="SoundVariant"/> para el blip de cada letra).</param>
        /// <returns>true solo si cambió algo que se ve (como mucho 25 veces por segundo).</returns>
        public bool Advance(float deltaTime, out MenuSound sound)
        {
            sound = MenuSound.None;
            JustAte = false;
            CursorJustEntered = false;
            SoundVariant = 0;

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

            sound = SoundBetween(At(previous), At(now));
            CursorJustEntered = Crossed(At(previous), At(now), _eatAt + _revealOffsets[(int)IntroPart.Cursor]);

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
                case IntroStage.PanelClose:
                    return border ? IntroCell.Wall : IntroCell.Game;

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

                // 📖 Del piso en adelante el fondo está completo: igual al del menú.
                default:
                    return border ? IntroCell.Wall : IntroCell.Floor;
            }
        }

        public IntroReveal RevealOf(IntroPart part)
        {
            if (Stage == IntroStage.Done || (int)part >= PartCount)
                return IntroReveal.Shown;

            float since = _t - _eatAt - _revealOffsets[(int)part];

            if (since < 0f)
                return IntroReveal.Hidden;

            return since < _revealFlash ? IntroReveal.Flashing : IntroReveal.Shown;
        }

        // ---------------- calendario ----------------

        /// <summary>La completa: cada etapa empieza donde termina la anterior. Un tiempo en 0 la saltea.</summary>
        private void UseFull()
        {
            MenuTimings timings = _timings;
            _short = false;
            ClosingScreen = MenuScreen.None;

            _revealOffsets[(int)IntroPart.Item1] = Positive(timings.RevealItem1);
            _revealOffsets[(int)IntroPart.Item2] = Positive(timings.RevealItem2);
            _revealOffsets[(int)IntroPart.Item3] = Positive(timings.RevealItem3);
            _revealOffsets[(int)IntroPart.Cursor] = Positive(timings.RevealCursor);
            _revealOffsets[(int)IntroPart.Hud] = Positive(timings.RevealHud);
            _revealOffsets[(int)IntroPart.Help] = Positive(timings.RevealHelp);
            _revealFlash = Positive(timings.RevealFlash);

            _panelCloseEnd = 0f;
            _frameStart = Positive(timings.Black) + AnticipationDuration(timings);
            _closeStart = _frameStart + Math.Max(_pathA.Duration, _pathB.Duration);
            _floorStart = _closeStart + Positive(timings.Pause1);
            _floorEnd = _floorStart + Positive(timings.FloorSweep);
            _panelStart = _floorEnd + Positive(timings.Pause2);
            _splitAt = _panelStart + Positive(timings.PanelLine);
            _panelEnd = _splitAt + Positive(timings.PanelOpen);
            _titleStart = _panelEnd + Positive(timings.Pause3);
            _titleEnd = _titleStart + _letterIndexes.Length * Positive(timings.TitleLetter);
            _snakeStart = _titleEnd + Positive(timings.Pause4);
            _eatAt = _snakeStart + _snakeSteps * Positive(timings.TitleSnakeStep);

            // 📖 La intro termina cuando se apagó el destello de lo último que se revela (la
            //    ayuda). El rayo sigue solo después: es decoración y no retiene nada.
            float lastReveal = 0f;
            for (int i = 0; i < PartCount; i++)
                lastReveal = Math.Max(lastReveal, _revealOffsets[i] + _revealFlash);

            Duration = _eatAt + lastReveal;
        }

        /// <summary>
        /// La corta (tabla "Corta" de la spec, sobre 600 ms): 0-100 se cierra el panel que había,
        /// 100-300 el barrido borra la partida, 300-450 se abre el panel (50 de línea y 100 de
        /// apertura) y a los 450 aparecen el título y la víbora del título, con los ítems de a
        /// uno cada 30 ms y el cursor a los 540.
        /// </summary>
        private void UseShort(MenuScreen closing)
        {
            float total = Positive(_timings.ShortIntro);
            _short = true;
            ClosingScreen = closing;

            _panelCloseEnd = total * ShortCloseEnd;

            // 📖 Del marco no hay nada que construir: ya está.
            _frameStart = 0f;
            _closeStart = 0f;

            _floorStart = _panelCloseEnd;
            _floorEnd = total * ShortSweepEnd;
            _panelStart = _floorEnd;
            _splitAt = total * ShortSplit;
            _panelEnd = total * ShortContent;

            // 📖 El título y la víbora del título aparecen de una: sus etapas duran 0, sin
            //    interferencia, sin glitch y sin manzana.
            _titleStart = _panelEnd;
            _titleEnd = _panelEnd;
            _snakeStart = _panelEnd;
            _eatAt = _panelEnd;

            float step = total * ShortItemStep;
            _revealOffsets[(int)IntroPart.Item1] = 0f;
            _revealOffsets[(int)IntroPart.Item2] = step;
            _revealOffsets[(int)IntroPart.Item3] = 2f * step;
            _revealOffsets[(int)IntroPart.Cursor] = 3f * step;

            // 📖 El HUD pasa a "NIVEL n/8" en el primer cuadro; la ayuda aparece cuando el menú
            //    empieza a responder, que es cuando sirve. Sin rayo que revele, nada destella.
            _revealOffsets[(int)IntroPart.Hud] = -_eatAt;
            _revealOffsets[(int)IntroPart.Help] = 0f;
            _revealFlash = 0f;

            Duration = total;
        }

        private void Begin()
        {
            _elapsed = 0.0;
            _shownStep = 0;
            JustAte = false;
            CursorJustEntered = false;
            SoundVariant = 0;
            IsPlaying = Duration > 0f;
            Evaluate(IsPlaying ? 0.0 : Duration);
        }

        // ---------------- tiempo ----------------

        private static float Positive(float value) => Math.Max(0f, value);

        /// <summary>Un instante del reloj, con el margen para que los bordes caigan del lado de adentro.</summary>
        private static float At(double time) => (float)(time + TimeEpsilon);

        /// <summary>"Prendida, apagada, prendida": con 2 parpadeos de 80 ms son 240 ms.</summary>
        private static float AnticipationDuration(in MenuTimings timings)
        {
            if (timings.AnticipationBlinks <= 0 || timings.AnticipationBlink <= 0f)
                return 0f;

            return (2 * timings.AnticipationBlinks - 1) * timings.AnticipationBlink;
        }

        private static int[] LetterIndexes(string title)
        {
            int count = 0;
            for (int i = 0; i < title.Length; i++)
                count += title[i] != ' ' ? 1 : 0;

            var indexes = new int[count];
            int next = 0;
            for (int i = 0; i < title.Length; i++)
            {
                if (title[i] != ' ')
                    indexes[next++] = i;
            }

            return indexes;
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
            float oldOpenness = PanelOpenness;
            float oldClosing = ClosingOpenness;
            int oldTitle = TitleLength;
            CellKind oldNoise = TitleNoise;
            int oldShift = TitleShift;
            int oldSnake = TitleSnakeHead;
            int oldReveal = _revealKey;

            float t = At(time);
            _t = t;
            Stage = StageAt(t);

            _cornerOn = Stage == IntroStage.Anticipation
                && (int)((t - _timings.Black) / _timings.AnticipationBlink) % 2 == 0;

            float building = Math.Clamp(t - _frameStart, 0f, _closeStart - _frameStart);
            _headA = _pathA.HeadAt(building);
            _headB = _pathB.HeadAt(building);

            _flashOn = Stage == IntroStage.FrameClose && t - _closeStart < _timings.FrameCloseFlash;
            _floorFront = Stage == IntroStage.Floor ? FloorFrontAt(t - _floorStart) : 0;

            // 📖 El panel que había se cierra con la misma forma con la que se abre, al revés.
            ClosingOpenness = Stage == IntroStage.PanelClose ? 1f - t / _panelCloseEnd : 0f;
            PanelOpenness = PanelOpennessAt(t);
            EvaluateTitle(t);
            TitleShift = IsGlitching(t) ? GlitchShift : 0;
            TitleSnakeHead = SnakeHeadAt(t);
            _revealKey = RevealKey();

            return Stage != oldStage || _cornerOn != oldCorner || _headA != oldA || _headB != oldB
                || _flashOn != oldFlash || _floorFront != oldFront || ClosingOpenness != oldClosing
                || PanelOpenness != oldOpenness || TitleLength != oldTitle || TitleNoise != oldNoise
                || TitleShift != oldShift || TitleSnakeHead != oldSnake || _revealKey != oldReveal;
        }

        private IntroStage StageAt(float t)
        {
            if (_short)
            {
                if (t < _panelCloseEnd)
                    return IntroStage.PanelClose;
                if (t < _floorEnd)
                    return IntroStage.Floor;
                if (t < _panelEnd)
                    return IntroStage.Panel;

                return t < Duration ? IntroStage.Reveal : IntroStage.Done;
            }

            if (t < _timings.Black)
                return IntroStage.Black;
            if (t < _frameStart)
                return IntroStage.Anticipation;
            if (t < _closeStart)
                return IntroStage.Frame;
            if (t < _floorStart)
                return IntroStage.FrameClose;
            if (t < _floorEnd)
                return IntroStage.Floor;
            if (t < _panelStart)
                return IntroStage.FloorPause;
            if (t < _panelEnd)
                return IntroStage.Panel;
            if (t < _titleStart)
                return IntroStage.PanelPause;
            if (t < _titleEnd)
                return IntroStage.Title;
            if (t < _snakeStart)
                return IntroStage.TitleBreath;
            if (t < _eatAt)
                return IntroStage.TitleSnake;
            if (t < Duration)
                return IntroStage.Reveal;

            return IntroStage.Done;
        }

        /// <summary>Hasta qué diagonal llegó el barrido (sin incluirla).</summary>
        private int FloorFrontAt(float t)
        {
            // 📖 El frente llega hasta la última diagonal más su grosor: así, al terminar, ya
            //    no queda ninguna en magenta y el piso es todo del color normal.
            float progress = Math.Clamp(t / (_floorEnd - _floorStart), 0f, 1f);
            return (int)Math.Ceiling(progress * (_floorDiagonals + _floorThickness));
        }

        /// <summary>
        /// El panel con la misma forma que la pausa (<see cref="MenuLayout.PanelFrameAt"/>):
        /// el primer tercio de la apertura es la línea creciendo, el resto los bordes separándose.
        /// Acá cada parte dura lo suyo (150 y 200 ms), así que se reparte el tiempo en esos tramos.
        /// </summary>
        private float PanelOpennessAt(float t)
        {
            if (t < _panelStart)
                return 0f;

            if (t >= _panelEnd)
                return 1f;

            float line = MenuLayout.OpenLinePart;

            if (t < _splitAt)
                return (t - _panelStart) / (_splitAt - _panelStart) * line;

            return line + (t - _splitAt) / (_panelEnd - _splitAt) * (1f - line);
        }

        /// <summary>
        /// Una letra cada 60 ms. En los primeros 40 ms de cada una se ve un glifo de
        /// interferencia en su lugar (2 de 20 ms; con el reloj de 40 ms se llega a ver uno).
        /// </summary>
        private void EvaluateTitle(float t)
        {
            TitleNoise = CellKind.Empty;

            if (t < _titleStart)
            {
                TitleLength = 0;
                return;
            }

            if (t >= _titleEnd)
            {
                TitleLength = _titleChars;
                return;
            }

            float letterTime = _timings.TitleLetter;
            int letter = Math.Min(_letterIndexes.Length - 1, (int)((t - _titleStart) / letterTime));
            float into = t - _titleStart - letter * letterTime;
            float noiseTime = Math.Min(letterTime, Math.Max(0, _timings.NoiseGlyphsPerLetter) * Positive(_timings.NoiseGlyph));

            if (into >= noiseTime)
            {
                TitleLength = _letterIndexes[letter] + 1;
                return;
            }

            TitleLength = _letterIndexes[letter];

            // 📖 Qué glifo sale depende de la letra y de cuál de sus glifos de interferencia es:
            //    redibujar el mismo instante da lo mismo, pero cada letra tiene los suyos.
            int glyph = (int)(into / _timings.NoiseGlyph);
            TitleNoise = NoiseKinds[AsciiNoise.Pick(letter, glyph, 0, NoiseKinds.Length)];
        }

        /// <summary>Los glitches se reparten parejo en el respiro P4: uno solo cae en la mitad.</summary>
        private bool IsGlitching(float t)
        {
            for (int k = 0; k < GlitchCount; k++)
            {
                float start = GlitchStart(k);

                // 📖 Dura al menos un salto del reloj: si no, un glitch de 20 ms podría no verse nunca.
                if (t >= start && t < start + Math.Max(_timings.Glitch, FrameStep))
                    return true;
            }

            return false;
        }

        private int GlitchCount => _snakeStart > _titleEnd ? Math.Max(0, _timings.TitleGlitches) : 0;

        private float GlitchStart(int index)
            => _titleEnd + (index + 1) * (_snakeStart - _titleEnd) / (GlitchCount + 1);

        private int SnakeHeadAt(float t)
        {
            if (t < _snakeStart)
                return -1;

            if (t >= _eatAt)
                return _snakeHeadColumn;

            int step = Math.Min(_snakeSteps, (int)((t - _snakeStart) / _timings.TitleSnakeStep));
            return _snakeStartColumn + step * BoardLayer.CharsPerCell;
        }

        /// <summary>Un número que cambia si cambia cómo se ve alguna parte del revelado.</summary>
        private int RevealKey()
        {
            int key = 0;
            for (int i = 0; i < PartCount; i++)
                key = key * 3 + (int)RevealOf((IntroPart)i);

            return key;
        }

        // ---------------- sonido ----------------

        /// <summary>
        /// Lo que suena al pasar de un instante al otro. Si en un salto pasan dos cosas, suena
        /// la más importante. Comer avisa siempre (<see cref="JustAte"/>), suene o no.
        /// </summary>
        private MenuSound SoundBetween(float previous, float now)
        {
            // 📖 La corta no suena: ya sonó el confirmar que la disparó (o nada, desde el fin de partida).
            if (_short)
                return MenuSound.None;

            if (Crossed(previous, now, _eatAt))
                JustAte = true;

            if (Crossed(previous, now, _closeStart) && _closeStart > _frameStart)
                return MenuSound.IntroFrameClose;

            if (Crossed(previous, now, _splitAt) && _panelEnd > _panelStart)
                return MenuSound.IntroPanelSplit;

            if (JustAte)
                return MenuSound.IntroEat;

            for (int k = 0; k < GlitchCount; k++)
            {
                if (Crossed(previous, now, GlitchStart(k)))
                    return MenuSound.IntroGlitch;
            }

            int lettersBefore = LettersStarted(previous);
            int lettersAfter = LettersStarted(now);

            if (lettersAfter > lettersBefore)
            {
                // 📖 Cada letra suena un poco más aguda que la anterior: 660 + 44 × i Hz.
                SoundVariant = lettersAfter - 1;
                return MenuSound.IntroTitleLetter;
            }

            int every = _timings.FrameTickEvery;

            if (every <= 0)
                return MenuSound.None;

            // 📖 El tic cuenta las celdas de la víbora más adelantada, cada 4: suenan las dos
            //    juntas como una sola, y no al doble de ritmo.
            int before = BuiltCells(previous) / every;
            int after = BuiltCells(now) / every;

            return after > before ? MenuSound.IntroFrameTick : MenuSound.None;
        }

        private static bool Crossed(float previous, float now, float at) => previous < at && now >= at;

        /// <summary>Cuántas letras del título ya empezaron a aparecer.</summary>
        private int LettersStarted(float t)
        {
            if (t < _titleStart || _letterIndexes.Length == 0)
                return 0;

            if (_timings.TitleLetter <= 0f)
                return _letterIndexes.Length;

            return Math.Min(_letterIndexes.Length, (int)((t - _titleStart) / _timings.TitleLetter) + 1);
        }

        private int BuiltCells(float t)
        {
            float building = Math.Clamp(t - _frameStart, 0f, _closeStart - _frameStart);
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

            if (diagonal < _floorFront)
                return IntroCell.FloorFront;

            // 📖 Delante del barrido: en la completa todavía no hay piso; en la corta sigue la partida.
            return _short ? IntroCell.Game : IntroCell.Blank;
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
