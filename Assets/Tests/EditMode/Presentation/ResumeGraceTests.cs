using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class ResumeGraceTests
    {
        private const float Grace = 0.3f;

        private ResumeGrace _grace = null!;

        [SetUp]
        public void SetUp() => _grace = new ResumeGrace();

        [Test]
        public void SinEmpezar_NoEstaActivaYLaCabezaSeVe()
        {
            Assert.IsFalse(_grace.IsActive);
            Assert.IsTrue(_grace.HeadVisible);
            Assert.AreEqual(GraceChange.None, _grace.Advance(1f));
        }

        // Regla 16: 300 ms de gracia antes del primer tick. Con un cuadro de margen: en float,
        // 0,299 + 0,001 da apenas menos que 0,3.
        [Test]
        public void TerminaALos300ms()
        {
            Assert.IsTrue(_grace.Begin(Grace));

            Assert.AreNotEqual(GraceChange.Ended, _grace.Advance(0.29f));
            Assert.IsTrue(_grace.IsActive);

            Assert.AreEqual(GraceChange.Ended, _grace.Advance(0.02f));
            Assert.IsFalse(_grace.IsActive);
        }

        [Test]
        public void ConUnCuadroLargo_TerminaIgualYAvisaUnaSolaVez()
        {
            _grace.Begin(Grace);

            Assert.AreEqual(GraceChange.Ended, _grace.Advance(5f));
            Assert.AreEqual(GraceChange.None, _grace.Advance(0.1f));
        }

        // 📖 Dos parpadeos en 300 ms: cada uno es 75 ms apagada y 75 ms prendida.
        [TestCase(0.000f, false)]
        [TestCase(0.074f, false)]
        [TestCase(0.076f, true)]
        [TestCase(0.149f, true)]
        [TestCase(0.151f, false)]
        [TestCase(0.224f, false)]
        [TestCase(0.226f, true)]
        public void LaCabezaParpadeaDosVeces(float time, bool visible)
        {
            _grace.Begin(Grace);

            _grace.Advance(time);

            Assert.AreEqual(visible, _grace.HeadVisible);
        }

        [Test]
        public void CadaCambioDeLaCabeza_PideRedibujar()
        {
            _grace.Begin(Grace);
            int changes = 0;
            GraceChange step;

            // 60 fps: cuenta los cuadros en los que la cabeza cambió hasta que termina.
            do
            {
                step = _grace.Advance(1f / 60f);
                if (step == GraceChange.HeadChanged)
                    changes++;
            }
            while (step != GraceChange.Ended);

            Assert.AreEqual(ResumeGrace.Blinks * 2 - 1, changes, "apagada → prendida → apagada → prendida");
            Assert.IsTrue(_grace.HeadVisible, "al terminar la cabeza queda prendida");
        }

        [Test]
        public void ConDuracionCero_NoHayGracia()
        {
            Assert.IsFalse(_grace.Begin(0f));
            Assert.IsFalse(_grace.IsActive);
            Assert.IsTrue(_grace.HeadVisible);
        }

        // 📖 Si se pausa durante la gracia, el final de la gracia no tiene que reanudar nada.
        [Test]
        public void Stop_CortaLaGraciaSinAvisarQueTermino()
        {
            _grace.Begin(Grace);
            _grace.Advance(0.1f);

            _grace.Stop();

            Assert.IsFalse(_grace.IsActive);
            Assert.IsTrue(_grace.HeadVisible);
            Assert.AreEqual(GraceChange.None, _grace.Advance(1f));
        }

        [Test]
        public void Begin_ReiniciaLaCuenta()
        {
            _grace.Begin(Grace);
            _grace.Advance(0.25f);

            _grace.Begin(Grace);

            Assert.AreNotEqual(GraceChange.Ended, _grace.Advance(0.25f));
            Assert.IsTrue(_grace.IsActive);
        }

        [Test]
        public void Advance_NoAlocaMemoria()
        {
            _grace.Begin(1000f);

            // 📖 TestDelegate explícito: si la lambda devuelve un valor, NUnit la toma como
            //    "el valor a medir" y no como "el código a ejecutar".
            TestDelegate advance = () => _grace.Advance(0.016f);

            Assert.That(advance, Is.Not.AllocatingGCMemory());
        }
    }
}
