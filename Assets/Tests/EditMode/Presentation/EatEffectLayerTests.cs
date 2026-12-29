using System;
using NUnit.Framework;
using UnityEngine;
using Vibora.Core;
using Object = UnityEngine.Object;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// Los efectos de comer dibujados en el cuadro de 96×27 (tarea 5 de
    /// docs/specs/recoleccion-de-manzanas.md), con un nivel de 14×9 centrado como en
    /// <see cref="LevelTransitionLayerTests"/>: su celda (x, y) cae en la columna 34 + 2x y la fila 9 + y.
    /// </summary>
    [TestFixture]
    public sealed class EatEffectLayerTests
    {
        private const int Columns = 96;
        private const int Rows = 27;

        // 📖 El de la paleta por defecto, que es la de los tests. En el asset del juego es '0'.
        private const char FoodGlyph = '*';

        private static readonly HudInfo Hud = new HudInfo(1, 8, "EL PATIO", 1, false);
        private static readonly GridPos Head = new GridPos(5, 4);
        private static readonly GridPos Food = new GridPos(5, 1);

        private AsciiPalette _palette = null!;
        private GridModel _level = null!;
        private StubBoard _board = null!;
        private AsciiFrame _frame = null!;

        /// <summary>El mismo cuadro sin efectos, para comparar.</summary>
        private AsciiFrame _plain = null!;

        /// <summary>
        /// Una víbora de 5 que acaba de comer en (5, 4), con el cuerpo doblado; la manzana nueva y
        /// una pared quedan a 3 celdas de la cabeza, donde pasa el anillo a los 200 ms.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _palette = ScriptableObject.CreateInstance<AsciiPalette>();

            var walkable = new bool[14 * 9];
            for (int i = 0; i < walkable.Length; i++)
                walkable[i] = true;
            walkable[(5 * 14) + 7] = false;

            _level = new GridModel(14, 9, walkable);
            _board = new StubBoard(_level)
            {
                Body = new[] { Head, new GridPos(4, 4), new GridPos(3, 4), new GridPos(3, 5), new GridPos(3, 6) },
                SnakeHead = Head,
                HasFood = true,
                Food = Food,
                Score = 2,
                FoodTarget = 9,
            };

            _frame = NewFrame();
            _plain = NewFrame();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        private AsciiFrame NewFrame()
        {
            var frame = new AsciiFrame(Columns, Rows, _palette, drawBorder: true);
            frame.Board.SetLevel(_level);
            return frame;
        }

        /// <summary>Solo un anillo por comida, sin bocado ni destellos.</summary>
        private static MenuTimings OnlyRing() => new MenuTimings { EatRing = 0.4f, EatRingRadius = 4 };

        private EatEffect Eaten(MenuTimings timings, float time = 0f) => Eaten(timings, time, Head);

        private EatEffect Eaten(MenuTimings timings, float time, GridPos origin)
        {
            var eat = new EatEffect(timings);
            eat.Trigger(origin, _board.SnakeLength);
            eat.Advance(time);
            return eat;
        }

        private void Compose(EatEffect? eat, IMenuView? menu = null, bool headVisible = true)
        {
            _frame.Compose(_board, Hud, menu, headVisible, eat: eat);
            _plain.Compose(_board, Hud, menu, headVisible);
        }

        private void AssertSameAsWithoutEffects(string message)
            => Assert.AreEqual(_plain.Text.ToString(), _frame.Text.ToString(), message);

        private char GlyphAt(GridPos cell) => _frame.Canvas.GlyphAt(34 + cell.X * 2, 9 + cell.Y);

        private CellKind KindAt(GridPos cell) => _frame.Canvas.KindAt(34 + cell.X * 2, 9 + cell.Y);

        // ---------------- anillos ----------------

        // 📖 Criterio 8. Recorre el cuadro entero y no solo el nivel: si el anillo pintara el
        //    contorno, el negro de afuera o el HUD, aparece acá. El segundo caso es una esquina.
        [TestCase(5, 4)]
        [TestCase(0, 0)]
        [TestCase(13, 8)]
        public void ElAnillo_PintaSoloElPisoLibre(int originX, int originY)
        {
            var origin = new GridPos(originX, originY);
            EatEffect eat = Eaten(OnlyRing(), 0.2f, origin);
            Compose(eat);
            int painted = 0;

            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    var cell = new GridPos((int)Math.Floor((column - 34) / 2f), row - 9);
                    float heat = eat.RingAt(cell);
                    bool free = _level.IsWalkable(cell) && !_board.SnakeOccupies(cell) && cell != Food;
                    string where = $"columna {column}, fila {row}";

                    if (heat > 0f && free)
                    {
                        Assert.AreEqual(AsciiPalette.Shade(ColorRamp.EatRing, heat), _frame.Canvas.KindAt(column, row), where);
                        painted++;
                        continue;
                    }

                    Assert.AreEqual(_plain.Canvas.KindAt(column, row), _frame.Canvas.KindAt(column, row), where);
                    Assert.AreEqual(_plain.Canvas.GlyphAt(column, row), _frame.Canvas.GlyphAt(column, row), where);
                }
            }

            Assert.Greater(painted, 0, "algo del anillo se ve");
        }

        [Test]
        public void ElAnillo_NoTapaLaParedLaViboraNiLaManzana()
        {
            Compose(Eaten(OnlyRing(), 0.2f));

            Assert.AreEqual(CellKind.Wall, KindAt(new GridPos(7, 5)), "pared a 3 celdas");
            Assert.AreEqual(CellKind.SnakeBody, KindAt(new GridPos(3, 5)), "víbora a 3 celdas");
            Assert.AreEqual(CellKind.Food, KindAt(Food), "manzana a 3 celdas");
        }

        // 📖 Criterio 2. El frente llega a la distancia 1 a los 75 ms y a la 4, más débil, a los 300.
        [TestCase(0.08f, 1, 'o')]
        [TestCase(0.105f, 1, '°')]
        [TestCase(0.135f, 1, '·')]
        [TestCase(0.305f, 4, '°')]
        [TestCase(0.34f, 4, '·')]
        public void ElAnillo_CambiaDeGlifoAlApagarse(float time, int distance, char glyph)
        {
            EatEffect eat = Eaten(OnlyRing(), time);
            Compose(eat);

            var cell = new GridPos(Head.X + distance, Head.Y);
            Assert.AreEqual(glyph, GlyphAt(cell));
            Assert.AreEqual(AsciiPalette.Shade(ColorRamp.EatRing, eat.RingAt(cell)), KindAt(cell));
        }

        // ---------------- la cabeza, la manzana nueva y el contador ----------------

        // 📖 Criterio 9.
        [Test]
        public void ElPrimerCuadro_MuestraLaCabezaRojaLaSemillaYElContador()
        {
            Compose(Eaten(EatEffectTests.Everything()));

            Assert.AreEqual('@', GlyphAt(Head));
            Assert.AreEqual(AsciiPalette.Shade(ColorRamp.EatHead, 1f), KindAt(Head));
            Assert.AreEqual('·', GlyphAt(Food));
            Assert.AreEqual(CellKind.FoodSeed, KindAt(Food));

            int counter = _frame.Board.HudCounterColumn;
            Assert.AreEqual('2', _frame.Canvas.GlyphAt(counter, 0));
            Assert.AreEqual(AsciiPalette.Shade(ColorRamp.Counter, 1f), _frame.Canvas.KindAt(counter, 0), "el 2 de 2/9");
            Assert.AreEqual('9', _frame.Canvas.GlyphAt(_frame.Board.HudCounterEnd - 1, 0));
            Assert.AreEqual(AsciiPalette.Shade(ColorRamp.Counter, 1f), _frame.Canvas.KindAt(_frame.Board.HudCounterEnd - 1, 0), "el 9 de 2/9");
        }

        // 📖 El destello no puede correr nada de lugar: las marcas van en los espacios que ya hay.
        [Test]
        public void ElContador_DestellaConSuTextoYEntreMarcas()
        {
            Compose(Eaten(EatEffectTests.Everything()));
            int start = _frame.Board.HudStateColumn;
            string row = "";
            for (int column = start; column <= _frame.Board.HudCounterEnd; column++)
            {
                row += _frame.Canvas.GlyphAt(column, 0);
                Assert.AreEqual(AsciiPalette.Shade(ColorRamp.Counter, 1f), _frame.Canvas.KindAt(column, 0), $"columna {column}");
            }

            Assert.AreEqual("MANZANAS[2/9]", row);
            Assert.AreEqual(CellKind.Hud, _frame.Canvas.KindAt(start - 1, 0), "el nombre del nivel no destella");
            Assert.AreEqual(_plain.Canvas.GlyphAt(_frame.Board.HudCounterEnd + 1, 0), _frame.Canvas.GlyphAt(_frame.Board.HudCounterEnd + 1, 0), "el marco sigue igual");
        }

        [Test]
        public void AlPerder_ElContadorNoDestella()
        {
            _board.IsOver = true;

            Compose(Eaten(new MenuTimings { EatCounterFlash = 0.6f }, 0.05f));

            AssertSameAsWithoutEffects("el HUD dice que chocaste");
        }

        [Test]
        public void LaManzanaNueva_CreceYDestella()
        {
            Compose(Eaten(EatEffectTests.Everything(), 0.06f));
            Assert.AreEqual('+', GlyphAt(Food));
            Assert.AreEqual(CellKind.FoodSprout, KindAt(Food));

            Compose(Eaten(EatEffectTests.Everything(), 0.13f));
            Assert.AreEqual(FoodGlyph, GlyphAt(Food));
            Assert.AreEqual(AsciiPalette.Shade(ColorRamp.NewFood, 1f), KindAt(Food), "destella apenas crece");

            Compose(Eaten(EatEffectTests.Everything(), 0.55f));
            Assert.AreEqual(CellKind.Food, KindAt(Food), "vuelve a la de siempre");
        }

        // 📖 A los 375 ms el anillo llega a las celdas pegadas a la manzana, que está en (5, 1).
        [Test]
        public void ElAnilloDeLaManzana_LaRodeaSinTaparla()
        {
            Compose(Eaten(new MenuTimings { EatFoodRing = 0.5f, EatFoodRingRadius = 4 }, 0.375f));

            foreach (GridPos side in new[] { new GridPos(4, 1), new GridPos(6, 1), new GridPos(5, 0), new GridPos(5, 2) })
            {
                Assert.AreEqual('o', GlyphAt(side), side.ToString());
                Assert.AreEqual(AsciiPalette.Shade(ColorRamp.FoodRing, 1f), KindAt(side), "con sus colores, no los del anillo de comer");
            }

            Assert.AreEqual(FoodGlyph, GlyphAt(Food));
            Assert.AreEqual(CellKind.SnakeHead, KindAt(Head), "no pinta la víbora");
        }

        // 📖 En la pausa la cabeza parpadea y los efectos siguen (regla 13): apagada es piso.
        [Test]
        public void ConLaCabezaApagadaEnSuParpadeo_NoSeVeRoja()
        {
            Compose(Eaten(new MenuTimings { EatHeadFlash = 0.1f }), headVisible: false);

            Assert.AreEqual(CellKind.Empty, KindAt(Head));
        }

        [Test]
        public void SinManzana_NoDibujaNingunaSemilla()
        {
            _board.HasFood = false;

            Compose(Eaten(new MenuTimings { EatFoodPopStep = 0.06f, EatFoodRing = 0.5f, EatFoodRingRadius = 4 }));

            AssertSameAsWithoutEffects("no hay manzana que aparezca");
        }

        // ---------------- el bocado ----------------

        // 📖 Con 5 segmentos y 500 ms baja uno cada 100 ms.
        [TestCase(0f, 1, FoodGlyph, ColorRamp.BiteWhole)]
        [TestCase(0.2f, 3, FoodGlyph, ColorRamp.BiteWhole)]
        [TestCase(0.3f, 4, 'O', ColorRamp.BiteDigested)]
        public void ElBocado_SigueAlCuerpoDoblado(float time, int segment, char glyph, ColorRamp ramp)
        {
            Compose(Eaten(new MenuTimings { EatBite = 0.5f, EatDigestFraction = 0.5f }, time));

            for (int i = 1; i < _board.SnakeLength; i++)
                Assert.AreEqual(i == segment ? glyph : 'o', GlyphAt(_board.Body[i]), $"segmento {i}");

            Assert.AreEqual(AsciiPalette.Shade(ramp, 1f), KindAt(_board.Body[segment]));
        }

        [Test]
        public void ElBocadoEntreDosSegmentos_TieneUnSoloGlifoYColoreaAlVecino()
        {
            // 📖 A los 230 ms va por el 3,3.
            Compose(Eaten(new MenuTimings { EatBite = 0.5f, EatDigestFraction = 0.5f }, 0.23f));

            Assert.AreEqual(FoodGlyph, GlyphAt(_board.Body[3]));
            Assert.AreEqual('o', GlyphAt(_board.Body[4]));
            Assert.AreEqual(AsciiPalette.Shade(ColorRamp.BiteWhole, 0.3f), KindAt(_board.Body[4]), "el vecino toma algo de color");
            Assert.AreEqual(CellKind.SnakeBody, KindAt(_board.Body[2]), "el que ya pasó, no");
        }

        // 📖 Criterio 10.
        [Test]
        public void AlChocar_LaViboraMuertaNoTieneBocadoNiCabezaRoja()
        {
            EatEffect eat = Eaten(EatEffectTests.Everything(), 0.06f);
            eat.StopBites();
            _board.IsOver = true;

            Compose(eat);

            foreach (GridPos segment in _board.Body)
                Assert.AreEqual(CellKind.SnakeDead, KindAt(segment), segment.ToString());

            Assert.AreEqual('o', GlyphAt(new GridPos(6, 4)), "el anillo termina solo");
        }

        // ---------------- cuándo no se dibuja ----------------

        // 📖 Criterio 11.
        [Test]
        public void DespuesDeClear_ElCuadroEsElDeSiempre()
        {
            EatEffect eat = Eaten(EatEffectTests.Everything(), 0.05f);
            Compose(eat);
            Assert.AreNotEqual(_plain.Text.ToString(), _frame.Text.ToString(), "con efectos se ve distinto");

            eat.Clear();
            Compose(eat);

            AssertSameAsWithoutEffects("Clear no deja nada");
        }

        [Test]
        public void AlTerminar_ElCuadroVuelveAlDeSiempre()
        {
            Compose(Eaten(EatEffectTests.Everything(), 1f));

            AssertSameAsWithoutEffects("los efectos no dejan rastro");
        }

        [Test]
        public void EnElMenuPrincipal_NoSeDibujan()
        {
            Compose(Eaten(EatEffectTests.Everything(), 0.05f), new StubMenuView(MenuScreen.Main));

            AssertSameAsWithoutEffects("en el menú principal no hay tablero");
        }

        // 📖 Regla 13: en la pausa siguen, debajo del panel. El HUD queda a la vista.
        [Test]
        public void EnLaPausa_SeDibujanDebajoDelPanel()
        {
            EatEffect eat = Eaten(EatEffectTests.Everything(), 0.05f);
            Compose(eat, new StubMenuView(MenuScreen.Pause));

            Assert.AreEqual(AsciiPalette.Shade(ColorRamp.Counter, eat.CounterFlash), _frame.Canvas.KindAt(_frame.Board.HudCounterColumn, 0), "el contador destella");

            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    if (_plain.Canvas.KindAt(column, row) == CellKind.MenuText)
                        Assert.AreEqual(_plain.Canvas.GlyphAt(column, row), _frame.Canvas.GlyphAt(column, row), $"texto del panel en {column}, {row}");
                }
            }
        }

        [Test]
        public void ConElHudClasico_NoHayContadorQueDestelle()
        {
            Assert.DoesNotThrow(() => _frame.Compose(_board, HudInfo.Classic(5), null, headVisible: true,
                                                     eat: Eaten(EatEffectTests.Everything())));
        }
    }
}
