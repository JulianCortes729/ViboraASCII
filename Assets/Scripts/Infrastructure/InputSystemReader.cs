using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Vibora.Core;

namespace Vibora.Infrastructure
{
    /// <summary>
    /// Adaptador: traduce el Input System al puerto <see cref="IInputReader"/> del Core y
    /// a las entradas de los menús.
    /// </summary>
    /// <remarks>
    /// Tiene dos modos (<see cref="InputMode"/>). En modo juego las flechas encolan giros;
    /// en modo menú mueven la selección y la víbora no se entera. Todas las acciones quedan
    /// habilitadas siempre: el modo decide qué se escucha. Con Disable/Enable, Move
    /// dispararía al rehabilitarse con la flecha que estuviera apretada, y el asset de
    /// acciones es compartido.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class InputSystemReader : MonoBehaviour, IInputReader, IConfirmReader
    {
        [Header("Acciones de juego")]
        [Tooltip("Arrastrá acá Player/Move de Assets/Settings/InputSystem_Actions.")]
        [SerializeField] private InputActionReference? _moveAction;

        [Tooltip("Arrastrá acá Player/Pause (Escape y Start). Es la tecla de pausa: cambiala acá para configurarla.")]
        [SerializeField] private InputActionReference? _pauseAction;

        [Tooltip("Arrastrá acá UI/Submit. Confirma en los menús y reinicia en el fin de partida (Enter o Espacio).")]
        [SerializeField] private InputActionReference? _confirmAction;

        [Header("Acciones de menú")]
        [Tooltip("Arrastrá acá UI/Navigate. Flechas, WASD, stick y cruceta en los menús.")]
        [SerializeField] private InputActionReference? _navigateAction;

        [Tooltip("Arrastrá acá UI/Cancel. Volver en los menús (Escape y el botón este del gamepad).")]
        [SerializeField] private InputActionReference? _cancelAction;

        [Tooltip("Arrastrá acá UI/Skip. Cualquier tecla o click: saltea la intro.")]
        [SerializeField] private InputActionReference? _skipAction;

        [Tooltip("Arrastrá acá UI/Point. Posición del mouse.")]
        [SerializeField] private InputActionReference? _pointAction;

        [Tooltip("Arrastrá acá UI/Click. Botón izquierdo del mouse.")]
        [SerializeField] private InputActionReference? _clickAction;

        [Header("Ajustes")]
        [Tooltip("Cuántos giros se recuerdan entre paso y paso. 2 permite pre-programar una esquina.")]
        [SerializeField, Range(1, 4)] private int _bufferCapacity = 2;

        [Tooltip("Cuánto hay que mover el stick para que cuente. El teclado siempre da 1.")]
        [SerializeField, Range(0.1f, 0.9f)] private float _deadZone = 0.5f;

        [Tooltip("Lo cambia GameBootstrap. A mano solo para probar: en Play, pasalo a Menu y las flechas dejan de girar la víbora.")]
        [SerializeField] private InputMode _mode = InputMode.Game;

        private DirectionBuffer _buffer = null!;
        private readonly PointerMotion _pointerMotion = new PointerMotion();

        private InputAction? _move;
        private InputAction? _pause;
        private InputAction? _confirm;
        private InputAction? _navigate;
        private InputAction? _cancel;
        private InputAction? _skip;
        private InputAction? _point;
        private InputAction? _click;

        // 📖 Guardamos el vector anterior para desempatar diagonales (ver TryToDirection).
        private Vector2 _lastRaw;
        private Vector2 _lastNavigate;

        // 📖 Un solo bit por acción: "hubo una sin consumir". No se acumula a propósito:
        //    aporrear Enter o Escape tres veces no debe encolar tres reinicios o pausas.
        private bool _confirmPending;
        private bool _pausePending;
        private bool _cancelPending;
        private bool _skipPending;
        private bool _navigatePending;
        private Direction _navigateDirection;

        /// <summary>Giros esperando. Útil para mirarlo mientras probás.</summary>
        public int PendingCount => _buffer?.Count ?? 0;

        public InputMode Mode => _mode;

        private void Awake()
        {
            _buffer = new DirectionBuffer(_bufferCapacity);

            _move = Resolve(_moveAction, "movimiento", required: true);
            _pause = Resolve(_pauseAction, "pausa", required: false);
            _confirm = Resolve(_confirmAction, "confirmar", required: false);
            _navigate = Resolve(_navigateAction, "navegar", required: false);
            _cancel = Resolve(_cancelAction, "volver", required: false);
            _skip = Resolve(_skipAction, "saltear", required: false);
            _point = Resolve(_pointAction, "puntero", required: false);
            _click = Resolve(_clickAction, "click", required: false);
        }

        // 📖 OnEnable suscribe, OnDisable desuscribe. Sin el par, el callback sigue vivo
        //    cuando el objeto ya no está y explota o dispara input fantasma. ⚠️SOLID
        private void OnEnable()
        {
            Subscribe(_move, OnMovePerformed);
            Subscribe(_pause, OnPausePerformed);
            Subscribe(_confirm, OnConfirmPerformed);
            Subscribe(_navigate, OnNavigatePerformed);
            Subscribe(_cancel, OnCancelPerformed);
            Subscribe(_skip, OnSkipPerformed);

            // 📖 Point y Click no tienen callback: se consultan una vez por cuadro.
            _point?.Enable();
            _click?.Enable();
        }

        private void OnDisable()
        {
            // ⚠️ El asset de acciones es compartido: si más adelante otro sistema usa
            //    las mismas acciones, estos Disable lo van a apagar también. Cuando aparezca
            //    ese caso, hay que pasar a un InputActionMap propio.
            Unsubscribe(_move, OnMovePerformed);
            Unsubscribe(_pause, OnPausePerformed);
            Unsubscribe(_confirm, OnConfirmPerformed);
            Unsubscribe(_navigate, OnNavigatePerformed);
            Unsubscribe(_cancel, OnCancelPerformed);
            Unsubscribe(_skip, OnSkipPerformed);
            _point?.Disable();
            _click?.Disable();

            Clear();
            _lastNavigate = Vector2.zero;
        }

        // 📖 Para el campo de prueba del Inspector: si cambiás el modo a mano en Play, se
        //    descarta lo pendiente igual que con SetMode.
        private void OnValidate()
        {
            if (Application.isPlaying && _buffer != null)
                ClearPending();
        }

        /// <summary>
        /// Cambia a quién le llegan las teclas. Descarta todo lo pendiente: un giro o un
        /// Enter apretado en un modo no se aplica en el otro.
        /// </summary>
        public void SetMode(InputMode mode)
        {
            _mode = mode;
            ClearPending();
            _pointerMotion.Reset();
        }

        // ---------------- juego ----------------

        public bool TryConsumeDirection(out Direction direction) => _buffer.TryDequeue(out direction);

        public bool ConsumeConfirm() => Consume(ref _confirmPending);

        /// <summary>La tecla de pausa. Funciona en los dos modos: en el menú también vuelve atrás.</summary>
        public bool ConsumePause() => Consume(ref _pausePending);

        public void Clear()
        {
            ClearPending();
            _lastRaw = Vector2.zero;
        }

        // ---------------- menú ----------------

        /// <summary>Una flecha recién apretada en modo menú. Si hubo varias en el cuadro, la última.</summary>
        public bool TryConsumeNavigate(out Direction direction)
        {
            direction = _navigateDirection;
            return Consume(ref _navigatePending);
        }

        /// <summary>Volver (UI/Cancel). Para Escape en el menú usá <c>ConsumeCancel() | ConsumePause()</c>: Escape está en las dos.</summary>
        public bool ConsumeCancel() => Consume(ref _cancelPending);

        /// <summary>Cualquier tecla o click recién apretado, para saltear la intro.</summary>
        public bool ConsumeSkip() => Consume(ref _skipPending);

        /// <summary>
        /// Lee la posición del puntero en píxeles de pantalla. Devuelve true solo si se movió
        /// desde la lectura anterior. Llamalo una vez por cuadro, en modo menú.
        /// </summary>
        public bool ReadPointer(out Vector2 screenPosition)
        {
            screenPosition = _point != null ? _point.ReadValue<Vector2>() : Vector2.zero;
            return _point != null && _pointerMotion.Update(screenPosition);
        }

        public bool ClickPressedThisFrame => _click != null && _click.WasPressedThisFrame();

        public bool ClickReleasedThisFrame => _click != null && _click.WasReleasedThisFrame();

        // ---------------- callbacks ----------------

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            Vector2 raw = context.ReadValue<Vector2>();

            // 📖 En modo menú solo se recuerda el vector, sin encolar: así al volver al
            //    juego no aparece un giro que el jugador hizo para navegar (regla 18).
            if (_mode == InputMode.Game && TryToDirection(raw, _lastRaw, _deadZone, out Direction direction))
                _buffer.TryEnqueue(direction);

            _lastRaw = raw;
        }

        // 📖 Navigate es PassThrough: dispara performed en CADA cambio de valor, también
        //    al soltar (valor cero). Por eso alcanza con performed para seguir el flanco.
        private void OnNavigatePerformed(InputAction.CallbackContext context)
        {
            Vector2 raw = context.ReadValue<Vector2>();

            if (_mode == InputMode.Menu && TryNavigateEdge(raw, _lastNavigate, _deadZone, out Direction direction))
            {
                _navigateDirection = direction;
                _navigatePending = true;
            }

            _lastNavigate = raw;
        }

        // 📖 Alt+Enter es el atajo de Unity para pantalla completa: no tiene que elegir la
        //    opción marcada ni reiniciar la partida (B02).
        private void OnConfirmPerformed(InputAction.CallbackContext context)
        {
            if (context.control?.device is Keyboard keyboard && keyboard.altKey.isPressed)
                return;

            _confirmPending = true;
        }

        private void OnPausePerformed(InputAction.CallbackContext context) => _pausePending = true;

        private void OnCancelPerformed(InputAction.CallbackContext context) => _cancelPending |= _mode == InputMode.Menu;

        private void OnSkipPerformed(InputAction.CallbackContext context)
        {
            if (_mode != InputMode.Menu)
                return;

            // 📖 UI/Skip escucha <Keyboard>/anyKey, que también se dispara con Alt, Win y
            //    Alt+Tab. La spec dice que esas no saltean: se mira qué tecla fue.
            if (context.control?.device is Keyboard keyboard && !AnySkipKeyPressed(keyboard))
                return;

            _skipPending = true;
        }

        /// <summary>¿Alguna de las teclas apretadas saltea la intro?</summary>
        /// <remarks>
        /// 📖 Se mira isPressed y no wasPressedThisFrame: anyKey solo se dispara cuando se
        /// aprieta una tecla con ninguna otra apretada, así que la que está apretada es la
        /// nueva. Recorre ~110 teclas solo en ese momento, no en cada cuadro. No aloca.
        /// </remarks>
        private static bool AnySkipKeyPressed(Keyboard keyboard)
        {
            bool altHeld = keyboard.altKey.isPressed;
            var keys = keyboard.allKeys;

            for (int i = 0; i < keys.Count; i++)
            {
                KeyControl? key = keys[i];

                if (key != null && key.isPressed && IsSkipKey(key.keyCode, altHeld))
                    return true;
            }

            return false;
        }

        // ---------------- reglas puras ----------------

        /// <summary>
        /// ¿Esta tecla saltea la intro? Todas menos Alt, Win y el menú contextual, y ninguna con
        /// Alt apretado: Alt+Tab (cambiar de ventana) o Alt+Enter (pantalla completa) no son
        /// "quiero ver el menú".
        /// </summary>
        public static bool IsSkipKey(Key key, bool altHeld)
        {
            if (altHeld)
                return false;

            switch (key)
            {
                case Key.None:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftMeta:
                case Key.RightMeta:
                case Key.ContextMenu:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Vector2 -> Direction. <c>public static</c> y sin estado a propósito: es la regla
        /// con más casos borde de todo el input, así que tiene que poder testearse sola.
        /// </summary>
        // 📖 raw.y > 0 es "arriba en la pantalla" y mapea a Direction.Up, que en la grilla
        //    resta en Y. La inversión de ejes se resuelve acá, una sola vez.
        public static bool TryToDirection(Vector2 raw, Vector2 previous, float deadZone, out Direction direction)
        {
            direction = default;

            float ax = Mathf.Abs(raw.x);
            float ay = Mathf.Abs(raw.y);

            bool xActive = ax >= deadZone;
            bool yActive = ay >= deadZone;

            if (!xActive && !yActive)
                return false; // soltó todo

            bool horizontal;

            if (xActive && yActive)
            {
                // 📖 Diagonal. Pasa constantemente: el jugador aprieta Izquierda sin haber
                //    soltado Arriba. Descartarla sería comerse el giro. La regla: gana el eje
                //    que se ACABA de activar, porque es la tecla que el jugador acaba de tocar.
                bool xIsNew = Mathf.Abs(previous.x) < deadZone;
                bool yIsNew = Mathf.Abs(previous.y) < deadZone;

                if (xIsNew == yIsNew)
                    return false; // los dos a la vez, o ninguno nuevo: genuinamente ambiguo

                horizontal = xIsNew;
            }
            else
            {
                horizontal = xActive;
            }

            direction = horizontal
                ? (raw.x > 0f ? Direction.Right : Direction.Left)
                : (raw.y > 0f ? Direction.Up : Direction.Down);

            return true;
        }

        /// <summary>
        /// Navegar por flanco: true solo cuando aparece una dirección que en
        /// <paramref name="previous"/> no estaba activa. Mantener la flecha no repite.
        /// </summary>
        /// <remarks>
        /// 📖 Usa la misma regla de diagonales que <see cref="TryToDirection"/> y además pide
        /// que esa dirección sea NUEVA. Así, soltar la segunda tecla de una diagonal (volver
        /// de abajo+izquierda a solo abajo) no mueve la selección: abajo ya estaba apretada.
        /// La repetición al mantener apretado queda fuera de alcance (spec de menús).
        /// </remarks>
        public static bool TryNavigateEdge(Vector2 raw, Vector2 previous, float deadZone, out Direction direction)
        {
            if (!TryToDirection(raw, previous, deadZone, out direction))
                return false;

            return !IsActive(previous, direction, deadZone);
        }

        /// <summary>¿El vector empuja hacia esa dirección más allá de la zona muerta?</summary>
        private static bool IsActive(Vector2 value, Direction direction, float deadZone) => direction switch
        {
            Direction.Up => value.y >= deadZone,
            Direction.Down => value.y <= -deadZone,
            Direction.Right => value.x >= deadZone,
            Direction.Left => value.x <= -deadZone,
            _ => false
        };

        // ---------------- internos ----------------

        private void ClearPending()
        {
            _buffer.Clear();
            _confirmPending = false;
            _pausePending = false;
            _cancelPending = false;
            _skipPending = false;
            _navigatePending = false;
        }

        private static bool Consume(ref bool pending)
        {
            if (!pending)
                return false;

            pending = false;
            return true;
        }

        private InputAction? Resolve(InputActionReference? reference, string label, bool required)
        {
            InputAction? action = reference != null ? reference.action : null;

            if (action == null && required)
                Debug.LogError($"[{nameof(InputSystemReader)}] Falta asignar la acción de {label} en el Inspector.", this);
            else if (action == null)
                Debug.LogWarning($"[{nameof(InputSystemReader)}] Sin acción de {label}: esa entrada no va a responder.", this);

            return action;
        }

        private static void Subscribe(InputAction? action, System.Action<InputAction.CallbackContext> handler)
        {
            if (action == null)
                return;

            action.performed += handler;
            action.Enable();
        }

        private static void Unsubscribe(InputAction? action, System.Action<InputAction.CallbackContext> handler)
        {
            if (action == null)
                return;

            action.performed -= handler;
            action.Disable();
        }
    }
}
