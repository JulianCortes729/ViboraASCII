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

        private const string CurvatureKeyword = "_CURVATURE_ON";
        private const string ScanlinesKeyword = "_SCANLINES_ON";
        private const string VignetteKeyword = "_VIGNETTE_ON";
        private const string GlowKeyword = "_GLOW_ON";
        private const string AberrationKeyword = "_ABERRATION_ON";

        // 📖 Los tamaños del shader son píxeles a 1080 de alto: esto los pasa a píxeles de la imagen de prueba.
        private const float ReferencePixels = 1080f / Height;

        private static readonly int CrtOn = Shader.PropertyToID("_CrtOn");
        private static readonly int Intensity = Shader.PropertyToID("_Intensity");
        private static readonly int Curvature = Shader.PropertyToID("_Curvature");
        private static readonly int ScanlineIntensity = Shader.PropertyToID("_ScanlineIntensity");
        private static readonly int ScanlineCount = Shader.PropertyToID("_ScanlineCount");
        private static readonly int VignetteIntensity = Shader.PropertyToID("_VignetteIntensity");
        private static readonly int GlowIntensity = Shader.PropertyToID("_GlowIntensity");
        private static readonly int GlowRadius = Shader.PropertyToID("_GlowRadius");
        private static readonly int Aberration = Shader.PropertyToID("_Aberration");
        private static readonly int Brightness =Shader.PropertyToID("_Brightness");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int GlassColor = Shader.PropertyToID("_GlassColor");
        private static readonly int BlitTexture = Shader.PropertyToID("_BlitTexture");
        private static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");

        private Material _material = null!;
        private Texture2D _source = null!;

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
            _material.SetFloat(Brightness, 1f);
            _material.SetColor(Tint, Color.white);
            _material.SetColor(GlassColor, Color.black);

            // 📖 Cada test prende solo lo que mira. La curvatura queda prendida, en el valor del juego.
            _material.EnableKeyword(CurvatureKeyword);
            _material.DisableKeyword(ScanlinesKeyword);
            _material.DisableKeyword(VignetteKeyword);
            _material.DisableKeyword(GlowKeyword);
            _material.DisableKeyword(AberrationKeyword);
            _source = Coordinates();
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
        public void Vineta_OscureceCasiSoloLasEsquinas()
        {
            UseFlatImage(Color.white);
            _material.SetFloat(Curvature, 0f);
            _material.EnableKeyword(VignetteKeyword);
            _material.SetFloat(VignetteIntensity, 0.4f);

            Color[] pixels = Draw();

            // 📖 La tolerancia es porque se lee el píxel de al lado: el borde exacto cae entre dos.
            Assert.AreEqual(1f, pixels[Height / 2 * Width + Width / 2].g, 0.01f, "Centro");
            Assert.AreEqual(0.9f, pixels[(Height - 1) * Width + Width / 2].g, 0.01f, "Mitad del borde de arriba, donde va el HUD");
            Assert.AreEqual(0.6f, pixels[0].g, 0.01f, "Esquina");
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
            _material.SetFloat(Curvature, 0f);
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
            _material.SetFloat(Curvature, curvature);
            AssertMatchesMouse(curvature);
        }

        [Test]
        public void IntensidadGeneral_TambienAchicaLaCurvatura()
        {
            _material.SetFloat(Curvature, 0.1f);
            _material.SetFloat(Intensity, 0.5f);
            AssertMatchesMouse(0.05f);
        }

        [Test]
        public void SinCurvatura_LosBordesNoSeOscurecen()
        {
            _material.SetFloat(Curvature, 0f);
            Color[] pixels = Draw();

            // 📖 El azul del dibujo de prueba es 1 en todos lados: lo que falte lo sacó el borde.
            foreach (int index in new[] { 0, Width - 1, (Height - 1) * Width, Height * Width - 1 })
                Assert.AreEqual(1f, pixels[index].b, 1e-3f, $"El píxel de la esquina ({index % Width}, {index / Width}) perdió luz");
        }

        [Test]
        public void VidrioApagado_AclaraElNegro_PeroNoLasEsquinasDeAfuera()
        {
            UseFlatImage(Color.black);
            _material.SetFloat(Curvature, 0.1f);
            _material.SetColor(GlassColor, Color.gray);

            Color[] pixels = Draw();

            Assert.Greater(pixels[Height / 2 * Width + Width / 2].g, 0.01f, "El centro del vidrio tiene que verse gris");
            Assert.AreEqual(0f, pixels[0].g, 1e-6f, "Afuera del tubo tiene que ser negro puro");
        }

        [TestCase("_CurvatureOn", CurvatureKeyword)]
        [TestCase("_ScanlinesOn", ScanlinesKeyword)]
        [TestCase("_VignetteOn", VignetteKeyword)]
        [TestCase("_GlowOn", GlowKeyword)]
        [TestCase("_AberrationOn", AberrationKeyword)]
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
            _material.EnableKeyword(VignetteKeyword);
            _material.SetFloat(VignetteIntensity, 0.8f);
            _material.SetFloat(Curvature, 0.1f);
            _material.SetFloat(Brightness, 1.5f);
            _material.SetColor(Tint, Color.green);
            _material.SetColor(GlassColor, Color.white);
        }

        private void TurnScanlinesOn(float intensity, float count)
        {
            _material.EnableKeyword(ScanlinesKeyword);
            _material.SetFloat(ScanlineIntensity, intensity);
            _material.SetFloat(ScanlineCount, count);
            _material.SetFloat(Curvature, 0f);
        }

        /// <param name="radius">En píxeles de la imagen de prueba.</param>
        private void TurnGlowOn(float intensity, float radius)
        {
            _material.EnableKeyword(GlowKeyword);
            _material.SetFloat(GlowIntensity, intensity);
            _material.SetFloat(GlowRadius, radius * ReferencePixels);
            _material.SetFloat(Curvature, 0f);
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

        /// <summary>Cada píxel dibujado tiene que ser el punto de la imagen que dice <see cref="CrtCurvature"/>.</summary>
        private void AssertMatchesMouse(float curvature)
        {
            Color[] pixels = Draw();
            int compared = 0;

            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    float x = (column + 0.5f) / Width * 2f - 1f;
                    float y = (row + 0.5f) / Height * 2f - 1f;
                    CrtCurvature.ToImage(x, y, curvature, out float imageX, out float imageY);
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
