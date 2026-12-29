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
        // 📖 El HUD de nivel, el que usa el juego (el clásico es solo del golden).
        private static readonly HudInfo Hud = new HudInfo(3, 8, "LA DONA", 4, false);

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

            frame.Compose(_loop, Hud,null, headVisible: true);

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
        [TestCase(MenuScreen.LevelComplete)]
        [TestCase(MenuScreen.CampaignComplete)]
        [TestCase(MenuScreen.PlayChoice)]
        public void Compose_NoAlocaMemoria(MenuScreen screen)
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);
            frame.Board.TriggerRay(_loop.SnakeHead);
            IMenuView? menu = screen == MenuScreen.None ? null : new StubMenuView(screen) { VolumeLevel = 7 };

            // Una pasada de calentamiento: la primera llamada puede armar caches de Unity.
            frame.Compose(_loop, Hud,menu, headVisible: true);

            Assert.That(() => frame.Compose(_loop, Hud,menu, headVisible: true), Is.Not.AllocatingGCMemory());
        }

        // 📖 Criterio 13 de la spec de niveles (la parte del nivel; el barrido llega en la tarea 16).
        [TestCase(MenuScreen.None)]
        [TestCase(MenuScreen.Pause)]
        [TestCase(MenuScreen.LevelComplete)]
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

            frame.Compose(loop, Hud,menu, headVisible: true);

            Assert.That(() => frame.Compose(loop, Hud,menu, headVisible: true), Is.Not.AllocatingGCMemory());
        }

        // 📖 Criterio 13 de la spec de niveles, la parte del barrido (tarea 16), más la celebración
        //    y el final: cada cuadro de la transición, sin memoria nueva.
        [TestCase(LevelTransitionKind.Sweep, 0.321f)]
        [TestCase(LevelTransitionKind.Sweep, 0.041f)]
        [TestCase(LevelTransitionKind.Celebrate, 0.281f)]
        [TestCase(LevelTransitionKind.Finale, 0.401f)]
        public void Compose_DuranteUnaTransicionConUnNivelEnL_NoAlocaMemoria(LevelTransitionKind kind, float time)
        {
            var walkable = new bool[20 * 12];
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 20; x++)
                    walkable[(y * 20) + x] = x < 4 || y >= 8;

            var level = new GridModel(20, 12, walkable);
            var snake = new SnakeModel(level, new GridPos(10, 10), Direction.Right, 3);
            var loop = new GameLoop(snake, new NoInput(), new FoodSpawner(level, new SystemRandom(1)), 5);

            var frame = new AsciiFrame(96, 27, _palette, drawBorder: true);
            frame.Board.SetLevel(level);

            var transition = new LevelTransition(new MenuTimings
            {
                LevelCompleteFreeze = 0.2f, WaveSegment = 0.04f, WaveMax = 0.6f, LevelSweep = 0.4f,
                HeadAppearBlinks = 2, HeadAppearBlink = 0.08f, FinaleRippleCell = 0.015f,
                PauseClose = 0.1f, RevealFlash = 0.06f, FloorSweepThickness = 2,
            }, 48, 27);

            if (kind == LevelTransitionKind.Sweep)
            {
                frame.CaptureSweepBackground(loop, Hud, new StubMenuView(MenuScreen.LevelComplete), transition);
                transition.StartSweep();
            }
            else if (kind == LevelTransitionKind.Finale)
                transition.StartFinale(3, LevelTransitionLayer.FarthestFloorDistance(level, loop.SnakeHead));
            else
                transition.StartCelebrate(3);

            for (float done = 0f; done < time; done += 0.01f)
                transition.Advance(0.01f);

            frame.Compose(loop, Hud, null, headVisible: true, transition);

            Assert.That(() => frame.Compose(loop, Hud, null, headVisible: true, transition), Is.Not.AllocatingGCMemory());
        }

        // 📖 Criterio 12 de docs/specs/recoleccion-de-manzanas.md: con todos los efectos a la vez.
        [TestCase(MenuScreen.None)]
        [TestCase(MenuScreen.Pause)]
        public void Compose_ConLosEfectosDeComerEnUnNivelEnL_NoAlocaMemoria(MenuScreen screen)
        {
            var walkable = new bool[20 * 12];
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 20; x++)
                    walkable[(y * 20) + x] = x < 4 || y >= 8;

            var level = new GridModel(20, 12, walkable);
            var snake = new SnakeModel(level, new GridPos(10, 10), Direction.Right, 8);
            var loop = new GameLoop(snake, new NoInput(), new FoodSpawner(level, new SystemRandom(1)), 5);

            var frame = new AsciiFrame(96, 27, _palette, drawBorder: true);
            frame.Board.SetLevel(level);
            IMenuView? menu = screen == MenuScreen.None ? null : new StubMenuView(screen);

            var eat = new EatEffect(EatEffectTests.Everything());
            for (int meal = 0; meal < 5; meal++)
            {
                eat.Advance(0.04f);
                eat.Trigger(new GridPos(8 + meal, 9), loop.SnakeLength);
            }

            eat.Advance(0.04f);
            frame.Compose(loop, Hud, menu, headVisible: true, eat: eat);

            Assert.That(() => frame.Compose(loop, Hud, menu, headVisible: true, eat: eat), Is.Not.AllocatingGCMemory());
        }

        // 📖 Tarea 6 de la spec de niveles: el cuadro del juego es fijo y el nivel más grande lo llena.
        [Test]
        public void ElCuadroDelJuego_Mide96x27YElNivelMasGrandeLoLlena()
        {
            Assert.AreEqual((96, 27), (AsciiFrame.GameColumns, AsciiFrame.GameRows));
            Assert.AreEqual((46, 25), (AsciiFrame.MaxLevelWidth, AsciiFrame.MaxLevelHeight));

            var biggest = new GridModel(AsciiFrame.MaxLevelWidth, AsciiFrame.MaxLevelHeight);
            Assert.AreEqual(AsciiFrame.GameColumns, BoardLayer.ColumnsFor(biggest, drawBorder: true));
            Assert.AreEqual(AsciiFrame.GameRows, BoardLayer.RowsFor(biggest, drawBorder: true));
        }

        // 📖 El juego hasta la tarea 8: cuadro fijo y el tablero de 46×25. Tiene que dar el mismo
        //    texto que el cuadro justo de antes (el atajo por grilla).
        [Test]
        public void ElCuadroFijoConElTableroQueLoLlena_DaElMismoTextoQueElCuadroJusto()
        {
            var grid = new GridModel(46, 25);
            var snake = new SnakeModel(grid, new GridPos(23, 12), Direction.Right, 3);
            var loop = new GameLoop(snake, new NoInput(), new FoodSpawner(grid, new SystemRandom(3)));

            var fitted = new AsciiFrame(grid, _palette, drawBorder: true);
            var fixedFrame = new AsciiFrame(AsciiFrame.GameColumns, AsciiFrame.GameRows, _palette, drawBorder: true);
            fixedFrame.Board.SetLevel(grid);

            foreach (IMenuView? menu in new IMenuView?[] { null, new StubMenuView(MenuScreen.Main), new StubMenuView(MenuScreen.Pause) })
            {
                fitted.Compose(loop, Hud,menu, headVisible: true);
                fixedFrame.Compose(loop, Hud,menu, headVisible: true);

                Assert.AreEqual(fitted.Text.ToString(), fixedFrame.Text.ToString(), $"menú {menu?.Screen.ToString() ?? "ninguno"}");
            }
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
            frame.Compose(_loop, Hud,new StubMenuView(MenuScreen.Pause), headVisible: true);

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

            frame.Compose(_loop, Hud,null, headVisible: true);

            StringAssert.DoesNotContain(AsciiFrame.MarkerGlyph.ToString(), frame.Text.ToString());
        }

        [Test]
        public void ElMarcadorFueraDelCuadro_NoRompeNada()
        {
            var frame = new AsciiFrame(_grid, _palette, drawBorder: true);
            frame.SetMarker(500, 500);

            Assert.DoesNotThrow(() => frame.Compose(_loop, Hud,null, headVisible: true));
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
