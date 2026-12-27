using System.Text;
using NUnit.Framework;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>Tablero armado a mano: cada test pone la víbora y la manzana donde quiere.</summary>
    internal sealed class StubBoard : IBoardView
    {
        public StubBoard(GridModel grid) => Grid = grid;

        public GridModel Grid { get; }

        public GridPos SnakeHead { get; set; }

        public GridPos[] Body { get; set; } = new GridPos[0];

        public int SnakeLength => Body.Length;

        /// <summary>El orden de <see cref="Body"/>: el primero es la cabeza.</summary>
        public GridPos SnakeSegment(int index) => Body[index];

        public bool HasFood { get; set; }

        public GridPos Food { get; set; }

        public int Score { get; set; }

        public bool IsOver { get; set; }

        public bool IsWon { get; set; }

        public int FoodTarget { get; set; }

        public bool SnakeOccupies(GridPos position)
        {
            foreach (GridPos segment in Body)
                if (segment == position)
                    return true;

            return false;
        }

        public bool TryGetFood(out GridPos food)
        {
            food = Food;
            return HasFood;
        }
    }

    /// <summary>
    /// <see cref="BoardLayer"/> sobre una grilla de 3×3, con la paleta por defecto:
    /// piso '.', marco '#', cuerpo 'o', cabeza '@', manzana '*', muerta 'x', rayo '.'.
    /// </summary>
    [TestFixture]
    public sealed class BoardLayerTests
    {
        private AsciiPalette _palette = null!;
        private GridModel _grid = null!;
        private StubBoard _board = null!;

        [SetUp]
        public void SetUp()
        {
            _palette = ScriptableObject.CreateInstance<AsciiPalette>();
            _grid = new GridModel(3, 3);

            // Víbora de 2 en la fila de arriba mirando a la derecha; manzana abajo a la derecha.
            _board = new StubBoard(_grid)
            {
                Body = new[] { new GridPos(1, 0), new GridPos(0, 0) },
                SnakeHead = new GridPos(1, 0),
                HasFood = true,
                Food = new GridPos(2, 2)
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        private (BoardLayer layer, AsciiCanvas canvas) Drawn(bool drawBorder, int highScore = 0)
        {
            var layer = new BoardLayer(_grid, _palette, drawBorder);
            var canvas = new AsciiCanvas(layer.Columns, layer.Rows);
            layer.Draw(canvas, _board, HudInfo.Classic(highScore), headVisible: true);
            return (layer, canvas);
        }

        private static string RowText(AsciiCanvas canvas, int row)
        {
            var text = new StringBuilder(canvas.Width);
            for (int column = 0; column < canvas.Width; column++)
                text.Append(canvas.GlyphAt(column, row));
            return text.ToString();
        }

        [Test]
        public void ConMarco_OcupaUnaCeldaMasDeCadaLado()
        {
            var layer = new BoardLayer(_grid, _palette, drawBorder: true);

            Assert.AreEqual(1, layer.Border);
            Assert.AreEqual((3 + 2) * BoardLayer.CharsPerCell, layer.Columns);
            Assert.AreEqual(3 + 2, layer.Rows);
        }

        [Test]
        public void SinMarco_OcupaJustoElTablero()
        {
            var layer = new BoardLayer(_grid, _palette, drawBorder: false);

            Assert.AreEqual(0, layer.Border);
            Assert.AreEqual(3 * BoardLayer.CharsPerCell, layer.Columns);
            Assert.AreEqual(3, layer.Rows);
        }

        [Test]
        public void SinMarco_CadaCeldaEsGlifoMasEspacio()
        {
            (_, AsciiCanvas canvas) = Drawn(drawBorder: false);

            Assert.AreEqual("o @ . ", RowText(canvas, 0));
            Assert.AreEqual(". . . ", RowText(canvas, 1));
            Assert.AreEqual(". . * ", RowText(canvas, 2));
        }

        [Test]
        public void ElRellenoTieneElColorDeSuCelda()
        {
            (_, AsciiCanvas canvas) = Drawn(drawBorder: false);

            // Cabeza en la celda (1,0) → columnas 2 y 3.
            Assert.AreEqual(CellKind.SnakeHead, canvas.KindAt(2, 0));
            Assert.AreEqual(CellKind.SnakeHead, canvas.KindAt(3, 0));
            Assert.AreEqual(CellKind.SnakeBody, canvas.KindAt(1, 0));
            Assert.AreEqual(CellKind.Food, canvas.KindAt(5, 2));
            Assert.AreEqual(CellKind.Empty, canvas.KindAt(0, 1));
        }

        [Test]
        public void ConMarco_LasCeldasDeAfueraSonMarco()
        {
            (_, AsciiCanvas canvas) = Drawn(drawBorder: true);

            Assert.AreEqual("# o @ . # ", RowText(canvas, 1));
            Assert.AreEqual("# # # # # ", RowText(canvas, 4));
            Assert.AreEqual(CellKind.Wall, canvas.KindAt(0, 2));
            Assert.AreEqual(CellKind.Wall, canvas.KindAt(9, 2));
        }

        [Test]
        public void ConMarco_ElScoreVaArribaYSiNoEntraGanaElTexto()
        {
            // " SCORE 7  BEST 42 " mide 18 y el cuadro 10: arranca en 0 y se recorta.
            _board.Score = 7;
            (_, AsciiCanvas canvas) = Drawn(drawBorder: true, highScore: 42);

            Assert.AreEqual(" SCORE 7  ", RowText(canvas, 0));
            Assert.AreEqual(CellKind.Hud, canvas.KindAt(0, 0));
            Assert.AreEqual(CellKind.Hud, canvas.KindAt(9, 0));
        }

        [Test]
        public void ConMarco_ElScoreQueEntraQuedaCentradoSobreElMarco()
        {
            var wide = new GridModel(12, 3);
            _board = new StubBoard(wide);
            var layer = new BoardLayer(wide, _palette, drawBorder: true);
            var canvas = new AsciiCanvas(layer.Columns, layer.Rows);

            layer.Draw(canvas, _board, HudInfo.Classic(5), headVisible: true);

            // 28 columnas, " SCORE 0  BEST 5 " mide 17: (28 - 17) / 2 = 5.
            Assert.AreEqual("# # # SCORE 0  BEST 5 # # # ", RowText(canvas, 0));
        }

        [Test]
        public void AlPerder_ElScoreDiceFinYLaViboraQuedaMuerta()
        {
            var wide = new GridModel(12, 3);
            _board = new StubBoard(wide)
            {
                Body = new[] { new GridPos(1, 1), new GridPos(0, 1) },
                SnakeHead = new GridPos(1, 1),
                IsOver = true
            };
            var layer = new BoardLayer(wide, _palette, drawBorder: true);
            var canvas = new AsciiCanvas(layer.Columns, layer.Rows);

            layer.Draw(canvas, _board, HudInfo.Classic(0), headVisible: true);

            StringAssert.Contains(" FIN ", RowText(canvas, 0));
            Assert.AreEqual(CellKind.SnakeDead, canvas.KindAt(2, 2));
            Assert.AreEqual(CellKind.SnakeDead, canvas.KindAt(4, 2));
            Assert.AreEqual('x', canvas.GlyphAt(4, 2));
        }

        [Test]
        public void AlGanar_ElScoreDiceGanaste()
        {
            var wide = new GridModel(20, 3);
            _board = new StubBoard(wide) { IsOver = true, IsWon = true };
            var layer = new BoardLayer(wide, _palette, drawBorder: true);
            var canvas = new AsciiCanvas(layer.Columns, layer.Rows);

            layer.Draw(canvas, _board, HudInfo.Classic(0), headVisible: true);

            StringAssert.Contains(" GANASTE ", RowText(canvas, 0));
        }

        [Test]
        public void ElRayo_PintaElPisoPeroNoTapaVivoraNiManzana()
        {
            var layer = new BoardLayer(_grid, _palette, drawBorder: false);
            var canvas = new AsciiCanvas(layer.Columns, layer.Rows);

            // Desde (2,0): el frente avanza 50 celdas/s, a los 0,05 s va por la distancia 2.5.
            layer.TriggerRay(new GridPos(2, 0));
            layer.AdvanceRay(0.05f);
            layer.Draw(canvas, _board, HudInfo.Classic(0), headVisible: true);

            Assert.AreEqual(CellKind.Ray, canvas.KindAt(4, 1), "(2,1) está en la columna del rayo");
            Assert.AreEqual(CellKind.Ray, canvas.KindAt(4, 0), "el origen también");
            Assert.AreEqual(CellKind.SnakeHead, canvas.KindAt(2, 0), "la cabeza le gana al rayo");
            Assert.AreEqual(CellKind.Food, canvas.KindAt(4, 2), "la manzana le gana al rayo");
            Assert.AreEqual(CellKind.Empty, canvas.KindAt(0, 1), "(0,1) no está en la cruz");
        }

        [Test]
        public void ElRayo_SeApagaDespuesDeCruzarElTablero()
        {
            var layer = new BoardLayer(_grid, _palette, drawBorder: true);

            layer.TriggerRay(new GridPos(0, 0));
            Assert.IsTrue(layer.HasActiveRay);

            // Distancia máxima 2 + grosor 10 = 12 celdas, a 50 celdas/s: 0,24 s.
            layer.AdvanceRay(0.3f);

            Assert.IsFalse(layer.HasActiveRay);
        }

        // 📖 El parpadeo de la pausa y de la gracia: la cabeza apagada se ve como piso, y el
        //    resto de la víbora queda igual.
        [Test]
        public void ConLaCabezaApagada_SeVeElPisoEnSuLugar()
        {
            var layer = new BoardLayer(_grid, _palette, drawBorder: false);
            var canvas = new AsciiCanvas(layer.Columns, layer.Rows);

            layer.Draw(canvas, _board, HudInfo.Classic(0), headVisible: false);

            Assert.AreEqual('.', canvas.GlyphAt(2, 0));
            Assert.AreEqual(CellKind.Empty, canvas.KindAt(2, 0));
            Assert.AreEqual(CellKind.Empty, canvas.KindAt(3, 0), "el relleno también");
            Assert.AreEqual('o', canvas.GlyphAt(0, 0), "el cuerpo no parpadea");
        }

        [Test]
        public void TableroVacio_SoloMarcoYPiso()
        {
            var layer = new BoardLayer(_grid, _palette, drawBorder: true);
            var canvas = new AsciiCanvas(layer.Columns, layer.Rows);

            layer.DrawEmpty(canvas);

            Assert.AreEqual("# # # # # ", RowText(canvas, 0), "sin score arriba");
            Assert.AreEqual("# . . . # ", RowText(canvas, 1), "sin víbora");
            Assert.AreEqual("# . . . # ", RowText(canvas, 3), "sin manzana");
        }

        [Test]
        public void SinTableroOSinPaleta_Lanza()
        {
            Assert.Throws<System.ArgumentNullException>(() => new BoardLayer(null!, _palette, true));
            Assert.Throws<System.ArgumentNullException>(() => new BoardLayer(_grid, null!, true));
        }
    }
}
