using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class AsciiNoiseTests
    {
        private const int Rows = 27;
        private const int Columns = 84;

        [Test]
        public void LasMismasEntradas_DanSiempreLoMismo()
        {
            Assert.AreEqual(AsciiNoise.Hash(3, 5, 7), AsciiNoise.Hash(3, 5, 7));
            Assert.AreEqual(AsciiNoise.Pick(9, 40, 12, 5), AsciiNoise.Pick(9, 40, 12, 5));
        }

        [Test]
        public void NuncaDaNegativo()
        {
            for (int frame = 0; frame < 10; frame++)
                for (int row = 0; row < Rows; row++)
                    for (int column = 0; column < Columns; column++)
                        Assert.GreaterOrEqual(AsciiNoise.Hash(row, column, frame), 0);

            Assert.GreaterOrEqual(AsciiNoise.Hash(-1, -7, int.MaxValue), 0, "con entradas negativas o enormes tampoco");
        }

        [Test]
        public void FilaYColumnaNoSonIntercambiables()
        {
            Assert.AreNotEqual(AsciiNoise.Hash(1, 2, 0), AsciiNoise.Hash(2, 1, 0));
        }

        // 📖 La interferencia elige entre 5 glifos ('# o 0 x @'): ninguno tiene que salir
        //    mucho más que los otros.
        [Test]
        public void Elegir_QuedaEnRangoYReparteParejo()
        {
            const int Glyphs = 5;
            int[] counts = new int[Glyphs];
            int total = 0;

            for (int frame = 0; frame < 4; frame++)
            {
                for (int row = 0; row < Rows; row++)
                {
                    for (int column = 0; column < Columns; column++)
                    {
                        int index = AsciiNoise.Pick(row, column, frame, Glyphs);
                        Assert.That(index, NUnit.Framework.Is.InRange(0, Glyphs - 1));
                        counts[index]++;
                        total++;
                    }
                }
            }

            float expected = total / (float)Glyphs;

            for (int i = 0; i < Glyphs; i++)
                Assert.AreEqual(expected, counts[i], expected * 0.1f, $"el glifo {i} salió {counts[i]} veces de {total}");
        }

        [Test]
        public void CambiaDeUnCuadroAlOtro()
        {
            int changed = 0;

            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                    if (AsciiNoise.Pick(row, column, 0, 5) != AsciiNoise.Pick(row, column, 1, 5))
                        changed++;

            // 📖 Al azar, 4 de cada 5 celdas cambiarían de glifo.
            Assert.Greater(changed, Rows * Columns * 7 / 10);
        }

        [Test]
        public void ElegirEntreCero_DaCero()
        {
            Assert.AreEqual(0, AsciiNoise.Pick(3, 4, 5, 0));
            Assert.AreEqual(0, AsciiNoise.Pick(3, 4, 5, -2));
        }

        [Test]
        public void NoAlocaMemoria()
        {
            TestDelegate pick = () => AsciiNoise.Pick(9, 40, 12, 5);

            Assert.That(pick, Is.Not.AllocatingGCMemory());
        }
    }
}
