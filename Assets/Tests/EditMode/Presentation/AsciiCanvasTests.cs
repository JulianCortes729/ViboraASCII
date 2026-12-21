using System;
using System.Text;
using NUnit.Framework;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class AsciiCanvasTests
    {
        /// <summary>Lee una fila entera como string, para comparar contra lo esperado de un vistazo.</summary>
        private static string RowText(AsciiCanvas canvas, int row)
        {
            var text = new StringBuilder(canvas.Width);
            for (int column = 0; column < canvas.Width; column++)
                text.Append(canvas.GlyphAt(column, row));
            return text.ToString();
        }

        // ---------------- construcción ----------------

        [Test]
        public void Nuevo_Cuadro_Esta_Lleno_De_Espacios_Empty()
        {
            var canvas = new AsciiCanvas(3, 2);

            Assert.AreEqual("   ", RowText(canvas, 0));
            Assert.AreEqual("   ", RowText(canvas, 1));
            Assert.AreEqual(CellKind.Empty, canvas.KindAt(2, 1));
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(-1, 5)]
        public void Tamano_No_Positivo_Lanza(int width, int height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AsciiCanvas(width, height));
        }

        // ---------------- Put y lectura ----------------

        [Test]
        public void Put_Escribe_Caracter_Y_Color()
        {
            var canvas = new AsciiCanvas(3, 2);

            canvas.Put(2, 1, '@', CellKind.SnakeHead);

            Assert.AreEqual('@', canvas.GlyphAt(2, 1));
            Assert.AreEqual(CellKind.SnakeHead, canvas.KindAt(2, 1));
            Assert.AreEqual(' ', canvas.GlyphAt(1, 1), "no tiene que tocar la vecina");
        }

        [TestCase(-1, 0)]
        [TestCase(3, 0)]
        [TestCase(0, -1)]
        [TestCase(0, 2)]
        public void Put_Afuera_No_Hace_Nada_Ni_Lanza(int column, int row)
        {
            var canvas = new AsciiCanvas(3, 2);

            canvas.Put(column, row, '#', CellKind.Wall);

            Assert.AreEqual("   ", RowText(canvas, 0));
            Assert.AreEqual("   ", RowText(canvas, 1));
        }

        [Test]
        public void Leer_Afuera_Devuelve_Espacio_Y_Empty()
        {
            var canvas = new AsciiCanvas(3, 2);
            canvas.Fill('#', CellKind.Wall);

            Assert.AreEqual(' ', canvas.GlyphAt(-1, 0));
            Assert.AreEqual(CellKind.Empty, canvas.KindAt(5, 5));
        }

        [Test]
        public void Fill_Pisa_Todo_El_Cuadro()
        {
            var canvas = new AsciiCanvas(3, 2);
            canvas.Put(0, 0, '@', CellKind.SnakeHead);

            canvas.Fill('.', CellKind.Ray);

            Assert.AreEqual("...", RowText(canvas, 0));
            Assert.AreEqual(CellKind.Ray, canvas.KindAt(0, 0));
        }

        // ---------------- PutText ----------------

        [Test]
        public void PutText_Escribe_Y_Devuelve_La_Columna_Siguiente()
        {
            var canvas = new AsciiCanvas(8, 1);

            int next = canvas.PutText(1, 0, "HOLA", CellKind.Hud);

            Assert.AreEqual(" HOLA   ", RowText(canvas, 0));
            Assert.AreEqual(5, next);
            Assert.AreEqual(CellKind.Hud, canvas.KindAt(4, 0));
        }

        [Test]
        public void PutText_Que_Se_Pasa_Por_La_Derecha_Se_Recorta()
        {
            var canvas = new AsciiCanvas(4, 1);

            canvas.PutText(2, 0, "HOLA", CellKind.Hud);

            Assert.AreEqual("  HO", RowText(canvas, 0));
        }

        [Test]
        public void PutText_Que_Empieza_Afuera_Por_La_Izquierda_Muestra_Lo_Visible()
        {
            var canvas = new AsciiCanvas(4, 1);

            canvas.PutText(-2, 0, "HOLA", CellKind.Hud);

            Assert.AreEqual("LA  ", RowText(canvas, 0));
        }

        // ---------------- PutInt y DigitCount ----------------

        [TestCase(0, "0")]
        [TestCase(7, "7")]
        [TestCase(42, "42")]
        [TestCase(-7, "-7")]
        [TestCase(int.MaxValue, "2147483647")]
        [TestCase(int.MinValue, "-2147483648")]
        public void PutInt_Escribe_El_Numero(int value, string expected)
        {
            var canvas = new AsciiCanvas(12, 1);

            int next = canvas.PutInt(0, 0, value, CellKind.Hud);

            Assert.AreEqual(expected, RowText(canvas, 0).TrimEnd());
            Assert.AreEqual(expected.Length, next);
        }

        [TestCase(0, 1)]
        [TestCase(9, 1)]
        [TestCase(10, 2)]
        [TestCase(-1, 2)]
        [TestCase(-10, 3)]
        [TestCase(int.MaxValue, 10)]
        [TestCase(int.MinValue, 11)]
        public void DigitCount_Coincide_Con_Lo_Que_Escribe_PutInt(int value, int expected)
        {
            Assert.AreEqual(expected, AsciiCanvas.DigitCount(value));
        }

        // ---------------- rectángulos ----------------

        [Test]
        public void FillRect_Pinta_Solo_El_Rectangulo_Y_Recorta()
        {
            var canvas = new AsciiCanvas(4, 3);

            canvas.FillRect(2, 1, 5, 5, '.', CellKind.Empty);

            Assert.AreEqual("    ", RowText(canvas, 0));
            Assert.AreEqual("  ..", RowText(canvas, 1));
            Assert.AreEqual("  ..", RowText(canvas, 2));
        }

        [Test]
        public void DrawBox_Dibuja_El_Borde_Y_No_Toca_El_Interior()
        {
            var canvas = new AsciiCanvas(5, 3);
            canvas.Fill('.', CellKind.Empty);

            canvas.DrawBox(0, 0, 5, 3, '#', CellKind.Wall);

            Assert.AreEqual("#####", RowText(canvas, 0));
            Assert.AreEqual("#...#", RowText(canvas, 1));
            Assert.AreEqual("#####", RowText(canvas, 2));
            Assert.AreEqual(CellKind.Empty, canvas.KindAt(2, 1));
            Assert.AreEqual(CellKind.Wall, canvas.KindAt(4, 1));
        }

        [Test]
        public void DrawBox_Con_Paso_2_Hace_El_Patron_Del_Marco()
        {
            var canvas = new AsciiCanvas(7, 3);

            canvas.DrawBox(0, 0, 7, 3, '#', CellKind.Wall, horizontalStep: 2);

            Assert.AreEqual("# # # #", RowText(canvas, 0));
            Assert.AreEqual("#     #", RowText(canvas, 1));
            Assert.AreEqual("# # # #", RowText(canvas, 2));
            Assert.AreEqual(CellKind.Wall, canvas.KindAt(1, 0), "los espacios del borde llevan el color del borde");
        }

        [Test]
        public void DrawBox_Sin_Tamano_No_Hace_Nada()
        {
            var canvas = new AsciiCanvas(3, 3);

            canvas.DrawBox(0, 0, 0, 3, '#', CellKind.Wall);

            Assert.AreEqual("   ", RowText(canvas, 1));
        }

        [Test]
        public void DrawBox_Con_Paso_Menor_A_1_Lanza()
        {
            var canvas = new AsciiCanvas(3, 3);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => canvas.DrawBox(0, 0, 3, 3, '#', CellKind.Wall, horizontalStep: 0));
        }
    }
}
