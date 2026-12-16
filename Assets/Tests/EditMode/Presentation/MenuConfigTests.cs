using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class MenuConfigTests
    {
        private MenuConfig _config = null!;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<MenuConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private static FieldInfo[] SerializedFields() => typeof(MenuConfig)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(field => field.GetCustomAttribute<SerializeField>() != null)
            .ToArray();

        // 📖 Si un valor inicial queda fuera de su [Range], el Inspector lo recorta en
        //    cuanto lo tocás y el juego cambia sin que nadie lo haya decidido.
        [Test]
        public void CadaValorInicial_EstaDentroDeSuRango()
        {
            foreach (FieldInfo field in SerializedFields())
            {
                UnityEngine.RangeAttribute? range = field.GetCustomAttribute<UnityEngine.RangeAttribute>();
                Assert.IsNotNull(range, $"{field.Name} no tiene [Range]");

                float value = System.Convert.ToSingle(field.GetValue(_config));

                Assert.That(value, Is.InRange(range!.min, range.max), field.Name);
            }
        }

        // 📖 Todos los valores iniciales son mayores que 0. Si ToTimings se olvida de copiar
        //    un campo, esa propiedad queda en 0 y este test la nombra.
        [Test]
        public void ToTimings_CopiaTodosLosCampos()
        {
            MenuTimings timings = _config.ToTimings();
            object boxed = timings;

            PropertyInfo[] properties = typeof(MenuTimings).GetProperties();

            Assert.AreEqual(SerializedFields().Length, properties.Length,
                "MenuConfig y MenuTimings tienen que tener la misma cantidad de valores");

            foreach (PropertyInfo property in properties)
                Assert.AreNotEqual(0f, System.Convert.ToSingle(property.GetValue(boxed)), property.Name);
        }

        [Test]
        public void ToTimings_PasaLosMilisegundosASegundos()
        {
            MenuTimings timings = _config.ToTimings();

            Assert.AreEqual(0.2f, timings.Black, 1e-6f);
            Assert.AreEqual(0.6f, timings.ShortIntro, 1e-6f);
            Assert.AreEqual(0.3f, timings.ResumeGrace, 1e-6f);
            Assert.AreEqual(0.035f, timings.SameSoundMinInterval, 1e-6f);
        }

        [Test]
        public void ToTimings_DejaIgualLoQueNoEsTiempo()
        {
            MenuTimings timings = _config.ToTimings();

            Assert.AreEqual(2, timings.AnticipationBlinks);
            Assert.AreEqual(84f, timings.BuilderSpeed);
            Assert.AreEqual(0.6f, timings.BuilderEaseStart, 1e-6f);
            Assert.AreEqual(1.4f, timings.BuilderEaseEnd, 1e-6f);
            Assert.AreEqual(4, timings.BuilderLength);
            Assert.AreEqual(10, timings.MenuRayThickness);
        }

        [Test]
        public void ToTimings_PasaElPorcentajeAFraccion()
        {
            Assert.AreEqual(0.7f, _config.ToTimings().HeadBlinkOnFraction, 1e-6f);
        }

        [Test]
        public void UnTimingsArmadoAMano_EmpiezaTodoApagado()
        {
            var timings = new MenuTimings { ShortIntro = 0.6f };

            Assert.AreEqual(0.6f, timings.ShortIntro);
            Assert.AreEqual(0f, timings.Black);
            Assert.AreEqual(0, timings.TitleGlitches);
        }
    }
}
