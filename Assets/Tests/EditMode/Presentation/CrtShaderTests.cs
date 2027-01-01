using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// El shader de la pantalla CRT, dibujado de verdad en una textura chica (criterios 2 y 4 de
    /// su spec). Usa una copia del material del juego: no lo modifica.
    /// </summary>
    /// <remarks>
    /// 📖 Sin placa de video (línea de comandos con -nographics) no hay forma de dibujar: los
    /// tests quedan ignorados, no aprobados.
    /// </remarks>
    [TestFixture]
    public sealed class CrtShaderTests
    {
        private const string MaterialPath = "Assets/Settings/CrtScreen.mat";
        private const int Width = 320;
        private const int Height = 180;

        /// <summary>El índice del píxel del medio.</summary>
        private const int Center = Height / 2 * Width + Width / 2;

        // 📖 4 píxeles por línea, como en el juego a 1080 de alto. Es menos que el mínimo del
        //    Inspector porque la imagen de prueba es más chica.
        private const float TestLines = Height / 4f;

        // 📖 El borde suavizado del tubo redondea la primera y la última línea de píxeles. Es mucho
        //    menos que un nivel de color (1 / 255 = 0,004).
        private const float EdgeRounding = 1e-4f;

        private const string CurvatureKeyword = "_CURVATURE_ON";
        private const string ScanlinesKeyword = "_SCANLINES_ON";
        private const string BorderKeyword = "_BORDER_ON";
        private const string GlowKeyword = "_GLOW_ON";
        private const string AberrationKeyword = "_ABERRATION_ON";
        private const string NoiseKeyword = "_NOISE_ON";
        private const string FlickerKeyword = "_FLICKER_ON";

        // 📖 Los tamaños del shader son píxeles a 1080 de alto: esto los pasa a píxeles de la imagen de prueba.
        private const float ReferencePixels = 1080f / Height;

        private static readonly int CrtOn = Shader.PropertyToID("_CrtOn");
        private static readonly int Intensity = Shader.PropertyToID("_Intensity");
        private static readonly int CurvatureSides = Shader.PropertyToID("_CurvatureSides");
        private static readonly int CurvatureTopAndBottom = Shader.PropertyToID("_Curvature");
        private static readonly int ScanlineIntensity = Shader.PropertyToID("_ScanlineIntensity");
        private static readonly int ScanlineCount = Shader.PropertyToID("_ScanlineCount");
        private static readonly int BorderDarkness = Shader.PropertyToID("_BorderDarkness");
        private static readonly int BorderWidth = Shader.PropertyToID("_BorderWidth");
        private static readonly int BorderSoftness = Shader.PropertyToID("_BorderSoftness");
        private static readonly int BorderRounding = Shader.PropertyToID("_BorderRounding");
        private static readonly int BorderBowSides = Shader.PropertyToID("_BorderBowSides");
        private static readonly int BorderBowTop = Shader.PropertyToID("_BorderBowTop");
        private static readonly int GlowIntensity = Shader.PropertyToID("_GlowIntensity");
        private static readonly int GlowRadius = Shader.PropertyToID("_GlowRadius");
        private static readonly int Aberration = Shader.PropertyToID("_Aberration");
        private static readonly int Margin = Shader.PropertyToID("_Margin");
        private static readonly int Brightness = Shader.PropertyToID("_Brightness");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int GlassColor = Shader.PropertyToID("_GlassColor");
        private static readonly int BlitTexture = Shader.PropertyToID("_BlitTexture");
        private static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");

        private static readonly int NoiseIntensity = Shader.PropertyToID("_NoiseIntensity");
        private static readonly int FlickerIntensity = Shader.PropertyToID("_FlickerIntensity");
        private static readonly int FlickerSpeed = Shader.PropertyToID("_FlickerSpeed");
        private static readonly int ShaderTime = Shader.PropertyToID("_Time");

        private Material _material = null!;
        private Texture2D _source = null!;

        /// <summary>El reloj que ve el shader, en segundos. Lo mueve cada test: no pasa solo.</summary>
        private float _time;

        [SetUp]
        public void SetUp()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Sin placa de video no se puede dibujar el shader.");

            var asset = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.IsNotNull(asset, $"No se encontró {MaterialPath}");

            _material = new Material(asset);
            _material.SetFloat(CrtOn, 1f);
            _material.SetFloat(Intensity, 1f);
            _material.SetFloat(Margin, 0f);
            _material.SetFloat(Brightness, 1f);
            _material.SetColor(Tint, Color.white);
            _material.SetColor(GlassColor, Color.black);

            // 📖 Cada test prende solo lo que mira. La curvatura queda prendida.
            _material.EnableKeyword(CurvatureKeyword);
            SetCurvature(0.035f);
            _material.DisableKeyword(ScanlinesKeyword);
            _material.DisableKeyword(BorderKeyword);
            _material.DisableKeyword(GlowKeyword);
            _material.DisableKeyword(AberrationKeyword);
            _material.DisableKeyword(NoiseKeyword);
            _material.DisableKeyword(FlickerKeyword);
            _source = Coordinates();
            _time = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            if (_material != null)
                UnityEngine.Object.DestroyImmediate(_material);
            if (_source != null)
                UnityEngine.Object.DestroyImmediate(_source);
        }

        [Test]
        public void Shader_CompilaSinErrores()
        {
            Assert.IsFalse(ShaderUtil.ShaderHasError(_material.shader), "El shader tiene errores de compilación");
            Assert.IsTrue(_material.shader.isSupported, "La placa de video no soporta el shader");
        }

        [Test]
        public void EfectoApagado_LaImagenSaleComoEntro()
        {
            TurnEverythingOn();
            _material.SetFloat(CrtOn, 0f);
            AssertSameAsSource();
        }

        [Test]
        public void IntensidadGeneralEnCero_LaImagenSaleComoEntro()
        {
            TurnEverythingOn();
            _material.SetFloat(Intensity, 0f);
            AssertSameAsSource();
        }

        [Test]
        public void Lineas_SeRepitenCadaCuatroPixeles_YOscurecenLoPedido()
        {
            const float gray = 0.2f;
            UseFlatImage(new Color(gray, gray, gray, 1f));
            TurnScanlinesOn(0.4f, TestLines);

            Color[] pixels = Draw();

            // 📖 Con 4 píxeles por línea la onda se mide en 1/8, 3/8, 5/8 y 7/8 de su ciclo.
            float dark = gray * (1f - 0.4f * (1f - 0.5f * gray) * 0.8536f);
            float light = gray * (1f - 0.4f * (1f - 0.5f * gray) * 0.1464f);

            for (int row = 0; row < Height; row++)
            {
                float expected = row % 4 == 0 || row % 4 == 3 ? dark : light;
                Assert.AreEqual(expected, pixels[row * Width + Width / 2].g, 1e-3f, $"Fila {row}");
            }
        }

        [Test]
        public void Lineas_EnElBlancoOscurecenLaMitad()
        {
            TurnScanlinesOn(0.4f, TestLines);

            UseFlatImage(Color.white);
            float lostInWhite = 1f - Draw()[Width / 2].g;

            const float almostBlack = 0.001f;
            UseFlatImage(new Color(almostBlack, almostBlack, almostBlack, 1f));
            float lostInDark = 1f - Draw()[Width / 2].g / almostBlack;

            Assert.AreEqual(0.5f, lostInWhite / lostInDark, 0.01f, "Luz perdida en el blanco contra la perdida en lo oscuro");
        }

        [Test]
        public void Lineas_DeDosPixeles_NoSeDibujan()
        {
            UseFlatImage(Color.gray);
            TurnScanlinesOn(0.7f, Height / 2f);
            AssertSameAsSource();
        }

        [Test]
        public void Bordes_SonIgualesEnLosCuatroLados_YNoTocanElMedio()
        {
            UseFlatImage(Color.white);
            TurnBorderOn(darkness: 1f, width: 10f, softness: 1f, rounding: 0f);

            Color[] pixels = Draw();

            for (int distance = 0; distance < 20; distance++)
            {
                // 📖 El píxel se mide en su centro. El degradé va de 1, a 10 píxeles del borde, a 0 en el borde.
                float t = Math.Max(0f, (10f - (distance + 0.5f)) / 10f);
                float expected = 1f - t * t * (3f - 2f * t);

                Assert.AreEqual(expected, pixels[Height / 2 * Width + distance].g, 0.002f, $"Izquierda, a {distance} píxeles");
                Assert.AreEqual(expected, pixels[Height / 2 * Width + Width - 1 - distance].g, 0.002f, $"Derecha, a {distance} píxeles");
                Assert.AreEqual(expected, pixels[distance * Width + Width / 2].g, 0.002f, $"Abajo, a {distance} píxeles");
                Assert.AreEqual(expected, pixels[(Height - 1 - distance) * Width + Width / 2].g, 0.002f, $"Arriba, a {distance} píxeles");
            }

            Assert.AreEqual(1f, pixels[Center].g, 1e-6f, "Centro");
        }

        [Test]
        public void Bordes_SinSuavidad_SonUnCorte()
        {
            UseFlatImage(Color.white);
            TurnBorderOn(darkness: 1f, width: 10f, softness: 0f, rounding: 0f);

            Color[] pixels = Draw();

            Assert.AreEqual(0f, pixels[Height / 2 * Width + 8].g, 1e-6f, "Dentro del marco es negro");
            Assert.AreEqual(1f, pixels[Height / 2 * Width + 10].g, 1e-6f, "Apenas pasado el marco ya no oscurece");
        }

        [Test]
        public void Bordes_LaOscuridadDiceCuantaLuzSacan()
        {
            UseFlatImage(Color.white);
            TurnBorderOn(darkness: 0.4f, width: 10f, softness: 0f, rounding: 0f);
            Assert.AreEqual(0.6f, Draw()[Height / 2 * Width].g, 0.002f);
        }

        [Test]
        public void Bordes_ElRedondeoCortaSoloLasPuntas()
        {
            // 📖 Un píxel a 12 de cada lado queda adentro de un marco de 10 con puntas rectas, y
            //    afuera si las puntas se redondean con un radio de 20.
            const int nearCorner = 12 * Width + 12;
            const int middleOfSide = Height / 2 * Width + 12;
            UseFlatImage(Color.white);

            TurnBorderOn(darkness: 1f, width: 10f, softness: 0f, rounding: 0f);
            Assert.AreEqual(1f, Draw()[nearCorner].g, 1e-6f, "Puntas rectas");

            TurnBorderOn(darkness: 1f, width: 10f, softness: 0f, rounding: 20f);
            Color[] rounded = Draw();
            Assert.AreEqual(0f, rounded[nearCorner].g, 1e-6f, "Puntas redondeadas");
            Assert.AreEqual(1f, rounded[middleOfSide].g, 1e-6f, "El redondeo no toca los costados");
        }

        [TestCase(20f, 0f)]
        [TestCase(0f, 20f)]
        public void Bordes_CadaRedondeoArqueaSoloSusLados(float sides, float top)
        {
            // 📖 A 12 píxeles del borde, con un marco de 10: en el medio del lado se ve, y a mitad de
            //    camino hacia la punta lo tapa solo si ese lado se arquea.
            const int distance = 12;
            const int nearRow = Height / 4;
            const int nearColumn = Width / 4;
            UseFlatImage(Color.white);
            TurnBorderOn(darkness: 1f, width: 10f, softness: 0f, rounding: 0f);
            SetBorderBow(sides, top);

            Color[] pixels = Draw();
            float sidesExpected = sides > 0f ? 0f : 1f;
            float topExpected = top > 0f ? 0f : 1f;

            Assert.AreEqual(1f, pixels[Height / 2 * Width + distance].g, 1e-6f, "Medio del costado");
            Assert.AreEqual(1f, pixels[distance * Width + Width / 2].g, 1e-6f, "Medio de abajo");
            Assert.AreEqual(sidesExpected, pixels[nearRow * Width + distance].g, 1e-6f, "Izquierda, hacia la punta");
            Assert.AreEqual(sidesExpected, pixels[nearRow * Width + Width - 1 - distance].g, 1e-6f, "Derecha, hacia la punta");
            Assert.AreEqual(topExpected, pixels[distance * Width + nearColumn].g, 1e-6f, "Abajo, hacia la punta");
            Assert.AreEqual(topExpected, pixels[(Height - 1 - distance) * Width + nearColumn].g, 1e-6f, "Arriba, hacia la punta");
        }

        [Test]
        public void Halo_AlrededorDeUnPuntoBrillante_BajaConLaDistancia_YTerminaEnElRadio()
        {
            const int radius = 4;
            UseImageWithDot(Color.white);
            TurnGlowOn(1f, radius);

            Color[] pixels = Draw();
            float near = pixels[Center + radius / 2].g;
            float far = pixels[Center + radius * Width].g;

            // 📖 A medio radio y al radio, un solo punto de cada anillo cae sobre el píxel brillante.
            Assert.AreEqual(0.65f / 6f, near, 1e-3f, "A medio radio");
            Assert.AreEqual(0.35f / 6f, far, 1e-3f, "Al radio");
            Assert.AreEqual(0f, pixels[Center + radius + 2].g, 1e-6f, "Más allá del radio no hay luz");
        }

        [Test]
        public void Halo_NoAgregaLuzDondeYaHayLetra()
        {
            UseFlatImage(Color.white);
            TurnGlowOn(1f, 4f);
            AssertSameAsSource();
        }

        [Test]
        public void Halo_ConservaElColorDeLaLetra()
        {
            UseImageWithDot(Color.red);
            TurnGlowOn(1f, 4f);

            Color pixel = Draw()[Center + 2];

            Assert.Greater(pixel.r, 0.05f, "El halo de una letra roja tiene que ser rojo");
            Assert.AreEqual(0f, pixel.g + pixel.b, 1e-6f, "El halo de una letra roja no puede tener otro color");
        }

        [Test]
        public void Aberracion_SeparaElRojoYElAzul_MasLejosDelCentro()
        {
            UseHorizontalRamp();
            SetCurvature(0f);
            _material.EnableKeyword(AberrationKeyword);
            _material.SetFloat(Aberration, 2f * ReferencePixels);

            Color[] pixels = Draw();

            foreach (int column in new[] { Width / 2, Width * 3 / 4, Width * 7 / 8 })
            {
                const int row = Height * 7 / 8;
                float x = (column + 0.5f) / Width * 2f - 1f;
                float y = (row + 0.5f) / Height * 2f - 1f;
                float expected = 2f * x * (x * x + y * y) * 0.5f;
                Color pixel = pixels[row * Width + column];

                // 📖 En la rampa, un píxel hacia la derecha suma 1 / Width.
                Assert.AreEqual(expected, (pixel.g - pixel.r) * Width, 0.02f, $"Columna {column}: el rojo se lee hacia el centro");
                Assert.AreEqual(expected, (pixel.b - pixel.g) * Width, 0.02f, $"Columna {column}: el azul se lee hacia afuera");
            }
        }

        [Test]
        public void Ruido_SonGranosDeDosPixeles_QueNoCambianLaLuzMedia()
        {
            const float gray = 0.5f;
            const float noise = 0.1f;
            UseFlatImage(new Color(gray, gray, gray, 1f));
            SetCurvature(0f);
            TurnNoiseOn(noise);

            Color[] pixels = Draw();
            float min = 1f, max = 0f, sum = 0f;

            for (int i = 0; i < pixels.Length; i++)
            {
                int column = i % Width;
                int row = i / Width;
                float value = pixels[i].g;

                if (Math.Abs(value - pixels[row / 2 * 2 * Width + column / 2 * 2].g) > EdgeRounding)
                    Assert.Fail($"El píxel ({column}, {row}) no es igual al resto de su grano");

                min = Math.Min(min, value);
                max = Math.Max(max, value);
                sum += value;
            }

            Assert.AreEqual(gray * (1f - noise), min, 0.002f, "El grano más oscuro");
            Assert.AreEqual(gray * (1f + noise), max, 0.002f, "El grano más claro");
            Assert.AreEqual(gray, sum / pixels.Length, 0.002f, "La luz media no tiene que cambiar");
        }

        [Test]
        public void Ruido_SobreNegroYSinVidrio_NoSeVe()
        {
            UseFlatImage(Color.black);
            SetCurvature(0f);
            TurnNoiseOn(0.15f);
            AssertSameAsSource();
        }

        [Test]
        public void Ruido_CambiaVeinticuatroVecesPorSegundo_TambienDespuesDeHoras([Values(0f, 36000f)] float start)
        {
            UseFlatImage(Color.gray);
            TurnNoiseOn(0.1f);

            _time = start + 0.25f / 24f;
            Color[] first = Draw();
            _time = start + 0.75f / 24f;
            Color[] sameGrain = Draw();
            _time = start + 1.5f / 24f;
            Color[] nextGrain = Draw();

            Assert.AreEqual(0f, PartThatChanged(first, sameGrain), "Dentro del mismo veinticuatroavo de segundo no cambia");
            Assert.Greater(PartThatChanged(first, nextGrain), 0.9f, "En el siguiente cambian casi todos los granos");
        }

        [Test]
        public void Flicker_VariaTodaLaImagenJunta_SuaveYSinPasarseDelLimite([Values(0f, 36000f)] float start)
        {
            const float intensity = 0.05f;
            const float speed = 8f;
            const int framesPerSecond = 60;
            UseFlatImage(Color.white);
            SetCurvature(0f);
            TurnFlickerOn(intensity, speed);

            float previous = 0f, min = 1f, max = 0f, biggestStep = 0f;

            for (int frame = 0; frame < framesPerSecond * 2; frame++)
            {
                _time = start + frame / (float)framesPerSecond;
                Color[] pixels = Draw();
                float light = pixels[Center].g;

                Assert.AreEqual(light, pixels[0].g, EdgeRounding, "Toda la imagen cambia igual");

                if (frame > 0)
                    biggestStep = Math.Max(biggestStep, Math.Abs(light - previous));

                previous = light;
                min = Math.Min(min, light);
                max = Math.Max(max, light);
            }

            Assert.GreaterOrEqual(min, 1f - intensity - 1e-5f, "Nunca quita más luz que el parámetro");
            Assert.LessOrEqual(max, 1f, "Nunca agrega luz");
            Assert.Greater(max - min, intensity * 0.5f, "En dos segundos tiene que recorrer buena parte del rango");

            // 📖 La curva suave avanza como mucho 1,5 veces lo que avanzaría una recta. El 1,1 deja
            //    lugar al redondeo del reloj después de horas.
            Assert.LessOrEqual(biggestStep, intensity * 1.5f * speed / framesPerSecond * 1.1f, "Un salto entre dos cuadros sería un parpadeo");
        }

        [Test]
        public void BrilloYTono_MultiplicanElColor()
        {
            UseFlatImage(new Color(0.5f, 0.5f, 0.5f, 1f));
            _material.SetFloat(Brightness, 1.2f);
            _material.SetColor(Tint, new Color(1f, 0f, 1f, 1f));

            Color pixel = Draw()[Height / 2 * Width + Width / 2];

            Assert.AreEqual(0.6f, pixel.r, 1e-3f, "Rojo");
            Assert.AreEqual(0f, pixel.g, 1e-3f, "Verde: el tono lo apaga");
            Assert.AreEqual(0.6f, pixel.b, 1e-3f, "Azul");
        }

        [Test]
        public void Curvatura_CoincideConLaDelMouse([Values(0f, 0.035f, 0.1f)] float curvature)
        {
            SetCurvature(curvature);
            AssertMatchesMouse();
        }

        [Test]
        public void CurvaturaSoloEnUnEje_CoincideConLaDelMouse([Values(0f, 0.1f)] float sides)
        {
            _material.SetFloat(CurvatureSides, sides);
            _material.SetFloat(CurvatureTopAndBottom, 0.1f - sides);
            AssertMatchesMouse();
        }

        [Test]
        public void Margen_CoincideConElDelMouse()
        {
            SetCurvature(0.035f);
            _material.SetFloat(Margin, 0.1f);
            AssertMatchesMouse();
        }

        [Test]
        public void IntensidadGeneral_TambienAchicaLaCurvaturaYElMargen()
        {
            SetCurvature(0.1f);
            _material.SetFloat(Margin, 0.1f);
            _material.SetFloat(Intensity, 0.5f);
            AssertMatchesMouse();
        }

        [Test]
        public void SinCurvatura_LosBordesNoSeOscurecen()
        {
            SetCurvature(0f);
            Color[] pixels = Draw();

            // 📖 El azul del dibujo de prueba es 1 en todos lados: lo que falte lo sacó el borde.
            foreach (int index in new[] { 0, Width - 1, (Height - 1) * Width, Height * Width - 1 })
                Assert.AreEqual(1f, pixels[index].b, 1e-3f, $"El píxel de la esquina ({index % Width}, {index / Width}) perdió luz");
        }

        [Test]
        public void VidrioApagado_LlegaHastaElBordeDeLaVentana_SinCorteNegro()
        {
            UseFlatImage(Color.black);
            SetCurvature(0.1f);
            _material.SetColor(GlassColor, Color.gray);

            Color[] pixels = Draw();
            float glass = pixels[Center].g;

            Assert.Greater(glass, 0.01f, "El centro del vidrio tiene que verse gris");

            for (int i = 0; i < pixels.Length; i++)
            {
                if (Math.Abs(pixels[i].g - glass) > EdgeRounding)
                    Assert.Fail($"El vidrio cambia en ({i % Width}, {i / Width}): {pixels[i].g} en lugar de {glass}");
            }
        }

        [Test]
        public void Esquina_TieneVidrioPeroNoImagen()
        {
            UseFlatImage(Color.white);
            SetCurvature(0.1f);
            _material.SetColor(GlassColor, Color.gray);
            float withImage = Draw()[0].g;

            UseFlatImage(Color.black);
            float onlyGlass = Draw()[0].g;

            Assert.AreEqual(onlyGlass, withImage, 1e-6f, "La imagen no se estira hasta la esquina");
        }

        [TestCase("_CurvatureOn", CurvatureKeyword)]
        [TestCase("_ScanlinesOn", ScanlinesKeyword)]
        [TestCase("_BorderOn", BorderKeyword)]
        [TestCase("_GlowOn", GlowKeyword)]
        [TestCase("_AberrationOn", AberrationKeyword)]
        [TestCase("_NoiseOn", NoiseKeyword)]
        [TestCase("_FlickerOn", FlickerKeyword)]
        public void MaterialDelJuego_CadaCasillaPrendeSuKeyword(string toggle, string keyword)
        {
            // 📖 En el Inspector la casilla cambia las dos cosas juntas. Por código se puede olvidar
            //    una, y el efecto figura prendido pero no se ve.
            var asset = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            Assert.AreEqual(asset.GetFloat(toggle) > 0.5f, asset.IsKeywordEnabled(keyword), $"La casilla {toggle} no coincide con su keyword");
        }

        /// <summary>Todos los efectos prendidos y fuertes: lo que tiene que quedar anulado al apagarlos.</summary>
        private void TurnEverythingOn()
        {
            TurnScanlinesOn(0.7f, TestLines);
            TurnGlowOn(1f, 4f);
            _material.EnableKeyword(AberrationKeyword);
            _material.SetFloat(Aberration, 3f * ReferencePixels);
            TurnNoiseOn(0.15f);
            TurnFlickerOn(0.05f, 8f);
            TurnBorderOn(darkness: 1f, width: 30f, softness: 1f, rounding: 40f);
            SetBorderBow(sides: 20f, top: 20f);
            _material.SetFloat(Margin, 0.1f);
            SetCurvature(0.1f);
            _material.SetFloat(Brightness, 1.5f);
            _material.SetColor(Tint, Color.green);
            _material.SetColor(GlassColor, Color.white);
        }

        /// <summary>La misma en los costados que arriba y abajo.</summary>
        private void SetCurvature(float curvature)
        {
            _material.SetFloat(CurvatureSides, curvature);
            _material.SetFloat(CurvatureTopAndBottom, curvature);
        }

        private void TurnScanlinesOn(float intensity, float count)
        {
            _material.EnableKeyword(ScanlinesKeyword);
            _material.SetFloat(ScanlineIntensity, intensity);
            _material.SetFloat(ScanlineCount, count);
            SetCurvature(0f);
        }

        /// <param name="radius">En píxeles de la imagen de prueba.</param>
        private void TurnGlowOn(float intensity, float radius)
        {
            _material.EnableKeyword(GlowKeyword);
            _material.SetFloat(GlowIntensity, intensity);
            _material.SetFloat(GlowRadius, radius * ReferencePixels);
            SetCurvature(0f);
        }

        /// <summary>El ancho y el redondeo, en píxeles de la imagen de prueba.</summary>
        private void TurnBorderOn(float darkness, float width, float softness, float rounding)
        {
            _material.EnableKeyword(BorderKeyword);
            _material.SetFloat(BorderDarkness, darkness);
            _material.SetFloat(BorderWidth, width * ReferencePixels);
            _material.SetFloat(BorderSoftness, softness);
            _material.SetFloat(BorderRounding, rounding * ReferencePixels);
            SetBorderBow(sides: 0f, top: 0f);
            SetCurvature(0f);
        }

        /// <summary>Cuánto más ancho es el marco en las puntas, en píxeles de la imagen de prueba.</summary>
        private void SetBorderBow(float sides, float top)
        {
            _material.SetFloat(BorderBowSides, sides * ReferencePixels);
            _material.SetFloat(BorderBowTop, top * ReferencePixels);
        }

        private void TurnNoiseOn(float intensity)
        {
            _material.EnableKeyword(NoiseKeyword);
            _material.SetFloat(NoiseIntensity, intensity);
        }

        private void TurnFlickerOn(float intensity, float speed)
        {
            _material.EnableKeyword(FlickerKeyword);
            _material.SetFloat(FlickerIntensity, intensity);
            _material.SetFloat(FlickerSpeed, speed);
        }

        private void UseFlatImage(Color color)
        {
            UnityEngine.Object.DestroyImmediate(_source);
            _source = Filled(color);
        }

        /// <summary>Todo negro, con un solo píxel de color en <see cref="Center"/>.</summary>
        private void UseImageWithDot(Color color)
        {
            UseFlatImage(Color.black);
            _source.SetPixel(Center % Width, Center / Width, color);
            _source.Apply();
        }

        /// <summary>Un gris que va de 0 a 1 de izquierda a derecha.</summary>
        private void UseHorizontalRamp()
        {
            var pixels = new Color[Width * Height];

            for (int i = 0; i < pixels.Length; i++)
            {
                float gray = (i % Width + 0.5f) / Width;
                pixels[i] = new Color(gray, gray, gray, 1f);
            }

            UnityEngine.Object.DestroyImmediate(_source);
            _source = FromPixels(pixels);
        }

        /// <summary>Qué parte de los píxeles es distinta, de 0 a 1.</summary>
        private static float PartThatChanged(Color[] before, Color[] after)
        {
            int changed = 0;

            for (int i = 0; i < before.Length; i++)
            {
                if (before[i] != after[i])
                    changed++;
            }

            return changed / (float)before.Length;
        }

        private void AssertSameAsSource()
        {
            Color[] expected = _source.GetPixels();
            Color[] actual = Draw();

            for (int i = 0; i < expected.Length; i++)
            {
                // 📖 El mensaje se arma solo si falla: con 57.600 píxeles, armarlo siempre tardaba segundos.
                if (expected[i] != actual[i])
                    Assert.Fail($"El píxel ({i % Width}, {i / Width}) cambió: era {expected[i]} y salió {actual[i]}");
            }
        }

        /// <summary>
        /// Cada píxel dibujado tiene que ser el punto de la imagen que elige el mouse
        /// (<see cref="AsciiRenderer.ToImagePoint"/>) con este mismo material.
        /// </summary>
        private void AssertMatchesMouse()
        {
            var screen = new Rect(0f, 0f, Width, Height);
            Color[] pixels = Draw();
            int compared = 0;

            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    Vector2 point = AsciiRenderer.ToImagePoint(new Vector2(column + 0.5f, row + 0.5f), screen, _material);
                    float imageX = point.x / Width * 2f - 1f;
                    float imageY = point.y / Height * 2f - 1f;
                    Color pixel = pixels[row * Width + column];

                    // 📖 El borde suavizado ocupa un píxel: ahí el color ya no dice la posición.
                    float marginX = 1f - Math.Abs(imageX);
                    float marginY = 1f - Math.Abs(imageY);

                    if (marginX < -3f / Width || marginY < -3f / Height)
                    {
                        if (pixel.b > 1e-6f)
                            Assert.Fail($"({column}, {row}) está afuera del tubo y no es negro: {pixel}");
                        continue;
                    }

                    if (marginX < 3f / Width || marginY < 3f / Height)
                        continue;

                    float errorX = Math.Abs(pixel.r - (imageX * 0.5f + 0.5f)) * Width;
                    float errorY = Math.Abs(pixel.g - (imageY * 0.5f + 0.5f)) * Height;

                    // 📖 Al revés (falla si no es menor) para que un NaN también falle.
                    if (!(errorX < 0.1f && errorY < 0.1f))
                        Assert.Fail($"({column}, {row}): el shader y el mouse difieren en {errorX} × {errorY} píxeles");

                    compared++;
                }
            }

            Assert.Greater(compared, Width * Height / 2, "Se compararon muy pocos píxeles");
        }

        /// <summary>Corre el pase como lo hace el Full Screen Pass de URP: un triángulo que tapa todo.</summary>
        private Color[] Draw()
        {
            var descriptor = new RenderTextureDescriptor(Width, Height, RenderTextureFormat.ARGBFloat, 0);
            RenderTexture target = RenderTexture.GetTemporary(descriptor);
            RenderTexture previous = RenderTexture.active;
            var readback = new Texture2D(Width, Height, TextureFormat.RGBAFloat, false, true);
            var block = new MaterialPropertyBlock();
            block.SetTexture(BlitTexture, _source);
            block.SetVector(BlitScaleBias, new Vector4(1f, 1f, 0f, 0f));

            using (var commands = new CommandBuffer())
            {
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(false, true, Color.magenta);
                commands.SetGlobalVector(ShaderTime, new Vector4(_time / 20f, _time, _time * 2f, _time * 3f));
                commands.DrawProcedural(Matrix4x4.identity, _material, 0, MeshTopology.Triangles, 3, 1, block);
                Graphics.ExecuteCommandBuffer(commands);
            }

            try
            {
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                return readback.GetPixels();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(readback);
            }
        }

        /// <summary>Una imagen donde el color de cada píxel dice dónde está: rojo = X, verde = Y, azul = 1.</summary>
        private static Texture2D Coordinates()
        {
            var pixels = new Color[Width * Height];

            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color((i % Width + 0.5f) / Width, (i / Width + 0.5f) / Height, 1f, 1f);

            return FromPixels(pixels);
        }

        private static Texture2D Filled(Color color)
        {
            var pixels = new Color[Width * Height];
            Array.Fill(pixels, color);
            return FromPixels(pixels);
        }

        private static Texture2D FromPixels(Color[] pixels)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBAFloat, false, true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
