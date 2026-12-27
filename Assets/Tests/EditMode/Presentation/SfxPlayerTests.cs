using NUnit.Framework;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// La síntesis de los sonidos (<see cref="SfxPlayer.SquareWave"/>), sin audio: los arpegios de
    /// la tarea 17 de docs/specs/sistema-de-niveles.md y los tonos de siempre.
    /// </summary>
    [TestFixture]
    public sealed class SfxPlayerTests
    {
        private const int SampleRate = 44100;

        /// <summary>Muestras de una nota, con la misma cuenta que el reproductor (en float y truncada).</summary>
        private static int NoteSamples(float duration) => (int)(SampleRate * duration);

        /// <summary>Cuántas veces la onda cambia de signo en un tramo: dos por ciclo.</summary>
        private static int SignChanges(float[] samples, int start, int count)
        {
            int changes = 0;
            float previous = 0f;

            for (int i = start; i < start + count; i++)
            {
                float value = samples[i];
                if (value == 0f)
                    continue;

                if (previous != 0f && (value > 0f) != (previous > 0f))
                    changes++;

                previous = value;
            }

            return changes;
        }

        [Test]
        public void UnArpegio_DuraUnaNotaPorCadaNota()
        {
            float[] samples = SfxPlayer.SquareWave(new[] { 660f, 880f, 1320f }, 0.08f, SampleRate);

            Assert.AreEqual(3 * NoteSamples(0.08f), samples.Length, "3 notas de 80 ms a 44,1 kHz");
            Assert.That(NoteSamples(0.08f), Is.InRange(3527, 3528));
        }

        [Test]
        public void CadaNotaDelArpegio_SuenaASuFrecuencia()
        {
            float[] samples = SfxPlayer.SquareWave(new[] { 660f, 880f, 1320f }, 0.08f, SampleRate);
            int note = NoteSamples(0.08f);

            // 📖 660 Hz en 80 ms son 52,8 ciclos: unos 105 cambios de signo (el apagado final se come alguno).
            Assert.That(SignChanges(samples, 0, note), Is.InRange(100, 107), "660 Hz");
            Assert.That(SignChanges(samples, note, note), Is.InRange(134, 141), "880 Hz");
            Assert.That(SignChanges(samples, 2 * note, note), Is.InRange(204, 212), "1320 Hz");
        }

        [Test]
        public void CadaNota_TerminaApagada()
        {
            float[] samples = SfxPlayer.SquareWave(new[] { 523f, 659f }, 0.1f, SampleRate);
            int note = NoteSamples(0.1f);

            Assert.Less(System.Math.Abs(samples[note - 1]), 0.01f, "la primera se apaga antes de la segunda: sin click");
            Assert.Less(System.Math.Abs(samples[2 * note - 1]), 0.01f, "y la última también");

            foreach (float sample in samples)
                Assert.That(sample, Is.InRange(-1f, 1f));
        }

        [Test]
        public void UnaSolaNota_EsElTonoDeSiempre()
        {
            // 📖 El de comer: 880 Hz y 60 ms, como antes del arpegio.
            float[] samples = SfxPlayer.SquareWave(new[] { 880f }, 0.06f, SampleRate);

            Assert.AreEqual(NoteSamples(0.06f), samples.Length);
            Assert.AreEqual(1f, samples[10], "onda cuadrada: +1 en el primer medio ciclo");
        }

        [Test]
        public void UnaDuracionDiminuta_DaAlMenosUnaMuestra()
        {
            Assert.AreEqual(1, SfxPlayer.SquareWave(new[] { 440f }, 0f, SampleRate).Length, "AudioClip.Create con 0 falla");
        }
    }
}
