using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class AsciiPaletteTests
    {
        private const string PalettePath = "Assets/Settings/AsciiPalette.asset";
        private const string FontPath = "Assets/Fonts/CASCADIAMONO SDF.asset";

        private AsciiPalette _palette = null!;

        [SetUp]
        public void SetUp() => _palette = ScriptableObject.CreateInstance<AsciiPalette>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        [Test]
        public void KindCount_SaleDelEnum()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(CellKind)).Length, AsciiPalette.KindCount);
            Assert.AreEqual(19, AsciiPalette.KindCount);
        }

        [Test]
        public void CadaTipo_TieneUnColor()
        {
            for (int kind = 0; kind < AsciiPalette.KindCount; kind++)
                StringAssert.StartsWith("#", _palette.HexOf((CellKind)kind), ((CellKind)kind).ToString());
        }

        // 📖 El piso por defecto no es blanco: si MenuText cayera en el "_ => _empty" del
        //    switch por olvido, este test lo nota.
        [Test]
        public void MenuText_EsBlancoPorDefecto()
        {
            Assert.AreEqual("#FFFFFF", _palette.HexOf(CellKind.MenuText));
        }

        // 📖 Un tipo que faltara en el switch caería en el piso ('.'): el glifo lo delata.
        [TestCase(CellKind.EatRingNear, 'o')]
        [TestCase(CellKind.EatRingMid, '°')]
        [TestCase(CellKind.EatRingFar, '·')]
        [TestCase(CellKind.FoodRingNear, 'o')]
        [TestCase(CellKind.FoodRingMid, '°')]
        [TestCase(CellKind.FoodRingFar, '·')]
        [TestCase(CellKind.EatDigest, 'O')]
        [TestCase(CellKind.EatHead, '@')]
        [TestCase(CellKind.FoodSeed, '·')]
        [TestCase(CellKind.FoodSprout, '+')]
        public void LosEfectosDeComer_TienenSuGlifo(CellKind kind, char glyph)
        {
            Assert.AreEqual(glyph, _palette.GlyphOf(kind));
        }

        [Test]
        public void ElUltimoTonoDeCadaDegrade_EsElColorDelEfecto()
        {
            Assert.AreEqual(_palette.HexOf(CellKind.EatRingNear), _palette.HexOf(AsciiPalette.Shade(ColorRamp.EatRing, 1f)));
            Assert.AreEqual(_palette.HexOf(CellKind.Food), _palette.HexOf(AsciiPalette.Shade(ColorRamp.BiteWhole, 1f)));
            Assert.AreEqual(_palette.HexOf(CellKind.EatDigest), _palette.HexOf(AsciiPalette.Shade(ColorRamp.BiteDigested, 1f)));
            Assert.AreEqual(_palette.HexOf(CellKind.EatHead), _palette.HexOf(AsciiPalette.Shade(ColorRamp.EatHead, 1f)));
            Assert.AreEqual(_palette.HexOf(CellKind.Food), _palette.HexOf(AsciiPalette.Shade(ColorRamp.Counter, 1f)));
            Assert.AreEqual(_palette.HexOf(CellKind.Hud), _palette.HexOf(AsciiPalette.Shade(ColorRamp.NewFood, 1f)));
        }

        [TestCase(ColorRamp.EatRing, CellKind.EatRingFar, CellKind.EatRingMid, CellKind.EatRingNear)]
        [TestCase(ColorRamp.FoodRing, CellKind.FoodRingFar, CellKind.FoodRingMid, CellKind.FoodRingNear)]
        public void ElDegradeDeCadaAnillo_PasaPorSusTresColores(ColorRamp ramp, CellKind far, CellKind mid, CellKind near)
        {
            // 📖 Apenas por debajo de cada tercio: justo en el borde, el redondeo puede dar el tono siguiente.
            Assert.AreEqual(_palette.HexOf(far), _palette.HexOf(AsciiPalette.Shade(ramp, 0.33f)));
            Assert.AreEqual(_palette.HexOf(mid), _palette.HexOf(AsciiPalette.Shade(ramp, 0.66f)));
            Assert.AreEqual(_palette.HexOf(near), _palette.HexOf(AsciiPalette.Shade(ramp, 1f)));
        }

        // 📖 Los tonos van después de los tipos con nombre: uno fuera de rango pintaría otra cosa.
        [Test]
        public void LosTonos_NoPisanLosTiposNiSeSalenDeLaTabla()
        {
            foreach (ColorRamp ramp in System.Enum.GetValues(typeof(ColorRamp)))
            {
                foreach (float amount in new[] { -1f, 0f, 0.001f, 0.5f, 1f, 2f })
                    Assert.That((int)AsciiPalette.Shade(ramp, amount), Is.InRange(AsciiPalette.KindCount, AsciiPalette.ColorCount - 1), $"{ramp} {amount}");
            }
        }

        // 📖 Con el asset del juego y no con los valores por defecto: es el que se ve, y el
        //    que se edita en el Inspector.
        [Test]
        public void LosGlifosDelJuego_EstanEnLaFuente()
        {
            var palette = AssetDatabase.LoadAssetAtPath<AsciiPalette>(PalettePath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Assert.IsNotNull(palette, $"No se encontró {PalettePath}");
            Assert.IsNotNull(font, $"No se encontró {FontPath}");

            for (int kind = 0; kind < AsciiPalette.KindCount; kind++)
            {
                char glyph = palette.GlyphOf((CellKind)kind);
                Assert.IsTrue(font.characterLookupTable.ContainsKey(glyph), $"{(CellKind)kind}: falta '{glyph}' en la fuente");
            }
        }
    }
}
