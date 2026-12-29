using System;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// Las transiciones entre niveles en el cuadro de 48×27 celdas (tarea 15 de
    /// docs/specs/sistema-de-niveles.md): celebración, barrido y final.
    /// </summary>
    /// <remarks>
    /// 📖 El reloj avanza de a 40 ms, como el de la intro: los tiempos de los tests caen un poco
    /// después de un múltiplo de 40 ms para saber qué instante se muestra.
    /// Con los valores de la spec (a ritmo 100): celebración de una víbora de 3 = 200 de
    /// congelamiento + 120 de ola; barrido = 100 de cierre + 400 de barrido + 160 de parpadeos
    /// + 60 de destello de la manzana = 720 ms.
    /// </remarks>
    [TestFixture]
    public sealed class LevelTransitionTests
    {
        private const int Columns = 48;
        private const int Rows = 27;

        /// <summary>Los valores iniciales del MenuConfig a ritmo 100 (tablas "Globales" y "Barrido" de la spec).</summary>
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

        private static LevelTransition Create(MenuTimings timings) => new LevelTransition(timings, Columns, Rows);

        /// <summary>Avanza hasta el instante <paramref name="time"/> desde el arranque, de a 10 ms.</summary>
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

        /// <summary>Avanza de a 10 ms hasta que aparece <paramref name="wanted"/>. Devuelve el instante mostrado entonces.</summary>
        private static float AdvanceUntil(LevelTransition transition, LevelTransitionChange wanted)
        {
            for (int frame = 0; frame < 1000; frame++)
            {
                if (transition.Advance(0.01f) == wanted)
                    return transition.ShownTime;
            }

            Assert.Fail($"Nunca llegó {wanted}");
            return -1f;
        }

        // ---------------- sin empezar ----------------

        [Test]
        public void SinEmpezar_NoHaceNadaYElTableroSeVeComoSiempre()
        {
            LevelTransition transition = Create(SpecTimings());

            Assert.AreEqual(LevelTransitionKind.None, transition.Kind);
            Assert.IsFalse(transition.IsPlaying);
            Assert.AreEqual(LevelTransitionChange.None, transition.Advance(1f));
            Assert.AreEqual(LevelWaveCell.Normal, transition.WaveCellAt(0));
            Assert.AreEqual(LevelSweepCell.New, transition.SweepCellAt(47, 26), "sin barrido se ve el nivel");
            Assert.IsTrue(transition.HeadVisible && transition.BodyVisible);
            Assert.AreEqual(IntroReveal.Shown, transition.FoodReveal);
        }

        [Test]
        public void UnCuadroSinCeldas_Explota()
        {
            TestDelegate create = () => new LevelTransition(SpecTimings(), 0, Rows);

            Assert.Throws<ArgumentOutOfRangeException>(create);
        }

        // ---------------- celebración ----------------

        [Test]
        public void Celebracion_ConUnaVibora3_DuraElCongelamientoMasLaOla()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(3);

            Assert.AreEqual(0.32f, transition.Duration, 1e-5f, "200 ms quieto + 3 segmentos × 40 ms");
            Assert.IsTrue(transition.IsPlaying);
            Assert.AreEqual(LevelTransitionKind.Celebrate, transition.Kind);
        }

        [Test]
        public void Celebracion_ConUnaViboraLarga_LaOlaNoPasaDelTope()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(30);

            Assert.AreEqual(0.8f, transition.Duration, 1e-5f, "30 × 40 = 1200 ms, recortado a 600");
        }

        [Test]
        public void Celebracion_EnElCongelamiento_SoloDestellaElContador()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(3);
            AdvanceTo(transition, 0.041f);

            Assert.AreEqual(LevelTransitionStage.Freeze, transition.Stage);
            Assert.IsTrue(transition.CounterFlashing, "el contador destella al comer la última");
            Assert.AreEqual(LevelWaveCell.Normal, transition.WaveCellAt(0), "la ola todavía no salió");

            AdvanceTo(transition, 0.081f - 0.041f);

            Assert.IsFalse(transition.CounterFlashing, "el destello dura 60 ms");
            Assert.AreEqual(LevelTransitionStage.Freeze, transition.Stage);
        }

        [Test]
        public void Celebracion_LaOlaVaDeLaCabezaALaCola()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(10);

            // 📖 10 segmentos en 400 ms. A los 320 ms la ola recorrió el 30 %: el frente está
            //    en el segmento 4 y destellan los dos de detrás.
            AdvanceTo(transition, 0.321f);

            Assert.AreEqual(LevelTransitionStage.Wave, transition.Stage);
            Assert.AreEqual(LevelWaveCell.Settled, transition.WaveCellAt(0), "por la cabeza ya pasó: verde claro");
            Assert.AreEqual(LevelWaveCell.Settled, transition.WaveCellAt(1));
            Assert.AreEqual(LevelWaveCell.Flashing, transition.WaveCellAt(2));
            Assert.AreEqual(LevelWaveCell.Flashing, transition.WaveCellAt(3));
            Assert.AreEqual(LevelWaveCell.Normal, transition.WaveCellAt(4));
            Assert.AreEqual(LevelWaveCell.Normal, transition.WaveCellAt(9), "la cola todavía no");
        }

        [Test]
        public void Celebracion_AlTerminar_PideAbrirElCartelYLaViboraQuedaVerdeClara()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(5);

            float shown = AdvanceUntil(transition, LevelTransitionChange.OpenPanel);

            Assert.AreEqual(0.4f, shown, 1e-4f, "200 + 5 × 40 ms");
            Assert.IsFalse(transition.IsPlaying);
            Assert.AreEqual(LevelTransitionStage.Done, transition.Stage);
            Assert.AreEqual(LevelTransitionKind.Celebrate, transition.Kind, "sigue la celebración detrás del cartel");

            for (int segment = 0; segment < 5; segment++)
                Assert.AreEqual(LevelWaveCell.Settled, transition.WaveCellAt(segment), $"segmento {segment}");

            Assert.AreEqual(LevelTransitionChange.None, transition.Advance(0.04f), "terminada no pide nada más");
        }

        [Test]
        public void Celebracion_NuncaCambiaDeNivelNiEscondeLaVibora()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(8);

            while (transition.IsPlaying)
            {
                LevelTransitionChange change = transition.Advance(0.01f);

                Assert.AreNotEqual(LevelTransitionChange.SwapLevel, change);
                Assert.AreNotEqual(LevelTransitionChange.Done, change, "la celebración termina en el cartel");
                Assert.IsTrue(transition.HeadVisible && transition.BodyVisible);
                Assert.AreEqual(LevelSweepCell.New, transition.SweepCellAt(0, 0));
                Assert.IsFalse(transition.RippleFlashesAt(0), "la onda es solo del final");
            }
        }

        // ---------------- barrido ----------------

        [Test]
        public void Barrido_ConLosValoresDeLaSpec_Dura720ms()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();

            Assert.AreEqual(0.72f, transition.Duration, 1e-5f, "100 + 400 + 2 × 80 + 60 ms");
        }

        [Test]
        public void Barrido_PrimeroSeCierraElPanelSobreLoViejo()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();
            AdvanceTo(transition, 0.041f);

            Assert.AreEqual(LevelTransitionStage.PanelClose, transition.Stage);
            Assert.That(transition.ClosingOpenness, Is.InRange(0.5f, 0.7f), "a los 40 de 100 ms le falta el 60 %");
            Assert.AreEqual(LevelSweepCell.Old, transition.SweepCellAt(0, 0));
            Assert.IsFalse(transition.HeadVisible, "la víbora nueva todavía no está");
            Assert.AreEqual(IntroReveal.Hidden, transition.FoodReveal);
        }

        [Test]
        public void Barrido_PideCambiarDeNivelUnaSolaVezAlTerminarDeCerrarse()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();
            int swaps = 0;
            float swapAt = -1f;
            float doneAt = -1f;

            for (int frame = 0; frame < 200 && transition.IsPlaying; frame++)
            {
                LevelTransitionChange change = transition.Advance(0.01f);

                if (change == LevelTransitionChange.SwapLevel)
                {
                    swaps++;
                    swapAt = transition.ShownTime;
                    Assert.AreEqual(LevelSweepCell.Old, transition.SweepCellAt(Columns - 1, Rows - 1),
                        "al cambiar, el frente recién sale: lo viejo sigue a la vista");
                }
                else if (change == LevelTransitionChange.Done)
                    doneAt = transition.ShownTime;
            }

            Assert.AreEqual(1, swaps);
            Assert.AreEqual(0.12f, swapAt, 1e-4f, "el primer salto del reloj después de los 100 ms del cierre");
            Assert.AreEqual(0.72f, doneAt, 1e-4f);
        }

        [Test]
        public void Barrido_DetrasDelFrenteElNivelNuevoYDelanteElViejo()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();

            // 📖 74 diagonales más 2 de grosor en 400 ms. A los 320 ms lleva 220 de barrido
            //    (el 55 %): el frente ocupa las diagonales 40 y 41.
            AdvanceTo(transition, 0.321f);

            Assert.AreEqual(LevelTransitionStage.Sweep, transition.Stage);
            Assert.AreEqual(LevelSweepCell.New, transition.SweepCellAt(0, 0));
            Assert.AreEqual(LevelSweepCell.New, transition.SweepCellAt(39, 0));
            Assert.AreEqual(LevelSweepCell.Front, transition.SweepCellAt(40, 0));
            Assert.AreEqual(LevelSweepCell.Front, transition.SweepCellAt(20, 21), "es diagonal: x + y = 41");
            Assert.AreEqual(LevelSweepCell.Old, transition.SweepCellAt(42, 0));
            Assert.AreEqual(LevelSweepCell.Old, transition.SweepCellAt(Columns - 1, Rows - 1));
            Assert.IsFalse(transition.HeadVisible || transition.BodyVisible, "durante el barrido no hay víbora");
        }

        [Test]
        public void Barrido_LaCabezaParpadeaYDespuesAparecenElCuerpoYLaManzana()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();

            AdvanceTo(transition, 0.521f);
            Assert.AreEqual(LevelTransitionStage.HeadBlink, transition.Stage);
            Assert.IsTrue(transition.HeadVisible, "primer parpadeo: prendida");
            Assert.IsFalse(transition.BodyVisible);
            Assert.AreEqual(LevelSweepCell.New, transition.SweepCellAt(Columns - 1, Rows - 1), "el barrido ya pasó todo");

            AdvanceTo(transition, 0.04f);
            Assert.IsFalse(transition.HeadVisible, "apagada");

            AdvanceTo(transition, 0.04f);
            Assert.IsTrue(transition.HeadVisible, "segundo parpadeo");

            AdvanceTo(transition, 0.04f);
            Assert.IsFalse(transition.HeadVisible);
            Assert.AreEqual(IntroReveal.Hidden, transition.FoodReveal);

            AdvanceTo(transition, 0.04f);
            Assert.AreEqual(LevelTransitionStage.FoodFlash, transition.Stage);
            Assert.IsTrue(transition.HeadVisible && transition.BodyVisible, "a los 660 ms aparece el cuerpo");
            Assert.AreEqual(IntroReveal.Flashing, transition.FoodReveal, "y destella la primera manzana");

            AdvanceUntil(transition, LevelTransitionChange.Done);
            Assert.AreEqual(IntroReveal.Shown, transition.FoodReveal);
            Assert.AreEqual(LevelTransitionStage.Done, transition.Stage);
        }

        [Test]
        public void Barrido_SinParpadeos_LaViboraApareceEnteraAlTerminarElBarrido()
        {
            MenuTimings timings = SpecTimings();
            timings.HeadAppearBlinks = 0;
            LevelTransition transition = Create(timings);
            transition.StartSweep();

            Assert.AreEqual(0.56f, transition.Duration, 1e-5f);

            AdvanceTo(transition, 0.521f);

            Assert.AreEqual(LevelTransitionStage.FoodFlash, transition.Stage);
            Assert.IsTrue(transition.HeadVisible && transition.BodyVisible);
        }

        // ---------------- final ----------------

        [Test]
        public void Final_ElCartelEsperaAQueLaOndaTermineDeRecorrerElPiso()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartFinale(3, 40);

            Assert.AreEqual(LevelTransitionKind.Finale, transition.Kind);
            Assert.AreEqual(0.815f, transition.Duration, 1e-5f, "200 + 41 distancias × 15 ms (la ola de 120 ms termina antes)");
        }

        [Test]
        public void Final_LaOndaSaleDeLaCabezaYSeAleja()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartFinale(3, 40);

            AdvanceTo(transition, 0.041f);
            Assert.IsFalse(transition.RippleFlashesAt(0), "en el congelamiento no hay onda");

            // 📖 41 distancias más 2 de grosor en 615 ms. A los 520 ms (320 de onda, el 52 %)
            //    el frente ocupa las distancias 21 y 22.
            AdvanceTo(transition, 0.521f - 0.041f);

            Assert.AreEqual(LevelTransitionStage.Wave, transition.Stage);
            Assert.IsFalse(transition.RippleFlashesAt(5), "cerca de la cabeza ya pasó");
            Assert.IsFalse(transition.RippleFlashesAt(20));
            Assert.IsTrue(transition.RippleFlashesAt(21));
            Assert.IsTrue(transition.RippleFlashesAt(22));
            Assert.IsFalse(transition.RippleFlashesAt(23), "lejos todavía no llegó");
            Assert.AreEqual(LevelWaveCell.Settled, transition.WaveCellAt(2), "la ola de la víbora ya terminó");
        }

        [Test]
        public void Final_TerminaEnElCartelSinCambiarDeNivel()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartFinale(4, 10);

            float shown = AdvanceUntil(transition, LevelTransitionChange.OpenPanel);

            Assert.AreEqual(transition.Duration, shown, 1e-4f);
            Assert.IsFalse(transition.RippleFlashesAt(10), "al abrirse el cartel no queda nada en magenta");
        }

        // ---------------- saltear (criterio 23) ----------------

        [Test]
        public void Saltear_LaCelebracion_AbreElCartelEnSeguida()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(6);
            AdvanceTo(transition, 0.05f);

            transition.Skip();

            Assert.AreEqual(LevelTransitionChange.OpenPanel, transition.Advance(0f));
            Assert.AreEqual(LevelWaveCell.Settled, transition.WaveCellAt(5), "como si la ola hubiera terminado");
            Assert.IsFalse(transition.IsPlaying);
        }

        [Test]
        public void Saltear_AntesDelCambioDeNivel_NoLoSaltea()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();
            AdvanceTo(transition, 0.02f);

            transition.Skip();

            Assert.IsTrue(transition.IsPlaying, "faltan informar el cambio y el final");
            Assert.AreEqual(LevelTransitionChange.SwapLevel, transition.Advance(0f), "primero el cambio de nivel");
            Assert.AreEqual(LevelTransitionChange.Done, transition.Advance(0f), "después el nivel listo");
            Assert.IsFalse(transition.IsPlaying);
            Assert.IsTrue(transition.HeadVisible && transition.BodyVisible);
            Assert.AreEqual(IntroReveal.Shown, transition.FoodReveal);
            Assert.AreEqual(LevelSweepCell.New, transition.SweepCellAt(0, 0));
        }

        [Test]
        public void Saltear_DespuesDelCambioDeNivel_NoLoRepite()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();
            AdvanceUntil(transition, LevelTransitionChange.SwapLevel);

            transition.Skip();

            Assert.AreEqual(LevelTransitionChange.Done, transition.Advance(0f));
        }

        [Test]
        public void Saltear_SinTransicion_NoHaceNada()
        {
            LevelTransition transition = Create(SpecTimings());

            transition.Skip();

            Assert.AreEqual(LevelTransitionChange.None, transition.Advance(0f));
        }

        [Test]
        public void UnCuadroLargo_InformaElCambioYElFinalEnOrden()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();

            Assert.AreEqual(LevelTransitionChange.SwapLevel, transition.Advance(5f), "un tirón de 5 s cruza todo");
            Assert.AreEqual(LevelTransitionChange.Done, transition.Advance(0.016f));
        }

        [Test]
        public void ConTodoEn0_IgualCambiaDeNivelYTermina()
        {
            LevelTransition sweep = Create(new MenuTimings());
            sweep.StartSweep();

            Assert.AreEqual(0f, sweep.Duration);
            Assert.AreEqual(LevelTransitionChange.SwapLevel, sweep.Advance(0f));
            Assert.AreEqual(LevelTransitionChange.Done, sweep.Advance(0f));

            LevelTransition celebrate = Create(new MenuTimings());
            celebrate.StartCelebrate(3);

            Assert.AreEqual(LevelTransitionChange.OpenPanel, celebrate.Advance(0f));
        }

        // ---------------- detener ----------------

        [Test]
        public void Detener_DespuesDelCartel_ElTableroVuelveAVerseComoSiempre()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(3);
            AdvanceUntil(transition, LevelTransitionChange.OpenPanel);

            transition.Stop();

            Assert.AreEqual(LevelTransitionKind.None, transition.Kind);
            Assert.AreEqual(LevelWaveCell.Normal, transition.WaveCellAt(0));
            Assert.IsFalse(transition.CounterFlashing);
        }

        [Test]
        public void Detener_ElBarridoAMitad_NoInformaNadaMas()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();
            AdvanceTo(transition, 0.3f);

            transition.Stop();

            Assert.AreEqual(LevelTransitionChange.None, transition.Advance(1f));
            Assert.AreEqual(LevelSweepCell.New, transition.SweepCellAt(Columns - 1, Rows - 1));
            Assert.IsTrue(transition.HeadVisible && transition.BodyVisible);
        }

        [Test]
        public void EmpezarOtra_ReiniciaElReloj()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(3);
            AdvanceUntil(transition, LevelTransitionChange.OpenPanel);

            transition.StartSweep();

            Assert.AreEqual(LevelTransitionStage.PanelClose, transition.Stage);
            Assert.AreEqual(0f, transition.ShownTime);
            Assert.AreEqual(LevelWaveCell.Normal, transition.WaveCellAt(0), "la víbora verde claro era del nivel anterior");
            Assert.AreEqual(LevelTransitionChange.SwapLevel, AdvanceUntilAny(transition));
        }

        private static LevelTransitionChange AdvanceUntilAny(LevelTransition transition)
        {
            for (int frame = 0; frame < 1000; frame++)
            {
                LevelTransitionChange change = transition.Advance(0.01f);

                if (change != LevelTransitionChange.None && change != LevelTransitionChange.Redraw)
                    return change;
            }

            return LevelTransitionChange.None;
        }

        // ---------------- sonido (tarea 17) ----------------

        /// <summary>Corre la transición de a 10 ms hasta el final y anota cuándo suena cada cosa.</summary>
        private static System.Collections.Generic.List<(MenuSound sound, float at)> SoundsUntilEnd(LevelTransition transition)
        {
            var sounds = new System.Collections.Generic.List<(MenuSound, float)>();

            for (int frame = 0; frame < 1000 && transition.IsPlaying; frame++)
            {
                transition.Advance(0.01f, out MenuSound sound);

                if (sound != MenuSound.None)
                    sounds.Add((sound, transition.ShownTime));
            }

            return sounds;
        }

        [Test]
        public void Celebracion_ElArpegioSuenaUnaVezCuandoArrancaLaOla()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartCelebrate(10);

            var sounds = SoundsUntilEnd(transition);

            Assert.AreEqual(1, sounds.Count, "un solo sonido: el de comer y el del cartel los pone el bootstrap");
            Assert.AreEqual(MenuSound.LevelCompleteArpeggio, sounds[0].sound);
            Assert.AreEqual(0.2f, sounds[0].at, 1e-4f, "al terminar los 200 ms quieto");
        }

        [Test]
        public void Final_SuenaElArpegioDelFinalEnLugarDelDeCompletado()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartFinale(10, 40);

            var sounds = SoundsUntilEnd(transition);

            Assert.AreEqual(1, sounds.Count);
            Assert.AreEqual(MenuSound.FinaleArpeggio, sounds[0].sound);
        }

        [Test]
        public void ConElCongelamientoEn0_ElArpegioIgualSuena()
        {
            MenuTimings timings = SpecTimings();
            timings.LevelCompleteFreeze = 0f;
            LevelTransition transition = Create(timings);
            transition.StartCelebrate(3);

            transition.Advance(0f, out MenuSound sound);

            Assert.AreEqual(MenuSound.LevelCompleteArpeggio, sound);
        }

        [Test]
        public void Barrido_TicCada4DiagonalesYElBlipDeLaManzanaAlFinal()
        {
            MenuTimings timings = SpecTimings();
            timings.FrameTickEvery = 4;
            LevelTransition transition = Create(timings);
            transition.StartSweep();

            var sounds = SoundsUntilEnd(transition);
            int ticks = 0;

            foreach ((MenuSound sound, float at) in sounds)
            {
                if (sound != MenuSound.IntroFrameTick)
                    continue;

                ticks++;
                Assert.That(at, Is.InRange(0.1f, 0.5f), "solo mientras barre");
            }

            // 📖 76 diagonales de frente en 10 saltos del reloj: casi 2 tics por salto, y suena uno.
            Assert.That(ticks, Is.InRange(8, 19), "el tic del marco, a lo largo del barrido");

            Assert.AreEqual(MenuSound.LevelFirstFood, sounds[sounds.Count - 1].sound, "lo último que suena");
            Assert.AreEqual(0.68f, sounds[sounds.Count - 1].at, 1e-4f,
                "cuando destella la manzana: el primer salto del reloj de 40 ms desde los 660 ms");
        }

        [Test]
        public void Barrido_SinTicEnElMenuConfig_SoloSuenaLaManzana()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();

            var sounds = SoundsUntilEnd(transition);

            Assert.AreEqual(1, sounds.Count, "FrameTickEvery en 0 apaga el tic");
            Assert.AreEqual(MenuSound.LevelFirstFood, sounds[0].sound);
        }

        [TestCase(LevelTransitionKind.Celebrate)]
        [TestCase(LevelTransitionKind.Sweep)]
        public void Saltear_NoSuenaLoSalteado(LevelTransitionKind kind)
        {
            MenuTimings timings = SpecTimings();
            timings.FrameTickEvery = 4;
            LevelTransition transition = Create(timings);

            if (kind == LevelTransitionKind.Sweep)
                transition.StartSweep();
            else
                transition.StartCelebrate(5);

            transition.Advance(0.01f);
            transition.Skip();

            Assert.IsEmpty(SoundsUntilEnd(transition), "como al saltear la intro: ni arpegio ni manzana");
        }

        [Test]
        public void SinEmpezar_NoSuenaNada()
        {
            LevelTransition transition = Create(SpecTimings());

            transition.Advance(1f, out MenuSound sound);

            Assert.AreEqual(MenuSound.None, sound);
        }

        // ---------------- redibujos y memoria (criterio 24) ----------------

        [Test]
        public void DentroDelMismoSalto_NoPideRedibujar()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartSweep();
            AdvanceTo(transition, 0.201f);

            Assert.AreEqual(LevelTransitionChange.None, transition.Advance(0.01f));
            Assert.AreEqual(LevelTransitionChange.None, transition.Advance(0.01f));
            Assert.AreEqual(LevelTransitionChange.Redraw, transition.Advance(0.02f), "pasó al salto siguiente y el frente avanzó");
        }

        [TestCase(LevelTransitionKind.Celebrate)]
        [TestCase(LevelTransitionKind.Sweep)]
        [TestCase(LevelTransitionKind.Finale)]
        public void ComoMucho25RedibujosPorSegundo(LevelTransitionKind kind)
        {
            LevelTransition transition = Create(SpecTimings());

            if (kind == LevelTransitionKind.Celebrate)
                transition.StartCelebrate(20);
            else if (kind == LevelTransitionKind.Finale)
                transition.StartFinale(20, 60);
            else
                transition.StartSweep();

            int redraws = 0;
            int frames = 0;

            while (transition.IsPlaying && frames < 10000)
            {
                if (transition.Advance(0.001f) != LevelTransitionChange.None)
                    redraws++;
                frames++;
            }

            Assert.IsFalse(transition.IsPlaying);
            Assert.LessOrEqual(redraws, (int)Math.Ceiling(transition.Duration * 25f) + 2);
            Assert.Greater(redraws, 5, "algo se mueve: hay redibujos");
        }

        [Test]
        public void AvanzarYPreguntar_NoAlocaMemoria()
        {
            LevelTransition transition = Create(SpecTimings());
            transition.StartFinale(10, 40);
            AdvanceTo(transition, 0.25f);

            TestDelegate frame = () =>
            {
                transition.Advance(0.04f);
                transition.WaveCellAt(3);
                transition.RippleFlashesAt(4);
                transition.SweepCellAt(10, 10);
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }
    }
}
