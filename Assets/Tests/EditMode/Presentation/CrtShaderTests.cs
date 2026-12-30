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

        private static readonly int CrtOn = Shader.PropertyToID("_CrtOn");
        private static readonly int Intensity = Shader.PropertyToID("_Intensity");
        private static readonly int Curvature = Shader.PropertyToID("_Curvature");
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
            _material.SetColor(GlassColor, Color.black);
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
            _material.SetFloat(CrtOn, 0f);
            _material.SetColor(GlassColor, Color.white);

            Color[] expected = _source.GetPixels();
            Color[] actual = Draw();

            for (int i = 0; i < expected.Length; i++)
            {
                // 📖 El mensaje se arma solo si falla: con 57.600 píxeles, armarlo siempre tardaba segundos.
                if (expected[i] != actual[i])
                    Assert.Fail($"El píxel ({i % Width}, {i / Width}) cambió: era {expected[i]} y salió {actual[i]}");
            }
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
            UnityEngine.Object.DestroyImmediate(_source);
            _source = Filled(Color.black);
            _material.SetFloat(Curvature, 0.1f);
            _material.SetColor(GlassColor, Color.gray);

            Color[] pixels = Draw();

            Assert.Greater(pixels[Height / 2 * Width + Width / 2].g, 0.01f, "El centro del vidrio tiene que verse gris");
            Assert.AreEqual(0f, pixels[0].g, 1e-6f, "Afuera del tubo tiene que ser negro puro");
        }

        [Test]
        public void MaterialDelJuego_CadaCasillaPrendeSuKeyword()
        {
            // 📖 En el Inspector la casilla cambia las dos cosas juntas. Por código se puede olvidar
            //    una, y el efecto figura prendido pero no se ve.
            var asset = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            Assert.AreEqual(asset.GetFloat("_CurvatureOn") > 0.5f, asset.IsKeywordEnabled("_CURVATURE_ON"), "La casilla de la curvatura no coincide con su keyword");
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
