using TMPro;
using Unity.Profiling;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Muestra el juego en un único TMP: le pide el cuadro a <see cref="AsciiFrame"/> y lo
    /// copia al label. Además ajusta el tamaño de fuente para que el cuadro entre.
    /// </summary>
    /// <remarks>
    /// Solo LEE el estado del juego, por eso recibe <see cref="IBoardView"/> y no el
    /// GameLoop: desde acá es imposible hacer avanzar la partida. ⚠️SOLID
    /// 📖 Hasta la tarea 5 este archivo armaba el string a mano (446 líneas). El dibujo
    /// ahora vive en <see cref="BoardLayer"/>, el canvas y el serializer; acá queda solo
    /// lo que necesita Unity: el TMP, el tiempo y el tamaño del rect.
    /// </remarks>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public sealed class AsciiRenderer : MonoBehaviour
    {
        // 📖 Cuántos caracteres de texto con tags se reservan por cada carácter del cuadro. Medido
        //    con el cuadro de 84×27: la intro llega a 4.400 y una víbora enredada de 300, a 8.800.
        //    Con 4 son 9.072, unos 3,3 MB; con el de 96×27 del juego, 10.368 y unos 3,9 MB. El
        //    peor caso teórico (24) costaría más de 20 MB y no pasa nunca.
        private const int ReservedPerCharacter = 4;

        [SerializeField] private AsciiPalette? _palette;

        [Tooltip("Marco alrededor del tablero. Va POR FUERA de la grilla jugable, y arriba lleva el score.")]
        [SerializeField] private bool _drawBorder = true;

        [Tooltip("El material de la pantalla CRT, el MISMO que usa el pase de Renderer2D: de acá salen la curva y el margen para que el mouse elija lo que se ve. Vacío = el mouse no se corrige.")]
        [SerializeField] private Material? _crtMaterial;

        [Header("Depuración")]
        [Tooltip("Dibuja un + en el carácter que está bajo el puntero, para comprobar que el mouse queda alineado con el texto.")]
        [SerializeField] private bool _showPointerCell;

        private TMP_Text _label = null!;
        private AsciiFrame? _frame;

        // 📖 Dónde quedó la grilla dentro del rect. Solo cambia con el tamaño de fuente o
        //    del rect, no con el texto (la fuente es monoespaciada): se lee una vez y se
        //    vuelve a leer cuando cambia el tamaño de la ventana.
        private AsciiGridGeometry _geometry;
        private bool _geometryDirty = true;

        // 📖 Los nombres son los de Assets/Shaders/CrtScreen.shader.
        private const string CurvatureKeyword = "_CURVATURE_ON";
        private static readonly int _crtOnId = Shader.PropertyToID("_CrtOn");
        private static readonly int _crtIntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int _crtCurvatureId = Shader.PropertyToID("_Curvature");
        private static readonly int _crtCurvatureSidesId = Shader.PropertyToID("_CurvatureSides");
        private static readonly int _crtMarginId = Shader.PropertyToID("_Margin");

        private static readonly ProfilerMarker _setTextMarker = new ProfilerMarker("AsciiRenderer.SetText");
        private static readonly ProfilerMarker _buildMarker = new ProfilerMarker("AsciiRenderer.BuildFrame");

        /// <summary>
        /// Las posiciones del menú en el cuadro que se dibuja. El director las usa para el
        /// mouse: así lo que se clickea es exactamente lo que se ve. null antes de Initialize.
        /// </summary>
        public MenuLayout? MenuLayout => _frame?.Menu.Layout;

        /// <summary>Si está prendido el marcador de depuración del puntero (Inspector).</summary>
        public bool ShowPointerCell => _showPointerCell;

        private void Awake()
        {
            _label = GetComponent<TMP_Text>();
            ConfigureLabel(_label);

            if (_palette == null)
                Debug.LogError($"[{nameof(AsciiRenderer)}] Falta la paleta en el Inspector.", this);
        }

        /// <summary>
        /// La configuración del TMP que necesita el cuadro ASCII. Pública para que los tests
        /// de la geometría usen exactamente la misma.
        /// </summary>
        public static void ConfigureLabel(TMP_Text label)
        {
            // ⚠️API En TMP de Unity 6 el no-wrap es 'textWrappingMode'. En versiones
            //       viejas era enableWordWrapping = false.
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = true;
            label.enableAutoSizing = false;
            label.lineSpacing = 0f;
            label.characterSpacing = 0f;

            // 📖 Alineado a la IZQUIERDA y centrado con el margen que pone FitToRect, no con
            //    Center. Center centra cada línea por separado y no cuenta los espacios del
            //    final: como todas las filas terminan en "# ", una fila con algo visible en la
            //    última columna (el '+' del marcador, por ejemplo) quedaba medio carácter más
            //    a la izquierda que las demás. Vertical sigue en el medio: son siempre 27 líneas.
            label.alignment = TextAlignmentOptions.Left;
        }

        // 📖 Unity lo llama cuando cambia el tamaño del rect (por ejemplo, al cambiar la
        //    resolución o el tamaño de la ventana). Puede llegar antes de Initialize.
        private void OnRectTransformDimensionsChange()
        {
            if (_frame == null || _label == null)
                return;

            FitToRect(_label, _frame.Canvas.Width, _frame.Canvas.Height, this);
            _geometryDirty = true;
        }

        /// <summary>
        /// Arma el cuadro del juego (<see cref="AsciiFrame.GameColumns"/> × <see cref="AsciiFrame.GameRows"/>),
        /// calcula el tamaño de fuente que lo hace entrar y reserva la memoria de TMP. Lo llama
        /// el bootstrap una sola vez, antes de <see cref="ShowLevel"/> y del primer Render.
        /// </summary>
        /// <remarks>
        /// 📖 Tarea 6 de la spec de niveles: el cuadro mide siempre lo mismo, sea cual sea el
        /// nivel. Así el fontSize, la geometría del mouse y la reserva se calculan una vez y
        /// cambiar de nivel no mueve nada en pantalla salvo el tablero.
        /// </remarks>
        public void Initialize()
        {
            // 📖 Sin paleta no hay nada que dibujar. El error ya lo avisó Awake.
            if (_palette == null)
                return;

            _frame = new AsciiFrame(AsciiFrame.GameColumns, AsciiFrame.GameRows, _palette, _drawBorder);
            FitToRect(_label, _frame.Canvas.Width, _frame.Canvas.Height, this);
            ReserveCharacters(_label, _frame.Canvas.Width, _frame.Canvas.Height);
            _geometryDirty = true;
        }

        /// <summary>
        /// Elige el nivel que se dibuja: centrado en el cuadro, con su contorno. No reajusta la
        /// fuente ni la geometría del mouse. Reserva memoria (el fondo del nivel): una vez por
        /// nivel, nunca por cuadro.
        /// </summary>
        public void ShowLevel(GridModel grid)
        {
            if (_frame == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] ShowLevel sin Initialize.", this);
                return;
            }

            // 📖 El validador de niveles ya lo impide; esto cubre un tablero armado a mano
            //    (el del bootstrap hasta la tarea 8 de la spec de niveles).
            if (BoardLayer.ColumnsFor(grid, _drawBorder) > _frame.Canvas.Width || BoardLayer.RowsFor(grid, _drawBorder) > _frame.Canvas.Height)
                Debug.LogWarning($"[{nameof(AsciiRenderer)}] El tablero de {grid.Width}×{grid.Height} no entra en el cuadro de {_frame.Canvas.Width}×{_frame.Canvas.Height}: se va a ver recortado.", this);

            _frame.Board.SetLevel(grid);
        }

        /// <summary>
        /// Reserva de una vez, al cargar, el arreglo de TMP que más pesa, para que no crezca
        /// en medio de la intro o de la partida. Pública para que la pruebe su test.
        /// </summary>
        /// <remarks>
        /// 🔴GC TMP dimensiona <c>characterInfo</c> por el largo del texto CON los tags de color,
        /// y lo rehace entero (~1,5 MB) cada vez que ese largo pasa su récord: ~20 MB de basura
        /// solo en la intro. Si algún cuadro pasa lo reservado, TMP lo agranda como siempre.
        /// ⚠️API Depende de que TMP nunca achique el arreglo (vertexBufferAutoSizeReduction
        /// apagado, como viene por defecto).
        /// </remarks>
        public static void ReserveCharacters(TMP_Text label, int columns, int rows)
        {
            int capacity = columns * rows * ReservedPerCharacter;
            TMP_TextInfo info = label.textInfo;

            if (info.characterInfo.Length < capacity)
                TMP_TextInfo.Resize(ref info.characterInfo, capacity, false);
        }

        /// <summary>El carácter del cuadro que está bajo un punto de la pantalla.</summary>
        /// <param name="screenPosition">En píxeles de pantalla, como lo da el Input System.</param>
        /// <returns>false si el punto cae fuera del cuadro o todavía no se dibujó nada.</returns>
        public bool TryGetCellAt(Vector2 screenPosition, out int row, out int column)
        {
            if (TryGetLocalPoint(screenPosition, out Vector2 local))
                return _geometry.TryHit(local.x, local.y, out row, out column);

            row = -1;
            column = -1;
            return false;
        }

        /// <summary>
        /// Como <see cref="TryGetCellAt"/>, pero a lo alto cuenta solo la banda de las
        /// mayúsculas: en el aire entre dos líneas no hay nada. Para el mouse de los menús (B04).
        /// </summary>
        public bool TryGetLetterAt(Vector2 screenPosition, out int row, out int column)
        {
            if (TryGetLocalPoint(screenPosition, out Vector2 local))
                return _geometry.TryHitLetters(local.x, local.y, out row, out column);

            row = -1;
            column = -1;
            return false;
        }

        /// <summary>Un punto de la pantalla en coordenadas locales del rect, con la geometría al día.</summary>
        private bool TryGetLocalPoint(Vector2 screenPosition, out Vector2 local)
        {
            local = default;

            if (_frame == null)
                return false;

            if (_geometryDirty)
                RefreshGeometry(_frame);

            if (!_geometry.IsValid)
                return false;

            // 📖 Con un canvas Overlay no hay cámara: se pasa null. Con Screen Space -
            //    Camera hay que pasar la del canvas, o el punto queda corrido.
            Canvas? canvas = _label.canvas;
            Camera? eventCamera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            // 📖 El efecto CRT lo dibuja la cámara: sin cámara no hay vidrio curvo que corregir.
            if (eventCamera != null && _crtMaterial != null)
                screenPosition = ToImagePoint(screenPosition, eventCamera.pixelRect, _crtMaterial);

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_label.rectTransform, screenPosition, eventCamera, out local);
        }

        /// <summary>
        /// El punto de la imagen que se ve en un punto de la pantalla, según la curva del vidrio y
        /// el margen que tiene ahora el material CRT. Pública para que la pruebe su test.
        /// </summary>
        /// <param name="screenPosition">En píxeles de pantalla.</param>
        /// <param name="screen">Lo que ocupa la imagen de la cámara, en píxeles de pantalla.</param>
        /// <returns>
        /// También en píxeles. En el margen y en las esquinas cae fuera de <paramref name="screen"/>:
        /// ahí no hay ninguna celda.
        /// </returns>
        /// <remarks>
        /// 🔴GC Corre en cada cuadro con un menú abierto: solo lee el material. Se lee siempre, sin
        /// guardar los valores, para que mover la curvatura en Play mueva también el mouse.
        /// </remarks>
        public static Vector2 ToImagePoint(Vector2 screenPosition, Rect screen, Material crt)
        {
            // 📖 Con el efecto apagado, el shader dibuja la imagen como entró.
            if (crt.GetFloat(_crtOnId) < 0.5f || screen.width <= 0f || screen.height <= 0f)
                return screenPosition;

            float intensity = crt.GetFloat(_crtIntensityId);
            float curved = crt.IsKeywordEnabled(CurvatureKeyword) ? intensity : 0f;
            float sides = crt.GetFloat(_crtCurvatureSidesId) * curved;
            float topAndBottom = crt.GetFloat(_crtCurvatureId) * curved;
            float x = (screenPosition.x - screen.x) / screen.width * 2f - 1f;
            float y = (screenPosition.y - screen.y) / screen.height * 2f - 1f;

            CrtCurvature.ToImage(x, y, sides, topAndBottom, out float imageX, out float imageY);

            // 📖 El margen achica la imagen dentro del vidrio: es GlassScale en el shader.
            float scale = 1f + crt.GetFloat(_crtMarginId) * intensity;

            return new Vector2(
                screen.x + (imageX * scale + 1f) * 0.5f * screen.width,
                screen.y + (imageY * scale + 1f) * 0.5f * screen.height);
        }

        /// <summary>
        /// Mueve el marcador de depuración a la celda bajo el puntero, o lo saca si
        /// <paramref name="show"/> es false o el puntero está fuera del cuadro.
        /// </summary>
        /// <returns>true si el marcador cambió (hay que redibujar).</returns>
        public bool SetPointerMarker(bool show, Vector2 screenPosition)
        {
            if (_frame == null)
                return false;

            if (show && TryGetCellAt(screenPosition, out int row, out int column))
                return _frame.SetMarker(row, column);

            return _frame.SetMarker(-1, -1);
        }

        private void RefreshGeometry(AsciiFrame frame)
        {
            // 📖 textInfo se completa cuando TMP genera la malla, que normalmente pasa al
            //    final del cuadro. Se fuerza acá para medir ya. Pasa solo al arrancar y al
            //    cambiar el tamaño de la ventana, no en cada cuadro.
            _label.ForceMeshUpdate();
            _geometryDirty = !TmpGridGeometry.TryRead(_label.textInfo, frame.Canvas.Width, frame.Canvas.Height, out _geometry);
        }

        /// <summary>Vuelca el estado actual del tablero, y el menú si hay uno abierto, a la pantalla.</summary>
        /// <param name="menu">El menú abierto, o null si se está jugando o en el fin de partida.</param>
        /// <param name="headVisible">false = la cabeza de la víbora está apagada en su parpadeo.</param>
        /// <param name="hud">Nivel, total y nombre para el HUD y el menú.</param>
        /// <param name="transition">La transición entre niveles en curso (o la última, que sigue a la vista), o null.</param>
        /// <param name="eat">Los efectos de comer, o null.</param>
        public void Render(IBoardView board, in HudInfo hud, IMenuView? menu, bool headVisible,
                           LevelTransition? transition = null, EatEffect? eat = null)
        {
            if (_palette == null)
                return;

            if (_frame == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] Render sin Initialize.", this);
                return;
            }

            if (_frame.Board.Level == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] Render sin ShowLevel.", this);
                return;
            }

            using (_buildMarker.Auto())
            {
                _frame.Compose(board, hud, menu, headVisible, transition, eat);
            }

            using (_setTextMarker.Auto())
            {
                // ⚠️API Confirmá el overload SetText(StringBuilder) en tu TMP.
                _label.SetText(_frame.Text);
            }
        }

        /// <summary>Al empezar un barrido entre niveles: guarda lo que se ve detrás del panel.</summary>
        /// <param name="menu">El menú que se va a cerrar (el cartel, el principal o JUGAR), o null.</param>
        public void CaptureSweepBackground(IBoardView board, in HudInfo hud, IMenuView? menu, LevelTransition? transition)
        {
            if (_frame == null || _frame.Board.Level == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] CaptureSweepBackground sin Initialize o sin ShowLevel.", this);
                return;
            }

            _frame.CaptureSweepBackground(board, hud, menu, transition);
        }

        /// <summary>
        /// Pone el fontSize más grande con el que lo que se ve del cuadro entra en el rect, y
        /// el margen izquierdo que lo centra a lo ancho (sin contar el espacio de relleno del
        /// final de cada fila). Pública para que los tests de la
        /// geometría midan con exactamente el mismo ajuste.
        /// </summary>
        /// <param name="context">Para los mensajes de error en la consola (opcional).</param>
        /// <returns>false si la fuente no sirve (sin Font Asset o sin '#').</returns>
        public static bool FitToRect(TMP_Text label, int columns, int rows, Object? context = null)
        {
            TMP_FontAsset? font = label.font;

            if (font == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] El TMP no tiene Font Asset.", context);
                return false;
            }

            if (!font.characterLookupTable.TryGetValue('#', out TMP_Character sample) || sample.glyph == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] La fuente no tiene '#'. ¿Generaste el rango 32-126?", context);
                return false;
            }

            float pointSize = font.faceInfo.pointSize;
            float charWidthRatio = sample.glyph.metrics.horizontalAdvance / pointSize;
            float lineHeightRatio = font.faceInfo.lineHeight / pointSize;

            // 📖 B03: cada fila termina en "# ": la última columna es el espacio de relleno de la
            //    celda del marco y nunca se ve. Se ajusta y se centra lo que se ve; ese espacio
            //    queda fuera del rect (el TMP no corta: overflow). Centrando las 96 columnas,
            //    sobraba un carácter de negro solo a la derecha y el mapa parecía torcido.
            int drawnColumns = Mathf.Max(1, columns - (BoardLayer.CharsPerCell - 1));

            Rect rect = label.rectTransform.rect;
            float byWidth = rect.width / (drawnColumns * charWidthRatio);
            float byHeight = rect.height / (rows * lineHeightRatio);
            float fontSize = Mathf.Min(byWidth, byHeight);

            // 📖 Lo que sobra a lo ancho se reparte a los dos lados. Como el fontSize es el
            //    mínimo de los dos, lo que se ve nunca es más ancho que el rect: el margen no
            //    puede dar negativo.
            float blockWidth = drawnColumns * charWidthRatio * fontSize;
            float sideMargin = Mathf.Max(0f, (rect.width - blockWidth) / 2f);

            label.fontSize = fontSize;
            label.margin = new Vector4(sideMargin, 0f, 0f, 0f);
            return true;
        }
    }
}
