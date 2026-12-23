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

        // 📖 Criterio 13 de la spec de niveles (la parte del nivel; el barrido llega en la tarea 16).
        [TestCase(MenuScreen.None)]
        [TestCase(MenuScreen.Pause)]
        public void Compose_ConUnNivelEnLCentrado_NoAlocaMemoria(MenuScreen screen)
        {
            // Una L de 20×12: el palo de 4 de ancho a la izquierda y el pie de 4 de alto abajo.
            var walkable = new bool[20 * 12];
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 20; x++)
                    walkable[(y * 20) + x] = x < 4 || y >= 8;

            var level = new GridModel(20, 12, walkable);
            var snake = new SnakeModel(level, new GridPos(10, 10), Direction.Right, 3);
            var loop = new GameLoop(snake, new NoInput(), new FoodSpawner(level, new SystemRandom(1)), 5);

            var frame = new AsciiFrame(96, 27, _palette, drawBorder: true);
            frame.Board.SetLevel(level);
            frame.Board.TriggerRay(loop.SnakeHead);
            IMenuView? menu = screen == MenuScreen.None ? null : new StubMenuView(screen);

            frame.Compose(loop, 0, menu, headVisible: true);

            Assert.That(() => frame.Compose(loop, 0, menu, headVisible: true), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void PorTamano_ElCuadroMideLoPedido()
        {
            var frame = new AsciiFrame(96, 27, _palette, drawBorder: true);

            Assert.AreEqual((96, 27), (frame.Canvas.Width, frame.Canvas.Height));
            Assert.IsNull(frame.Board.Level, "el nivel se elige después");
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
