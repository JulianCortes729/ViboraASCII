using System;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Vibora.Core;
using Object = UnityEngine.Object;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// <see cref="BoardLayer"/> con un nivel en un cuadro más grande que él (tarea 5 de la spec
    /// de niveles): centrado, con su contorno y negro alrededor.
    /// </summary>
    [TestFixture]
    public sealed class BoardLayerLevelTests
    {
        // El cuadro del juego: 96×27 caracteres, 48×27 celdas.
        private const int Columns = 96;
        private const int Rows = 27;

        private AsciiPalette _palette = null!;

        [SetUp]
        public void SetUp() => _palette = ScriptableObject.CreateInstance<AsciiPalette>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        private (BoardLayer layer, AsciiCanvas canvas) Drawn(GridModel level, StubBoard? board = null)
        {
            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);
            layer.SetLevel(level);

            var canvas = new AsciiCanvas(Columns, Rows);
            layer.Draw(canvas, board ?? new StubBoard(level), HudInfo.Classic(0), headVisible: true);
            return (layer, canvas);
        }

        private static string Text(AsciiCanvas canvas, int column, int row, int length)
        {
            var text = new StringBuilder(length);
            for (int i = 0; i < length; i++)
                text.Append(canvas.GlyphAt(column + i, row));
            return text.ToString();
        }

        // ---------------- criterio 11: centrado ----------------

        [Test]
        public void UnNivelDe14x9_QuedaCentradoEnElCuadro()
        {
            // La caja más el anillo mide 16×11: el origen es ((48 − 16) / 2, (27 − 11) / 2) = (16, 8) en celdas.
            (BoardLayer layer, AsciiCanvas canvas) = Drawn(new GridModel(14, 9));

            Assert.AreEqual(34, layer.LevelColumn, "la celda 0 del nivel, después del contorno");
            Assert.AreEqual(9, layer.LevelRow);
            Assert.AreEqual(0, layer.LevelColumn % 2, "la columna en caracteres es par");

            Assert.AreEqual("# # # ", Text(canvas, 32, 8, 6), "el contorno de arriba");
            Assert.AreEqual("# . . ", Text(canvas, 32, 9, 6), "el contorno de la izquierda y el piso");
            Assert.AreEqual(". # ", Text(canvas, 60, 9, 4), "el piso de la derecha y su contorno");
            Assert.AreEqual("# # ", Text(canvas, 32, 18, 4), "el contorno de abajo");
        }

        [Test]
        public void AlrededorDelNivel_TodoEsNegro()
        {
            (_, AsciiCanvas canvas) = Drawn(new GridModel(14, 9));

            Assert.AreEqual(new string(' ', 32), Text(canvas, 0, 9, 32), "a la izquierda");
            Assert.AreEqual(new string(' ', 32), Text(canvas, 64, 9, 32), "a la derecha");
            Assert.AreEqual(new string(' ', Columns), Text(canvas, 0, 19, Columns), "abajo");
            Assert.AreEqual(new string(' ', Columns), Text(canvas, 0, 26, Columns), "la última fila");
        }

        [Test]
        public void UnNivelDelTamanoDelCuadro_ArrancaEnLaEsquina()
        {
            (BoardLayer layer, AsciiCanvas canvas) = Drawn(new GridModel(46, 25));

            Assert.AreEqual((2, 1), (layer.LevelColumn, layer.LevelRow));
            Assert.AreEqual('#', canvas.GlyphAt(0, 1));
            Assert.AreEqual('#', canvas.GlyphAt(94, 26));
        }

        [Test]
        public void ConAltoImpar_SeRedondeaHaciaArriba()
        {
            // 46×24 + anillo = 48×26: sobra una fila del cuadro y queda abajo (floor).
            (BoardLayer layer, AsciiCanvas canvas) = Drawn(new GridModel(46, 24));

            Assert.AreEqual(1, layer.LevelRow);
            Assert.AreEqual(new string(' ', Columns), Text(canvas, 0, 26, Columns));
        }

        // ---------------- criterio 12: huecos y formas ----------------

        [Test]
        public void UnHuecoInterior_TieneBordeYAdentroNegro()
        {
            (BoardLayer layer, AsciiCanvas canvas) = Drawn(LevelGrids.Ring());
            int column = layer.LevelColumn;
            int row = layer.LevelRow;

            Assert.AreEqual(". . # # # . . ", Text(canvas, column, row + 2, 14), "la fila de arriba del hueco es borde");
            Assert.AreEqual(". . #   # . . ", Text(canvas, column, row + 3, 14), "el centro del hueco es negro");
            Assert.AreEqual(CellKind.Wall, canvas.KindAt(column + 4, row + 3));
        }

        [Test]
        public void UnaL_ElRinconDeAfueraEsNegro()
        {
            (BoardLayer layer, AsciiCanvas canvas) = Drawn(LevelGrids.L());
            int column = layer.LevelColumn;
            int row = layer.LevelRow;

            Assert.AreEqual("# # #   ", Text(canvas, column - 2, row - 1, 8), "arriba: contorno del palo y negro sobre el rincón");
            Assert.AreEqual(". #     ", Text(canvas, column, row, 8));
            Assert.AreEqual(". . . # ", Text(canvas, column, row + 2, 8), "el pie");
        }

        [Test]
        public void LaViboraYLaManzana_SeDibujanCorridasConElNivel()
        {
            GridModel level = LevelGrids.L();
            var board = new StubBoard(level)
            {
                Body = new[] { new GridPos(0, 1), new GridPos(0, 0) },
                SnakeHead = new GridPos(0, 1),
                HasFood = true,
                Food = new GridPos(2, 2),
            };

            (BoardLayer layer, AsciiCanvas canvas) = Drawn(level, board);

            Assert.AreEqual(CellKind.SnakeBody, canvas.KindAt(layer.LevelColumn, layer.LevelRow));
            Assert.AreEqual(CellKind.SnakeHead, canvas.KindAt(layer.LevelColumn, layer.LevelRow + 1));
            Assert.AreEqual(CellKind.Food, canvas.KindAt(layer.LevelColumn + 4, layer.LevelRow + 2));
        }

        [Test]
        public void ElRayo_NoPintaElContornoNiElNegro()
        {
            GridModel level = LevelGrids.L();
            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);
            layer.SetLevel(level);
            layer.TriggerRay(new GridPos(0, 2));

            for (int i = 0; i < 10; i++)
            {
                layer.AdvanceRay(0.02f);
                var canvas = new AsciiCanvas(Columns, Rows);
                layer.Draw(canvas, new StubBoard(level), HudInfo.Classic(0), headVisible: true);

                Assert.AreEqual(' ', canvas.GlyphAt(layer.LevelColumn + 4, layer.LevelRow), $"el rincón negro, cuadro {i}");
                Assert.AreEqual(CellKind.Wall, canvas.KindAt(layer.LevelColumn + 2, layer.LevelRow), $"el contorno, cuadro {i}");
            }
        }

        // ---------------- SetLevel, DrawEmpty y errores ----------------

        [Test]
        public void CambiarDeNivel_ApagaElRayoYRecentra()
        {
            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);
            layer.SetLevel(new GridModel(14, 9));
            layer.TriggerRay(new GridPos(3, 3));
            Assert.IsTrue(layer.HasActiveRay);

            layer.SetLevel(new GridModel(46, 25));

            Assert.IsFalse(layer.HasActiveRay, "el rayo era del nivel anterior");
            Assert.AreEqual((2, 1), (layer.LevelColumn, layer.LevelRow));
            Assert.AreEqual(46, layer.Level!.Width);
        }

        [Test]
        public void ElFondoDelMenu_EsElMarcoDelCuadroEnteroSinImportarElNivel()
        {
            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);
            layer.SetLevel(new GridModel(14, 9));
            var canvas = new AsciiCanvas(Columns, Rows);

            layer.DrawEmpty(canvas);

            Assert.AreEqual("# # # ", Text(canvas, 0, 0, 6));
            Assert.AreEqual("# . . ", Text(canvas, 0, 1, 6));
            Assert.AreEqual(". # ", Text(canvas, 92, 25, 4));
            Assert.AreEqual('#', canvas.GlyphAt(94, 26));
        }

        [Test]
        public void ElFondoDelMenu_NoNecesitaNivel()
        {
            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);

            Assert.DoesNotThrow(() => layer.DrawEmpty(new AsciiCanvas(Columns, Rows)));
            Assert.IsNull(layer.Level);
        }

        [Test]
        public void DibujarSinNivel_Explota()
        {
            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);
            var level = new GridModel(3, 3);

            Assert.Throws<InvalidOperationException>(
                () => layer.Draw(new AsciiCanvas(Columns, Rows), new StubBoard(level), HudInfo.Classic(0), headVisible: true));
        }

        [TestCase(0, 27)]
        [TestCase(95, 27)]
        [TestCase(96, 0)]
        public void UnCuadroQueNoSirve_Explota(int columns, int rows)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardLayer(columns, rows, _palette, true));
        }

        [Test]
        public void ElAtajoPorTablero_MideLoMismoQueAntes()
        {
            var layer = new BoardLayer(new GridModel(40, 25), _palette, drawBorder: true);

            Assert.AreEqual((84, 27), (layer.Columns, layer.Rows));
            Assert.AreEqual((2, 1), (layer.LevelColumn, layer.LevelRow));
        }

        // ---------------- HUD y ayuda de nivel (tarea 13) ----------------

        private static readonly HudInfo LaDona = new HudInfo(3, 8, "LA DONA", 3, false);

        /// <summary>Un nivel de 40×25 jugándose, con 4 de 12 manzanas comidas.</summary>
        private (BoardLayer layer, AsciiCanvas canvas) DrawnWithHud(bool isOver = false, bool isWon = false, int score = 4)
        {
            var level = new GridModel(40, 25);
            var board = new StubBoard(level) { Score = score, FoodTarget = 12, IsOver = isOver, IsWon = isWon };

            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);
            layer.SetLevel(level);

            var canvas = new AsciiCanvas(Columns, Rows);
            layer.Draw(canvas, board, LaDona, headVisible: true);
            return (layer, canvas);
        }

        private static string Trimmed(AsciiCanvas canvas, int row) => Text(canvas, 0, row, Columns).Trim().Trim('#', ' ');

        [Test]
        public void Jugando_ElHudDiceNivelNombreYManzanas()
        {
            (_, AsciiCanvas canvas) = DrawnWithHud();

            // " NIVEL 3/8  LA DONA  MANZANAS 4/12 " mide 35: (96 - 35) / 2 = 30.
            Assert.AreEqual(" NIVEL 3/8  LA DONA  MANZANAS 4/12 ", Text(canvas, 30, 0, 35));
            Assert.AreEqual(CellKind.Hud, canvas.KindAt(31, 0));
        }

        [Test]
        public void AlMorir_ElHudDiceChocaste()
        {
            (_, AsciiCanvas canvas) = DrawnWithHud(isOver: true, score: 7);

            Assert.AreEqual("NIVEL 3/8  LA DONA  CHOCASTE  7/12", Trimmed(canvas, 0));
        }

        [Test]
        public void AlGanar_ElHudDiceCompleto()
        {
            (_, AsciiCanvas canvas) = DrawnWithHud(isOver: true, isWon: true, score: 12);

            Assert.AreEqual("NIVEL 3/8  LA DONA  ¡COMPLETO!  12/12", Trimmed(canvas, 0));
        }

        [Test]
        public void Jugando_LaAyudaDiceComoMoverYPausar()
        {
            (_, AsciiCanvas canvas) = DrawnWithHud();

            Assert.AreEqual("FLECHAS MOVER  ESC PAUSA", Trimmed(canvas, Rows - 1));
            Assert.AreEqual(CellKind.Hud, canvas.KindAt(Columns / 2, Rows - 1));
        }

        [Test]
        public void AlMorir_LaAyudaDiceComoReintentar()
        {
            (_, AsciiCanvas canvas) = DrawnWithHud(isOver: true);

            Assert.AreEqual("ENTER REINTENTAR  ESC MENÚ", Trimmed(canvas, Rows - 1));
        }

        // 📖 El HUD clásico es el del golden: sin ayuda abajo, el marco queda entero.
        [Test]
        public void ConElHudClasico_NoHayAyuda()
        {
            (_, AsciiCanvas canvas) = Drawn(new GridModel(46, 25));

            StringAssert.DoesNotContain("FLECHAS", Text(canvas, 0, Rows - 1, Columns));
            StringAssert.Contains("SCORE", Text(canvas, 0, 0, Columns));
        }

        // 📖 El HUD más largo posible (nombre de 14 letras, ¡COMPLETO! y dos cifras) entra en el cuadro.
        [Test]
        public void ElHudMasLargo_EntraEnElCuadro()
        {
            var level = new GridModel(10, 25);
            var board = new StubBoard(level) { Score = 99, FoodTarget = 99, IsOver = true, IsWon = true };
            var layer = new BoardLayer(Columns, Rows, _palette, drawBorder: true);
            layer.SetLevel(level);
            var canvas = new AsciiCanvas(Columns, Rows);

            layer.Draw(canvas, board, new HudInfo(8, 8, "ABCDEFGHIJKLMN", 8, false), headVisible: true);

            StringAssert.Contains("NIVEL 8/8  ABCDEFGHIJKLMN  ¡COMPLETO!  99/99", Text(canvas, 0, 0, Columns));
        }
    }
}
