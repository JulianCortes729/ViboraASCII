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
        private StubBoard _board = null!;
        private StubMenuView _menu = null!;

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

            _board = new StubBoard(grid)
            {
                Body = new[] { new GridPos(12, 3), new GridPos(11, 3), new GridPos(10, 3) },
                SnakeHead = new GridPos(12, 3),
                HasFood = true,
                Food = new GridPos(30, 20),
                Score = 42
            };

            // Pausa con VOLVER AL MENÚ: la 'Ú' no es ASCII, y tiene que medir lo mismo que las demás.
            _menu = new StubMenuView(MenuScreen.Pause) { Selected = 3 };
            _frame.Compose(_board, 57, _menu, headVisible: true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvasObject);
            Object.DestroyImmediate(_palette);
        }

        /// <summary>Ajusta el TMP a un rect de ese tamaño, como el juego, y mide.</summary>
        private AsciiGridGeometry Measure(float width, float height)
        {
            _label.rectTransform.sizeDelta = new Vector2(width, height);
            Assert.IsTrue(AsciiRenderer.FitToRect(_label, _frame.Canvas.Width, _frame.Canvas.Height));
            _label.SetText(_frame.Text);
            _label.ForceMeshUpdate();

            Assert.IsTrue(TmpGridGeometry.TryRead(_label.textInfo, _frame.Canvas.Width, _frame.Canvas.Height, out AsciiGridGeometry geometry),
                $"TMP generó {_label.textInfo.lineCount} líneas");
            return geometry;
        }

        // 📖 1920×1080 (sobra ancho), 1280×1024 (sobra alto) y uno raro, para que no dependa
        //    de números redondos.
        [TestCase(1920f, 1080f)]
        [TestCase(1280f, 1024f)]
        [TestCase(1000.5f, 700.3f)]
        public void CadaCaracter_CaeEnSuFilaYSuColumna(float width, float height)
        {
            AsciiGridGeometry geometry = Measure(width, height);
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
        [TestCase(1920f, 1080f)]
        [TestCase(1000.5f, 700.3f)]
        public void LaCajaDeCadaLetraVisible_CaeEnSuCelda(float width, float height)
        {
            AsciiGridGeometry geometry = Measure(width, height);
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

        // 📖 Regresión (playtest de la tarea 12): todas las filas terminan en "# ", y TMP no
        //    cuenta los espacios del final al centrar. Con el '+' del marcador en la última
        //    columna, esa fila tenía un carácter visible más y TMP la corría medio carácter.
        [TestCase(5, 83)]
        [TestCase(0, 83)]
        [TestCase(26, 83)]
        public void UnaFilaConAlgoEnLaUltimaColumna_NoSeCorre(int row, int column)
        {
            _frame.SetMarker(row, column);
            _frame.Compose(_board, 57, _menu, headVisible: true);

            AsciiGridGeometry geometry = Measure(1920f, 1080f);
            TMP_TextInfo info = _label.textInfo;

            for (int line = 0; line < _frame.Canvas.Height; line++)
            {
                TMP_CharacterInfo first = info.characterInfo[info.lineInfo[line].firstCharacterIndex];
                Assert.AreEqual(geometry.Left, first.origin, geometry.ColumnWidth * 0.01f, $"la fila {line} empieza en otro lado");
            }

            TMP_CharacterInfo marker = info.characterInfo[info.lineInfo[row].firstCharacterIndex + column];
            Assert.AreEqual(AsciiFrame.MarkerGlyph, marker.character);
            AssertHit(geometry, (marker.origin + marker.xAdvance) / 2f, (info.lineInfo[row].ascender + info.lineInfo[row].descender) / 2f,
                row, column, marker.character, "marcador");
        }

        // 📖 Alineado a la izquierda, el centrado lo hace el margen de FitToRect: el bloque
        //    tiene que quedar a la misma distancia de los dos bordes del rect.
        [TestCase(1920f, 1080f)]
        [TestCase(1280f, 1024f)]
        [TestCase(1000.5f, 700.3f)]
        public void ElBloque_QuedaCentradoEnElRect(float width, float height)
        {
            AsciiGridGeometry geometry = Measure(width, height);
            Rect rect = _label.rectTransform.rect;

            float leftGap = geometry.Left - rect.xMin;
            float rightGap = rect.xMax - (geometry.Left + geometry.Columns * geometry.ColumnWidth);

            Assert.GreaterOrEqual(leftGap, -0.01f, "el bloque se sale por la izquierda");
            Assert.AreEqual(leftGap, rightGap, geometry.ColumnWidth * 0.05f, "no está centrado a lo ancho");
        }

        // 📖 Tarea 16: la intro arranca con el cuadro en negro, todo espacios. Si la geometría
        //    se midiera en ese cuadro, tiene que dar lo mismo que con el cuadro lleno: queda
        //    guardada hasta que cambie el tamaño de la ventana.
        [TestCase(1920f, 1080f)]
        [TestCase(1000.5f, 700.3f)]
        public void ConElCuadroEnNegro_LaGeometriaEsLaMisma(float width, float height)
        {
            AsciiGridGeometry full = Measure(width, height);

            var intro = new IntroTimeline(new MenuTimings { Black = 1f }, 42, 27);
            intro.Start();
            _frame.Compose(_board, 57, new StubMenuView(MenuScreen.Main) { Intro = intro }, headVisible: true);
            Assert.AreEqual(' ', _frame.Canvas.GlyphAt(0, 0), "el cuadro está en negro");

            AsciiGridGeometry blank = Measure(width, height);

            float tolerance = full.ColumnWidth * 0.01f;
            Assert.AreEqual(full.Left, blank.Left, tolerance, "izquierda");
            Assert.AreEqual(full.Top, blank.Top, tolerance, "arriba");
            Assert.AreEqual(full.ColumnWidth, blank.ColumnWidth, tolerance, "ancho de columna");
            Assert.AreEqual(full.RowHeight, blank.RowHeight, tolerance, "alto de fila");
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
            Measure(1920f, 1080f);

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
