namespace Vibora.Core
{
    /// <summary>Qué pantalla de menú está abierta.</summary>
    public enum MenuScreen : byte
    {
        /// <summary>Ningún menú: se está jugando o en el fin de partida.</summary>
        None,
        Main,
        Pause,
        Options,

        /// <summary>Cartel de abandonar abierto desde REINICIAR PARTIDA ("SÍ, REINICIAR").</summary>
        ConfirmRestart,

        /// <summary>Cartel de abandonar abierto desde VOLVER AL MENÚ ("SÍ, IR AL MENÚ").</summary>
        ConfirmQuitToMenu
    }

    /// <summary>Cada opción que se puede elegir en algún menú.</summary>
    public enum MenuItem : byte
    {
        Play,
        Options,
        Quit,
        Continue,
        Restart,
        QuitToMenu,
        Volume,
        Back,
        No,
        Yes
    }

    /// <summary>
    /// Qué provocó una acción en el menú. Igual que <see cref="StateChange"/>: el menú no
    /// ejecuta nada, nombra el efecto y quien lo llama decide (sonido, animación, partida).
    /// </summary>
    public enum MenuCommand : byte
    {
        /// <summary>La acción no aplica acá: no pasó nada.</summary>
        None,

        /// <summary>Cambió el ítem elegido, en la misma pantalla.</summary>
        SelectionChanged,

        /// <summary>Se abrió Opciones (desde el menú principal o desde la pausa).</summary>
        OpenedOptions,

        /// <summary>Se abrió el cartel de abandonar, con NO elegido.</summary>
        OpenedConfirm,

        /// <summary>Se volvió a la pantalla anterior: de Opciones a su origen, o del cartel a la pausa.</summary>
        WentBack,

        /// <summary>JUGAR: empezar una partida.</summary>
        StartGame,

        /// <summary>SALIR: cerrar la aplicación.</summary>
        Quit,

        /// <summary>CONTINUAR, o Escape en la pausa.</summary>
        Resume,

        /// <summary>SÍ en el cartel de REINICIAR: partida nueva sin guardar récord.</summary>
        Restart,

        /// <summary>SÍ en el cartel de VOLVER AL MENÚ: menú principal sin guardar récord.</summary>
        QuitToMainMenu,

        /// <summary>El volumen subió o bajó un nivel (ya quedó guardado).</summary>
        VolumeChanged,

        /// <summary>Se quiso pasar del tope (0 o 10): el volumen no cambió.</summary>
        VolumeAtLimit
    }
}
