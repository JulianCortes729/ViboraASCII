using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Vibora.Core;
using Vibora.Presentation;

namespace Vibora.Infrastructure
{
    /// <summary>
    /// El composition root: el único lugar del juego que sabe quién usa a quién.
    /// </summary>
    /// <remarks>
    /// 🧩 Todas las demás clases reciben lo que necesitan por constructor y no salen a
    /// buscar nada (nada de FindObjectOfType, nada de singletons). El precio es que
    /// alguien tiene que armar el rompecabezas: ese alguien es este archivo. La ventaja:
    /// para cambiar cómo está cableado el juego, hay un solo lugar donde mirar.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Niveles")]
        // 📖 El tablero, la víbora inicial, el objetivo y la velocidad son de cada nivel: se
        //    editan en los LevelAsset de Assets/Levels, no acá.
        [Tooltip("Los niveles en orden de juego (Assets/Levels/LevelCatalog.asset).")]
        [SerializeField] private LevelCatalog? _levelCatalog;

        [Header("Azar")]
        [Tooltip("Con semilla fija la partida es siempre igual: sirve para reproducir un bug.")]
        [SerializeField] private bool _useFixedSeed;
        [SerializeField] private int _seed = 12345;

        [Header("Sonido")]
        [Tooltip("Volumen de los efectos si el jugador nunca lo cambió (0-10).")]
        [SerializeField, Range(SfxVolume.MinLevel, SfxVolume.MaxLevel)] private int _defaultSfxVolume = 7;

        [Tooltip("Curva del volumen: 1 = recta, 2 = los niveles bajos suenan más bajo.")]
        [SerializeField, Range(1f, 3f)] private float _sfxVolumeExponent = 2f;

        [Header("Menús")]
        [Tooltip("Tiempos de los menús, de la gracia al continuar y del parpadeo de la cabeza.")]
        [SerializeField] private MenuConfig? _menuConfig;

        [Header("Piezas de la escena")]
        [SerializeField] private TickDriver? _tickDriver;
        [SerializeField] private InputSystemReader? _inputReader;
        [SerializeField] private AsciiRenderer? _renderer;
        [SerializeField] private SfxPlayer? _sfx;

        private GameLoop? _loop;

        // 📖 Los niveles ya validados, convertidos una sola vez en Awake. Cuál se juega lo dice
        //    la progresión, que se arma en Start (lee progress.json).
        private readonly List<LevelDefinition> _levels = new List<LevelDefinition>();
        private LevelProgression? _progression;

        // 📖 El tablero que tiene el renderer: cambiar de nivel arma su fondo (reserva memoria),
        //    reintentar el mismo no.
        private GridModel? _shownGrid;

        // 📖 El nivel que arranca SEGUIR. Lo decide CompleteCurrent al ganar; -1 = no hay.
        private int _nextLevel = -1;

        private SfxVolume? _sfxVolume;
        private MenuDirector? _menu;
        private MenuTimings _menuTimings;
        private readonly ResumeGrace _grace = new ResumeGrace();

        // 📖 La celebración al completar un nivel y el barrido al entrar en uno. Mientras corre,
        //    no hay juego ni menú: solo se puede saltear. Se arma en Start, con los tiempos.
        private LevelTransition? _transition;

        // 📖 Los anillos, el bocado y los destellos de comer. Se arma en Start, con los tiempos.
        private EatEffect? _eat;
        private bool _needsRedraw;
        private bool _reportedMenuMismatch;

        // 📖 SALIR espera a que termine el sonido de morir. -1 = no se está saliendo.
        private float _quitAt = -1f;

        // 📖 Después de morir, Enter y Escape se ignoran un rato para que se vea la muerte.
        private readonly DeathLock _deathLock = new DeathLock();

        // 📖 highscore.json ya no se lee ni se escribe (decisión 9 de la spec de niveles): con
        //    objetivos por nivel el récord de manzanas perdió sentido. El archivo no se borra.
        private const string SettingsFileName = "settings.json";
        private const string ProgressFileName = "progress.json";
        private readonly GameStateMachine _states = new GameStateMachine();


        // 📖 Awake SOLO valida. Unity no garantiza en qué orden corre el Awake de
        //    GameObjects distintos: si acá tocáramos al renderer podríamos llegar antes
        //    que su propio Awake. Lo garantizado es que TODOS los Awake terminan antes
        //    de que empiece cualquier Start. Por eso el cableado va en Start.
        private void Awake()
        {
            if (_tickDriver == null || _inputReader == null || _renderer == null || _levelCatalog == null)
            {
                Debug.LogError($"[{nameof(GameBootstrap)}] Faltan referencias en el Inspector. El juego no arranca.", this);
                enabled = false;
                return;
            }

            // 📖 Convertir el catálogo no toca otros objetos, así que puede ir en Awake. Un nivel
            //    roto apaga el juego, como una referencia faltante: jugar un nivel a medias
            //    escondería el error. LevelCatalogTests impide que llegue al build.
            var errors = new List<string>();
            if (!_levelCatalog.TryGetDefinitions(_levels, errors))
            {
                Debug.LogError($"[{nameof(GameBootstrap)}] El catálogo {_levelCatalog.name} tiene errores. El juego no arranca.\n{string.Join("\n", errors)}", _levelCatalog);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_tickDriver != null)
                _tickDriver.Ticked += OnTick;
        }

        private void OnDisable()
        {
            if (_tickDriver != null)
                _tickDriver.Ticked -= OnTick;
        }

        private void Start()
        {
            if (_tickDriver == null || _inputReader == null || _renderer == null)
                return;

            // 📖 Reglas 19 a 23: se arranca parado en el nivel más lejano. Un progress.json roto
            //    equivale a empezar de cero (lo tolera el repositorio).
            string progressPath = Path.Combine(Application.persistentDataPath, ProgressFileName);
            _progression = new LevelProgression(_levels, new JsonProgressRepository(progressPath));
            Debug.Log($"[{nameof(GameBootstrap)}] Progreso: nivel {_progression.Highest + 1}/{_progression.Count}{(_progression.Completed ? " (campaña completa)" : "")}.");

            // 📖 El cuadro es siempre de 96×27 y el nivel se dibuja centrado en él, con su
            //    contorno. La fuente se ajusta una vez; cambiar de nivel no la toca.
            _renderer.Initialize();
            ShowCurrentLevel();

            // 📖 Antes de cualquier sonido: la intro del menú ya tiene que sonar al volumen guardado.
            string settingsPath = Path.Combine(Application.persistentDataPath, SettingsFileName);
            _sfxVolume = new SfxVolume(new JsonSettingsRepository(settingsPath), _defaultSfxVolume, _sfxVolumeExponent);
            _sfx?.SetVolume(_sfxVolume.Gain);
            Debug.Log($"[{nameof(GameBootstrap)}] Volumen de efectos: {_sfxVolume.Level}/{SfxVolume.MaxLevel} (ganancia {_sfxVolume.Gain:0.00}).");

            // 📖 Sin MenuConfig todo queda en 0: sin gracia y sin parpadeo. El juego anda igual.
            if (_menuConfig != null)
                _menuTimings = _menuConfig.ToTimings();
            else
                Debug.LogWarning($"[{nameof(GameBootstrap)}] Falta el MenuConfig en el Inspector: menús sin gracia ni parpadeo.", this);

            // 📖 El barrido recorre el cuadro entero, en celdas: 48×27.
            _transition = new LevelTransition(_menuTimings, AsciiFrame.GameColumns / BoardLayer.CharsPerCell, AsciiFrame.GameRows);
            _eat = new EatEffect(_menuTimings);

            // 📖 El mouse usa las mismas posiciones con las que se dibuja el menú. Sin renderer
            //    inicializado (falta la paleta) se usan las del cuadro de referencia.
            MenuLayout layout = _renderer.MenuLayout ?? new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows);
            // 📖 El menú solo lee la progresión, para saber si JUGAR pregunta (regla 22).
            _menu = new MenuDirector(new MenuFlow(_sfxVolume, _progression), _menuTimings, layout);

            BuildNewGame();
            _tickDriver.Pause();

            // 📖 La sesión arranca en MainMenu (GameStateMachine), así que el menú arranca abierto,
            //    y la primera vez con la intro completa (regla 1).
            OpenMenu(MenuScreen.Main, IntroKind.Full);
        }

        // 📖 El ruteo depende del estado de la sesión: jugando solo importa la pausa; en el fin
        //    de partida, Enter reinicia y Escape vuelve al menú; con un menú abierto, todo va
        //    al MenuDirector, que devuelve qué pasó.
        private void Update()
        {
            if (_inputReader == null || _menu == null)
                return;

            if (_quitAt >= 0f && Time.unscaledTime >= _quitAt)
            {
                _quitAt = -1f;
                QuitGame();
            }

            // 📖 En cualquier estado, también en la pausa: es decisión del desarrollador (regla 13
            //    de la spec de comer). Los casos en que se apagan llaman a Clear.
            if (_eat != null && _eat.Advance(Time.unscaledDeltaTime))
                _needsRedraw = true;

            // 📖 El puntero se lee una sola vez por cuadro: "se movió" se calcula comparando con
            //    la lectura anterior, y una segunda lectura en el mismo cuadro daría siempre false.
            bool pointerMoved = _inputReader.ReadPointer(out Vector2 pointer);
            UpdatePointerMarker(pointer);

            // 📖 Durante una transición de nivel la sesión ya cambió (LevelCompleted o Playing),
            //    pero todavía no hay cartel ni partida que responda.
            if (_transition != null && _transition.IsPlaying)
            {
                UpdateTransition(_transition);
                return;
            }

            switch (_states.Current)
            {
                case GameState.Playing:
                    // 📖 Enter no hace nada jugando, pero se descarta igual: si quedara pendiente,
                    //    al morir reiniciaría la partida solo.
                    _inputReader.ConsumeConfirm();

                    if (_inputReader.ConsumePause())
                        Apply(_states.TogglePause());
                    else
                        AdvanceGrace(Time.unscaledDeltaTime);
                    break;

                case GameState.GameOver:
                    // 📖 Las dos teclas se consumen siempre, antes de mirar el bloqueo: las de los
                    //    primeros 300 ms se descartan en vez de quedar pendientes y saltar al terminar el
                    //    bloqueo. Enter reintenta el mismo nivel (la progresión no cambia al morir);
                    //    volver al menú no pide confirmación porque no hay nada que perder.
                    bool retry = _inputReader.ConsumeConfirm();
                    bool toMenu = _inputReader.ConsumePause();

                    switch (_deathLock.Advance(Time.unscaledDeltaTime, retry, toMenu))
                    {
                        case DeathCommand.Retry:
                            Apply(_states.Confirm());
                            break;
                        case DeathCommand.QuitToMenu:
                            Apply(_states.QuitToMainMenu());
                            break;
                    }
                    break;

                // 📖 Menú principal, pausa y los carteles de nivel: todo lo decide el menú.
                default:
                    // 📖 Escape está en UI/Cancel y en Player/Pause: se consumen los dos, con |
                    //    y no con ||, para que no quede ninguno pendiente para el cuadro siguiente.
                    bool back = _inputReader.ConsumeCancel() | _inputReader.ConsumePause();
                    bool submit = _inputReader.ConsumeConfirm();
                    bool hasDirection = _inputReader.TryConsumeNavigate(out Direction direction);

                    // 📖 Saltear se consume siempre, aunque no haya intro: si quedara pendiente,
                    //    saltearía la próxima.
                    bool skip = _inputReader.ConsumeSkip();

                    var frame = new MenuInputFrame(hasDirection, direction, submit, back, ReadMenuPointer(pointerMoved, pointer), skip);
                    ApplyMenu(_menu.Update(frame, Time.unscaledDeltaTime));
                    break;
            }
        }

        /// <summary>
        /// Marcador de depuración del renderer: un '+' en el carácter bajo el puntero, en
        /// cualquier pantalla, si está prendido en el Inspector.
        /// </summary>
        private void UpdatePointerMarker(Vector2 pointer)
        {
            if (_renderer != null && _renderer.SetPointerMarker(_renderer.ShowPointerCell, pointer))
                _needsRedraw = true;
        }

        /// <summary>El mouse de este cuadro, pasado a fila y columna del cuadro de texto.</summary>
        private MenuPointer ReadMenuPointer(bool moved, Vector2 pointer)
        {
            if (_renderer == null || _inputReader == null)
                return MenuPointer.None;

            // 📖 B04: solo la banda de las letras, no el aire entre líneas: si no, cada ítem
            //    se iluminaba unos 10 px antes de que el mouse llegara a su palabra.
            bool hasCell = _renderer.TryGetLetterAt(pointer, out int row, out int column);
            return new MenuPointer(moved, hasCell, row, column, _inputReader.ClickPressedThisFrame, _inputReader.ClickReleasedThisFrame);
        }

        /// <summary>
        /// Arranca la gracia: la víbora espera quieta con la cabeza parpadeando y el primer
        /// tick llega cuando termina (reglas 16 y 17 de la spec).
        /// </summary>
        private void BeginGrace()
        {
            // 📖 El metrónomo ya viene frenado (menú o fin de partida); se frena igual para
            //    que ningún tick se cuele durante la gracia, venga de donde venga.
            _tickDriver?.Pause();
            _needsRedraw = true;

            if (!_grace.Begin(_menuTimings.ResumeGrace))
                _tickDriver?.Resume();
        }

        private void AdvanceGrace(float deltaTime)
        {
            switch (_grace.Advance(deltaTime))
            {
                case GraceChange.HeadChanged:
                    _needsRedraw = true;
                    break;
                case GraceChange.Ended:
                    _needsRedraw = true;
                    _tickDriver?.Resume();
                    break;
            }
        }

        // ---------------- transiciones de nivel ----------------

        /// <summary>Un cuadro de la celebración o del barrido.</summary>
        private void UpdateTransition(LevelTransition transition)
        {
            if (_inputReader == null)
                return;

            // 📖 Enter, Espacio o click la saltean (spec de niveles, "Controles"). Todo lo demás
            //    se descarta, también las flechas: el lector se vacía en cada cuadro, así ninguna
            //    tecla de la transición llega al cartel ni al nivel nuevo.
            bool skip = _inputReader.ConsumeConfirm() | _inputReader.ClickPressedThisFrame;
            _inputReader.Clear();

            if (skip)
                transition.Skip();

            LevelTransitionChange change = transition.Advance(Time.unscaledDeltaTime, out MenuSound sound);

            // 📖 Antes de aplicar: el cartel que abre OpenPanel suena después del último sonido de la ola.
            _sfx?.Play(sound);
            ApplyTransition(change);
        }

        private void ApplyTransition(LevelTransitionChange change)
        {
            switch (change)
            {
                case LevelTransitionChange.Redraw:
                    _needsRedraw = true;
                    break;
                case LevelTransitionChange.SwapLevel:
                    // 📖 Desde acá, detrás del frente se ve el nivel nuevo: su víbora y el contador en 0.
                    ShowCurrentLevel();
                    BuildNewGame();
                    break;
                case LevelTransitionChange.OpenPanel:
                    OpenLevelEndPanel();
                    break;
                case LevelTransitionChange.Done:
                    // 📖 El nivel está listo: arranca la gracia de siempre. Lo que se aprieta en ella cuenta.
                    _inputReader?.Clear();
                    BeginGrace();
                    break;
            }
        }

        /// <summary>La última manzana: el juego ya se frenó y festeja la víbora (o la campaña).</summary>
        private void StartCelebration(bool finale)
        {
            _tickDriver?.Pause();

            // 📖 Los efectos de la manzana anterior no se mezclan con la ola.
            _eat?.Clear();

            if (_transition == null || _loop == null)
            {
                OpenLevelEndPanel();
                return;
            }

            if (finale)
                _transition.StartFinale(_loop.SnakeLength, LevelTransitionLayer.FarthestFloorDistance(_loop.Grid, _loop.SnakeHead));
            else
                _transition.StartCelebrate(_loop.SnakeLength);

            _needsRedraw = true;
        }

        /// <summary>Terminó la celebración: se abre el cartel de nivel o el del final.</summary>
        private void OpenLevelEndPanel()
        {
            // 📖 Current sigue siendo el nivel completado: el siguiente se elige al SEGUIR.
            if (_states.Current == GameState.CampaignCompleted)
                _menu?.OpenCampaignComplete(_levels.Count);
            else if (_progression != null && _nextLevel >= 0)
                _menu?.OpenLevelComplete(_progression.Current + 1, _levels[_nextLevel].Name);

            _sfx?.Play(MenuSound.OpenPause);

            // 📖 Pasar el lector a modo menú descarta lo que quedara del nivel.
            EnterMenuMode();
        }

        /// <summary>
        /// Empieza el barrido que construye un nivel: guarda lo que se ve detrás del panel, cierra
        /// el menú y deja que la transición pida el cambio de nivel y la gracia.
        /// </summary>
        /// <param name="levelToSelect">El nivel que se va a jugar (SEGUIR), o -1 si ya está elegido (JUGAR).</param>
        private void BeginSweep(int levelToSelect)
        {
            // 📖 La foto va antes de elegir el nivel nuevo: es la del que termina (o el fondo del menú).
            IMenuView? menu = _menu != null && _menu.IsOpen ? _menu : null;
            if (_transition != null && _renderer != null && _loop != null && _progression != null)
                _renderer.CaptureSweepBackground(_loop, CurrentHud(_progression), menu, _transition);

            if (levelToSelect >= 0)
                _progression?.Select(levelToSelect);

            CloseMenu();

            if (_transition == null)
            {
                ShowCurrentLevel();
                BuildNewGame();
                BeginGrace();
                return;
            }

            _transition.StartSweep();
            _needsRedraw = true;
        }

        /// <summary>Nivel, total y nombre para el HUD y el menú.</summary>
        /// <remarks>🔴GC Un struct con el nombre del nivel (el string de su definición): no reserva memoria.</remarks>
        private static HudInfo CurrentHud(LevelProgression progression)
            => new HudInfo(progression.Current + 1, progression.Count, progression.CurrentLevel.Name,
                progression.Highest + 1, progression.Completed);

        /// <summary>
        /// Recrea todos los modelos y el GameLoop para empezar una partida nueva.
        /// </summary>
        /// <remarks>
        /// Recrea los modelos en vez de resetearlos in-place. Son ~9 KB de allocations
        /// por muerte, no por frame: no vale la pena el código extra de un Reset(). 🟡PERF
        /// </remarks>
        private void BuildNewGame()
        {
            if (_progression == null || _tickDriver == null || _inputReader == null || _renderer == null)
                return;

            LevelDefinition level = _progression.CurrentLevel;
            var snake = new SnakeModel(level.Grid, level.Start, level.StartDirection, level.InitialLength);

            IRandom random = _useFixedSeed ? new SystemRandom(_seed) : new SystemRandom();
            var spawner = new FoodSpawner(level.Grid, random);

            // 📖 Acá se ve la inyección: GameLoop recibe un IInputReader y un IFoodSpawner,
            //    no las clases concretas. No sabe que atrás hay un teclado ni de dónde
            //    sale el azar. El objetivo y la primera manzana son del nivel.
            _loop = new GameLoop(snake, _inputReader, spawner, level.FoodTarget, level.FirstFood);

            // 📖 Limpiar el input pendiente: los giros que quedaron encolados mientras
            //    la víbora agonizaba no tienen por qué aplicarse a la partida nueva.
            _inputReader.Clear();

            _tickDriver.TicksPerSecond = level.Speed.For(0);

            // 📖 Los efectos eran de la víbora anterior: reintentar, reiniciar y cambiar de nivel pasan por acá.
            _eat?.Clear();

            _needsRedraw = true;
        }

        /// <summary>Le pasa al renderer el tablero del nivel actual, si no es el que ya tiene.</summary>
        private void ShowCurrentLevel()
        {
            if (_progression == null || _renderer == null)
                return;

            // 📖 Reintentar el mismo nivel no rearma su fondo: SetLevel reserva memoria y la
            //    regla es una vez por nivel, no una vez por muerte.
            GridModel grid = _progression.CurrentLevel.Grid;
            if (grid == _shownGrid)
                return;

            _renderer.ShowLevel(grid);
            _shownGrid = grid;
        }

        /// <summary>
        /// La última manzana del nivel: guarda el avance en el acto (regla 20, antes de cualquier
        /// cartel) y pasa al cartel de nivel o de campaña completa.
        /// </summary>
        private void CompleteLevel()
        {
            if (_progression == null || _loop == null)
                return;

            string name = _progression.CurrentLevel.Name;
            LevelAdvance advance = _progression.CompleteCurrent();
            _nextLevel = advance.NextLevel;

            // 📖 Al ganar suena el de comer (lo reprodujo OnTick); el arpegio llega con la ola.
            Apply(advance.CampaignCompleted ? _states.NotifyCampaignCompleted() : _states.NotifyLevelCompleted());

            Debug.Log(advance.CampaignCompleted
                ? $"[{nameof(GameBootstrap)}] {name} completo: ¡campaña completa!"
                : $"[{nameof(GameBootstrap)}] {name} completo en {_loop.StepCount} pasos. Sigue: {_levels[advance.NextLevel].Name}.");
        }

        private void OnTick()
        {
            if (_loop == null || _renderer == null || _progression == null || _tickDriver == null)
                return;

            int scoreAntes = _loop.Score;
            StepOutcome outcome = _loop.Step();
            bool comio = _loop.Score > scoreAntes;

            // 📖 La velocidad se recalcula desde el score, no se incrementa al comer.
            //    Así no hay estado que se pueda desincronizar: mismo score, misma velocidad,
            //    siempre — incluso después de reiniciar.
            _tickDriver.TicksPerSecond = _progression.CurrentLevel.Speed.For(_loop.Score);

            if (comio)
            {
                _sfx?.PlayEat();

                // 📖 La última manzana no dispara nada: manda la celebración.
                if (!_loop.IsWon)
                    _eat?.Trigger(_loop.SnakeHead, _loop.SnakeLength);
            }

            _needsRedraw = true;

            if (!_loop.IsOver)
                return;

            if (_loop.IsWon)
            {
                CompleteLevel();
                return;
            }

            // 📖 El tick se frena acá y no adentro del GameLoop: el Core no sabe que
            //    existe un metrónomo, y no tiene por qué saberlo. Al morir no se guarda nada.
            Apply(_states.NotifyGameOver());
            _sfx?.PlayDead();

            Debug.Log($"[{nameof(GameBootstrap)}] Fin: {outcome} · {_loop.Score}/{_loop.FoodTarget} manzanas · {_loop.StepCount} pasos. Enter para reintentar.");
        }

        /// <summary>Lo que pidió el menú: casi todo pasa por la máquina de estados y termina en <see cref="Apply"/>.</summary>
        private void ApplyMenu(MenuStep step)
        {
            // 📖 El volumen nuevo se aplica ANTES de sonar: la prueba tiene que oírse al nivel nuevo.
            if (step.Command == MenuCommand.VolumeChanged && _sfxVolume != null)
                _sfx?.SetVolume(_sfxVolume.Gain);

            _sfx?.Play(step.Sound, step.SoundVariant);

            switch (step.Command)
            {
                case MenuCommand.StartGame:
                    // 📖 JUGAR sin progreso o CONTINUAR: el nivel más lejano habilitado (con
                    //    highest 0 es el primero).
                    _progression?.Select(_progression.Highest);
                    Apply(_states.StartGame());
                    break;
                case MenuCommand.StartFromFirstLevel:
                    // 📖 DESDE EL NIVEL 1 no borra nada: completar niveles ya pasados no baja
                    //    ni guarda el progreso (regla 20).
                    _progression?.Select(0);
                    Apply(_states.StartGame());
                    break;
                case MenuCommand.Resume:
                    Apply(_states.Resume());
                    break;
                case MenuCommand.Restart:
                    // 📖 REINICIAR NIVEL: el mismo nivel desde cero. Abandonar no guarda nada.
                    Apply(_states.Restart());
                    break;
                case MenuCommand.QuitToMainMenu:
                    Apply(_states.QuitToMainMenu());
                    break;
                case MenuCommand.NextLevel:
                    Apply(_states.StartNextLevel());
                    break;
                case MenuCommand.Quit:
                    // 📖 Ya está sonando el de morir (step.Sound): la app se cierra cuando termina.
                    _quitAt = Time.unscaledTime + (_sfx != null ? _sfx.QuitSoundDuration : 0f);
                    break;
            }

            if (step.NeedsRedraw)
                _needsRedraw = true;
        }

        /// <summary>
        /// El único lugar que sincroniza la sesión, el menú, el input y el metrónomo. Si algo
        /// cambia de estado, pasa por acá.
        /// </summary>
        private void Apply(StateChange change)
        {
            // 📖 Cualquier cambio de estado corta la gracia que estuviera corriendo. Si no, pausar
            //    durante la gracia dejaría que su final reanude el metrónomo con la pausa abierta.
            if (change != StateChange.None)
                _grace.Stop();

            switch (change)
            {
                case StateChange.GameStarted:
                    // 📖 Desde el menú principal o JUGAR, donde no se veía la partida, el nivel se
                    //    construye con el barrido (el nivel ya lo eligió ApplyMenu). Reintentar y
                    //    REINICIAR NIVEL son instantáneos: meta de menos de 1 s entre el choque y el paso.
                    if (_menu != null && _menu.IsOpen && !MenuLayout.ShowsBoard(_menu))
                    {
                        BeginSweep(-1);
                        break;
                    }

                    // 📖 Al reintentar es el mismo nivel y ShowCurrentLevel no hace nada.
                    _transition?.Stop();
                    ShowCurrentLevel();
                    BuildNewGame();
                    CloseMenu();
                    BeginGrace();
                    break;
                case StateChange.LevelCompleted:
                    // 📖 Primero la celebración; el cartel se abre cuando termina (OpenPanel).
                    StartCelebration(finale: false);
                    break;
                case StateChange.CampaignCompleted:
                    StartCelebration(finale: true);
                    break;
                case StateChange.LevelStarted:
                    BeginSweep(_nextLevel);
                    _nextLevel = -1;
                    break;
                case StateChange.Paused:
                    _tickDriver?.Pause();
                    OpenMenu(MenuScreen.Pause);
                    _sfx?.Play(MenuSound.OpenPause);
                    break;
                case StateChange.Resumed:
                    // 📖 CloseMenu pasa el lector a modo juego, y eso descarta lo pendiente: las
                    //    flechas usadas para navegar la pausa no giran la víbora al continuar.
                    //    Las que se aprieten durante la gracia sí cuentan, a propósito.
                    CloseMenu();
                    BeginGrace();
                    break;
                case StateChange.Ended:
                    _tickDriver?.Pause();
                    // 📖 La víbora muerta no digiere. Los anillos y los destellos terminan solos.
                    _eat?.StopBites();
                    _deathLock.Begin(_menuTimings.DeathInputLock);
                    break;
                case StateChange.ReturnedToMenu:
                    // 📖 Regla 2: desde la pausa o el fin de partida, con la intro corta.
                    _tickDriver?.Pause();
                    _eat?.Clear();
                    OpenMenu(MenuScreen.Main, IntroKind.Short);
                    break;
                case StateChange.None:
                    break;
            }
        }

        /// <param name="intro">Con qué intro se construye el menú principal (no aplica a la pausa).</param>
        private void OpenMenu(MenuScreen screen, IntroKind intro = IntroKind.None)
        {
            if (screen == MenuScreen.Pause)
                _menu?.OpenPause();
            else
                _menu?.OpenMain(intro);

            EnterMenuMode();
        }

        /// <summary>Con un menú ya abierto en el director: el lector pasa a modo menú y se ve el puntero.</summary>
        private void EnterMenuMode()
        {
            _inputReader?.SetMode(InputMode.Menu);

            // 📖 Regla 21: el puntero se ve en los menús y se oculta jugando.
            Cursor.visible = true;
            _needsRedraw = true;
        }

        private void CloseMenu()
        {
            _menu?.Close();
            _inputReader?.SetMode(InputMode.Game);
            Cursor.visible = false;
            _needsRedraw = true;
        }

        /// <summary>SALIR. En el editor Application.Quit no hace nada: queda solo el log (regla 20).</summary>
        private void QuitGame()
        {
            Debug.Log($"[{nameof(GameBootstrap)}] Salir.");
            Application.Quit();

#if UNITY_EDITOR
            // 📖 En el editor la app no se cierra: el menú vuelve a estar vivo para seguir probando.
            OpenMenu(MenuScreen.Main);
#endif
        }

        private void LateUpdate()
        {
            CheckMenuMatchesSession();

            if (_renderer == null || !_needsRedraw)
                return;

            // 📖 Acá y no en Update: el metrónomo corre después que este Update. Frenado vuelve a 0,
            //    así que en la pausa queda el último valor y el bocado no pega un salto.
            if (_eat != null && _tickDriver != null && _tickDriver.IsRunning)
                _eat.StepProgress = _tickDriver.StepProgress;

            _needsRedraw = false;
            Draw();
        }
           
        private void Draw()
        {
            if (_loop == null || _renderer == null || _progression == null)
                return;

            IMenuView? menu = _menu != null && _menu.IsOpen ? _menu : null;

            // 📖 La cabeza parpadea en la pausa (lo cuenta el director) y en la gracia.
            bool headVisible = menu != null ? _menu!.HeadVisible : _grace.HeadVisible;

            _renderer.Render(_loop, CurrentHud(_progression), menu, headVisible, _transition, _eat);
        }

        /// <summary>
        /// Solo en el editor: avisa si la sesión y el menú se desincronizaron (por ejemplo,
        /// Paused sin menú abierto). Avisa una vez, no en cada cuadro.
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void CheckMenuMatchesSession()
        {
            // 📖 Durante la celebración la sesión ya está en LevelCompleted y el cartel todavía no se abrió.
            if (_menu == null || _reportedMenuMismatch || (_transition != null && _transition.IsPlaying))
                return;

            bool shouldBeOpen = _states.Current == GameState.MainMenu || _states.Current == GameState.Paused
                                || _states.Current == GameState.LevelCompleted || _states.Current == GameState.CampaignCompleted;

            if (shouldBeOpen == _menu.IsOpen)
                return;

            _reportedMenuMismatch = true;
            Debug.LogError($"[{nameof(GameBootstrap)}] Sesión en {_states.Current} y menú en {_menu.Screen}: no coinciden.", this);
        }
    }
}
