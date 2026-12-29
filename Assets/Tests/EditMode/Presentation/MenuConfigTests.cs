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

        private const string PaceField = "_animationPacePercent";

        private static FieldInfo[] SerializedFields() => typeof(MenuConfig)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(field => field.GetCustomAttribute<SerializeField>() != null)
            .ToArray();

        /// <summary>Los campos que se copian a MenuTimings: todos menos el ritmo, que se aplica.</summary>
        private static FieldInfo[] CopiedFields() => SerializedFields().Where(field => field.Name != PaceField).ToArray();

        private void SetPace(int percent)
            => typeof(MenuConfig).GetField(PaceField, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_config, percent);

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

            Assert.AreEqual(CopiedFields().Length, properties.Length,
                "MenuConfig y MenuTimings tienen que tener la misma cantidad de valores");

            foreach (PropertyInfo property in properties)
                Assert.AreNotEqual(0f, System.Convert.ToSingle(property.GetValue(boxed)), property.Name);
        }

        [Test]
        public void ToTimings_PasaLosMilisegundosASegundos()
        {
            SetPace(100);
            MenuTimings timings = _config.ToTimings();

            Assert.AreEqual(0.2f, timings.Black, 1e-6f);
            Assert.AreEqual(0.6f, timings.ShortIntro, 1e-6f);
            Assert.AreEqual(0.3f, timings.ResumeGrace, 1e-6f);
            Assert.AreEqual(0.035f, timings.SameSoundMinInterval, 1e-6f);
        }

        [Test]
        public void ElRitmoPorDefecto_HaceLasAnimacionesUn20PorCientoMasLentas()
        {
            MenuTimings timings = _config.ToTimings();

            Assert.AreEqual(0.72f, timings.ShortIntro, 1e-5f, "600 ms × 1,2");
            Assert.AreEqual(0.072f, timings.TitleLetter, 1e-5f, "60 ms × 1,2");
            Assert.AreEqual(0.144f, timings.PauseOpen, 1e-5f, "120 ms × 1,2");
            Assert.AreEqual(0.03f, timings.CursorStep, 1e-5f, "25 ms × 1,2");
            Assert.AreEqual(70f, timings.BuilderSpeed, 1e-3f, "las velocidades bajan: 84 / 1,2");
            Assert.AreEqual(50f / 1.2f, timings.MenuRaySpeed, 1e-3f);
        }

        // 📖 El ritmo es de las animaciones: lo que no se ve moverse no cambia.
        [Test]
        public void ElRitmo_NoTocaLoQueNoEsAnimacion()
        {
            SetPace(200);
            MenuTimings timings = _config.ToTimings();

            Assert.AreEqual(0.2f, timings.Black, 1e-6f, "el negro es margen para la ventana");
            Assert.AreEqual(0.15f, timings.ConfirmLockAfterSkip, 1e-6f);
            Assert.AreEqual(0.3f, timings.ResumeGrace, 1e-6f, "la gracia es del juego");
            Assert.AreEqual(1f, timings.HeadBlinkPeriod, 1e-6f);
            Assert.AreEqual(0.2f, timings.EscapeIgnoreAfterSubpanel, 1e-6f);
            Assert.AreEqual(0.3f, timings.DeathInputLock, 1e-6f, "el bloqueo al morir no se escala");
            Assert.AreEqual(0.25f, timings.LevelEndConfirmLock, 1e-6f, "el bloqueo del cartel no se escala");
            Assert.AreEqual(0.035f, timings.SameSoundMinInterval, 1e-6f);
            Assert.AreEqual(0.06f, timings.VolumeTestMinInterval, 1e-6f);
            Assert.AreEqual(2, timings.AnticipationBlinks, "las cantidades no son tiempos");
            Assert.AreEqual(10, timings.MenuRayThickness);
        }

        // 📖 Spec de niveles, "Globales": salvo los bloqueos, todo se escala por el ritmo.
        [Test]
        public void LosTiemposDeLasTransicionesDeNivel_SeEscalanPorElRitmo()
        {
            MenuTimings timings = _config.ToTimings();

            Assert.AreEqual(0.24f, timings.LevelCompleteFreeze, 1e-5f, "200 ms × 1,2");
            Assert.AreEqual(0.048f, timings.WaveSegment, 1e-5f, "40 ms × 1,2");
            Assert.AreEqual(0.72f, timings.WaveMax, 1e-5f, "600 ms × 1,2");
            Assert.AreEqual(0.48f, timings.LevelSweep, 1e-5f, "400 ms × 1,2");
            Assert.AreEqual(0.096f, timings.HeadAppearBlink, 1e-5f, "80 ms × 1,2");
            Assert.AreEqual(0.018f, timings.FinaleRippleCell, 1e-5f, "15 ms × 1,2");
            Assert.AreEqual(2, timings.HeadAppearBlinks, "una cantidad no se escala");
        }

        // 📖 Spec de comer: se escalan los tiempos; el radio y el porcentaje, no.
        [Test]
        public void LosTiemposDeComer_SeEscalanPorElRitmo()
        {
            MenuTimings timings = _config.ToTimings();

            Assert.AreEqual(0.48f, timings.EatRing, 1e-5f, "400 ms × 1,2");
            Assert.AreEqual(0.12f, timings.EatRingEcho, 1e-5f, "100 ms × 1,2");
            Assert.AreEqual(0.6f, timings.EatBite, 1e-5f, "500 ms × 1,2");
            Assert.AreEqual(0.12f, timings.EatHeadFlash, 1e-5f, "100 ms × 1,2");
            Assert.AreEqual(0.072f, timings.EatFoodPopStep, 1e-5f, "60 ms × 1,2");
            Assert.AreEqual(0.6f, timings.EatFoodRing, 1e-5f, "500 ms × 1,2");
            Assert.AreEqual(2, timings.EatFoodRingRadius, "el radio son celdas");
            Assert.AreEqual(0.72f, timings.EatCounterFlash, 1e-5f, "600 ms × 1,2");
            Assert.AreEqual(4, timings.EatRingRadius, "el radio son celdas");
            Assert.AreEqual(0.5f, timings.EatDigestFraction, 1e-6f, "el porcentaje pasa a fracción");
        }

        [Test]
        public void ToTimings_DejaIgualLoQueNoEsTiempo()
        {
            SetPace(100);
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
