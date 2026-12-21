using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Todo lo que el jugador hizo en un cuadro, ya leído del Input System. Lo arma el
    /// bootstrap y lo consume el <see cref="MenuDirector"/>.
    /// </summary>
    /// <remarks>
    /// Struct y no clase: se crea uno por cuadro y no tiene que dejar basura. 🔴GC
    /// </remarks>
    public readonly struct MenuInputFrame
    {
        /// <summary>Solo teclado: el puntero no se movió ni hizo click.</summary>
        public MenuInputFrame(bool hasDirection, Direction direction, bool submit, bool back)
            : this(hasDirection, direction, submit, back, MenuPointer.None)
        {
        }

        /// <param name="skip">Cualquier tecla o click recién apretado (UI/Skip): saltea la intro.</param>
        public MenuInputFrame(bool hasDirection, Direction direction, bool submit, bool back, MenuPointer pointer, bool skip = false)
        {
            HasDirection = hasDirection;
            Direction = direction;
            Submit = submit;
            Back = back;
            Pointer = pointer;
            Skip = skip;
        }

        /// <summary>Hubo una flecha recién apretada (por flanco).</summary>
        public bool HasDirection { get; }

        /// <summary>La flecha, si <see cref="HasDirection"/> es true.</summary>
        public Direction Direction { get; }

        /// <summary>Enter o Espacio.</summary>
        public bool Submit { get; }

        /// <summary>Escape (Cancel o Pause, que comparten la tecla).</summary>
        public bool Back { get; }

        /// <summary>El mouse en este cuadro.</summary>
        public MenuPointer Pointer { get; }

        /// <summary>Cualquier tecla (menos Alt y Win) o click recién apretado. Solo importa durante la intro.</summary>
        public bool Skip { get; }

        /// <summary>
        /// ¿Hay algo en este cuadro que saltee la intro? Además de <see cref="Skip"/>, cuentan
        /// Enter, Escape, las flechas y el click: así funciona aunque UI/Skip no se haya
        /// disparado (por ejemplo, si ya había otra tecla apretada). Mover el mouse no cuenta.
        /// </summary>
        public bool SkipsIntro => Skip || Submit || Back || HasDirection || Pointer.Pressed;
    }

    /// <summary>
    /// El mouse en un cuadro, ya pasado a fila y columna del cuadro de texto.
    /// </summary>
    public readonly struct MenuPointer
    {
        /// <summary>Sin mouse: ni movimiento ni click.</summary>
        public static MenuPointer None => default;

        /// <param name="moved">Si se movió desde el cuadro anterior. La primera lectura no cuenta.</param>
        /// <param name="hasCell">Si está sobre el cuadro de texto (si no, fila y columna no valen).</param>
        public MenuPointer(bool moved, bool hasCell, int row, int column, bool pressed, bool released)
        {
            Moved = moved;
            HasCell = hasCell;
            Row = row;
            Column = column;
            Pressed = pressed;
            Released = released;
        }

        public bool Moved { get; }

        public bool HasCell { get; }

        public int Row { get; }

        public int Column { get; }

        /// <summary>El botón izquierdo se apretó en este cuadro.</summary>
        public bool Pressed { get; }

        /// <summary>El botón izquierdo se soltó en este cuadro.</summary>
        public bool Released { get; }
    }

    /// <summary>Qué pasó en el menú en este cuadro.</summary>
    public readonly struct MenuStep
    {
        /// <param name="visualChanged">Algo cambió a la vista sin que haya comando (por ejemplo, el parpadeo de la cabeza).</param>
        /// <param name="sound">Lo que tiene que sonar en este cuadro.</param>
        /// <param name="soundVariant">Qué versión del sonido: la letra del título (0 a 9) en el blip de la intro.</param>
        public MenuStep(MenuCommand command, bool visualChanged = false, MenuSound sound = MenuSound.None, int soundVariant = 0)
        {
            Command = command;
            Sound = sound;
            SoundVariant = soundVariant;
            _visualChanged = visualChanged;
        }

        private readonly bool _visualChanged;

        public MenuCommand Command { get; }

        /// <summary>El sonido de este cuadro, ya filtrado (no repite el mismo sonido muy seguido).</summary>
        public MenuSound Sound { get; }

        /// <summary>La versión del sonido (el blip de cada letra del título suena distinto).</summary>
        public int SoundVariant { get; }

        /// <summary>Si hay que volver a dibujar el cuadro.</summary>
        public bool NeedsRedraw => Command != MenuCommand.None || _visualChanged;
    }
}
