using NUnit.Framework;
using UnityEngine;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class AsciiPaletteTests
    {
        private AsciiPalette _palette = null!;

        [SetUp]
        public void SetUp() => _palette = ScriptableObject.CreateInstance<AsciiPalette>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        [Test]
        public void KindCount_SaleDelEnum()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(CellKind)).Length, AsciiPalette.KindCount);
            Assert.AreEqual(9, AsciiPalette.KindCount);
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
    }
}
