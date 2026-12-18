using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Todo lo que el jugador hizo en un cuadro, ya leído del Input System. Lo arma el
    /// bootstrap y lo consume el <see cref="MenuDirector"/>.
    /// </summary>
    /// <remarks>
    /// Struct y no clase: se crea uno por cuadro y no tiene que dejar basura. 🔴GC
    /// La entrada de saltear la intro se suma en una tarea posterior.
    /// </remarks>
    public readonly struct MenuInputFrame
    {
        /// <summary>Solo teclado: el puntero no se movió ni hizo click.</summary>
        public MenuInputFrame(bool hasDirection, Direction direction, bool submit, bool back)
            : this(hasDirection, direction, submit, back, MenuPointer.None)
        {
        }

        public MenuInputFrame(bool hasDirection, Direction direction, bool submit, bool back, MenuPointer pointer)
        {
            HasDirection = hasDirection;
            Direction = direction;
            Submit = submit;
            Back = back;
            Pointer = pointer;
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
        public MenuStep(MenuCommand command, bool visualChanged = false, MenuSound sound = MenuSound.None)
        {
            Command = command;
            Sound = sound;
            _visualChanged = visualChanged;
        }

        private readonly bool _visualChanged;

        public MenuCommand Command { get; }

        /// <summary>El sonido de este cuadro, ya filtrado (no repite el mismo sonido muy seguido).</summary>
        public MenuSound Sound { get; }

        /// <summary>Si hay que volver a dibujar el cuadro.</summary>
        public bool NeedsRedraw => Command != MenuCommand.None || _visualChanged;
    }
}
