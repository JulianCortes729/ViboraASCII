namespace Vibora.Presentation
{
    /// <summary>
    /// Qué tiene que sonar en un cuadro del menú. Lo decide el <see cref="MenuDirector"/>
    /// y lo reproduce el <see cref="SfxPlayer"/>. La tabla es la de "Feedback" en
    /// docs/specs/sistema-de-menus.md.
    /// </summary>
    public enum MenuSound : byte
    {
        None,

        /// <summary>Cambió el ítem elegido: un tic (660 Hz).</summary>
        Move,

        /// <summary>Se confirmó un ítem: el de comer (880 Hz). Elegir es comer.</summary>
        Confirm,

        /// <summary>Escape volvió a la pantalla anterior (440 Hz).</summary>
        Back,

        /// <summary>Se abrió la pausa (330 Hz). Lo reproduce el bootstrap, no el director.</summary>
        OpenPause,

        /// <summary>Se abrió el cartel de abandonar (260 Hz).</summary>
        OpenConfirm,

        /// <summary>Se quiso pasar del volumen 0 o 10 (220 Hz).</summary>
        VolumeLimit,

        /// <summary>Prueba de volumen: el de comer al volumen nuevo. Una prueba nueva corta la anterior.</summary>
        VolumeTest,

        /// <summary>SALIR: el de morir. La app se cierra cuando termina.</summary>
        Quit,

        /// <summary>Intro: las víboras constructoras avanzaron 4 celdas más (1760 Hz, muy corto y bajo).</summary>
        IntroFrameTick,

        /// <summary>Intro: las dos víboras se juntaron y el marco quedó cerrado (330 Hz).</summary>
        IntroFrameClose,

        /// <summary>Intro: la línea central se parte en los dos bordes del panel (440 Hz).</summary>
        IntroPanelSplit,

        /// <summary>Intro: aparece una letra del título. Un blip más agudo por letra (660 + 44 × i Hz).</summary>
        IntroTitleLetter,

        /// <summary>Intro: el título se corre un instante (110 Hz).</summary>
        IntroGlitch,

        /// <summary>Intro: la víbora del título se come la manzana (el de comer, 880 Hz).</summary>
        IntroEat,

        // ---- Niveles (docs/specs/sistema-de-niveles.md, "Celebración" y "Barrido") ----
        // 📖 El tic del barrido es IntroFrameTick: la spec pide el mismo de 1760 Hz.

        /// <summary>La ola de la celebración: arpegio de 660, 880 y 1320 Hz.</summary>
        LevelCompleteArpeggio,

        /// <summary>Destella la primera manzana del nivel nuevo: un blip de 660 Hz.</summary>
        LevelFirstFood,

        /// <summary>El final de la campaña: arpegio de 523, 659, 784, 1047 y 1319 Hz.</summary>
        FinaleArpeggio,
    }
}
