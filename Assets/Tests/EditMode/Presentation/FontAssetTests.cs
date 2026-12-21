using NUnit.Framework;
using TMPro;
using UnityEditor;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// La fuente del juego tiene que traer ASCII y Latin-1 (tarea 9 de la spec de menús):
    /// los menús escriben MENÚ, SÍ, RÉCORD y ¿ABANDONAR LA PARTIDA?.
    /// </summary>
    /// <remarks>
    /// 📖 Un carácter que falta en el atlas no da error: TMP lo dibuja como un cuadradito.
    /// Si alguien regenera la fuente con el rango viejo (32-126), este test lo avisa antes
    /// de que se vea en pantalla.
    /// </remarks>
    [TestFixture]
    public sealed class FontAssetTests
    {
        private const string FontPath = "Assets/Fonts/CASCADIAMONO SDF.asset";

        private static TMP_FontAsset LoadFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Assert.IsNotNull(font, "No está la fuente en " + FontPath);
            return font;
        }

        [TestCase(32, 126)]
        [TestCase(160, 255)]
        public void LaFuenteTraeElRangoCompleto(int first, int last)
        {
            TMP_FontAsset font = LoadFont();

            for (int code = first; code <= last; code++)
                Assert.IsTrue(font.characterLookupTable.ContainsKey((uint)code), $"Falta U+{code:X4} '{(char)code}'");
        }

        [Test]
        public void LosCaracteresDeLosMenusEstan()
        {
            TMP_FontAsset font = LoadFont();

            foreach (char c in "ÁÉÍÓÚÑ¿¡áéíóúñ")
                Assert.IsTrue(font.characterLookupTable.ContainsKey(c), $"Falta '{c}'");
        }

        // 📖 FitFontSize calcula el tamaño con estas dos medidas. Si cambian, el tablero
        //    entra distinto en la pantalla aunque el texto sea el mismo.
        [Test]
        public void LasMedidasQueUsaElRenderer_NoCambiaron()
        {
            TMP_FontAsset font = LoadFont();

            Assert.AreEqual(69f, font.faceInfo.pointSize, 1e-3f);
            Assert.AreEqual(80.18555f, font.faceInfo.lineHeight, 1e-3f);
            Assert.IsTrue(font.characterLookupTable.TryGetValue('#', out TMP_Character hash));
            Assert.AreEqual(40.4375f, hash.glyph.metrics.horizontalAdvance, 1e-3f);
        }
    }
}
