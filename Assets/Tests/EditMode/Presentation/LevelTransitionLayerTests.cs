using System.Text;
using NUnit.Framework;
using UnityEngine;
using Vibora.Core;
using Object = UnityEngine.Object;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// Las transiciones dibujadas en el cuadro de 96×27 (tarea 16 de docs/specs/sistema-de-niveles.md),
    /// con un nivel de 14×9 centrado: su celda (x, y) cae en la celda (17 + x, 9 + y) del cuadro,
    /// o sea en la columna 34 + 2x y la fila 9 + y.
    /// </summary>
    [TestFixture]
    public sealed class LevelTransitionLayerTests
    {
        private const int Columns = 96;
        private const int Rows = 27;

        private static readonly HudInfo Hud = new HudInfo(1, 8, "EL PATIO", 1, false);

        private AsciiPalette _palette = null!;
        private GridModel _level = null!;
        private AsciiFrame _frame = null!;

        [SetUp]
        public void SetUp()
        {
            _palette = ScriptableObject.CreateInstance<AsciiPalette>();
            _level = new GridModel(14, 9);
            _frame = new AsciiFrame(Columns, Rows, _palette, drawBorder: true);
            _frame.Board.SetLevel(_level);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        /// <summary>Los valores iniciales del MenuConfig a ritmo 100, como en LevelTransitionTests.</summary>
        private static MenuTimings SpecTimings() => new MenuTimings
        {
            LevelCompleteFreeze = 0.2f,
            WaveSegment = 0.04f,
            WaveMax = 0.6f,
            LevelSweep = 0.4f,
            HeadAppearBlinks = 2,
            HeadAppearBlink = 0.08f,
            FinaleRippleCell = 0.015f,
            PauseClose = 0.1f,
            RevealFlash = 0.06f,
            FloorSweepThickness = 2,
        };

        private static LevelTransition Transition() => new LevelTransition(SpecTimings(), Columns / 2, Rows);

        /// <summary>Una víbora de 3 mirando a la derecha con la cabeza en (5, 4), recién ganada.</summary>
        private StubBoard WonBoard() => new StubBoard(_level)
        {
            Body = new[] { new GridPos(5, 4), new GridPos(4, 4), new GridPos(3, 4) },
            SnakeHead = new GridPos(5, 4),
            Score = 3,
            FoodTarget = 3,
            IsOver = true,
            IsWon = true,
        };

        /// <summary>La misma víbora al empezar el nivel, con la primera manzana en (2, 4).</summary>
        private StubBoard NewBoard() => new StubBoard(_level)
        {
            Body = new[] { new GridPos(5, 4), new GridPos(4, 4), new GridPos(3, 4) },
            SnakeHead = new GridPos(5, 4),
            HasFood = true,
            Food = new GridPos(2, 4),
            FoodTarget = 3,
        };

        private static void AdvanceTo(LevelTransition transition, float time)
        {
            float done = 0f;

            while (done + 0.01f <= time)
            {
                transition.Advance(0.01f);
                done += 0.01f;
            }

            transition.Advance(time - done);
        }

        private char GlyphAt(GridPos cell) => _frame.Canvas.GlyphAt(34 + cell.X * 2, 9 + cell.Y);

        private CellKind KindAt(GridPos cell) => _frame.Canvas.KindAt(34 + cell.X * 2, 9 + cell.Y);

        /// <summary>Celda del cuadro entero (no del nivel), en celdas de 2 caracteres.</summary>
        private char FrameGlyph(int x, int y) => _frame.Canvas.GlyphAt(x * 2, y);

        private CellKind FrameKind(int x, int y) => _frame.Canvas.KindAt(x * 2, y);

        // ---------------- celebración ----------------

        [Test]
        public void Celebracion_AntesDeLaOla_LaViboraSeVeViva()
        {
            LevelTransition transition = Transition();
            StubBoard board = WonBoard();
            transition.StartCelebrate(3);

            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual('@', GlyphAt(new GridPos(5, 4)));
            Assert.AreEqual(CellKind.SnakeHead, KindAt(new GridPos(5, 4)));
            Assert.AreEqual('o', GlyphAt(new GridPos(4, 4)), "no la 'x' de la víbora muerta");
            Assert.AreEqual(CellKind.SnakeBody, KindAt(new GridPos(4, 4)));
        }

        [Test]
        public void SinTransicion_LaViboraGanadaSigueComoAntes()
        {
            // 📖 El golden fija este dibujo: sin transición, BoardLayer no cambió.
            _frame.Compose(WonBoard(), Hud, null, headVisible: true);

            Assert.AreEqual(CellKind.SnakeDead, KindAt(new GridPos(4, 4)));
        }

        [Test]
        public void Celebracion_LaOlaPintaMagentaYDejaVerdeClaro()
        {
            LevelTransition transition = Transition();
            StubBoard board = WonBoard();
            transition.StartCelebrate(3);

            // 📖 3 segmentos en 120 ms. A los 280 ms (80 de ola) el frente está en el 4: la
            //    cabeza y el primero del cuerpo ya pasaron, la cola destella.
            AdvanceTo(transition, 0.281f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual('@', GlyphAt(new GridPos(5, 4)));
            Assert.AreEqual(CellKind.SnakeHead, KindAt(new GridPos(5, 4)));
            Assert.AreEqual('o', GlyphAt(new GridPos(4, 4)));
            Assert.AreEqual(CellKind.SnakeHead, KindAt(new GridPos(4, 4)), "el cuerpo queda verde claro: el color de la cabeza");
            Assert.AreEqual('o', GlyphAt(new GridPos(3, 4)));
            Assert.AreEqual(CellKind.Ray, KindAt(new GridPos(3, 4)), "magenta: el color del rayo");
        }

        [Test]
        public void Celebracion_ElContadorDelHudDestellaYDespuesVuelveAlAmarillo()
        {
            LevelTransition transition = Transition();
            StubBoard board = WonBoard();
            transition.StartCelebrate(3);

            AdvanceTo(transition, 0.041f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            int counter = _frame.Board.HudCounterColumn;
            Assert.AreEqual('3', _frame.Canvas.GlyphAt(counter, 0));
            Assert.AreEqual(CellKind.Ray, _frame.Canvas.KindAt(counter, 0), "el 3 de 3/3");
            Assert.AreEqual(CellKind.Ray, _frame.Canvas.KindAt(_frame.Board.HudCounterEnd - 1, 0), "el 3 del objetivo");
            Assert.AreEqual(CellKind.Hud, _frame.Canvas.KindAt(counter - 2, 0), "el resto del HUD no destella");

            AdvanceTo(transition, 0.04f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual(CellKind.Hud, _frame.Canvas.KindAt(counter, 0), "el destello dura 60 ms");
        }

        [Test]
        public void Celebracion_Terminada_LaViboraQuedaVerdeClara()
        {
            LevelTransition transition = Transition();
            StubBoard board = WonBoard();
            transition.StartCelebrate(3);
            transition.Skip();
            Assert.AreEqual(LevelTransitionChange.OpenPanel, transition.Advance(0f));

            // 📖 Con el cartel abierto se dibuja igual, debajo del panel: lo que no tapa se ve verde claro.
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            for (int segment = 0; segment < 3; segment++)
                Assert.AreEqual(CellKind.SnakeHead, KindAt(board.Body[segment]), $"segmento {segment}");
        }

        // ---------------- final ----------------

        [Test]
        public void ElPisoMasLejano_SeMideEnFilasYColumnas()
        {
            Assert.AreEqual(21, LevelTransitionLayer.FarthestFloorDistance(_level, new GridPos(0, 0)), "13 + 8");
            Assert.AreEqual(12, LevelTransitionLayer.FarthestFloorDistance(_level, new GridPos(5, 4)), "hasta (13, 8): 8 + 4");
        }

        [Test]
        public void ElPisoMasLejano_NoCuentaLoQueNoSePisa()
        {
            // Una L: solo la columna 0 y la fila de abajo se pisan.
            var walkable = new bool[5 * 5];
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 5; x++)
                    walkable[y * 5 + x] = x == 0 || y == 4;

            Assert.AreEqual(4, LevelTransitionLayer.FarthestFloorDistance(new GridModel(5, 5, walkable), new GridPos(0, 4)),
                "(4, 0) estaría a 8, pero no es piso");
        }

        [Test]
        public void Final_LaOndaPintaDeMagentaElPisoQueAlcanzo()
        {
            LevelTransition transition = Transition();
            StubBoard board = WonBoard();
            transition.StartFinale(3, LevelTransitionLayer.FarthestFloorDistance(_level, board.SnakeHead));

            AdvanceTo(transition, 0.281f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            int flashing = 0;

            for (int i = 0; i < _level.WalkableCount; i++)
            {
                GridPos cell = _level.WalkableAt(i);
                if (board.SnakeOccupies(cell))
                    continue;

                int distance = System.Math.Abs(cell.X - 5) + System.Math.Abs(cell.Y - 4);
                bool expected = transition.RippleFlashesAt(distance);
                flashing += expected ? 1 : 0;

                Assert.AreEqual('.', GlyphAt(cell), $"({cell.X}, {cell.Y}) sigue siendo piso");
                Assert.AreEqual(expected ? CellKind.Ray : CellKind.Empty, KindAt(cell), $"({cell.X}, {cell.Y}) a {distance}");
            }

            Assert.Greater(flashing, 0, "a los 280 ms la onda ya salió");
        }

        // ---------------- barrido ----------------

        /// <summary>Empieza un barrido desde el menú principal: lo de antes es su fondo (marco y piso).</summary>
        private LevelTransition SweepFromMainMenu(StubBoard board)
        {
            LevelTransition transition = Transition();
            _frame.CaptureSweepBackground(board, Hud, new StubMenuView(MenuScreen.Main), transition);
            transition.StartSweep();
            return transition;
        }

        [Test]
        public void Barrido_LaFotoDelMenuPrincipal_EsSuFondo()
        {
            SweepFromMainMenu(NewBoard());
            AsciiCanvas old = _frame.Transition.Old;

            Assert.AreEqual('#', old.GlyphAt(0, 0), "el marco del cuadro");
            Assert.AreEqual('.', old.GlyphAt(4, 13), "piso donde el nivel tendría negro");
        }

        [Test]
        public void Barrido_MientrasSeCierraElPanel_SeVeLoDeAntesConElPanel()
        {
            StubBoard board = NewBoard();
            LevelTransition transition = SweepFromMainMenu(board);

            AdvanceTo(transition, 0.041f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual(LevelTransitionStage.PanelClose, transition.Stage);
            Assert.AreEqual('.', FrameGlyph(2, 13), "el piso del menú, no el negro alrededor del nivel");
            Assert.AreEqual('#', FrameGlyph(0, 0));

            int differences = 0;
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                    differences += _frame.Canvas.GlyphAt(column, row) != _frame.Transition.Old.GlyphAt(column, row) ? 1 : 0;

            Assert.Greater(differences, 0, "encima está el panel cerrándose");
        }

        [Test]
        public void Barrido_DelanteLoViejoYDetrasElNivelNuevo()
        {
            StubBoard board = NewBoard();
            LevelTransition transition = SweepFromMainMenu(board);

            // 📖 A los 320 ms el frente ocupa las diagonales 40 y 41 (LevelTransitionTests).
            AdvanceTo(transition, 0.321f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual(' ', FrameGlyph(0, 13), "detrás: el negro alrededor del nivel nuevo");
            Assert.AreEqual('#', FrameGlyph(16, 13), "detrás: el contorno del nivel nuevo");
            Assert.AreEqual('.', FrameGlyph(40, 0));
            Assert.AreEqual(CellKind.Ray, FrameKind(40, 0), "el frente: piso magenta");
            Assert.AreEqual(CellKind.Ray, _frame.Canvas.KindAt(81, 0), "con su relleno del mismo color");
            Assert.AreEqual('#', FrameGlyph(47, 26), "delante: el marco del menú");
            Assert.AreEqual('.', FrameGlyph(46, 25), "delante: el piso del menú");
        }

        [Test]
        public void Barrido_LaViboraYLaManzanaNoEstanHastaQueTermina()
        {
            StubBoard board = NewBoard();
            LevelTransition transition = SweepFromMainMenu(board);

            AdvanceTo(transition, 0.321f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual('.', GlyphAt(new GridPos(5, 4)), "sin cabeza");
            Assert.AreEqual('.', GlyphAt(new GridPos(4, 4)), "sin cuerpo");
            Assert.AreEqual('.', GlyphAt(new GridPos(2, 4)), "sin manzana");
            Assert.AreEqual(CellKind.Empty, KindAt(new GridPos(2, 4)));
        }

        [Test]
        public void Barrido_LaCabezaParpadeaSola()
        {
            StubBoard board = NewBoard();
            LevelTransition transition = SweepFromMainMenu(board);

            AdvanceTo(transition, 0.521f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual('@', GlyphAt(new GridPos(5, 4)));
            Assert.AreEqual('.', GlyphAt(new GridPos(4, 4)), "el cuerpo todavía no");

            AdvanceTo(transition, 0.04f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual('.', GlyphAt(new GridPos(5, 4)), "apagada");
        }

        [Test]
        public void Barrido_AlFinal_ApareceElCuerpoYDestellaLaManzana()
        {
            StubBoard board = NewBoard();
            LevelTransition transition = SweepFromMainMenu(board);

            AdvanceTo(transition, 0.681f);
            _frame.Compose(board, Hud, null, headVisible: true, transition);

            Assert.AreEqual('@', GlyphAt(new GridPos(5, 4)));
            Assert.AreEqual('o', GlyphAt(new GridPos(4, 4)));
            Assert.AreEqual(_palette.GlyphOf(CellKind.Food), GlyphAt(new GridPos(2, 4)));
            Assert.AreEqual(CellKind.Ray, KindAt(new GridPos(2, 4)), "la manzana destella magenta");
        }

        [Test]
        public void Barrido_Terminado_ElCuadroEsElDeSiempre()
        {
            StubBoard board = NewBoard();
            LevelTransition transition = SweepFromMainMenu(board);
            transition.Skip();
            transition.Advance(0f);
            Assert.AreEqual(LevelTransitionChange.Done, transition.Advance(0f));

            _frame.Compose(board, Hud, null, headVisible: true, transition);
            string withTransition = _frame.Text.ToString();

            _frame.Compose(board, Hud, null, headVisible: true);

            Assert.AreEqual(_frame.Text.ToString(), withTransition);
        }

        [Test]
        public void ElMenuPrincipal_NoDibujaLaCelebracionAunqueHayaQuedado()
        {
            LevelTransition transition = Transition();
            transition.StartCelebrate(3);
            transition.Skip();
            transition.Advance(0f);

            _frame.Compose(WonBoard(), Hud, new StubMenuView(MenuScreen.Main), headVisible: true, transition);
            string withTransition = _frame.Text.ToString();

            _frame.Compose(WonBoard(), Hud, new StubMenuView(MenuScreen.Main), headVisible: true);

            Assert.AreEqual(_frame.Text.ToString(), withTransition, "sin partida detrás no hay víbora que festejar");
        }

        // ---------------- el cuadro ----------------

        [Test]
        public void CopiarUnCuadro_CopiaGlifosYColores()
        {
            var source = new AsciiCanvas(4, 2);
            source.Put(3, 1, '@', CellKind.SnakeHead);
            var copy = new AsciiCanvas(4, 2);

            copy.CopyFrom(source);

            Assert.AreEqual('@', copy.GlyphAt(3, 1));
            Assert.AreEqual(CellKind.SnakeHead, copy.KindAt(3, 1));
        }

        [Test]
        public void CopiarUnCuadroDeOtroTamano_Explota()
        {
            var copy = new AsciiCanvas(4, 2);

            Assert.Throws<System.ArgumentException>(() => copy.CopyFrom(new AsciiCanvas(4, 3)));
        }

        [Test]
        public void ElHudDeNivel_DiceDondeQuedoElContador()
        {
            _frame.Compose(NewBoard(), Hud, null, headVisible: true);

            var counter = new StringBuilder();
            for (int column = _frame.Board.HudCounterColumn; column < _frame.Board.HudCounterEnd; column++)
                counter.Append(_frame.Canvas.GlyphAt(column, 0));

            Assert.AreEqual("0/3", counter.ToString());
        }

        [Test]
        public void ElHudClasico_NoTieneContador()
        {
            _frame.Compose(NewBoard(), HudInfo.Classic(5), null, headVisible: true);

            Assert.AreEqual(-1, _frame.Board.HudCounterColumn);
        }
    }
}
