using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Vibora.Core.Tests
{
    /// <summary><see cref="LevelProgression"/> con un repositorio en memoria. Reglas 19 a 24 de la spec de niveles.</summary>
    [TestFixture]
    public sealed class LevelProgressionTests
    {
        /// <summary>Repositorio de mentira: guarda en memoria y cuenta cuántas veces escribió.</summary>
        private sealed class FakeProgressRepository : IProgressRepository
        {
            private readonly bool _hasStored;
            private readonly LevelProgress _stored;

            public FakeProgressRepository()
            {
            }

            public FakeProgressRepository(int highest, bool completed = false)
            {
                _hasStored = true;
                _stored = new LevelProgress(highest, completed);
            }

            public int SaveCount { get; private set; }

            public LevelProgress LastSaved { get; private set; }

            public bool TryLoad(out LevelProgress progress)
            {
                progress = _stored;
                return _hasStored;
            }

            public void Save(LevelProgress progress)
            {
                SaveCount++;
                LastSaved = progress;
            }
        }

        /// <summary>Una campaña de <paramref name="count"/> niveles llamados N1, N2...</summary>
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

        // ---------------- carga ----------------

        [Test]
        public void SinProgresoGuardado_ArrancaEnElNivel1SinNadaQueContinuar()
        {
            var progression = new LevelProgression(Levels(8), new FakeProgressRepository());

            Assert.AreEqual(8, progression.Count);
            Assert.AreEqual(0, progression.Current);
            Assert.AreEqual(0, progression.Highest);
            Assert.IsFalse(progression.Completed);
            Assert.IsFalse(progression.HasProgress, "regla 22: con highest 0, JUGAR arranca directo");
            Assert.AreEqual("N1", progression.CurrentLevel.Name);
        }

        [Test]
        public void ConProgreso_SeParaEnElNivelMasLejano()
        {
            var progression = new LevelProgression(Levels(8), new FakeProgressRepository(highest: 3));

            Assert.AreEqual(3, progression.Highest);
            Assert.AreEqual(3, progression.Current, "CONTINUAR · NIVEL 4");
            Assert.AreEqual("N4", progression.CurrentLevel.Name);
            Assert.IsTrue(progression.HasProgress);
        }

        // 📖 Criterio 20 de la spec.
        [TestCase(99, 7)]
        [TestCase(8, 7)]
        [TestCase(-5, 0)]
        [TestCase(int.MaxValue, 7)]
        public void UnHighestFueraDeRango_SeRecortaAlCatalogo(int stored, int expected)
        {
            var progression = new LevelProgression(Levels(8), new FakeProgressRepository(stored));

            Assert.AreEqual(expected, progression.Highest);
            Assert.AreEqual(expected, progression.Current);
        }

        [Test]
        public void LaCampanaCompletaGuardada_SeRespeta()
        {
            var progression = new LevelProgression(Levels(8), new FakeProgressRepository(7, completed: true));

            Assert.IsTrue(progression.Completed);
            Assert.IsTrue(progression.IsLast);
        }

        [Test]
        public void CargarNoGuarda()
        {
            var repository = new FakeProgressRepository(99);

            _ = new LevelProgression(Levels(8), repository);

            Assert.AreEqual(0, repository.SaveCount, "recortar el 99 no reescribe el archivo hasta que haya un avance de verdad");
        }

        // ---------------- completar ----------------

        // 📖 Criterio 15 de la spec: el nivel 3 (índice 2) deja guardado el 4 antes del cartel.
        [Test]
        public void CompletarUnNivel_HabilitaElSiguienteYGuardaEnElActo()
        {
            var repository = new FakeProgressRepository(highest: 2);
            var progression = new LevelProgression(Levels(8), repository);

            LevelAdvance advance = progression.CompleteCurrent();

            Assert.AreEqual(1, repository.SaveCount);
            Assert.AreEqual(3, repository.LastSaved.Highest);
            Assert.IsFalse(repository.LastSaved.Completed);
            Assert.AreEqual(3, progression.Highest);
            Assert.AreEqual(3, advance.NextLevel);
            Assert.IsFalse(advance.CampaignCompleted);
        }

        [Test]
        public void CompletarNoCambiaDeNivel_ElSiguienteSeEligeAlSeguir()
        {
            var progression = new LevelProgression(Levels(8), new FakeProgressRepository());

            LevelAdvance advance = progression.CompleteCurrent();

            Assert.AreEqual(0, progression.Current, "el cartel todavía muestra el nivel que se completó");

            progression.Select(advance.NextLevel);

            Assert.AreEqual(1, progression.Current);
            Assert.AreEqual("N2", progression.CurrentLevel.Name);
        }

        [Test]
        public void RejugarUnNivelYaPasado_NoBajaElProgresoNiEscribe()
        {
            var repository = new FakeProgressRepository(highest: 5);
            var progression = new LevelProgression(Levels(8), repository);
            progression.Select(1);

            LevelAdvance advance = progression.CompleteCurrent();

            Assert.AreEqual(5, progression.Highest);
            Assert.AreEqual(0, repository.SaveCount);
            Assert.AreEqual(2, advance.NextLevel, "sigue con el que viene, no salta al más lejano");
        }

        // 📖 Regla 21.
        [Test]
        public void CompletarElUltimo_CompletaLaCampana()
        {
            var repository = new FakeProgressRepository(highest: 7);
            var progression = new LevelProgression(Levels(8), repository);

            LevelAdvance advance = progression.CompleteCurrent();

            Assert.IsTrue(advance.CampaignCompleted);
            Assert.AreEqual(-1, advance.NextLevel);
            Assert.IsTrue(progression.Completed);
            Assert.AreEqual(7, progression.Highest, "highest queda en el último");
            Assert.AreEqual(1, repository.SaveCount);
            Assert.AreEqual(7, repository.LastSaved.Highest);
            Assert.IsTrue(repository.LastSaved.Completed);
        }

        [Test]
        public void CompletarElUltimoOtraVez_NoEscribe()
        {
            var repository = new FakeProgressRepository(7, completed: true);
            var progression = new LevelProgression(Levels(8), repository);

            Assert.IsTrue(progression.CompleteCurrent().CampaignCompleted);
            Assert.AreEqual(0, repository.SaveCount);
        }

        [Test]
        public void LaCampanaEntera_DeUnoEnUno()
        {
            var repository = new FakeProgressRepository();
            var progression = new LevelProgression(Levels(3), repository);

            LevelAdvance advance = progression.CompleteCurrent();
            progression.Select(advance.NextLevel);
            advance = progression.CompleteCurrent();
            progression.Select(advance.NextLevel);
            Assert.IsTrue(progression.IsLast);
            advance = progression.CompleteCurrent();

            Assert.IsTrue(advance.CampaignCompleted);
            Assert.AreEqual((2, true), (repository.LastSaved.Highest, repository.LastSaved.Completed));
            Assert.AreEqual(3, repository.SaveCount);
        }

        [Test]
        public void UnaCampanaDeUnNivel_SeCompletaAlPrimero()
        {
            var progression = new LevelProgression(Levels(1), new FakeProgressRepository());

            Assert.IsTrue(progression.IsLast);
            Assert.IsTrue(progression.CompleteCurrent().CampaignCompleted);
        }

        // ---------------- elegir ----------------

        [Test]
        public void ElegirElNivel1_ConProgreso_NoBorraNada()
        {
            var repository = new FakeProgressRepository(highest: 4);
            var progression = new LevelProgression(Levels(8), repository);

            progression.Select(0);

            Assert.AreEqual(0, progression.Current);
            Assert.AreEqual(4, progression.Highest, "regla 22: DESDE EL NIVEL 1 no borra el progreso");
            Assert.AreEqual(0, repository.SaveCount);
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void ElegirUnNivelNoHabilitado_Lanza(int index)
        {
            var progression = new LevelProgression(Levels(8), new FakeProgressRepository(highest: 4));

            Assert.Throws<ArgumentOutOfRangeException>(() => progression.Select(index));
        }

        // ---------------- constructor ----------------

        [Test]
        public void SinNivelesOSinRepositorio_Lanza()
        {
            Assert.Throws<ArgumentNullException>(() => new LevelProgression(null!, new FakeProgressRepository()));
            Assert.Throws<ArgumentNullException>(() => new LevelProgression(Levels(2), null!));
            Assert.Throws<ArgumentException>(() => new LevelProgression(new List<LevelDefinition>(), new FakeProgressRepository()));
        }
    }
}
