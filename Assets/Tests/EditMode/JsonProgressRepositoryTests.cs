using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Vibora.Infrastructure;

namespace Vibora.Core.Tests
{
    [TestFixture]
    public sealed class JsonProgressRepositoryTests
    {
        // 📖 Archivo temporal con nombre único: nunca toca el progress.json real del jugador.
        private readonly string _path = Path.Combine(
            Path.GetTempPath(), $"vibora-progress-test-{Guid.NewGuid():N}.json");

        [SetUp]
        public void SetUp() => DeleteFile();

        [TearDown]
        public void TearDown() => DeleteFile();

        private void DeleteFile()
        {
            if (File.Exists(_path))
                File.Delete(_path);
        }

        private static List<LevelDefinition> Levels(int count)
        {
            var levels = new List<LevelDefinition>(count);
            for (int i = 0; i < count; i++)
            {
                Assert.IsTrue(LevelMapParser.TryParse("@.......", out LevelMap? map, new List<string>()));
                levels.Add(new LevelDefinition($"N{i + 1}", map!, Direction.Right, 1, 1, new SpeedCurve(8f, 0f, 8f)));
            }

            return levels;
        }

        // ---------------- lectura y escritura ----------------

        [Test]
        public void SinArchivo_TryLoadDevuelveFalse()
        {
            Assert.IsFalse(new JsonProgressRepository(_path).TryLoad(out _));
        }

        [Test]
        public void LoQueSeGuarda_SeLeeIgual()
        {
            var repository = new JsonProgressRepository(_path);

            repository.Save(new LevelProgress(5, completed: true));

            Assert.IsTrue(repository.TryLoad(out LevelProgress loaded));
            Assert.AreEqual((5, true), (loaded.Highest, loaded.Completed));
        }

        [Test]
        public void ElNivel1Guardado_SeLeeComoCeroYNoComoFaltante()
        {
            var repository = new JsonProgressRepository(_path);

            repository.Save(new LevelProgress(0, completed: false));

            Assert.IsTrue(repository.TryLoad(out LevelProgress loaded));
            Assert.AreEqual(0, loaded.Highest);
        }

        [Test]
        public void ElFormatoDelArchivo_EsElDeLaSpec()
        {
            new JsonProgressRepository(_path).Save(new LevelProgress(3, completed: false));

            Assert.AreEqual("{\"version\":1,\"highest\":3,\"completed\":false}", File.ReadAllText(_path));
        }

        // 📖 Criterio 20 de la spec, la parte del repositorio.
        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"version\":1,\"completed\":true}")]
        [TestCase("null")]
        [TestCase("esto no es json")]
        public void ArchivoVacioRotoOSinHighest_DevuelveFalse(string content)
        {
            File.WriteAllText(_path, content);

            Assert.IsFalse(new JsonProgressRepository(_path).TryLoad(out _));
        }

        [Test]
        public void SinCompleted_SeLeeComoNoCompletada()
        {
            File.WriteAllText(_path, "{\"version\":1,\"highest\":2}");

            Assert.IsTrue(new JsonProgressRepository(_path).TryLoad(out LevelProgress loaded));
            Assert.AreEqual((2, false), (loaded.Highest, loaded.Completed));
        }

        [Test]
        public void UnHighestFueraDeRango_SeLeeTalCual()
        {
            // 📖 El repositorio no conoce el catálogo: recortar es trabajo de LevelProgression.
            File.WriteAllText(_path, "{\"version\":1,\"highest\":99,\"completed\":false}");

            Assert.IsTrue(new JsonProgressRepository(_path).TryLoad(out LevelProgress loaded));
            Assert.AreEqual(99, loaded.Highest);
        }

        [Test]
        public void OtraVersion_SeLeeConLosCamposQueEntiende()
        {
            File.WriteAllText(_path, "{\"version\":2,\"highest\":4,\"completed\":false,\"records\":[1,2]}");

            Assert.IsTrue(new JsonProgressRepository(_path).TryLoad(out LevelProgress loaded));
            Assert.AreEqual(4, loaded.Highest);
        }

        // ---------------- constructor ----------------

        [TestCase("")]
        [TestCase("   ")]
        public void RutaVacia_Lanza(string path)
        {
            Assert.Throws<ArgumentException>(() => new JsonProgressRepository(path));
        }

        [Test]
        public void Construirse_NoCreaElArchivo()
        {
            _ = new JsonProgressRepository(_path);

            Assert.IsFalse(File.Exists(_path));
        }

        // ---------------- con LevelProgression ----------------

        [Test]
        public void ElProgreso_SobreviveAReabrirElJuego()
        {
            var first = new LevelProgression(Levels(8), new JsonProgressRepository(_path));
            first.CompleteCurrent();
            first.Select(1);
            first.CompleteCurrent();

            var second = new LevelProgression(Levels(8), new JsonProgressRepository(_path));

            Assert.AreEqual(2, second.Highest);
            Assert.AreEqual(2, second.Current);
        }

        // 📖 Criterio 20 de la spec, completo: un 99 arranca en el último; un archivo roto, en el 1.
        [TestCase("{\"version\":1,\"highest\":99,\"completed\":false}", 7)]
        [TestCase("esto no es json", 0)]
        [TestCase("", 0)]
        public void UnArchivoRaro_ArrancaSinExcepciones(string content, int expected)
        {
            File.WriteAllText(_path, content);

            LevelProgression? progression = null;
            Assert.DoesNotThrow(() => progression = new LevelProgression(Levels(8), new JsonProgressRepository(_path)));
            Assert.AreEqual(expected, progression!.Current);
        }
    }
}
