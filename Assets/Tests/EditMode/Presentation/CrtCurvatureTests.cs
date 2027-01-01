using NUnit.Framework;

namespace Vibora.Presentation.Tests
{
    /// <summary>La curva del vidrio (regla 3 y criterio 3 de la spec de la pantalla CRT).</summary>
    [TestFixture]
    public sealed class CrtCurvatureTests
    {
        private const float Tolerance = 1e-6f;

        // 📖 El rango del Inspector es de 0 a 0,1. Se prueban las puntas y el valor inicial.
        private static readonly float[] Curvatures = { 0f, 0.035f, 0.1f };

        [Test]
        public void Centro_NoSeMueve([ValueSource(nameof(Curvatures))] float curvature)
        {
            AssertMapsTo(0f, 0f, curvature, 0f, 0f);
        }

        [Test]
        public void MitadDeCadaBorde_NoSeMueve([ValueSource(nameof(Curvatures))] float curvature)
        {
            AssertMapsTo(1f, 0f, curvature, 1f, 0f);
            AssertMapsTo(-1f, 0f, curvature, -1f, 0f);
            AssertMapsTo(0f, 1f, curvature, 0f, 1f);
            AssertMapsTo(0f, -1f, curvature, 0f, -1f);
        }

        [Test]
        public void SinCurvatura_NadaSeMueve()
        {
            for (float y = -1f; y <= 1f; y += 0.25f)
                for (float x = -1f; x <= 1f; x += 0.25f)
                    AssertMapsTo(x, y, 0f, x, y);
        }

        [Test]
        public void Esquina_CaeAfueraDeLaImagen_LoQueDiceLaCurvatura()
        {
            AssertMapsTo(1f, 1f, 0.035f, 1.035f, 1.035f);
            AssertMapsTo(-1f, 1f, 0.035f, -1.035f, 1.035f);
        }

        [Test]
        public void SoloCostados_NoCurvaArribaNiAbajo()
        {
            CrtCurvature.ToImage(1f, 1f, 0.05f, 0f, out float x, out float y);
            Assert.AreEqual(1.05f, x, Tolerance, "El costado se corre en la esquina");
            Assert.AreEqual(1f, y, Tolerance, "El borde de arriba sigue recto");
        }

        [Test]
        public void SoloArribaYAbajo_NoCurvaLosCostados()
        {
            CrtCurvature.ToImage(1f, 1f, 0f, 0.05f, out float x, out float y);
            Assert.AreEqual(1f, x, Tolerance, "El costado sigue recto");
            Assert.AreEqual(1.05f, y, Tolerance, "El borde de arriba se corre en la esquina");
        }

        [Test]
        public void LosCuatroCuadrantes_SonSimetricos()
        {
            CrtCurvature.ToImage(0.6f, 0.8f, 0.035f, 0.035f, out float x, out float y);

            AssertMapsTo(-0.6f, 0.8f, 0.035f, -x, y);
            AssertMapsTo(0.6f, -0.8f, 0.035f, x, -y);
            AssertMapsTo(-0.6f, -0.8f, 0.035f, -x, -y);
        }

        [Test]
        public void AlAvanzarHaciaElBorde_NuncaRetrocede()
        {
            // 📖 Si la imagen se plegara, dos puntos de la pantalla mostrarían la misma letra.
            float previous = -2f;

            for (int i = 0; i <= 100; i++)
            {
                CrtCurvature.ToImage(-1f + i * 0.02f, 0.9f, 0.1f, 0.1f, out float x, out _);
                Assert.Greater(x, previous, $"La imagen se pliega en el paso {i}");
                previous = x;
            }
        }

        /// <summary>Con la misma curvatura en los costados que arriba y abajo.</summary>
        private static void AssertMapsTo(float x, float y, float curvature, float expectedX, float expectedY)
        {
            CrtCurvature.ToImage(x, y, curvature, curvature, out float imageX, out float imageY);
            Assert.AreEqual(expectedX, imageX, Tolerance, $"X de ({x}, {y}) con curvatura {curvature}");
            Assert.AreEqual(expectedY, imageY, Tolerance, $"Y de ({x}, {y}) con curvatura {curvature}");
        }
    }
}
