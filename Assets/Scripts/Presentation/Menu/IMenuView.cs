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

        // ---------------- feedback (tarea 14) ----------------

        /// <summary>
        /// Cuántas partes del cursor-víbora se ven, de 1 a 3: sale de la pared de a una
        /// ("@", "o @", "o o @") cada vez que cambia el ítem elegido.
        /// </summary>
        int CursorParts { get; }

        /// <summary>El texto del ítem elegido se ve magenta: se acaba de confirmar.</summary>
        bool ConfirmFlashing { get; }

        /// <summary>La flecha del volumen que chocó con el tope (Minus o Plus), o None.</summary>
        VolumeControl VolumeLimitFlash { get; }

        /// <summary>La víbora del título está muerta: se eligió SALIR.</summary>
        bool TitleSnakeDead { get; }

        /// <summary>¿El rayo de confirmar pasa por este carácter del cuadro?</summary>
        bool RayCovers(int row, int column);

        // ---------------- animaciones del panel (tarea 15) ----------------

        /// <summary>0 = cerrado, 1 = abierto. Entre medio, el panel se está abriendo o cerrando.</summary>
        float PanelOpenness { get; }

        /// <summary>Cuánto avanzó un cambio de pantalla dentro del panel. 1 = ninguno en curso.</summary>
        float ScreenSwitchProgress { get; }

        /// <summary>De qué pantalla viene el cambio en curso (None si no hay).</summary>
        MenuScreen SwitchedFrom { get; }

        // ---------------- intro (tarea 16) ----------------

        /// <summary>La intro que se está reproduciendo, o null si no hay. Mientras corre, es lo único que se dibuja.</summary>
        IIntroView? Intro { get; }

        // ---------------- carteles de nivel (spec de niveles, tarea 12) ----------------

        /// <summary>El número del nivel que se acaba de completar, contando desde 1 ("N I V E L   3").</summary>
        int CompletedLevel { get; }

        /// <summary>Cuántos niveles tiene la campaña ("8 DE 8 NIVELES").</summary>
        int LevelCount { get; }

        /// <summary>El nombre del nivel que arranca SEGUIR ("SIGUE: LA ESCUADRA").</summary>
        string NextLevelName { get; }

        // ---------------- JUGAR con progreso (spec de niveles, tarea 14) ----------------

        /// <summary>El número de "CONTINUAR · NIVEL n", desde 1. 0 = sin progreso.</summary>
        int ContinueLevel { get; }
    }
}
