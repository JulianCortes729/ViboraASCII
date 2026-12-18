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
        [SerializeField] private AsciiPalette? _palette;

        [Tooltip("Marco alrededor del tablero. Va POR FUERA de la grilla jugable, y arriba lleva el score.")]
        [SerializeField] private bool _drawBorder = true;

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

        private static readonly ProfilerMarker _setTextMarker = new ProfilerMarker("AsciiRenderer.SetText");
        private static readonly ProfilerMarker _buildMarker = new ProfilerMarker("AsciiRenderer.BuildFrame");

        public bool HasActiveRayEffect => _frame != null && _frame.Board.HasActiveRay;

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
            label.alignment = TextAlignmentOptions.Center;
        }

        // 📖 Unity lo llama cuando cambia el tamaño del rect (por ejemplo, al cambiar la
        //    resolución o el tamaño de la ventana). Puede llegar antes de Initialize.
        private void OnRectTransformDimensionsChange()
        {
            if (_frame == null || _label == null)
                return;

            FitFontSize(_frame.Canvas.Width, _frame.Canvas.Height);
            _geometryDirty = true;
        }

        /// <summary>
        /// Ata el renderer a un tablero y calcula el tamaño de fuente que lo hace entrar.
        /// Lo llama el bootstrap antes del primer Render.
        /// </summary>
        public void Initialize(GridModel grid)
        {
            // 📖 Sin paleta no hay nada que dibujar. El error ya lo avisó Awake.
            if (_palette == null)
                return;

            _frame = new AsciiFrame(grid, _palette, _drawBorder);
            FitFontSize(_frame.Canvas.Width, _frame.Canvas.Height);
            _geometryDirty = true;
        }

        /// <summary>El carácter del cuadro que está bajo un punto de la pantalla.</summary>
        /// <param name="screenPosition">En píxeles de pantalla, como lo da el Input System.</param>
        /// <returns>false si el punto cae fuera del cuadro o todavía no se dibujó nada.</returns>
        public bool TryGetCellAt(Vector2 screenPosition, out int row, out int column)
        {
            row = -1;
            column = -1;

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

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_label.rectTransform, screenPosition, eventCamera, out Vector2 local))
                return false;

            return _geometry.TryHit(local.x, local.y, out row, out column);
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
        public void Render(IBoardView board, int highScore, IMenuView? menu, bool headVisible)
        {
            if (_palette == null)
                return;

            if (_frame == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] Render sin Initialize.", this);
                return;
            }

            _frame.Board.AdvanceRay(Time.deltaTime);

            using (_buildMarker.Auto())
            {
                _frame.Compose(board, highScore, menu, headVisible);
            }

            using (_setTextMarker.Auto())
            {
                // ⚠️API Confirmá el overload SetText(StringBuilder) en tu TMP.
                _label.SetText(_frame.Text);
            }
        }

        public void TriggerRayEffect(GridPos origin)
        {
            if (_frame == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] TriggerRayEffect sin Initialize.", this);
                return;
            }

            _frame.Board.TriggerRay(origin);
        }

        /// <summary>El fontSize más grande con el que el cuadro entra completo en el rect.</summary>
        private void FitFontSize(int columns, int rows)
        {
            TMP_FontAsset? font = _label.font;

            if (font == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] El TMP no tiene Font Asset.", this);
                return;
            }

            if (!font.characterLookupTable.TryGetValue('#', out TMP_Character sample) || sample.glyph == null)
            {
                Debug.LogError($"[{nameof(AsciiRenderer)}] La fuente no tiene '#'. ¿Generaste el rango 32-126?", this);
                return;
            }

            float pointSize = font.faceInfo.pointSize;
            float charWidthRatio = sample.glyph.metrics.horizontalAdvance / pointSize;
            float lineHeightRatio = font.faceInfo.lineHeight / pointSize;

            Rect rect = _label.rectTransform.rect;
            float byWidth = rect.width / (columns * charWidthRatio);
            float byHeight = rect.height / (rows * lineHeightRatio);

            _label.fontSize = Mathf.Min(byWidth, byHeight);
        }
    }
}
