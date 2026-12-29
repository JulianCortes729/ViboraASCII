using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vibora.Infrastructure;

namespace Vibora.Core.Tests
{
    /// <summary>
    /// <see cref="LevelCatalog"/>, con el asset real del juego y con catálogos armados en el
    /// test. La tabla es "El primer set: 8 niveles" de docs/specs/sistema-de-niveles.md.
    /// </summary>
    [TestFixture]
    public sealed class LevelCatalogTests
    {
        private const string CatalogPath = "Assets/Levels/LevelCatalog.asset";

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);
            _created.Clear();
        }

        private static LevelCatalog LoadRealCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, $"No se encontró {CatalogPath}");
            return catalog;
        }

        private LevelCatalog NewCatalog(params LevelAsset?[] levels)
        {
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.name = "CatalogoDePrueba";
            _created.Add(catalog);

            var serialized = new SerializedObject(catalog);
            SerializedProperty list = serialized.FindProperty("_levels");
            list.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return catalog;
        }

        private LevelAsset NewLevel(string map = "")
        {
            var asset = ScriptableObject.CreateInstance<LevelAsset>();
            asset.name = "NivelDePrueba";
            _created.Add(asset);

            if (map.Length > 0)
            {
                var serialized = new SerializedObject(asset);
                serialized.FindProperty("_map").stringValue = map;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return asset;
        }

        // ---------------- el catálogo del juego ----------------

        [Test]
        public void ElCatalogoDelJuego_TieneLosOchoNivelesValidos()
        {
            var levels = new List<LevelDefinition>();
            var errors = new List<string>();

            bool ok = LoadRealCatalog().TryGetDefinitions(levels, errors);

            Assert.IsTrue(ok, string.Join("\n", errors));
            Assert.AreEqual(8, levels.Count);
        }

        // #, nombre, ancho, alto, transitables, manzanas, base, + por manzana, tope, largo, mira
        [TestCase(1, "EL PATIO", 42, 25, 1050, 9, 7f, 0.10f, 8f, 3, Direction.Right)]
        [TestCase(2, "LA CRUZ", 38, 25, 502, 14, 8f, 0.15f, 10f, 3, Direction.Up)]
        [TestCase(3, "LA DONA", 40, 25, 780, 16, 8f, 0.20f, 11f, 3, Direction.Right)]
        [TestCase(4, "LA ESCUADRA", 42, 25, 310, 14, 7.5f, 0.20f, 10f, 3, Direction.Down)]
        [TestCase(5, "LA CELDA", 10, 25, 250, 24, 6f, 0.10f, 7.5f, 8, Direction.Down)]
        [TestCase(6, "DOS SALAS", 46, 21, 558, 18, 9f, 0.20f, 12f, 3, Direction.Right)]
        [TestCase(7, "EL PEINE", 46, 25, 724, 20, 9f, 0.25f, 13f, 4, Direction.Right)]
        [TestCase(8, "LA FORTALEZA", 40, 25, 820, 24, 10f, 0.25f, 15f, 6, Direction.Right)]
        public void CadaNivelDelJuego_CoincideConLaTablaDeLaSpec(
            int number, string name, int width, int height, int walkable, int target,
            float baseSpeed, float perFood, float maxSpeed, int length, Direction direction)
        {
            var levels = new List<LevelDefinition>();
            LoadRealCatalog().TryGetDefinitions(levels, new List<string>());
            Assert.GreaterOrEqual(levels.Count, number, "faltan niveles en el catálogo");

            LevelDefinition level = levels[number - 1];

            Assert.AreEqual(name, level.Name);
            Assert.AreEqual((width, height), (level.Grid.Width, level.Grid.Height), "la caja");
            Assert.AreEqual(walkable, level.Grid.WalkableCount, "las transitables");
            Assert.AreEqual(target, level.FoodTarget, "las manzanas");
            Assert.AreEqual(baseSpeed, level.Speed.BaseTicksPerSecond, 1e-4f, "la base");
            Assert.AreEqual(perFood, level.Speed.IncrementPerFood, 1e-4f, "lo que sube por manzana");
            Assert.AreEqual(maxSpeed, level.Speed.MaxTicksPerSecond, 1e-4f, "el tope");
            Assert.AreEqual(length, level.InitialLength, "el largo");
            Assert.AreEqual(direction, level.StartDirection, "hacia dónde mira");
            Assert.IsNotNull(level.FirstFood, "los 8 niveles traen su primera manzana");
        }

        // 📖 Pedido de Julián (2026-12-23): cada nivel usa el cuadro, tocando todo el ancho o
        //    todo el alto. Con ancho par y alto impar el negro que sobra queda igual a los dos
        //    lados (el centrado usa floor): si no, el nivel se ve corrido una celda, como en B03.
        [Test]
        public void CadaNivelDelJuego_TocaTodoElAnchoOTodoElAltoYQuedaCentradoParejo()
        {
            var levels = new List<LevelDefinition>();
            LoadRealCatalog().TryGetDefinitions(levels, new List<string>());

            foreach (LevelDefinition level in levels)
            {
                int width = level.Grid.Width;
                int height = level.Grid.Height;

                Assert.IsTrue(width == 46 || height == 25, $"{level.Name} mide {width}×{height}: no toca ningún borde del cuadro");
                Assert.AreEqual(0, width % 2, $"{level.Name}: con ancho impar queda corrido media celda");
                Assert.AreEqual(1, height % 2, $"{level.Name}: con alto par queda corrido media fila");
            }
        }

        // ---------------- catálogos armados en el test ----------------

        [Test]
        public void UnCatalogoVacio_EsUnError()
        {
            var errors = new List<string>();

            Assert.IsFalse(NewCatalog().TryGetDefinitions(new List<LevelDefinition>(), errors));
            StringAssert.Contains("no tiene niveles", errors[0]);
        }

        [Test]
        public void UnLugarVacio_EsUnErrorConSuPosicion()
        {
            var levels = new List<LevelDefinition>();
            var errors = new List<string>();

            bool ok = NewCatalog(NewLevel(), null, NewLevel()).TryGetDefinitions(levels, errors);

            Assert.IsFalse(ok);
            Assert.AreEqual(1, errors.Count, string.Join(" | ", errors));
            StringAssert.Contains("lugar 2", errors[0]);
            Assert.AreEqual(2, levels.Count, "los que sirven se convierten igual");
        }

        [Test]
        public void LosErroresDeVariosNiveles_SeJuntan()
        {
            var errors = new List<string>();

            bool ok = NewCatalog(NewLevel("#x#"), NewLevel(), NewLevel("")).TryGetDefinitions(new List<LevelDefinition>(), errors);

            Assert.IsFalse(ok);
            Assert.GreaterOrEqual(errors.Count, 2, "uno por cada nivel roto: " + string.Join(" | ", errors));
        }

        [Test]
        public void ElOrdenDelCatalogo_EsElOrdenDeLosNiveles()
        {
            LevelAsset first = NewLevel("###########\n#..@......#\n#.........#\n#.........#\n###########");
            LevelAsset second = NewLevel();
            var levels = new List<LevelDefinition>();
            var errors = new List<string>();

            NewCatalog(second, first).TryGetDefinitions(levels, errors);

            Assert.AreEqual(2, levels.Count, string.Join(" | ", errors));
            Assert.AreEqual(46, levels[0].Grid.Width, "primero el del catálogo, no el creado primero");
            Assert.AreEqual(9, levels[1].Grid.Width);
        }

        [Test]
        public void SinListas_Explota()
        {
            LevelCatalog catalog = NewCatalog(NewLevel());

            Assert.Throws<System.ArgumentNullException>(() => catalog.TryGetDefinitions(null!, new List<string>()));
            Assert.Throws<System.ArgumentNullException>(() => catalog.TryGetDefinitions(new List<LevelDefinition>(), null!));
        }
    }
}
