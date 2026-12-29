using UnityEngine;
using UnityEngine.Serialization;

namespace Vibora.Presentation
{
    /// <summary>
    /// Los tiempos de los menús, editables desde el Inspector. Valores iniciales y rangos
    /// de la tabla "Parámetros ajustables" de docs/specs/sistema-de-menus.md.
    /// </summary>
    /// <remarks>
    /// Los tiempos se escriben en <b>milisegundos</b> porque así se leen mejor en el
    /// Inspector ("80" en vez de "0.08"). <see cref="ToTimings"/> los pasa a segundos.
    /// Solo comportamiento: colores y glifos siguen en <see cref="AsciiPalette"/>.
    /// Un 0 apaga el efecto donde el rango lo permite.
    /// 📖 <see cref="_animationPacePercent"/> escala todas las animaciones de una vez, para
    /// ajustar el ritmo sin tocar cada valor. No escala lo que no es animación: el negro del
    /// arranque (margen para la ventana), los bloqueos, los intervalos de sonido, la gracia
    /// antes de mover ni el parpadeo de la cabeza en la pausa.
    /// </remarks>
    [CreateAssetMenu(fileName = "MenuConfig", menuName = "Vibora/Config de menús")]
    public sealed class MenuConfig : ScriptableObject
    {
        private const float MsToSeconds = 0.001f;

        [Header("Ritmo")]
        [Tooltip("Escala todas las animaciones de los menús. 100 = los tiempos de abajo tal cual; 120 = un 20 % más lentas.")]
        [SerializeField, Range(50, 200)] private int _animationPacePercent = 120;

        [Header("Intro completa (ms)")]
        [Tooltip("Pantalla en negro antes de arrancar.")]
        [SerializeField, Range(0, 600)] private int _blackMs = 200;

        [Tooltip("Parpadeos de la @ en la esquina antes de que salgan las víboras constructoras.")]
        [SerializeField, Range(0, 4)] private int _anticipationBlinks = 2;

        [SerializeField, Range(40, 150)] private int _anticipationBlinkMs = 80;

        [Tooltip("Velocidad media de las víboras que construyen el marco, en celdas por segundo.")]
        [SerializeField, Range(40f, 200f)] private float _builderSpeed = 84f;

        [Tooltip("Multiplicador de velocidad al empezar cada tramo (ease-in).")]
        [SerializeField, Range(0.3f, 2f)] private float _builderEaseStart = 0.6f;

        [Tooltip("Multiplicador de velocidad al terminar cada tramo.")]
        [SerializeField, Range(0.3f, 2f)] private float _builderEaseEnd = 1.4f;

        [Tooltip("Largo de la víbora constructora, en celdas.")]
        [SerializeField, Range(1, 8)] private int _builderLength = 4;

        [Tooltip("Freno en cada esquina del marco.")]
        [SerializeField, Range(0, 100)] private int _cornerBrakeMs = 40;

        [Tooltip("Cada cuántas celdas suena el tic del marco. 0 = sin tic.")]
        [SerializeField, Range(0, 10)] private int _frameTickEvery = 4;

        [SerializeField, Range(0, 200)] private int _frameCloseFlashMs = 80;

        [SerializeField, Range(150, 1000)] private int _floorSweepMs = 400;

        [Tooltip("Grosor del frente del barrido del piso, en diagonales.")]
        [SerializeField, Range(1, 6)] private int _floorSweepThickness = 2;

        [Tooltip("La línea de # que crece en el centro antes de que el panel se abra.")]
        [SerializeField, Range(50, 300)] private int _panelLineMs = 150;

        [SerializeField, Range(80, 400)] private int _panelOpenMs = 200;

        [Tooltip("Pausas entre etapas de la intro (P1 a P4).")]
        [SerializeField, Range(0, 600)] private int _pause1Ms = 150;

        [SerializeField, Range(0, 600)] private int _pause2Ms = 100;
        [SerializeField, Range(0, 600)] private int _pause3Ms = 100;
        [SerializeField, Range(0, 600)] private int _pause4Ms = 200;

        [Header("Título (ms)")]
        [SerializeField, Range(20, 150)] private int _titleLetterMs = 60;

        [Tooltip("Glifos de interferencia antes de que se asiente cada letra.")]
        [SerializeField, Range(0, 4)] private int _noiseGlyphsPerLetter = 2;

        [SerializeField, Range(10, 40)] private int _noiseGlyphMs = 20;

        [Tooltip("Veces que la fila del título se corre una celda y vuelve.")]
        [SerializeField, Range(0, 3)] private int _titleGlitches = 1;

        [SerializeField, Range(20, 80)] private int _glitchMs = 40;

        [Tooltip("Paso de la víbora que cruza el título.")]
        [SerializeField, Range(25, 90)] private int _titleSnakeStepMs = 45;

        [Tooltip("Velocidad del rayo de los menús, en celdas por segundo.")]
        [SerializeField, Range(30f, 100f)] private float _menuRaySpeed = 50f;

        [Tooltip("Grosor del rayo de los menús, en celdas.")]
        [SerializeField, Range(4, 16)] private int _menuRayThickness = 10;

        [Header("Revelado después de comer (ms)")]
        [SerializeField, Range(0, 400)] private int _revealItem1Ms = 40;

        [SerializeField, Range(0, 400)] private int _revealItem2Ms = 80;
        [SerializeField, Range(0, 400)] private int _revealItem3Ms = 120;
        [SerializeField, Range(0, 400)] private int _revealCursorMs = 160;
        [SerializeField, Range(0, 600)] private int _revealHudMs = 200;
        [SerializeField, Range(0, 600)] private int _revealHelpMs = 320;

        [Tooltip("Destello magenta al revelar cada cosa.")]
        [SerializeField, Range(0, 150)] private int _revealFlashMs = 60;

        [Header("Intro corta y saltear (ms)")]
        [Tooltip("Duración total de la intro al volver desde la pausa o el fin de partida.")]
        [SerializeField, Range(300, 1000)] private int _shortIntroMs = 600;

        [Tooltip("Después de saltear la intro, confirmar no responde durante este tiempo.")]
        [SerializeField, Range(0, 300)] private int _confirmLockAfterSkipMs = 150;

        [Header("Navegación (ms)")]
        [Tooltip("Paso del cursor-víbora al cambiar de ítem. 0 = salta directo.")]
        [SerializeField, Range(0, 60)] private int _cursorStepMs = 25;

        [SerializeField, Range(30, 150)] private int _confirmFlashMs = 60;

        [Tooltip("Espera entre el destello de confirmar y la acción.")]
        [SerializeField, Range(0, 200)] private int _confirmDelayMs = 100;

        [Tooltip("La flecha del volumen se ve en rojo oscuro al chocar con el 0 o el 10.")]
        [SerializeField, Range(0, 300)] private int _volumeLimitFlashMs = 120;

        [Header("Pausa y transiciones (ms)")]
        [SerializeField, Range(0, 150)] private int _pauseOpenMs = 120;

        [SerializeField, Range(0, 150)] private int _pauseCloseMs = 100;

        [Tooltip("Cambio de pantalla dentro del panel (por ejemplo, de Pausa a Opciones).")]
        [SerializeField, Range(0, 250)] private int _screenChangeMs = 150;

        [Tooltip("Al continuar o empezar, la víbora espera quieta este tiempo.")]
        [SerializeField, Range(0, 800)] private int _resumeGraceMs = 300;

        [Tooltip("Parpadeo de la cabeza mientras está la pausa.")]
        [SerializeField, Range(500, 2000)] private int _headBlinkPeriodMs = 1000;

        [Tooltip("Porcentaje del período con la cabeza prendida.")]
        [SerializeField, Range(50, 100)] private int _headBlinkOnPercent = 70;

        [Tooltip("Escape ignorado después de volver de un subpanel.")]
        [SerializeField, Range(0, 400)] private int _escapeIgnoreAfterSubpanelMs = 200;

        // 📖 Antes bloqueaba solo Escape (_escapeIgnoreAfterDeathMs). FormerlySerializedAs
        //    conserva el valor ya ajustado en MenuConfig.asset.
        [Tooltip("Enter y Escape ignorados después de morir: la muerte se ve y un Enter apretado al chocar no reinicia.")]
        [FormerlySerializedAs("_escapeIgnoreAfterDeathMs")]
        [SerializeField, Range(0, 800)] private int _deathInputLockMs = 300;

        [Header("Niveles (ms)")]
        [Tooltip("Al comer la última manzana, todo queda quieto antes de la ola.")]
        [SerializeField, Range(0, 400)] private int _levelCompleteFreezeMs = 200;

        [Tooltip("La ola de la celebración: lo que tarda en pasar de un segmento de la víbora al siguiente.")]
        [SerializeField, Range(20, 60)] private int _waveSegmentMs = 40;

        [Tooltip("La ola dura como mucho esto, aunque la víbora sea larga.")]
        [SerializeField, Range(300, 1000)] private int _waveMaxMs = 600;

        [Tooltip("El barrido diagonal que construye el nivel siguiente.")]
        [SerializeField, Range(200, 800)] private int _levelSweepMs = 400;

        [Tooltip("Parpadeos de la cabeza al aparecer en el nivel nuevo, antes del cuerpo. 0 = aparece de una.")]
        [SerializeField, Range(0, 4)] private int _headAppearBlinks = 2;

        [Tooltip("Cada parpadeo de la cabeza: mitad prendida, mitad apagada.")]
        [SerializeField, Range(40, 150)] private int _headAppearBlinkMs = 80;

        [Tooltip("La onda del final: lo que tarda en avanzar una celda del piso.")]
        [SerializeField, Range(8, 30)] private int _finaleRippleCellMs = 15;

        [Tooltip("Al abrirse el cartel de nivel completado, Enter no responde: menos saltos al nivel siguiente por apretar sin querer.")]
        [SerializeField, Range(0, 500)] private int _levelEndConfirmLockMs = 250;

        [Header("Comer (ms)")]
        [Tooltip("Lo que tarda en abrirse cada anillo desde la celda donde se comió.")]
        [SerializeField, Range(200, 800)] private int _eatRingMs = 400;

        [Tooltip("Hasta dónde se abre el anillo, en celdas.")]
        [SerializeField, Range(2, 8)] private int _eatRingRadius = 4;

        [Tooltip("Cuánto después sale el segundo anillo. 0 = no hay segundo.")]
        [SerializeField, Range(0, 300)] private int _eatRingEchoMs = 100;

        [Tooltip("Lo que tarda el bocado en ir de la cabeza a la cola, sea cual sea el largo de la víbora.")]
        [SerializeField, Range(250, 900)] private int _eatBiteMs = 500;

        [Tooltip("En qué parte del viaje el bocado deja de verse como la manzana y se digiere.")]
        [SerializeField, Range(0, 100)] private int _eatDigestPercent = 50;

        [Tooltip("La cabeza se pone roja al comer. 0 = apagado.")]
        [SerializeField, Range(0, 200)] private int _eatHeadFlashMs = 100;

        [Tooltip("La manzana nueva aparece en dos pasos de esta duración. 0 = aparece de una.")]
        [SerializeField, Range(0, 120)] private int _eatFoodPopStepMs = 60;

        [Tooltip("Lo que tarda el anillo que se cierra sobre la manzana nueva y su destello. 0 = apagado.")]
        [SerializeField, Range(0, 1000)] private int _eatFoodRingMs = 500;

        [Tooltip("Desde qué distancia se cierra el anillo de la manzana nueva, en celdas.")]
        [SerializeField, Range(2, 8)] private int _eatFoodRingRadius = 2;

        [Tooltip("El contador de manzanas destella al subir. 0 = apagado.")]
        [SerializeField, Range(0, 1000)] private int _eatCounterFlashMs = 600;

        [Header("Sonido (ms)")]
        [Tooltip("Intervalo mínimo entre dos veces el mismo sonido.")]
        [SerializeField, Range(20, 80)] private int _sameSoundMinIntervalMs = 35;

        [Tooltip("Intervalo mínimo entre dos pruebas de volumen.")]
        [SerializeField, Range(30, 200)] private int _volumeTestMinIntervalMs = 60;

        /// <summary>
        /// Copia los valores a un <see cref="MenuTimings"/>, con los tiempos en segundos y las
        /// animaciones al ritmo de <see cref="_animationPacePercent"/>.
        /// </summary>
        /// <remarks>Se llama una vez al armar el menú, no por frame: crea un struct, no basura.</remarks>
        public MenuTimings ToTimings()
        {
            // 📖 Más lento = cada animación dura más y cada velocidad (celdas por segundo) baja.
            float pace = _animationPacePercent / 100f;
            float animation = MsToSeconds * pace;

            return new MenuTimings
            {
                Black = _blackMs * MsToSeconds,
                AnticipationBlinks = _anticipationBlinks,
                AnticipationBlink = _anticipationBlinkMs * animation,
                BuilderSpeed = _builderSpeed / pace,
                BuilderEaseStart = _builderEaseStart,
                BuilderEaseEnd = _builderEaseEnd,
                BuilderLength = _builderLength,
                CornerBrake = _cornerBrakeMs * animation,
                FrameTickEvery = _frameTickEvery,
                FrameCloseFlash = _frameCloseFlashMs * animation,
                FloorSweep = _floorSweepMs * animation,
                FloorSweepThickness = _floorSweepThickness,
                PanelLine = _panelLineMs * animation,
                PanelOpen = _panelOpenMs * animation,
                Pause1 = _pause1Ms * animation,
                Pause2 = _pause2Ms * animation,
                Pause3 = _pause3Ms * animation,
                Pause4 = _pause4Ms * animation,

                TitleLetter = _titleLetterMs * animation,
                NoiseGlyphsPerLetter = _noiseGlyphsPerLetter,
                NoiseGlyph = _noiseGlyphMs * animation,
                TitleGlitches = _titleGlitches,
                Glitch = _glitchMs * animation,
                TitleSnakeStep = _titleSnakeStepMs * animation,
                MenuRaySpeed = _menuRaySpeed / pace,
                MenuRayThickness = _menuRayThickness,

                RevealItem1 = _revealItem1Ms * animation,
                RevealItem2 = _revealItem2Ms * animation,
                RevealItem3 = _revealItem3Ms * animation,
                RevealCursor = _revealCursorMs * animation,
                RevealHud = _revealHudMs * animation,
                RevealHelp = _revealHelpMs * animation,
                RevealFlash = _revealFlashMs * animation,

                ShortIntro = _shortIntroMs * animation,
                ConfirmLockAfterSkip = _confirmLockAfterSkipMs * MsToSeconds,

                CursorStep = _cursorStepMs * animation,
                ConfirmFlash = _confirmFlashMs * animation,
                ConfirmDelay = _confirmDelayMs * animation,
                VolumeLimitFlash = _volumeLimitFlashMs * animation,

                PauseOpen = _pauseOpenMs * animation,
                PauseClose = _pauseCloseMs * animation,
                ScreenChange = _screenChangeMs * animation,
                ResumeGrace = _resumeGraceMs * MsToSeconds,
                HeadBlinkPeriod = _headBlinkPeriodMs * MsToSeconds,
                HeadBlinkOnFraction = _headBlinkOnPercent / 100f,
                EscapeIgnoreAfterSubpanel = _escapeIgnoreAfterSubpanelMs * MsToSeconds,
                DeathInputLock = _deathInputLockMs * MsToSeconds,

                LevelCompleteFreeze = _levelCompleteFreezeMs * animation,
                WaveSegment = _waveSegmentMs * animation,
                WaveMax = _waveMaxMs * animation,
                LevelSweep = _levelSweepMs * animation,
                HeadAppearBlinks = _headAppearBlinks,
                HeadAppearBlink = _headAppearBlinkMs * animation,
                FinaleRippleCell = _finaleRippleCellMs * animation,
                LevelEndConfirmLock = _levelEndConfirmLockMs * MsToSeconds,

                EatRing = _eatRingMs * animation,
                EatRingRadius = _eatRingRadius,
                EatRingEcho = _eatRingEchoMs * animation,
                EatBite = _eatBiteMs * animation,
                EatDigestFraction = _eatDigestPercent / 100f,
                EatHeadFlash = _eatHeadFlashMs * animation,
                EatFoodPopStep = _eatFoodPopStepMs * animation,
                EatFoodRing = _eatFoodRingMs * animation,
                EatFoodRingRadius = _eatFoodRingRadius,
                EatCounterFlash = _eatCounterFlashMs * animation,

                SameSoundMinInterval = _sameSoundMinIntervalMs * MsToSeconds,
                VolumeTestMinInterval = _volumeTestMinIntervalMs * MsToSeconds
            };
        }
    }
}
