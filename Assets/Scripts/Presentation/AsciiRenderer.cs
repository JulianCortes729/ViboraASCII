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

        private TMP_Text _label = null!;
        private AsciiFrame? _frame;

        private static readonly ProfilerMarker _setTextMarker = new ProfilerMarker("AsciiRenderer.SetText");
        private static readonly ProfilerMarker _buildMarker = new ProfilerMarker("AsciiRenderer.BuildFrame");

        public bool HasActiveRayEffect => _frame != null && _frame.Board.HasActiveRay;

        private void Awake()
        {
            _label = GetComponent<TMP_Text>();

            // ⚠️API En TMP de Unity 6 el no-wrap es 'textWrappingMode'. En versiones
            //       viejas era enableWordWrapping = false.
            _label.textWrappingMode = TextWrappingModes.NoWrap;
            _label.richText = true;
            _label.enableAutoSizing = false;
            _label.lineSpacing = 0f;
            _label.characterSpacing = 0f;
            _label.alignment = TextAlignmentOptions.Center;

            if (_palette == null)
                Debug.LogError($"[{nameof(AsciiRenderer)}] Falta la paleta en el Inspector.", this);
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
