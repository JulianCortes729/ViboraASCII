namespace Vibora.Presentation
{
    /// <summary>
    /// Los tiempos y cantidades de los menús, ya convertidos: tiempos en <b>segundos</b>
    /// (lo mismo que <c>deltaTime</c>), velocidades en celdas por segundo y cantidades en
    /// enteros. Un 0 apaga el efecto donde tiene sentido.
    /// </summary>
    /// <remarks>
    /// C# puro a propósito: la intro, las transiciones y el director reciben esto y no el
    /// <see cref="MenuConfig"/>, así que en un test se arma con <c>new MenuTimings { ... }</c>
    /// sin crear ningún asset. Lo que el test no pone queda en 0, o sea apagado.
    /// 📖 Se lee UNA vez del <see cref="MenuConfig"/> con <see cref="MenuConfig.ToTimings"/>.
    /// Los valores iniciales viven solo en el config, para que no haya dos copias que se
    /// desincronicen (como pasó con la paleta, deuda D6).
    /// </remarks>
    public struct MenuTimings
    {
        // ---- Intro completa ----

        /// <summary>Negro antes de arrancar.</summary>
        public float Black { get; set; }

        public int AnticipationBlinks { get; set; }

        public float AnticipationBlink { get; set; }

        /// <summary>Velocidad media de las víboras que construyen el marco, en celdas por segundo.</summary>
        public float BuilderSpeed { get; set; }

        /// <summary>Multiplicador de la velocidad al empezar el tramo (ease-in).</summary>
        public float BuilderEaseStart { get; set; }

        /// <summary>Multiplicador de la velocidad al terminar el tramo.</summary>
        public float BuilderEaseEnd { get; set; }

        /// <summary>Largo de la víbora constructora, en celdas.</summary>
        public int BuilderLength { get; set; }

        public float CornerBrake { get; set; }

        /// <summary>Cada cuántas celdas suena el tic del marco. 0 = sin tic.</summary>
        public int FrameTickEvery { get; set; }

        public float FrameCloseFlash { get; set; }

        public float FloorSweep { get; set; }

        /// <summary>Grosor del frente del barrido del piso, en diagonales.</summary>
        public int FloorSweepThickness { get; set; }

        public float PanelLine { get; set; }

        public float PanelOpen { get; set; }

        public float Pause1 { get; set; }

        public float Pause2 { get; set; }

        public float Pause3 { get; set; }

        public float Pause4 { get; set; }

        // ---- Título ----

        public float TitleLetter { get; set; }

        public int NoiseGlyphsPerLetter { get; set; }

        public float NoiseGlyph { get; set; }

        public int TitleGlitches { get; set; }

        public float Glitch { get; set; }

        public float TitleSnakeStep { get; set; }

        /// <summary>Velocidad del rayo de los menús, en celdas por segundo.</summary>
        public float MenuRaySpeed { get; set; }

        /// <summary>Grosor del rayo de los menús, en celdas.</summary>
        public int MenuRayThickness { get; set; }

        // ---- Revelado, después de que la víbora del título come ----

        public float RevealItem1 { get; set; }

        public float RevealItem2 { get; set; }

        public float RevealItem3 { get; set; }

        public float RevealCursor { get; set; }

        public float RevealHud { get; set; }

        public float RevealHelp { get; set; }

        public float RevealFlash { get; set; }

        // ---- Intro corta y saltear ----

        public float ShortIntro { get; set; }

        public float ConfirmLockAfterSkip { get; set; }

        // ---- Navegación ----

        public float CursorStep { get; set; }

        public float ConfirmFlash { get; set; }

        public float ConfirmDelay { get; set; }

        /// <summary>Cuánto se ve en rojo oscuro la flecha del volumen al chocar con el tope.</summary>
        public float VolumeLimitFlash { get; set; }

        // ---- Pausa y transiciones ----

        public float PauseOpen { get; set; }

        public float PauseClose { get; set; }

        public float ScreenChange { get; set; }

        /// <summary>Gracia al continuar o empezar: la víbora espera quieta.</summary>
        public float ResumeGrace { get; set; }

        public float HeadBlinkPeriod { get; set; }

        /// <summary>Fracción del período con la cabeza prendida, de 0 a 1.</summary>
        public float HeadBlinkOnFraction { get; set; }

        public float EscapeIgnoreAfterSubpanel { get; set; }

        /// <summary>Bloqueo de Enter y Escape después de morir (sin escalar por el ritmo).</summary>
        public float DeathInputLock { get; set; }

        // ---- Niveles ----

        /// <summary>Al comer la última manzana, todo quieto antes de la ola.</summary>
        public float LevelCompleteFreeze { get; set; }

        /// <summary>Lo que tarda la ola de la celebración en pasar de un segmento al siguiente.</summary>
        public float WaveSegment { get; set; }

        /// <summary>La ola dura como mucho esto, aunque la víbora sea larga.</summary>
        public float WaveMax { get; set; }

        /// <summary>El barrido diagonal que construye el nivel siguiente.</summary>
        public float LevelSweep { get; set; }

        /// <summary>Parpadeos de la cabeza al aparecer en el nivel nuevo. 0 = aparece de una.</summary>
        public int HeadAppearBlinks { get; set; }

        /// <summary>Cada parpadeo de la cabeza: mitad prendida, mitad apagada.</summary>
        public float HeadAppearBlink { get; set; }

        /// <summary>Lo que tarda la onda del final en avanzar una celda.</summary>
        public float FinaleRippleCell { get; set; }

        /// <summary>Al abrirse el cartel de nivel o del final, Enter y el click no responden (sin escalar).</summary>
        public float LevelEndConfirmLock { get; set; }

        // ---- Comer ----

        /// <summary>Lo que tarda un anillo en abrirse del todo.</summary>
        public float EatRing { get; set; }

        /// <summary>Hasta dónde se abre el anillo, en celdas.</summary>
        public int EatRingRadius { get; set; }

        /// <summary>Cuánto después sale el segundo anillo. 0 = no hay segundo.</summary>
        public float EatRingEcho { get; set; }

        /// <summary>Lo que tarda el bocado en ir de la cabeza a la cola.</summary>
        public float EatBite { get; set; }

        /// <summary>En qué parte del viaje se digiere el bocado, de 0 a 1.</summary>
        public float EatDigestFraction { get; set; }

        /// <summary>Cuánto se ve roja la cabeza al comer. 0 = apagado.</summary>
        public float EatHeadFlash { get; set; }

        /// <summary>Cada uno de los dos pasos con los que aparece la manzana nueva. 0 = aparece de una.</summary>
        public float EatFoodPopStep { get; set; }

        /// <summary>Lo que tarda el anillo que se cierra sobre la manzana nueva, con su destello. 0 = apagado.</summary>
        public float EatFoodRing { get; set; }

        /// <summary>Desde qué distancia se cierra ese anillo, en celdas.</summary>
        public int EatFoodRingRadius { get; set; }

        /// <summary>Cuánto destella el contador al subir. 0 = apagado.</summary>
        public float EatCounterFlash { get; set; }

        // ---- Sonido ----

        public float SameSoundMinInterval { get; set; }

        public float VolumeTestMinInterval { get; set; }
    }
}
