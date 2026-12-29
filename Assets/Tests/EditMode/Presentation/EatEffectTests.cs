using System;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Vibora.Core;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    /// <summary>Los efectos de comer (docs/specs/recoleccion-de-manzanas.md), sin tablero.</summary>
    /// <remarks>
    /// Con los valores de la spec a ritmo 100: anillo de 400 ms y radio 4, eco a los 100 ms.
    /// 📖 El frente tarda 75 ms por celda y cada celda se apaga en 100 ms desde que él pasa.
    /// </remarks>
    [TestFixture]
    public sealed class EatEffectTests
    {
        private const int Radius = 4;
        private const int SnakeLength = 10;
        private const float Frame = 1f / 60f;
        private static readonly GridPos Origin = new GridPos(20, 10);

        private static MenuTimings SpecTimings() => new MenuTimings
        {
            EatRing = 0.4f,
            EatRingRadius = Radius,
            EatRingEcho = 0.1f,
        };

        /// <summary>Un solo anillo por comida, para mirar un frente a la vez.</summary>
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
                if (effect.RingAt(Right(distance)) > 0f)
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
            Assert.AreEqual(0f, effect.RingAt(Origin));
        }

        // 📖 Criterio 1.
        [TestCase(0f, "0")]
        [TestCase(0.09f, "0,1,2")]
        [TestCase(0.2f, "2,3")]
        [TestCase(0.3f, "3,4")]
        [TestCase(0.39f, "4")]
        [TestCase(0.41f, "")]
        public void ElAnillo_SeAbreYSeApagaDesdeAdentro(float time, string radii)
        {
            Assert.AreEqual(radii, RadiiOf(Triggered(WithoutEcho(), time)));
        }

        // 📖 La fluidez: a 60 cuadros por segundo ninguna celda se prende ni se apaga de golpe.
        [Test]
        public void ElAnillo_NuncaPegaUnSaltoDeUnCuadroAlOtro()
        {
            EatEffect effect = Triggered(SpecTimings());
            var before = new float[Radius + 1];

            for (int frame = 1; effect.IsActive; frame++)
            {
                effect.Advance(Frame);

                // 📖 Desde el 1: el centro es la celda de la cabeza, que tapa el anillo.
                for (int distance = 1; distance <= Radius; distance++)
                {
                    float heat = effect.RingAt(Right(distance));
                    Assert.AreEqual(before[distance], heat, 0.34f, $"cuadro {frame}, distancia {distance}");
                    before[distance] = heat;
                }
            }
        }

        [Test]
        public void ElAnillo_CambiaEnTodosLosCuadros()
        {
            EatEffect effect = Triggered(WithoutEcho());
            float before = -1f;

            for (float time = 0f; time < 0.39f; time += Frame)
            {
                float sum = 0f;
                for (int distance = 0; distance <= Radius; distance++)
                    sum += effect.RingAt(Right(distance)) * (distance + 1);

                Assert.AreNotEqual(before, sum, $"a los {time * 1000f} ms");
                before = sum;
                effect.Advance(Frame);
            }
        }

        [Test]
        public void ElAnillo_LlegaMasDebilAlRadio()
        {
            Assert.AreEqual(1f, Triggered(WithoutEcho(), 0.075f).RingAt(Right(1)), 0.01f);
            Assert.AreEqual(0.5f, Triggered(WithoutEcho(), 0.3f).RingAt(Right(4)), 0.01f);
        }

        [Test]
        public void ElAnillo_EsUnRombo()
        {
            EatEffect effect = Triggered(WithoutEcho(), 0.2f);

            for (int y = -5; y <= 5; y++)
            {
                for (int x = -5; x <= 5; x++)
                {
                    int distance = Math.Abs(x) + Math.Abs(y);
                    Assert.AreEqual(effect.RingAt(Right(distance)), effect.RingAt(Origin + new GridPos(x, y)), $"celda ({x},{y}) desde el centro");
                }
            }
        }

        // ---------------- el segundo anillo ----------------

        [TestCase(0.45f, "4")]
        [TestCase(0.51f, "")]
        public void ElSegundoAnillo_TerminaDespuesQueElPrimero(float time, string radii)
        {
            Assert.AreEqual(radii, RadiiOf(Triggered(SpecTimings(), time)));
        }

        // 📖 Criterio 4. A los 175 ms el segundo pasa por la distancia 1, donde el primero ya se apagó.
        [Test]
        public void SinRetraso_HayUnSoloAnillo()
        {
            Assert.AreEqual(1f, Triggered(SpecTimings(), 0.175f).RingAt(Right(1)), 0.01f, "con el segundo");
            Assert.AreEqual(0f, Triggered(WithoutEcho(), 0.175f).RingAt(Right(1)), 0.01f, "sin el segundo");
        }

        // 📖 Que se lean dos anillos y no una mancha: en una misma celda, entre uno y otro, se apaga
        //    más de la mitad.
        [Test]
        public void EntreLosDosAnillos_LaCeldaSeApaga()
        {
            EatEffect effect = Triggered(SpecTimings(), 0.075f);
            float lowest = 1f;

            for (float time = 0.075f; time < 0.175f; time += 0.005f)
            {
                lowest = Math.Min(lowest, effect.RingAt(Right(1)));
                effect.Advance(0.005f);
            }

            Assert.Less(lowest, 0.5f);
        }

        // ---------------- varias comidas ----------------

        // 📖 Criterio 3.
        [Test]
        public void DosAnillosEnLaMismaCelda_GanaElMasFuerte()
        {
            EatEffect effect = Triggered(WithoutEcho(), 0.15f);
            effect.Trigger(Right(4), SnakeLength);
            effect.Advance(0.075f);

            Assert.AreEqual(1f, effect.RingAt(Right(3)), 0.01f, "la comparten los dos: recién llega el nuevo");
            Assert.Less(effect.RingAt(Right(-3)), 0.7f, "acá pasa solo el primero");
        }

        [Test]
        public void ComerDeNuevo_NoCortaLosAnillosAnteriores()
        {
            EatEffect effect = Triggered(WithoutEcho(), 0.3f);
            effect.Trigger(Origin + new GridPos(0, 12), SnakeLength);

            Assert.AreEqual("3,4", RadiiOf(effect));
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
                bool alive = effect.RingAt(new GridPos(meal * 10, 0)) > 0f;
                Assert.AreEqual(meal >= 5 - EatEffect.MaxRingPairs, alive, $"comida {meal + 1}");
            }
        }

        // ---------------- pedir redibujos ----------------

        // 📖 Criterio 7: en cada cuadro mientras hay algo vivo, una vez más para borrarlo, y nada después.
        [Test]
        public void Advance_PideRedibujarSoloMientrasHayAlgoVivo()
        {
            EatEffect effect = Triggered(Everything());
            int redraws = 0;

            for (int frame = 0; frame < 120; frame++)
            {
                if (effect.Advance(Frame))
                    redraws++;
            }

            Assert.IsFalse(effect.IsActive);
            Assert.That(redraws, Is.InRange(36, 37), "0,6 segundos a 60 cuadros por segundo");
        }

        // ---------------- casos límite ----------------

        [Test]
        public void UnCuadroLargo_TerminaTodoDeUnaVez()
        {
            EatEffect effect = Triggered(Everything());

            Assert.IsTrue(effect.Advance(5f));
            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual("", RadiiOf(effect));
            Assert.AreEqual("", BitesOf(effect, SnakeLength));
        }

        [TestCase(0f, Radius)]
        [TestCase(0.4f, 0)]
        public void ConDuracionORadioEnCero_NoHayAnillos(float duration, int radius)
        {
            EatEffect effect = Triggered(new MenuTimings { EatRing = duration, EatRingRadius = radius, EatRingEcho = 0.1f });

            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual("", RadiiOf(effect));
        }

        [Test]
        public void ConRadioUno_ElAnilloLlegaConToda()
        {
            // 📖 Con radio 1 el frente tarda 300 ms en llegar a la única celda.
            EatEffect effect = Triggered(new MenuTimings { EatRing = 0.4f, EatRingRadius = 1 }, 0.3f);

            Assert.AreEqual(1f, effect.RingAt(Right(1)), 0.01f);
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
            timings.EatFoodRing = 0.5f;
            timings.EatFoodRingRadius = 2;
            timings.EatCounterFlash = 0.6f;
            return timings;
        }

        /// <summary>Los segmentos donde está más de la mitad de un bocado. Por ejemplo, "1,3".</summary>
        private static string BitesOf(EatEffect effect, int length)
        {
            string segments = "";

            for (int segment = 0; segment < length; segment++)
            {
                if (effect.BiteAt(segment, out _) > 0.5f)
                    segments += segments.Length == 0 ? segment.ToString() : "," + segment;
            }

            return segments;
        }

        // 📖 Criterio 5: del segmento 1 a la cola.
        [TestCase(0f, "1")]
        [TestCase(0.1f, "3")]
        [TestCase(0.2f, "5")]
        [TestCase(0.4f, "9")]
        [TestCase(0.5f, "")]
        public void ElBocado_BajaDeLaCabezaALaCola(float time, string segments)
        {
            Assert.AreEqual(segments, BitesOf(Triggered(OnlyBite(), time), SnakeLength));
        }

        [Test]
        public void ElBocado_SeReparteEntreDosSegmentos()
        {
            // 📖 A los 115 ms va por el 3,3.
            EatEffect effect = Triggered(OnlyBite(), 0.115f);

            Assert.AreEqual(0.7f, effect.BiteAt(3, out _), 0.01f);
            Assert.AreEqual(0.3f, effect.BiteAt(4, out _), 0.01f);
            Assert.AreEqual(0f, effect.BiteAt(5, out _));
            Assert.AreEqual(0f, effect.BiteAt(2, out _));
        }

        // 📖 La fluidez: cuando la víbora avanza una celda, cada segmento pasa a ser el siguiente. El
        //    bocado tiene que quedar en la misma celda, o sea, un segmento más atrás.
        [Test]
        public void CuandoLaViboraAvanza_ElBocadoNoSeMueveDeSuCelda()
        {
            EatEffect effect = Triggered(OnlyBite(), 0.2f);
            effect.StepProgress = 1f;
            var before = new float[SnakeLength];
            for (int segment = 0; segment < SnakeLength; segment++)
                before[segment] = effect.BiteAt(segment, out _);

            effect.StepProgress = 0f;

            for (int segment = 1; segment < SnakeLength - 1; segment++)
                Assert.AreEqual(before[segment], effect.BiteAt(segment + 1, out _), 0.001f, $"segmento {segment}");
        }

        [TestCase(6f)]
        [TestCase(8f)]
        [TestCase(12f)]
        public void SobreElTablero_ElBocadoNuncaVuelveParaAtras(float stepsPerSecond)
        {
            EatEffect effect = Triggered(OnlyBite());
            float previous = float.PositiveInfinity;

            for (float time = 0f; time < 0.35f; time += Frame)
            {
                float steps = time * stepsPerSecond;
                float headCell = (float)Math.Floor(steps);
                effect.StepProgress = steps - headCell;

                float position = 0f;
                float total = 0f;
                for (int segment = 1; segment < SnakeLength; segment++)
                {
                    float strength = effect.BiteAt(segment, out _);
                    position += segment * strength;
                    total += strength;
                }

                // 📖 La celda, contada a lo largo del camino de la víbora: baja hacia la cola.
                float cell = headCell - position / total;
                Assert.LessOrEqual(cell, previous + 0.001f, $"a los {time * 1000f} ms");
                previous = cell;
                effect.Advance(Frame);
            }
        }

        [TestCase(-1f, 0f)]
        [TestCase(0.4f, 0.4f)]
        [TestCase(3f, 1f)]
        public void StepProgress_QuedaEntreCeroYUno(float value, float expected)
        {
            Assert.AreEqual(expected, new EatEffect(OnlyBite()) { StepProgress = value }.StepProgress);
        }

        [TestCase(0.24f, false)]
        [TestCase(0.26f, true)]
        public void ElBocado_SeDigiereALaMitadDelViaje(float time, bool expected)
        {
            Assert.Greater(Triggered(OnlyBite(), time).BiteAt(6, out bool digested), 0.5f);
            Assert.AreEqual(expected, digested);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ConUnaViboraMinima_ElBocadoNoSeSaleDelCuerpo(int length)
        {
            var effect = new EatEffect(OnlyBite());
            effect.Trigger(Origin, length);

            Assert.AreEqual(length > 1 ? "1" : "", BitesOf(effect, SnakeLength), "al comer");

            for (int frame = 0; frame < 50; frame++)
            {
                Assert.AreEqual(0f, effect.BiteAt(0, out _), $"cabeza, a los {frame * 10} ms");
                Assert.AreEqual(0f, effect.BiteAt(length, out _), $"después de la cola, a los {frame * 10} ms");
                effect.Advance(0.01f);
            }
        }

        [Test]
        public void PreguntarPorUnSegmentoQueNoExiste_NoEncuentraBocados()
        {
            Assert.AreEqual(0f, Triggered(OnlyBite()).BiteAt(-1, out _));
        }

        // 📖 Criterio 6, la parte de los bocados.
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

            Assert.AreEqual("1,7,13,19", BitesOf(effect, longSnake));
        }

        // ---------------- la cabeza, el contador y la manzana nueva ----------------

        [Test]
        public void SinComer_NoHayDestellos()
        {
            var effect = new EatEffect(Everything());

            Assert.AreEqual(0f, effect.HeadFlash);
            Assert.AreEqual(0f, effect.CounterFlash);
            Assert.AreEqual(EatFoodStage.Normal, effect.FoodStage);
            Assert.IsFalse(effect.IsActive);
        }

        // 📖 Criterio 9, sin el dibujo.
        [TestCase(0f, 1f, 1f, EatFoodStage.Seed, 0f)]
        [TestCase(0.05f, 0.75f, 0.993f, EatFoodStage.Seed, 0f)]
        [TestCase(0.06f, 0.64f, 0.99f, EatFoodStage.Sprout, 0f)]
        [TestCase(0.13f, 0f, 0.953f, EatFoodStage.Normal, 0.999f)]
        [TestCase(0.31f, 0f, 0.733f, EatFoodStage.Normal, 0.75f)]
        [TestCase(0.51f, 0f, 0.278f, EatFoodStage.Normal, 0f)]
        [TestCase(0.61f, 0f, 0f, EatFoodStage.Normal, 0f)]
        public void LosDestellos_SeApaganDeAPoco(float time, float head, float counter, EatFoodStage food, float foodFlash)
        {
            EatEffect effect = Triggered(Everything(), time);

            Assert.AreEqual(head, effect.HeadFlash, 0.001f, "cabeza");
            Assert.AreEqual(counter, effect.CounterFlash, 0.001f, "contador");
            Assert.AreEqual(food, effect.FoodStage, "manzana nueva");
            Assert.AreEqual(foodFlash, effect.FoodFlash, 0.001f, "destello de la manzana nueva");
        }

        // ---------------- el anillo que se cierra sobre la manzana nueva ----------------

        /// <summary>Solo ese anillo, sin que la manzana crezca. El frente tarda 93,75 ms por celda.</summary>
        private static MenuTimings OnlyFoodRing() => new MenuTimings { EatFoodRing = 0.5f, EatFoodRingRadius = Radius };

        [TestCase(0.09f, 4)]
        [TestCase(0.185f, 3)]
        [TestCase(0.28f, 2)]
        [TestCase(0.375f, 1)]
        public void ElAnilloDeLaManzana_SeCierraDeAfueraHaciaAdentro(float time, int expected)
        {
            EatEffect effect = Triggered(OnlyFoodRing(), time);
            int strongest = 0;

            for (int distance = 1; distance <= Radius + 1; distance++)
            {
                if (effect.FoodRingAt(distance) > effect.FoodRingAt(strongest))
                    strongest = distance;
            }

            Assert.AreEqual(expected, strongest);
        }

        [Test]
        public void ElAnilloDeLaManzana_LlegaConTodaYNoSeSaleDelRadio()
        {
            EatEffect effect = Triggered(OnlyFoodRing(), 0.375f);

            Assert.AreEqual(1f, effect.FoodRingAt(1), 0.01f);
            Assert.AreEqual(0f, effect.FoodRingAt(0), "la celda de la manzana");
            Assert.AreEqual(0f, effect.FoodRingAt(Radius + 1));

            effect.Advance(0.13f);
            Assert.AreEqual(0f, effect.FoodRingAt(1), "terminó");
            Assert.IsFalse(effect.IsActive);
        }

        [Test]
        public void ElAnilloDeLaManzana_NuncaPegaUnSalto()
        {
            EatEffect effect = Triggered(OnlyFoodRing());
            var before = new float[Radius + 1];

            for (int frame = 1; effect.IsActive; frame++)
            {
                effect.Advance(Frame);

                for (int distance = 1; distance <= Radius; distance++)
                {
                    float heat = effect.FoodRingAt(distance);
                    Assert.AreEqual(before[distance], heat, 0.34f, $"cuadro {frame}, distancia {distance}");
                    before[distance] = heat;
                }
            }
        }

        [TestCase(0f, Radius)]
        [TestCase(0.5f, 0)]
        public void SinDuracionORadio_NoHayAnilloDeLaManzana(float duration, int radius)
        {
            EatEffect effect = Triggered(new MenuTimings { EatFoodRing = duration, EatFoodRingRadius = radius });

            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual(0f, effect.FoodRingAt(1));
            Assert.AreEqual(0f, effect.FoodFlash);
        }

        [Test]
        public void ComerDeNuevo_ReiniciaLosDestellos()
        {
            EatEffect effect = Triggered(Everything(), 0.2f);

            effect.Trigger(Origin, SnakeLength);

            Assert.AreEqual(1f, effect.HeadFlash);
            Assert.AreEqual(1f, effect.CounterFlash);
            Assert.AreEqual(EatFoodStage.Seed, effect.FoodStage);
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

            Assert.AreEqual(0f, effect.HeadFlash);
            Assert.AreEqual("", BitesOf(effect, SnakeLength));
            Assert.AreEqual("0,1", RadiiOf(effect), "el anillo sigue");
            Assert.Greater(effect.CounterFlash, 0f, "el contador sigue");
            Assert.AreEqual(EatFoodStage.Seed, effect.FoodStage, "la manzana nueva sigue");
        }

        [Test]
        public void Clear_ApagaTodo()
        {
            EatEffect effect = Triggered(Everything(), 0.05f);

            effect.Clear();

            Assert.IsFalse(effect.IsActive);
            Assert.AreEqual(0f, effect.HeadFlash);
            Assert.AreEqual(0f, effect.CounterFlash);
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

            Assert.AreEqual(1f, effect.HeadFlash);
            Assert.AreEqual("0", RadiiOf(effect));
            Assert.AreEqual("1", BitesOf(effect, SnakeLength));
        }

        [Test]
        public void ComerAvanzarYPreguntar_NoAlocaMemoria()
        {
            EatEffect effect = Triggered(Everything());

            TestDelegate frame = () =>
            {
                effect.Trigger(Origin, SnakeLength);
                effect.Advance(0.05f);
                effect.StepProgress = 0.5f;
                effect.RingAt(Right(1));
                effect.FoodRingAt(1);
                effect.BiteAt(1, out _);
                effect.StopBites();
                effect.Clear();
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }
    }
}
