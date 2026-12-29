using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Vibora.Core;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    /// <summary>Los efectos de comer (docs/specs/recoleccion-de-manzanas.md), sin tablero.</summary>
    /// <remarks>
    /// Con los valores de la spec a ritmo 100: anillo de 400 ms y radio 4, eco a los 100 ms.
    /// 📖 El radio es round(4 × easeOut(p)): 0 al salir, 1 desde los 26 ms, 2 desde los 84,
    /// 3 desde los 155 y 4 desde los 259.
    /// </remarks>
    [TestFixture]
    public sealed class EatEffectTests
    {
        private const int Radius = 4;
        private const int SnakeLength = 10;
        private static readonly GridPos Origin = new GridPos(20, 10);

        private static MenuTimings SpecTimings() => new MenuTimings
        {
            EatRing = 0.4f,
            EatRingRadius = Radius,
            EatRingEcho = 0.1f,
        };

        /// <summary>Un solo anillo por comida, para mirar un radio a la vez.</summary>
        private static MenuTimings WithoutEcho()
        {
            MenuTimings timings = SpecTimings();
            timings.EatRingEcho = 0f;
            return timings;
        }

        private static EatEffect Triggered(MenuTimings timings, float time = 0f)
        {
            var effect = new EatEffect(timings);
            effect.Trigger(Origin, SnakeLength);
            effect.Advance(time);
            return effect;
        }

        private static GridPos Right(int distance) => Origin + new GridPos(distance, 0);

        /// <summary>Las distancias al origen con anillo, sobre su fila. Por ejemplo, "1,3".</summary>
        private static string RadiiOf(EatEffect effect)
        {
            string radii = "";

            for (int distance = 0; distance <= Radius + 2; distance++)
            {
                if (effect.RingAt(Right(distance)) != EatRingCell.None)
                    radii += radii.Length == 0 ? distance.ToString() : "," + distance;
            }

            return radii;
        }

        // ---------------- un anillo ----------------

        [Test]
        public void SinComer_NoHayNada()
        {
            var effect = new EatEffect(SpecTimings());

            Assert.IsFalse(effect.IsActive);
            Assert.IsFalse(effect.Advance(1f));
            Assert.AreEqual(EatRingCell.None, effect.RingAt(Origin));
        }

        // 📖 Criterio 1. Con easeOut, a la mitad del tiempo ya va por el 75 % del radio.
        [TestCase(0f, "0")]
        [TestCase(0.2f, "3")]
        [TestCase(0.4f, "4")]
        [TestCase(0.41f, "")]
        public void ElAnillo_SeAbreFrenandoYSeApaga(float time, string radii)
        {
            Assert.AreEqual(radii, RadiiOf(Triggered(WithoutEcho(), time)));
        }

        [Test]
        public void AlTerminarElAnillo_ElEfectoSeApaga()
        {
            EatEffect effect = Triggered(WithoutEcho(), 0.4f);
            Assert.IsTrue(effect.IsActive, "en el último instante todavía se ve");

            effect.Advance(0.01f);

            Assert.IsFalse(effect.IsActive);
        }

        [Test]
        public void ElAnillo_EsUnRombo()
        {
            EatEffect effect = Triggered(WithoutEcho(), 0.2f);

            for (int y = -5; y <= 5; y++)
            {
                for (int x = -5; x <= 5; x++)
                {
                    bool expected = System.Math.Abs(x) + System.Math.Abs(y) == 3;
                    bool painted = effect.RingAt(Origin + new GridPos(x, y)) != EatRingCell.None;

                    Assert.AreEqual(expected, painted, $"celda ({x},{y}) desde el centro");
                }
            }
        }

        // 📖 Criterio 2: la distancia elige el glifo, por tercios del radio.
        [TestCase(0.05f, 1, EatRingCell.Near)]
        [TestCase(0.12f, 2, EatRingCell.Mid)]
        [TestCase(0.2f, 3, EatRingCell.Far)]
        [TestCase(0.3f, 4, EatRingCell.Far)]
        public void ElGlifo_DependeDeLaDistancia(float time, int distance, EatRingCell cell)
        {
            Assert.AreEqual(cell, Triggered(WithoutEcho(), time).RingAt(Right(distance)));
        }

        // ---------------- el segundo anillo ----------------

        [TestCase(0.05f, "1")]
        [TestCase(0.2f, "2,3")]
        [TestCase(0.3f, "3,4")]
        [TestCase(0.45f, "4")]
        [TestCase(0.51f, "")]
        public void ElSegundoAnillo_SigueAlPrimero(float time, string radii)
        {
            Assert.AreEqual(radii, RadiiOf(Triggered(SpecTimings(), time)));
        }

        // 📖 Criterio 4.
        [Test]
        public void SinRetraso_HayUnSoloAnillo()
        {
            EatEffect effect = Triggered(WithoutEcho());

            for (int frame = 0; frame < 40; frame++)
            {
                Assert.AreEqual(1, RadiiOf(effect).Length, $"a los {frame * 10} ms");
                effect.Advance(0.01f);
            }
        }

        // ---------------- varias comidas ----------------

        // 📖 Criterio 3. A los 200 ms el primero está a 3 de su centro; el nuevo, a los 50 ms,
        //    a 1 del suyo. La celda que comparten es lejana para uno y cercana para el otro.
        [Test]
        public void DosAnillosEnLaMismaCelda_GanaElMasCercanoAlCentro()
        {
            EatEffect effect = Triggered(WithoutEcho(), 0.15f);
            effect.Trigger(Right(4), SnakeLength);
            effect.Advance(0.05f);

            Assert.AreEqual(EatRingCell.Near, effect.RingAt(Right(3)), "la comparten los dos");
            Assert.AreEqual(EatRingCell.Far, effect.RingAt(Right(-3)), "acá pasa solo el primero");
        }

        [Test]
        public void ComerDeNuevo_NoCortaLosAnillosAnteriores()
        {
            EatEffect effect = Triggered(WithoutEcho(), 0.2f);
            effect.Trigger(Origin + new GridPos(0, 12), SnakeLength);

            Assert.AreEqual("3", RadiiOf(effect));
        }

        // 📖 Criterio 6, la parte de los anillos.
        [Test]
        public void ConCincoComidasSeguidas_QuedanLosTresParesMasNuevos()
        {
            var effect = new EatEffect(SpecTimings());

            for (int meal = 0; meal < 5; meal++)
                effect.Trigger(new GridPos(meal * 10, 0), SnakeLength);

            for (int meal = 0; meal < 5; meal++)
            {
                bool alive = effect.RingAt(new GridPos(meal * 10, 0)) != EatRingCell.None;
                Assert.AreEqual(meal >= 5 - EatEffect.MaxRingPairs, alive, $"comida {meal + 1}");
            }
        }

        // ---------------- avisar los cambios ----------------

        // 📖 Criterio 7. Radio 0 hasta los 26 ms y 1 hasta los 84.
        [Test]
        public void Advance_AvisaSoloCuandoCambiaUnRadio()
        {
            EatEffect effect = Triggered(WithoutEcho());

            Assert.IsFalse(effect.Advance(0.01f), "10 ms: sigue en 0");
            Assert.IsTrue(effect.Advance(0.03f), "40 ms: pasó a 1");
            Assert.IsFalse(effect.Advance(0.03f), "70 ms: sigue en 1");
            Assert.IsFalse(effect.Advance(0f), "sin tiempo no hay cambio");
        }

        [Test]
        public void Advance_AvisaAlSalirElSegundoAnilloYAlApagarse()
        {
            EatEffect effect = Triggered(SpecTimings(), 0.09f);

            Assert.IsTrue(effect.Advance(0.02f), "110 ms: salió el segundo");
            Assert.IsTrue(effect.Advance(0.3f), "410 ms: se apagó el primero");
            Assert.IsTrue(effect.Advance(0.1f), "510 ms: se apagó el segundo");
            Assert.IsFalse(effect.Advance(0.1f), "ya no queda nada");
        }

        // 📖 Los dos anillos cambian de radio 4 veces, salen y se apagan: sin el aviso serían
        //    30 redibujos a 60 cuadros por segundo.
        [Test]
        public void UnaComida_PideMuchosMenosRedibujosQueCuadros()
        {
            EatEffect effect = Triggered(SpecTimings());
            int redraws = 0;

            for (int frame = 0; frame < 40; frame++)
            {
                if (effect.Advance(1f / 60f))
                    redraws++;
            }

            Assert.IsFalse(effect.IsActive);
            Assert.That(redraws, Is.InRange(5, 11));
        }

        // ---------------- casos límite ----------------

        [Test]
        public void UnCuadroLargo_TerminaTodoDeUnaVez()
        {
            EatEffect effect = Triggered(SpecTimings());

            Assert.IsTrue(effect.Advance(5f));
            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual("", RadiiOf(effect));
        }

        [TestCase(0f, Radius)]
        [TestCase(0.4f, 0)]
        public void ConDuracionORadioEnCero_NoHayAnillos(float duration, int radius)
        {
            EatEffect effect = Triggered(new MenuTimings { EatRing = duration, EatRingRadius = radius, EatRingEcho = 0.1f });

            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual("", RadiiOf(effect));
        }

        // ---------------- el bocado ----------------

        /// <summary>Solo el bocado, con los valores de la spec: 500 ms y se digiere a la mitad.</summary>
        private static MenuTimings OnlyBite() => new MenuTimings { EatBite = 0.5f, EatDigestFraction = 0.5f };

        /// <summary>Todo prendido, con los valores de la spec a ritmo 100.</summary>
        internal static MenuTimings Everything()
        {
            MenuTimings timings = SpecTimings();
            timings.EatBite = 0.5f;
            timings.EatDigestFraction = 0.5f;
            timings.EatHeadFlash = 0.1f;
            timings.EatFoodPopStep = 0.06f;
            timings.EatCounterFlash = 0.15f;
            return timings;
        }

        /// <summary>Los segmentos con bocado. Por ejemplo, "1,3".</summary>
        private static string BitesOf(EatEffect effect, int length)
        {
            string segments = "";

            for (int segment = 0; segment < length; segment++)
            {
                if (effect.BiteAt(segment) != EatBiteCell.None)
                    segments += segments.Length == 0 ? segment.ToString() : "," + segment;
            }

            return segments;
        }

        // 📖 Criterio 5: del segmento 1 a la cola, con easeInOut (a la mitad del tiempo, a la
        //    mitad del cuerpo).
        [TestCase(0f, "1")]
        [TestCase(0.125f, "2")]
        [TestCase(0.25f, "5")]
        [TestCase(0.375f, "8")]
        [TestCase(0.5f, "9")]
        [TestCase(0.51f, "")]
        public void ElBocado_BajaDeLaCabezaALaCola(float time, string segments)
        {
            Assert.AreEqual(segments, BitesOf(Triggered(OnlyBite(), time), SnakeLength));
        }

        [TestCase(0.24f, EatBiteCell.Whole)]
        [TestCase(0.25f, EatBiteCell.Digested)]
        public void ElBocado_SeDigiereALaMitadDelViaje(float time, EatBiteCell cell)
        {
            Assert.AreEqual(cell, Triggered(OnlyBite(), time).BiteAt(5));
        }

        [TestCase(1, "")]
        [TestCase(2, "1")]
        public void ConUnaViboraMinima_ElBocadoNoSeSaleDelCuerpo(int length, string segments)
        {
            var effect = new EatEffect(OnlyBite());
            effect.Trigger(Origin, length);

            for (int frame = 0; frame < 50; frame++)
            {
                Assert.AreEqual(segments, BitesOf(effect, SnakeLength), $"a los {frame * 10} ms");
                effect.Advance(0.01f);
            }
        }

        [Test]
        public void PreguntarPorUnSegmentoQueNoExiste_NoEncuentraBocadosTerminados()
        {
            Assert.AreEqual(EatBiteCell.None, new EatEffect(OnlyBite()).BiteAt(-1));
        }

        // 📖 Criterio 6, la parte de los bocados. A los 400 ms el primero estaría en el 27.
        [Test]
        public void ConCincoComidasSeguidas_QuedanLosCuatroBocadosMasNuevos()
        {
            const int longSnake = 30;
            var effect = new EatEffect(OnlyBite());

            for (int meal = 0; meal < 5; meal++)
            {
                if (meal > 0)
                    effect.Advance(0.1f);

                effect.Trigger(Origin, longSnake);
            }

            Assert.AreEqual("1,3,10,20", BitesOf(effect, longSnake));
        }

        [Test]
        public void DosBocadosEnElMismoSegmento_SeVeElQueTodaviaEsManzana()
        {
            var effect = new EatEffect(OnlyBite());
            effect.Trigger(Origin, 2);
            effect.Advance(0.3f);
            Assert.AreEqual(EatBiteCell.Digested, effect.BiteAt(1), "solo el primero");

            effect.Trigger(Origin, 2);

            Assert.AreEqual(EatBiteCell.Whole, effect.BiteAt(1));
        }

        // 📖 Criterio 7. Con 10 segmentos pasa al 2 a los 89 ms y está en el 5 de los 234 a los 266.
        [Test]
        public void Advance_AvisaSoloCuandoElBocadoCambiaDeSegmentoOSeDigiere()
        {
            EatEffect effect = Triggered(OnlyBite());

            Assert.IsFalse(effect.Advance(0.08f), "80 ms: sigue en el 1");
            Assert.IsTrue(effect.Advance(0.02f), "100 ms: pasó al 2");
            Assert.IsTrue(effect.Advance(0.14f), "240 ms: llegó al 5");
            Assert.IsTrue(effect.Advance(0.015f), "255 ms: sigue en el 5, pero se digirió");
            Assert.IsFalse(effect.Advance(0.005f), "260 ms: nada nuevo");
            Assert.IsTrue(effect.Advance(0.3f), "terminó");
        }

        // ---------------- la cabeza, el contador y la manzana nueva ----------------

        [Test]
        public void SinComer_NoHayDestellos()
        {
            var effect = new EatEffect(Everything());

            Assert.IsFalse(effect.HeadFlashing);
            Assert.IsFalse(effect.CounterFlashing);
            Assert.AreEqual(EatFoodStage.Normal, effect.FoodStage);
            Assert.IsFalse(effect.IsActive);
        }

        // 📖 Criterio 9, sin el dibujo.
        [TestCase(0f, true, true, EatFoodStage.Seed)]
        [TestCase(0.05f, true, true, EatFoodStage.Seed)]
        [TestCase(0.06f, true, true, EatFoodStage.Sprout)]
        [TestCase(0.11f, false, true, EatFoodStage.Sprout)]
        [TestCase(0.12f, false, true, EatFoodStage.Normal)]
        [TestCase(0.16f, false, false, EatFoodStage.Normal)]
        public void LosDestellos_DuranLoSuyo(float time, bool head, bool counter, EatFoodStage food)
        {
            EatEffect effect = Triggered(Everything(), time);

            Assert.AreEqual(head, effect.HeadFlashing, "cabeza");
            Assert.AreEqual(counter, effect.CounterFlashing, "contador");
            Assert.AreEqual(food, effect.FoodStage, "manzana nueva");
        }

        [Test]
        public void ComerDeNuevo_ReiniciaLosDestellos()
        {
            EatEffect effect = Triggered(Everything(), 0.2f);

            effect.Trigger(Origin, SnakeLength);

            Assert.IsTrue(effect.HeadFlashing);
            Assert.IsTrue(effect.CounterFlashing);
            Assert.AreEqual(EatFoodStage.Seed, effect.FoodStage);
        }

        [Test]
        public void Advance_AvisaCadaCambioDeLosDestellos()
        {
            EatEffect effect = Triggered(new MenuTimings { EatHeadFlash = 0.1f, EatFoodPopStep = 0.06f, EatCounterFlash = 0.15f });

            Assert.IsFalse(effect.Advance(0.05f), "50 ms");
            Assert.IsTrue(effect.Advance(0.02f), "70 ms: la semilla pasó a brote");
            Assert.IsTrue(effect.Advance(0.04f), "110 ms: se apagó la cabeza");
            Assert.IsTrue(effect.Advance(0.02f), "130 ms: la manzana ya es la de siempre");
            Assert.IsTrue(effect.IsActive, "queda el contador");
            Assert.IsTrue(effect.Advance(0.03f), "160 ms: se apagó el contador");
            Assert.IsFalse(effect.IsActive);
            Assert.IsFalse(effect.Advance(0.1f), "ya no queda nada");
        }

        [Test]
        public void ConTodoEnCero_ComerNoPrendeNada()
        {
            EatEffect effect = Triggered(new MenuTimings());

            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual("", BitesOf(effect, SnakeLength));
        }

        // ---------------- cortar los efectos ----------------

        // 📖 Regla 14: la víbora muerta no digiere, pero el resto termina solo.
        [Test]
        public void AlChocar_SeCortanElBocadoYLaCabeza()
        {
            EatEffect effect = Triggered(Everything(), 0.05f);

            effect.StopBites();

            Assert.IsFalse(effect.HeadFlashing);
            Assert.AreEqual("", BitesOf(effect, SnakeLength));
            Assert.AreEqual("1", RadiiOf(effect), "el anillo sigue");
            Assert.IsTrue(effect.CounterFlashing, "el contador sigue");
            Assert.AreEqual(EatFoodStage.Seed, effect.FoodStage, "la manzana nueva sigue");
        }

        [Test]
        public void Clear_ApagaTodo()
        {
            EatEffect effect = Triggered(Everything(), 0.05f);

            effect.Clear();

            Assert.IsFalse(effect.IsActive);
            Assert.IsFalse(effect.HeadFlashing);
            Assert.IsFalse(effect.CounterFlashing);
            Assert.AreEqual(EatFoodStage.Normal, effect.FoodStage);
            Assert.AreEqual("", RadiiOf(effect));
            Assert.AreEqual("", BitesOf(effect, SnakeLength));
            Assert.IsFalse(effect.Advance(0.1f), "no queda nada que cambie");
        }

        [Test]
        public void DespuesDeCortar_LaComidaSiguientePrendeTodoDeNuevo()
        {
            EatEffect effect = Triggered(Everything(), 0.05f);
            effect.StopBites();
            effect.Clear();

            effect.Trigger(Origin, SnakeLength);

            Assert.IsTrue(effect.HeadFlashing);
            Assert.AreEqual("0", RadiiOf(effect));
            Assert.AreEqual("1", BitesOf(effect, SnakeLength));
        }

        [Test]
        public void UnCuadroLargo_TerminaTambienElBocadoYLosDestellos()
        {
            EatEffect effect = Triggered(Everything());

            Assert.IsTrue(effect.Advance(5f));
            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual("", BitesOf(effect, SnakeLength));
        }

        [Test]
        public void ComerAvanzarYPreguntar_NoAlocaMemoria()
        {
            EatEffect effect = Triggered(Everything());

            TestDelegate frame = () =>
            {
                effect.Trigger(Origin, SnakeLength);
                effect.Advance(0.05f);
                effect.RingAt(Right(1));
                effect.BiteAt(1);
                effect.StopBites();
                effect.Clear();
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }
    }
}
