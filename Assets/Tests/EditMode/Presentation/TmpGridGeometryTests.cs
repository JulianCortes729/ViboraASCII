using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// La geometría medida contra lo que TMP dibuja de verdad: la fuente del juego, la
    /// configuración del <see cref="AsciiRenderer"/> y un cuadro real (pausa, con tildes).
    /// Si TMP pusiera un carácter en otro lado del que dice la geometría, el mouse
    /// apuntaría a la celda equivocada.
    /// </summary>
    [TestFixture]
    public sealed class TmpGridGeometryTests
    {
        private const string FontPath = "Assets/Fonts/CASCADIAMONO SDF.asset";

        private GameObject _canvasObject = null!;
        private TextMeshProUGUI _label = null!;
        private AsciiPalette _palette = null!;
        private AsciiFrame _frame = null!;

        [SetUp]
        public void SetUp()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Assert.IsNotNull(font, $"No se encontró {FontPath}");

            _canvasObject = new GameObject("Canvas", typeof(Canvas));
            _canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var textObject = new GameObject("Ascii", typeof(RectTransform));
            textObject.transform.SetParent(_canvasObject.transform, false);
            _label = textObject.AddComponent<TextMeshProUGUI>();
            _label.font = font;
            AsciiRenderer.ConfigureLabel(_label);

            _palette = ScriptableObject.CreateInstance<AsciiPalette>();
            var grid = new GridModel(40, 25);
            _frame = new AsciiFrame(grid, _palette, drawBorder: true);

            var board = new StubBoard(grid)
            {
                Body = new[] { new GridPos(12, 3), new GridPos(11, 3), new GridPos(10, 3) },
                SnakeHead = new GridPos(12, 3),
                HasFood = true,
                Food = new GridPos(30, 20),
                Score = 42
            };

            // Pausa con VOLVER AL MENÚ: la 'Ú' no es ASCII, y tiene que medir lo mismo que las demás.
            _frame.Compose(board, 57, new StubMenuView(MenuScreen.Pause) { Selected = 3 }, headVisible: true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
            Object.DestroyImmediate(_palette);
        }

        private AsciiGridGeometry Measure(float width, float height, float fontSize)
        {
            _label.rectTransform.sizeDelta = new Vector2(width, height);
            _label.fontSize = fontSize;
            _label.SetText(_frame.Text);
            _label.ForceMeshUpdate();

            Assert.IsTrue(TmpGridGeometry.TryRead(_label.textInfo, _frame.Canvas.Width, _frame.Canvas.Height, out AsciiGridGeometry geometry),
                $"TMP generó {_label.textInfo.lineCount} líneas");
            return geometry;
        }

        // 📖 Tamaños de fuente como los que calcula FitFontSize en 1920×1080 y en 1280×1024,
        //    y uno raro, para que no dependa de números redondos.
        [TestCase(1920f, 1080f, 32.2f)]
        [TestCase(1280f, 1024f, 26.8f)]
        [TestCase(1000f, 700f, 13.37f)]
        public void CadaCaracter_CaeEnSuFilaYSuColumna(float width, float height, float fontSize)
        {
            AsciiGridGeometry geometry = Measure(width, height, fontSize);
            TMP_TextInfo info = _label.textInfo;

            for (int line = 0; line < _frame.Canvas.Height; line++)
            {
                TMP_LineInfo lineInfo = info.lineInfo[line];
                float glyphCenterY = (lineInfo.ascender + lineInfo.descender) / 2f;

                for (int column = 0; column < _frame.Canvas.Width; column++)
                {
                    TMP_CharacterInfo character = info.characterInfo[lineInfo.firstCharacterIndex + column];
                    float left = character.origin;
                    float right = character.xAdvance;
                    float margin = (right - left) * 0.05f;

                    AssertHit(geometry, (left + right) / 2f, glyphCenterY, line, column, character.character, "centro");
                    AssertHit(geometry, left + margin, glyphCenterY, line, column, character.character, "borde izquierdo");
                    AssertHit(geometry, right - margin, glyphCenterY, line, column, character.character, "borde derecho");
                }
            }
        }

        // 📖 Lo que dibuja TMP (la caja de cada letra visible) tiene que caer en su celda.
        [TestCase(1920f, 1080f, 32.2f)]
        [TestCase(1000f, 700f, 13.37f)]
        public void LaCajaDeCadaLetraVisible_CaeEnSuCelda(float width, float height, float fontSize)
        {
            AsciiGridGeometry geometry = Measure(width, height, fontSize);
            TMP_TextInfo info = _label.textInfo;
            int checkedLetters = 0;

            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible)
                    continue;

                int line = character.lineNumber;
                int column = i - info.lineInfo[line].firstCharacterIndex;
                Vector3 center = (character.bottomLeft + character.topRight) / 2f;

                AssertHit(geometry, center.x, center.y, line, column, character.character, "caja");
                checkedLetters++;
            }

            Assert.Greater(checkedLetters, 500, "el cuadro tiene marco, piso y panel: muchas letras visibles");
        }

        [Test]
        public void SinTexto_NoHayGeometria()
        {
            _label.SetText(string.Empty);
            _label.ForceMeshUpdate();

            Assert.IsFalse(TmpGridGeometry.TryRead(_label.textInfo, 84, 27, out AsciiGridGeometry geometry));
            Assert.IsFalse(geometry.IsValid);
        }

        [Test]
        public void ConOtraCantidadDeLineas_NoHayGeometria()
        {
            Measure(1920f, 1080f, 32.2f);

            Assert.IsFalse(TmpGridGeometry.TryRead(_label.textInfo, 84, 26, out _));
            Assert.IsFalse(TmpGridGeometry.TryRead(null, 84, 27, out _));
        }

        private static void AssertHit(AsciiGridGeometry geometry, float x, float y, int row, int column, char glyph, string where)
        {
            bool hit = geometry.TryHit(x, y, out int hitRow, out int hitColumn);

            if (!hit || hitRow != row || hitColumn != column)
                Assert.Fail($"'{glyph}' en fila {row}, columna {column} ({where}): la geometría dio {(hit ? $"fila {hitRow}, columna {hitColumn}" : "afuera")}");
        }
    }
}
