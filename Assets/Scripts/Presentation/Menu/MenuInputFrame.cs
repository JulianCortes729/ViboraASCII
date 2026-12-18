using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Todo lo que el jugador hizo en un cuadro, ya leído del Input System. Lo arma el
    /// bootstrap y lo consume el <see cref="MenuDirector"/>.
    /// </summary>
    /// <remarks>
    /// Struct y no clase: se crea uno por cuadro y no tiene que dejar basura. 🔴GC
    /// Las entradas del mouse y la de saltear la intro se suman en tareas posteriores.
    /// </remarks>
    public readonly struct MenuInputFrame
    {
        public MenuInputFrame(bool hasDirection, Direction direction, bool submit, bool back)
        {
            HasDirection = hasDirection;
            Direction = direction;
            Submit = submit;
            Back = back;
        }

        /// <summary>Hubo una flecha recién apretada (por flanco).</summary>
        public bool HasDirection { get; }

        /// <summary>La flecha, si <see cref="HasDirection"/> es true.</summary>
        public Direction Direction { get; }

        /// <summary>Enter o Espacio.</summary>
        public bool Submit { get; }

        /// <summary>Escape (Cancel o Pause, que comparten la tecla).</summary>
        public bool Back { get; }
    }

    /// <summary>Qué pasó en el menú en este cuadro.</summary>
    public readonly struct MenuStep
    {
        public MenuStep(MenuCommand command)
        {
            Command = command;
        }

        public MenuCommand Command { get; }

        /// <summary>Si hay que volver a dibujar el cuadro.</summary>
        public bool NeedsRedraw => Command != MenuCommand.None;
    }
}
