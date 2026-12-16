using System;
using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Core.Tests
{
    [TestFixture]
    public sealed class SfxVolumeTests
    {
        private const int DefaultLevel = 7;

        /// <summary>
        /// Repositorio de mentira: guarda en memoria y cuenta cuántas veces escribió.
        /// </summary>
        /// <remarks>
        /// 🧩 Igual que en HighScoreTrackerTests: que Step devuelva false no prueba que no
        ///    escribió al disco; SaveCount en cero sí.
        /// </remarks>
        private sealed class FakeSettingsRepository : ISettingsRepository
        {
            private readonly bool _hasStored;
            private readonly GameSettings _stored;

            public FakeSettingsRepository()
            {
            }

            public FakeSettingsRepository(int storedVolume)
            {
                _hasStored = true;
                _stored = new GameSettings(storedVolume);
            }

            public int SaveCount { get; private set; }

            public GameSettings LastSaved { get; private set; }

            public bool TryLoad(out GameSettings settings)
            {
                settings = _stored;
                return _hasStored;
            }

            public void Save(GameSettings settings)
            {
                SaveCount++;
                LastSaved = settings;
            }
        }

        // ---------------- carga inicial ----------------

        [Test]
        public void Sin_Configuracion_Guardada_Usa_El_Nivel_Por_Defecto()
        {
            var volume = new SfxVolume(new FakeSettingsRepository(), DefaultLevel);

            Assert.AreEqual(DefaultLevel, volume.Level);
        }

        [Test]
        public void Con_Configuracion_Guardada_La_Carga()
        {
            var volume = new SfxVolume(new FakeSettingsRepository(storedVolume: 3), DefaultLevel);

            Assert.AreEqual(3, volume.Level);
        }

        [Test]
        public void Guardado_En_Cero_Se_Respeta_Y_No_Cae_Al_Por_Defecto()
        {
            var volume = new SfxVolume(new FakeSettingsRepository(storedVolume: 0), DefaultLevel);

            Assert.AreEqual(0, volume.Level);
        }

        [TestCase(50, 10)]
        [TestCase(-3, 0)]
        public void Nivel_Guardado_Fuera_De_Rango_Se_Recorta(int stored, int expected)
        {
            var volume = new SfxVolume(new FakeSettingsRepository(stored), DefaultLevel);

            Assert.AreEqual(expected, volume.Level);
        }

        [TestCase(15, 10)]
        [TestCase(-1, 0)]
        public void Nivel_Por_Defecto_Fuera_De_Rango_Se_Recorta(int defaultLevel, int expected)
        {
            var volume = new SfxVolume(new FakeSettingsRepository(), defaultLevel);

            Assert.AreEqual(expected, volume.Level);
        }

        [Test]
        public void Construirse_No_Guarda_Nada()
        {
            var repository = new FakeSettingsRepository(storedVolume: 50);

            _ = new SfxVolume(repository, DefaultLevel);

            Assert.AreEqual(0, repository.SaveCount);
        }

        [Test]
        public void Sin_Repositorio_Lanza()
        {
            Assert.Throws<ArgumentNullException>(() => new SfxVolume(null!, DefaultLevel));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        public void Exponente_No_Positivo_Lanza(double exponent)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new SfxVolume(new FakeSettingsRepository(), DefaultLevel, exponent));
        }

        // ---------------- Step ----------------

        [Test]
        public void Step_Sube_Un_Nivel_Y_Guarda()
        {
            var repository = new FakeSettingsRepository();
            var volume = new SfxVolume(repository, DefaultLevel);

            bool changed = volume.Step(+1);

            Assert.IsTrue(changed);
            Assert.AreEqual(8, volume.Level);
            Assert.AreEqual(1, repository.SaveCount);
            Assert.AreEqual(8, repository.LastSaved.SfxVolume);
        }

        [Test]
        public void Step_Baja_Un_Nivel_Y_Guarda()
        {
            var repository = new FakeSettingsRepository();
            var volume = new SfxVolume(repository, DefaultLevel);

            bool changed = volume.Step(-1);

            Assert.IsTrue(changed);
            Assert.AreEqual(6, volume.Level);
            Assert.AreEqual(6, repository.LastSaved.SfxVolume);
        }

        [TestCase(10, +1)]
        [TestCase(0, -1)]
        public void Step_En_El_Tope_No_Cambia_Ni_Guarda(int start, int delta)
        {
            var repository = new FakeSettingsRepository(start);
            var volume = new SfxVolume(repository, DefaultLevel);

            bool changed = volume.Step(delta);

            Assert.IsFalse(changed);
            Assert.AreEqual(start, volume.Level);
            Assert.AreEqual(0, repository.SaveCount);
        }

        [TestCase(int.MaxValue, 10)]
        [TestCase(int.MinValue, 0)]
        public void Step_Enorme_Se_Recorta_Sin_Desbordar(int delta, int expected)
        {
            var volume = new SfxVolume(new FakeSettingsRepository(), DefaultLevel);

            volume.Step(delta);

            Assert.AreEqual(expected, volume.Level);
        }

        // ---------------- SetLevel ----------------

        [Test]
        public void SetLevel_Pone_El_Nivel_Exacto_Y_Guarda()
        {
            var repository = new FakeSettingsRepository();
            var volume = new SfxVolume(repository, DefaultLevel);

            bool changed = volume.SetLevel(2);

            Assert.IsTrue(changed);
            Assert.AreEqual(2, volume.Level);
            Assert.AreEqual(2, repository.LastSaved.SfxVolume);
        }

        [Test]
        public void SetLevel_Al_Mismo_Nivel_No_Guarda()
        {
            var repository = new FakeSettingsRepository();
            var volume = new SfxVolume(repository, DefaultLevel);

            bool changed = volume.SetLevel(DefaultLevel);

            Assert.IsFalse(changed);
            Assert.AreEqual(0, repository.SaveCount);
        }

        [TestCase(99, 10)]
        [TestCase(-5, 0)]
        public void SetLevel_Fuera_De_Rango_Se_Recorta(int level, int expected)
        {
            var volume = new SfxVolume(new FakeSettingsRepository(), DefaultLevel);

            volume.SetLevel(level);

            Assert.AreEqual(expected, volume.Level);
        }

        // ---------------- Gain ----------------

        [TestCase(0, 0f)]
        [TestCase(5, 0.25f)]
        [TestCase(7, 0.49f)]
        [TestCase(10, 1f)]
        public void Gain_Con_Exponente_2_Es_El_Cuadrado(int level, float expected)
        {
            var volume = new SfxVolume(new FakeSettingsRepository(level), DefaultLevel);

            Assert.AreEqual(expected, volume.Gain, 1e-5f);
        }

        [Test]
        public void Gain_Con_Exponente_1_Es_Lineal()
        {
            var volume = new SfxVolume(new FakeSettingsRepository(storedVolume: 7), DefaultLevel, exponent: 1.0);

            Assert.AreEqual(0.7f, volume.Gain, 1e-5f);
        }

        [Test]
        public void Gain_Sigue_Al_Nivel_Despues_De_Cambiarlo()
        {
            var volume = new SfxVolume(new FakeSettingsRepository(), DefaultLevel);

            volume.SetLevel(10);

            Assert.AreEqual(1f, volume.Gain, 1e-5f);
        }
    }
}
