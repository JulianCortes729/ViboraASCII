using System;
using System.IO;
using NUnit.Framework;
using Vibora.Infrastructure;

namespace Vibora.Core.Tests
{
    [TestFixture]
    public sealed class JsonSettingsRepositoryTests
    {
        // 📖 Archivo temporal con nombre único: nunca toca el settings.json real del jugador.
        private readonly string _path = Path.Combine(
            Path.GetTempPath(), $"vibora-settings-test-{Guid.NewGuid():N}.json");

        [SetUp]
        public void SetUp() => DeleteFile();

        [TearDown]
        public void TearDown() => DeleteFile();

        private void DeleteFile()
        {
            if (File.Exists(_path))
                File.Delete(_path);
        }

        // ---------------- lectura ----------------

        [Test]
        public void Sin_Archivo_TryLoad_Devuelve_False()
        {
            var repo = new JsonSettingsRepository(_path);

            Assert.IsFalse(repo.TryLoad(out _));
        }

        [Test]
        public void Lo_Que_Se_Guarda_Se_Lee_Igual()
        {
            var repo = new JsonSettingsRepository(_path);

            repo.Save(new GameSettings(3));

            Assert.IsTrue(repo.TryLoad(out GameSettings loaded));
            Assert.AreEqual(3, loaded.SfxVolume);
        }

        [Test]
        public void Volumen_Cero_Guardado_Se_Lee_Como_Cero_Y_No_Como_Faltante()
        {
            var repo = new JsonSettingsRepository(_path);

            repo.Save(new GameSettings(0));

            Assert.IsTrue(repo.TryLoad(out GameSettings loaded));
            Assert.AreEqual(0, loaded.SfxVolume);
        }

        [Test]
        public void Guardar_Dos_Veces_Se_Queda_Con_El_Ultimo()
        {
            var repo = new JsonSettingsRepository(_path);

            repo.Save(new GameSettings(9));
            repo.Save(new GameSettings(4));

            Assert.IsTrue(repo.TryLoad(out GameSettings loaded));
            Assert.AreEqual(4, loaded.SfxVolume);
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"otraCosa\":5}")]
        [TestCase("null")]
        [TestCase("esto no es json")]
        public void Archivo_Vacio_Corrupto_O_Sin_El_Campo_Devuelve_False(string content)
        {
            File.WriteAllText(_path, content);
            var repo = new JsonSettingsRepository(_path);

            Assert.IsFalse(repo.TryLoad(out _));
        }

        [Test]
        public void Valor_Fuera_De_Rango_Se_Lee_Tal_Cual()
        {
            // 📖 El repositorio no conoce el rango 0-10: recortar es trabajo de SfxVolume.
            File.WriteAllText(_path, "{\"sfxVolume\":50}");
            var repo = new JsonSettingsRepository(_path);

            Assert.IsTrue(repo.TryLoad(out GameSettings loaded));
            Assert.AreEqual(50, loaded.SfxVolume);
        }

        [Test]
        public void Formato_Del_Archivo_Es_El_De_La_Spec()
        {
            new JsonSettingsRepository(_path).Save(new GameSettings(7));

            Assert.AreEqual("{\"sfxVolume\":7}", File.ReadAllText(_path));
        }

        // ---------------- constructor ----------------

        [TestCase("")]
        [TestCase("   ")]
        public void Ruta_Vacia_Lanza(string path)
        {
            Assert.Throws<ArgumentException>(() => new JsonSettingsRepository(path));
        }

        [Test]
        public void Construirse_No_Crea_El_Archivo()
        {
            _ = new JsonSettingsRepository(_path);

            Assert.IsFalse(File.Exists(_path));
        }

        // ---------------- con SfxVolume ----------------

        [Test]
        public void Volumen_Elegido_Sobrevive_A_Reabrir_El_Juego()
        {
            // 📖 Criterio 15 de la spec: dos SfxVolume sobre el mismo archivo simulan cerrar
            //    y volver a abrir el juego.
            var first = new SfxVolume(new JsonSettingsRepository(_path), defaultLevel: 7);
            first.SetLevel(3);

            var second = new SfxVolume(new JsonSettingsRepository(_path), defaultLevel: 7);

            Assert.AreEqual(3, second.Level);
        }

        [Test]
        public void Archivo_Con_50_Arranca_En_10()
        {
            // 📖 Criterio 16 de la spec.
            File.WriteAllText(_path, "{\"sfxVolume\":50}");

            var volume = new SfxVolume(new JsonSettingsRepository(_path), defaultLevel: 7);

            Assert.AreEqual(10, volume.Level);
        }
    }
}
