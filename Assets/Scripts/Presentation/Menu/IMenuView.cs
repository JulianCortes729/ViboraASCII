using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// El menú visto por quien solo tiene derecho a dibujarlo. Igual que <see cref="IBoardView"/>:
    /// desde acá no se puede navegar ni confirmar nada.
    /// </summary>
    public interface IMenuView
    {
        /// <summary><see cref="MenuScreen.None"/> si no hay menú abierto.</summary>
        MenuScreen Screen { get; }

        /// <summary>Índice del ítem elegido en <see cref="Screen"/>.</summary>
        int Selected { get; }

        /// <summary>Desde dónde se abrió Opciones (Main o Pause).</summary>
        MenuScreen OptionsOrigin { get; }

        /// <summary>Nivel de volumen de efectos, de 0 a 10.</summary>
        int VolumeLevel { get; }
    }
}
