using NUnit.Framework;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class AsciiGridGeometryTests
    {
        // Una grilla de 4 columnas de 10 de ancho y 3 filas de 20 de alto, con la esquina de
        // arriba a la izquierda en (-20, 30). Y hacia arriba, como en Unity.
        private static readonly AsciiGridGeometry Grid = new AsciiGridGeometry(-20f, 30f, 10f, 20f, 4, 3);

        [TestCase(-15f, 25f, 0, 0)]    // centro de la primera
        [TestCase(15f, -25f, 2, 3)]    // centro de la última
        [TestCase(-20f, 30f, 0, 0)]    // la esquina misma es de la primera
        [TestCase(-10.01f, 10.01f, 0, 0)]
        [TestCase(-10f, 10f, 1, 1)]    // el borde es de la celda siguiente
        [TestCase(19.99f, -29.99f, 2, 3)]
        public void UnPuntoAdentro_DaSuCelda(float x, float y, int row, int column)
        {
            Assert.IsTrue(Grid.TryHit(x, y, out int hitRow, out int hitColumn));
            Assert.AreEqual((row, column), (hitRow, hitColumn));
        }

        [TestCase(-20.5f, 25f)]   // apenas a la izquierda: con un cast a int daría columna 0
        [TestCase(20f, 25f)]      // borde derecho: ya es afuera
        [TestCase(-15f, 30.5f)]   // apenas arriba
        [TestCase(-15f, -30f)]    // borde de abajo
        [TestCase(1000f, -1000f)]
        public void UnPuntoAfuera_NoDaNada(float x, float y)
        {
            Assert.IsFalse(Grid.TryHit(x, y, out int row, out int column));
            Assert.AreEqual((-1, -1), (row, column));
        }

        [Test]
        public void SinMedir_NoEsValidaYNoDaNada()
        {
            AsciiGridGeometry empty = default;

            Assert.IsFalse(empty.IsValid);
            Assert.IsFalse(empty.TryHit(0f, 0f, out _, out _));
        }

        [Test]
        public void LosCentros_CaenEnSuCelda()
        {
            for (int row = 0; row < Grid.Rows; row++)
            {
                for (int column = 0; column < Grid.Columns; column++)
                {
                    Assert.IsTrue(Grid.TryHit(Grid.CenterX(column), Grid.CenterY(row), out int hitRow, out int hitColumn));
                    Assert.AreEqual((row, column), (hitRow, hitColumn));
                }
            }
        }

        // ---------------- banda de las letras (B04) ----------------

        // La misma grilla, con la línea base 15 debajo del borde de arriba de cada fila y
        // mayúsculas de 8 de alto: en la fila 0 (de 30 a 10) las letras van de 15 a 23.
        private static readonly AsciiGridGeometry Lettered = new AsciiGridGeometry(-20f, 30f, 10f, 20f, 4, 3, 15f, 8f);

        [TestCase(19f, 0)]     // en el medio de las letras de la fila 0
        [TestCase(15f, 0)]     // justo en la línea base
        [TestCase(23f, 0)]     // justo en el alto de las mayúsculas
        [TestCase(-1f, 1)]     // en las letras de la fila 1 (de -5 a 3)
        public void SobreLasLetras_DaSuCelda(float y, int row)
        {
            Assert.IsTrue(Lettered.TryHitLetters(-15f, y, out int hitRow, out int hitColumn));
            Assert.AreEqual((row, 0), (hitRow, hitColumn));
        }

        [TestCase(28f)]    // aire de arriba de la fila 0
        [TestCase(12f)]    // aire de abajo de la fila 0: con TryHit ya es la fila 0
        [TestCase(8f)]     // aire de arriba de la fila 1
        public void EnElAireEntreLineas_NoDaNada(float y)
        {
            Assert.IsTrue(Lettered.TryHit(-15f, y, out _, out _), "la celda entera sí lo cuenta");
            Assert.IsFalse(Lettered.TryHitLetters(-15f, y, out int row, out int column));
            Assert.AreEqual((-1, -1), (row, column));
        }

        [Test]
        public void SinAltoDeMayusculas_LaBandaEsLaFilaEntera()
        {
            Assert.IsTrue(Grid.TryHitLetters(-15f, 28f, out int row, out int column));
            Assert.AreEqual((0, 0), (row, column));
            Assert.IsFalse(Grid.TryHitLetters(1000f, 0f, out _, out _));
        }

        [Test]
        public void FromLines_LaBandaArrancaEnLaLineaBase()
        {
            // Filas de 20 (de 100 a -420 en 26 saltos); la fila 0 va de 115 a 95 y su línea base es 100.
            var geometry = AsciiGridGeometry.FromLines(0f, 840f, 84, 100f, -420f, 15f, 5f, 27, capHeight: 11f);

            Assert.IsTrue(geometry.TryHitLetters(5f, 100f, out int row, out _), "la línea base de la fila 0");
            Assert.AreEqual(0, row);
            Assert.IsTrue(geometry.TryHitLetters(5f, 111f, out _, out _), "el alto de las mayúsculas");
            Assert.IsFalse(geometry.TryHitLetters(5f, 99f, out _, out _), "apenas bajo la línea base");
            Assert.IsFalse(geometry.TryHitLetters(5f, 112f, out _, out _), "apenas sobre las mayúsculas");
        }

        // ---------------- FromLines ----------------

        [Test]
        public void FromLines_AnchoDeColumnaPorElLargoDeLaLinea()
        {
            // 84 caracteres que empiezan en -420 y terminan en 420: 10 de ancho cada uno.
            var geometry = AsciiGridGeometry.FromLines(-420f, 420f, 84, 100f, -160f, 15f, 5f, 27);

            Assert.AreEqual(-420f, geometry.Left, 1e-4f);
            Assert.AreEqual(10f, geometry.ColumnWidth, 1e-4f);
            Assert.AreEqual(84, geometry.Columns);
        }

        // 📖 Líneas base cada 10, letras de 15 arriba y 5 abajo: la caja de las letras mide
        //    20 y la línea, 10. Igual que TMP con lineSpacing 0, que encima las letras.
        [Test]
        public void FromLines_AltoDeFilaPorLaDistanciaEntreLineasBase()
        {
            var geometry = AsciiGridGeometry.FromLines(0f, 840f, 84, 100f, -160f, 15f, 5f, 27);

            Assert.AreEqual(10f, geometry.RowHeight, 1e-4f);
        }

        [Test]
        public void FromLines_CadaFilaSeCentraEnLaCajaDeSusLetras()
        {
            // Línea 0: base en 100, letras de 95 (100-5) a 115 (100+15): centro en 105.
            var geometry = AsciiGridGeometry.FromLines(0f, 840f, 84, 100f, -160f, 15f, 5f, 27);

            Assert.AreEqual(105f, geometry.CenterY(0), 1e-4f);
            Assert.AreEqual(110f, geometry.Top, 1e-4f);
            Assert.AreEqual(105f - 26 * 10f, geometry.CenterY(26), 1e-4f);
        }

        [Test]
        public void FromLines_ConUnaSolaLinea_ElAltoEsElDeLasLetras()
        {
            var geometry = AsciiGridGeometry.FromLines(0f, 10f, 1, 0f, 0f, 15f, 5f, 1);

            Assert.AreEqual(20f, geometry.RowHeight, 1e-4f);
            Assert.AreEqual(15f, geometry.Top, 1e-4f);
        }

        [TestCase(0, 27)]
        [TestCase(84, 0)]
        public void FromLines_SinFilasOColumnas_NoEsValida(int columns, int rows)
        {
            Assert.IsFalse(AsciiGridGeometry.FromLines(0f, 840f, columns, 100f, -160f, 15f, 5f, rows).IsValid);
        }
    }
}
