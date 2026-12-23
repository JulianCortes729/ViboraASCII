using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vibora.Infrastructure;

namespace Vibora.Core.Tests
{
    /// <summary>
    /// <see cref="LevelAsset"/>: del Inspector a un <see cref="LevelDefinition"/> validado.
    /// Los campos se escriben con SerializedObject, como lo hace el Inspector.
    /// </summary>
    [TestFixture]
    public sealed class LevelAssetTests
    {
        private LevelAsset _asset = null!;
        private List<string> _errors = null!;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<LevelAsset>();
            _asset.name = "07_Prueba";
            _errors = new List<string>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_asset);

        private void Set(string field, object value)
        {
            var serialized = new SerializedObject(_asset);
            SerializedProperty property = serialized.FindProperty(field);
            Assert.IsNotNull(property, $"no existe el campo {field}");

            switch (value)
            {
                case string text: property.stringValue = text; break;
                case int number: property.intValue = number; break;
                case float number: property.floatValue = number; break;
                case Direction direction: property.enumValueIndex = (int)direction; break;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void ElAssetNuevo_EsElTableroClasicoDeLaTabla()
        {
            LevelDefinition? level = _asset.ToDefinition(_errors);

            Assert.IsNotNull(level, string.Join(" | ", _errors));
            Assert.AreEqual("NIVEL", level!.Name);
            Assert.AreEqual((46, 25), (level.Grid.Width, level.Grid.Height));
            Assert.AreEqual(46 * 25, level.Grid.WalkableCount);
            Assert.AreEqual(new GridPos(23, 12), level.Start, "la cabeza en el centro");
            Assert.IsNull(level.FirstFood);
            Assert.AreEqual(Direction.Right, level.StartDirection);
            Assert.AreEqual(3, level.InitialLength);
            Assert.AreEqual(10, level.FoodTarget);
            Assert.AreEqual((8f, 0.25f, 18f), (level.Speed.BaseTicksPerSecond, level.Speed.IncrementPerFood, level.Speed.MaxTicksPerSecond));
        }

        [Test]
        public void LosCamposDelInspector_LleganAlNivel()
        {
            Set("_displayName", "LA PRUEBA");
            Set("_map", "###########\n#.........#\n#.@.......#\n#...0.....#\n###########");
            Set("_startDirection", Direction.Right);
            Set("_initialLength", 2);
            Set("_foodTarget", 4);
            Set("_baseTicksPerSecond", 6f);
            Set("_speedPerFood", 0.5f);
            Set("_maxTicksPerSecond", 9f);

            LevelDefinition? level = _asset.ToDefinition(_errors);

            Assert.IsNotNull(level, string.Join(" | ", _errors));
            Assert.AreEqual("LA PRUEBA", level!.Name);
            Assert.AreEqual((9, 3), (level.Grid.Width, level.Grid.Height));
            Assert.AreEqual(new GridPos(1, 1), level.Start);
            Assert.AreEqual(new GridPos(3, 2), level.FirstFood);
            Assert.AreEqual(2, level.InitialLength);
            Assert.AreEqual(4, level.FoodTarget);
            Assert.AreEqual(7f, level.Speed.For(2), 1e-5f, "6 + 2 × 0,5");
        }

        [Test]
        public void UnMapaRoto_DaNullYLosErroresLlevanElNombreDelNivelYDelAsset()
        {
            Set("_displayName", "LA PRUEBA");
            Set("_map", "#####\n#.x.#\n#####");

            Assert.IsNull(_asset.ToDefinition(_errors));
            Assert.IsNotEmpty(_errors);
            foreach (string error in _errors)
                StringAssert.StartsWith("LA PRUEBA (07_Prueba): ", error);
        }

        [Test]
        public void ErroresDelValidador_TambienLlevanElNombre()
        {
            Set("_foodTarget", 5000);

            Assert.IsNull(_asset.ToDefinition(_errors));
            Assert.AreEqual(1, _errors.Count, string.Join(" | ", _errors));
            StringAssert.StartsWith("NIVEL (07_Prueba): ", _errors[0]);
        }

        [Test]
        public void SinNombre_SeUsaElDelAssetYElValidadorAvisa()
        {
            Set("_displayName", "");

            Assert.IsNull(_asset.ToDefinition(_errors));
            StringAssert.StartsWith("(07_Prueba): ", _errors[0]);
        }

        [Test]
        public void ElTopeDebajoDeLaBase_EsUnErrorYNoExplota()
        {
            Set("_baseTicksPerSecond", 10f);
            Set("_maxTicksPerSecond", 6f);
            Set("_foodTarget", 5000);

            LevelDefinition? level = null;
            Assert.DoesNotThrow(() => level = _asset.ToDefinition(_errors));

            Assert.IsNull(level);
            Assert.AreEqual(2, _errors.Count, "la velocidad y el objetivo, juntos: " + string.Join(" | ", _errors));
            StringAssert.Contains("tope de velocidad", _errors[0]);
        }

        [Test]
        public void LosErroresSeAgregan_NoSeBorraLoQueHabia()
        {
            _errors.Add("de antes");
            Set("_map", "");

            _asset.ToDefinition(_errors);

            Assert.AreEqual("de antes", _errors[0]);
            Assert.Greater(_errors.Count, 1);
        }

        [Test]
        public void SinListaDeErrores_Explota()
        {
            Assert.Throws<System.ArgumentNullException>(() => _asset.ToDefinition(null!));
        }
    }
}
