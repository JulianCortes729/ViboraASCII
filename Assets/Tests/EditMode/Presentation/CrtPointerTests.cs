using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// El mouse con la pantalla curva (regla 18 de la spec de la pantalla CRT): qué punto de la
    /// imagen señala el puntero según cómo esté el material. La cuenta de la curva la prueban
    /// CrtCurvatureTests y CrtShaderTests. Usa una copia del material: no lo modifica.
    /// </summary>
    [TestFixture]
    public sealed class CrtPointerTests
    {
        private const string MaterialPath = "Assets/Settings/CrtScreen.mat";
        private const string CurvatureKeyword = "_CURVATURE_ON";
        private const float Tolerance = 0.01f;

        private static readonly Rect Screen = new Rect(0f, 0f, 1920f, 1080f);
        private static readonly Vector2 Corner = new Vector2(1920f, 1080f);

        private Material _material = null!;

        [SetUp]
        public void SetUp()
        {
            var asset = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.IsNotNull(asset, $"No se encontró {MaterialPath}");

            _material = new Material(asset);
            _material.SetFloat("_CrtOn", 1f);
            _material.SetFloat("_Intensity", 1f);
            _material.SetFloat("_CurvatureSides", 0.1f);
            _material.SetFloat("_Curvature", 0.1f);
            _material.SetFloat("_Margin", 0f);
            _material.EnableKeyword(CurvatureKeyword);
        }

        [TearDown]
        public void TearDown()
        {
            if (_material != null)
                Object.DestroyImmediate(_material);
        }

        [Test]
        public void Centro_NoSeMueve()
        {
            AssertPointsTo(Screen.center, Screen, Screen.center);
        }

        [Test]
        public void Esquina_CaeAfueraDeLaImagen()
        {
            // 📖 Un 10 % de media pantalla: 96 píxeles a lo ancho y 54 a lo alto.
            AssertPointsTo(Corner, Screen, new Vector2(2016f, 1134f));
            AssertPointsTo(Vector2.zero, Screen, new Vector2(-96f, -54f));
        }

        [Test]
        public void EfectoApagado_NoSeCorrige()
        {
            _material.SetFloat("_CrtOn", 0f);
            AssertPointsTo(Corner, Screen, Corner);
        }

        [Test]
        public void CurvaturaDestildada_NoSeCorrige()
        {
            _material.DisableKeyword(CurvatureKeyword);
            AssertPointsTo(Corner, Screen, Corner);
        }

        [Test]
        public void IntensidadGeneral_AchicaLaCorreccion()
        {
            _material.SetFloat("_Intensity", 0.5f);
            AssertPointsTo(Corner, Screen, new Vector2(1968f, 1107f));

            _material.SetFloat("_Intensity", 0f);
            AssertPointsTo(Corner, Screen, Corner);
        }

        [Test]
        public void CostadosCurvosYArribaRecto_CorrigenCadaUnoSuEje()
        {
            _material.SetFloat("_Curvature", 0f);
            AssertPointsTo(Corner, Screen, new Vector2(2016f, 1080f));

            _material.SetFloat("_CurvatureSides", 0f);
            _material.SetFloat("_Curvature", 0.1f);
            AssertPointsTo(Corner, Screen, new Vector2(1920f, 1134f));
        }

        [Test]
        public void Margen_CorreElMouseAunqueElVidrioSeaPlano()
        {
            _material.DisableKeyword(CurvatureKeyword);
            _material.SetFloat("_Margin", 0.05f);

            // 📖 La imagen es un 5 % más chica: la esquina de la ventana queda 48 × 27 píxeles afuera.
            AssertPointsTo(Screen.center, Screen, Screen.center);
            AssertPointsTo(Corner, Screen, new Vector2(1968f, 1107f));

            _material.SetFloat("_Intensity", 0f);
            AssertPointsTo(Corner, Screen, Corner);
        }

        [Test]
        public void ImagenQueNoEmpiezaEnCero_SeCorrigeDesdeSuCentro()
        {
            // 📖 Una cámara que no ocupa toda la ventana: la curva es la de su imagen.
            var screen = new Rect(100f, 50f, 1000f, 500f);

            AssertPointsTo(screen.center, screen, screen.center);
            AssertPointsTo(new Vector2(1100f, 550f), screen, new Vector2(1150f, 575f));
        }

        [Test]
        public void PantallaSinTamano_NoDaNaN()
        {
            AssertPointsTo(Corner, new Rect(0f, 0f, 0f, 0f), Corner);
        }

        [Test]
        public void Corregir_NoGeneraBasura()
        {
            // 📖 La primera llamada puede reservar cosas una sola vez: lo que importa es cada cuadro.
            AsciiRenderer.ToImagePoint(Corner, Screen, _material);

            Assert.That(() => { AsciiRenderer.ToImagePoint(Corner, Screen, _material); }, Is.Not.AllocatingGCMemory());
        }

        private void AssertPointsTo(Vector2 pointer, Rect screen, Vector2 expected)
        {
            Vector2 actual = AsciiRenderer.ToImagePoint(pointer, screen, _material);
            Assert.AreEqual(expected.x, actual.x, Tolerance, $"X del puntero en {pointer}");
            Assert.AreEqual(expected.y, actual.y, Tolerance, $"Y del puntero en {pointer}");
        }
    }
}
