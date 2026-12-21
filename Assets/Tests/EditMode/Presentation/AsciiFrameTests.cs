using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Vibora.Core;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class AsciiFrameTests
    {
        private AsciiPalette _palette = null!;
        private GridModel _grid = null!;
        private GameLoop _loop = null!;

        [SetUp]
        public void SetUp()
        {
            _palette = ScriptableObject.CreateInstance<AsciiPalette>();
            _grid = new GridModel(40, 25);
            var snake = new SnakeModel(_grid, new GridPos(20, 12), Direction.Right, 3);
            _loop = new GameLoop(snake, new NoInput(), new FoodSpawner(_grid, new SystemRandom(1)));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        [Test]
        public void ElTableroReal_DaUnCuadroDe84Por27()
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);

            Assert.AreEqual(84, frame.Canvas.Width);
            Assert.AreEqual(27, frame.Canvas.Height);
        }

        [Test]
        public void ElTextoTieneUnaLineaPorFila()
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);

            frame.Compose(_loop, 0, null, headVisible: true);

            Assert.AreEqual(27, frame.Text.ToString().Split('\n').Length);
        }

        // 📖 Es la versión automática de "0 B en el marcador BuildFrame" del profiler:
        //    Compose es exactamente lo que mide ese marcador.
        [TestCase(MenuScreen.None)]
        [TestCase(MenuScreen.Main)]
        [TestCase(MenuScreen.Pause)]
        [TestCase(MenuScreen.Options)]
        [TestCase(MenuScreen.ConfirmRestart)]
        [TestCase(MenuScreen.ConfirmQuitToMenu)]
        public void Compose_NoAlocaMemoria(MenuScreen screen)
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);
            frame.Board.TriggerRay(_loop.SnakeHead);
            IMenuView? menu = screen == MenuScreen.None ? null : new StubMenuView(screen) { VolumeLevel = 7 };

            // Una pasada de calentamiento: la primera llamada puede armar caches de Unity.
            frame.Compose(_loop, 12345, menu, headVisible: true);

            Assert.That(() => frame.Compose(_loop, 12345, menu, headVisible: true), Is.Not.AllocatingGCMemory());
        }

        // ---------------- marcador de depuración del puntero ----------------

        [Test]
        public void ElMarcador_VaEncimaDeTodoEnSuCelda()
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);

            Assert.IsTrue(frame.SetMarker(12, 40));
            frame.Compose(_loop, 0, new StubMenuView(MenuScreen.Pause), headVisible: true);

            Assert.AreEqual(AsciiFrame.MarkerGlyph, frame.Canvas.GlyphAt(40, 12), "encima del panel de la pausa");
            Assert.AreEqual(CellKind.Hud, frame.Canvas.KindAt(40, 12));
        }

        [Test]
        public void ElMarcador_SoloAvisaCuandoCambia()
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);

            Assert.IsTrue(frame.SetMarker(3, 4));
            Assert.IsFalse(frame.SetMarker(3, 4), "misma celda: no hay que redibujar");
            Assert.IsTrue(frame.SetMarker(-1, -1));
            Assert.IsFalse(frame.SetMarker(-1, 7), "cualquier negativo es 'sin marcador'");
        }

        [Test]
        public void SinMarcador_NoHayNingunMas()
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);
            frame.SetMarker(5, 5);
            frame.SetMarker(-1, -1);

            frame.Compose(_loop, 0, null, headVisible: true);

            StringAssert.DoesNotContain(AsciiFrame.MarkerGlyph.ToString(), frame.Text.ToString());
        }

        [Test]
        public void ElMarcadorFueraDelCuadro_NoRompeNada()
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);
            frame.SetMarker(500, 500);

            Assert.DoesNotThrow(() => frame.Compose(_loop, 0, null, headVisible: true));
        }

        [Test]
        public void SinTableroOSinPaleta_Lanza()
        {
            Assert.Throws<System.ArgumentNullException>(() => new AsciiFrame(null!, _palette, true));
            Assert.Throws<System.ArgumentNullException>(() => new AsciiFrame(_grid, null!, true));
        }

        private sealed class NoInput : IInputReader
        {
            public bool TryConsumeDirection(out Direction direction)
            {
                direction = default;
                return false;
            }

            public void Clear() { }
        }
    }
}
