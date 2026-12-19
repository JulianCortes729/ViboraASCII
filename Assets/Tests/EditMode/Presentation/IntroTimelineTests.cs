using System;
using NUnit.Framework;
using Vibora.Core;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// La intro en el cuadro de 42×27 celdas. Tarea 16: negro, '@' en la esquina,
    /// víboras que construyen el marco y barrido del piso. Tarea 17: panel, título,
    /// víbora del título que come y revelado. Tarea 18: la intro corta.
    /// </summary>
    /// <remarks>
    /// 📖 El reloj de la intro avanza de a 40 ms: los tiempos de los tests caen un poco
    /// después de un múltiplo de 40 ms para saber qué instante se muestra.
    /// Con los valores de la spec: negro 0-200, anticipación 200-440, marco 440-1278, cierre
    /// hasta 1428, piso hasta 1828, panel 1928-2278 (se parte a los 2078), título
    /// 2378-2978, glitch a los 3078, víbora del título 3178-3673 (come), cursor a los 3833
    /// y fin a los 4053 ms.
    /// </remarks>
    [TestFixture]
    public sealed class IntroTimelineTests
    {
        private const int Columns = 42;
        private const int Rows = 27;

        /// <summary>Los valores iniciales del MenuConfig (tabla de parámetros de la spec).</summary>
        private static MenuTimings SpecTimings() => new MenuTimings
        {
            Black = 0.2f,
            AnticipationBlinks = 2,
            AnticipationBlink = 0.08f,
            BuilderSpeed = 84f,
            BuilderEaseStart = 0.6f,
            BuilderEaseEnd = 1.4f,
            BuilderLength = 4,
            CornerBrake = 0.04f,
            FrameTickEvery = 4,
            FrameCloseFlash = 0.08f,
            FloorSweep = 0.4f,
            FloorSweepThickness = 2,
            Pause1 = 0.15f,
            Pause2 = 0.1f,
            PanelLine = 0.15f,
            PanelOpen = 0.2f,
            Pause3 = 0.1f,
            TitleLetter = 0.06f,
            NoiseGlyphsPerLetter = 2,
            NoiseGlyph = 0.02f,
            TitleGlitches = 1,
            Glitch = 0.04f,
            Pause4 = 0.2f,
            TitleSnakeStep = 0.045f,
            RevealItem1 = 0.04f,
            RevealItem2 = 0.08f,
            RevealItem3 = 0.12f,
            RevealCursor = 0.16f,
            RevealHud = 0.2f,
            RevealHelp = 0.32f,
            RevealFlash = 0.06f,
            ShortIntro = 0.6f,
        };

        private static IntroTimeline Started(MenuTimings timings, int columns = Columns, int rows = Rows)
        {
            var intro = new IntroTimeline(timings, columns, rows);
            intro.Start();
            return intro;
        }

        /// <summary>Avanza hasta el instante <paramref name="time"/> desde el arranque, de a 10 ms.</summary>
        private static void AdvanceTo(IntroTimeline intro, float time)
        {
            float done = 0f;

            while (done + 0.01f <= time)
            {
                intro.Advance(0.01f, out _);
                done += 0.01f;
            }

            intro.Advance(time - done, out _);
        }

        /// <summary>Columna de la cabeza en una fila, o -1.</summary>
        private static int HeadInRow(IntroTimeline intro, int row)
        {
            for (int x = 0; x < Columns; x++)
            {
                if (intro.CellAt(x, row) == IntroCell.BuilderHead)
                    return x;
            }

            return -1;
        }

        private static int HeadInColumn(IntroTimeline intro, int column)
        {
            for (int y = 0; y < Rows; y++)
            {
                if (intro.CellAt(column, y) == IntroCell.BuilderHead)
                    return y;
            }

            return -1;
        }

        private static bool IsBorder(int x, int y, int columns = Columns, int rows = Rows)
            => x == 0 || y == 0 || x == columns - 1 || y == rows - 1;

        // ---------------- duración y arranque ----------------

        /// <summary>Avanza de a 10 ms hasta que la intro llega a esa etapa. Devuelve el tiempo transcurrido.</summary>
        private static float AdvanceUntil(IntroTimeline intro, IntroStage stage)
        {
            float elapsed = 0f;

            while (intro.Stage < stage && intro.IsPlaying && elapsed < 10f)
            {
                intro.Advance(0.01f, out _);
                elapsed += 0.01f;
            }

            return elapsed;
        }

        [Test]
        public void ConLosValoresDeLaSpec_ElPisoTerminaCercaDe1790ms()
        {
            IntroTimeline intro = Started(SpecTimings());

            // 📖 La tabla de la spec dice 1790; las víboras tardan unos ms más por los frenos.
            Assert.AreEqual(1.79f, AdvanceUntil(intro, IntroStage.FloorPause), 0.06f);
        }

        // 📖 La spec: el menú completo a los 3960 ms. Acá termina cuando se apaga el destello
        //    de la ayuda (60 ms más), y las víboras del marco suman unos 40 ms de frenos.
        [Test]
        public void ConLosValoresDeLaSpec_DuraUnos4Segundos()
        {
            var intro = new IntroTimeline(SpecTimings(), Columns, Rows);

            Assert.AreEqual(4.05f, intro.Duration, 0.05f);
        }

        [Test]
        public void AlEmpezar_TodoNegro()
        {
            IntroTimeline intro = Started(SpecTimings());

            Assert.IsTrue(intro.IsPlaying);
            Assert.AreEqual(IntroStage.Black, intro.Stage);

            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                    Assert.AreEqual(IntroCell.Blank, intro.CellAt(x, y), $"({x}, {y})");
        }

        [Test]
        public void ConTodosLosTiemposEnCero_NoHayIntro()
        {
            IntroTimeline intro = Started(new MenuTimings());

            Assert.AreEqual(0f, intro.Duration);
            Assert.IsFalse(intro.IsPlaying);
            Assert.AreEqual(IntroStage.Done, intro.Stage);
        }

        [Test]
        public void UnCuadroSinTamano_NoSePuedeCrear()
        {
            TestDelegate create = () => new IntroTimeline(SpecTimings(), 0, Rows);

            Assert.Throws<ArgumentOutOfRangeException>(create);
        }

        // ---------------- anticipación ----------------

        [Test]
        public void Anticipacion_LaArrobaParpadeaEnLaEsquina()
        {
            IntroTimeline intro = Started(SpecTimings());

            AdvanceTo(intro, 0.201f);
            Assert.AreEqual(IntroStage.Anticipation, intro.Stage);
            Assert.AreEqual(IntroCell.BuilderHead, intro.CellAt(0, 0), "200-280: prendida");
            Assert.AreEqual(IntroCell.Blank, intro.CellAt(1, 0));

            intro.Advance(0.08f, out _);
            Assert.AreEqual(IntroCell.Blank, intro.CellAt(0, 0), "280-360: apagada");

            intro.Advance(0.08f, out _);
            Assert.AreEqual(IntroCell.BuilderHead, intro.CellAt(0, 0), "360-440: prendida otra vez");
        }

        // ---------------- marco ----------------

        [Test]
        public void AlEmpezarElMarco_LasDosVivorasSalenDeLaEsquina()
        {
            IntroTimeline intro = Started(SpecTimings());

            AdvanceTo(intro, 0.441f);

            Assert.AreEqual(IntroStage.Frame, intro.Stage);
            Assert.AreEqual(IntroCell.BuilderHead, intro.CellAt(0, 0), "la '@' de la anticipación es la que arranca");
        }

        [Test]
        public void LasConstructoras_DejanElMarcoDetras()
        {
            IntroTimeline intro = Started(SpecTimings());

            AdvanceTo(intro, 0.641f);
            Assert.AreEqual(IntroStage.Frame, intro.Stage);

            // A va por la fila de arriba hacia la derecha.
            int headA = HeadInRow(intro, 0);
            Assert.That(headA, NUnit.Framework.Is.InRange(5, Columns - 2), "A va por la fila de arriba");

            for (int x = 1; x <= 3; x++)
                Assert.AreEqual(IntroCell.BuilderBody, intro.CellAt(headA - x, 0), $"cuerpo de A, {x} detrás de la cabeza");

            for (int x = 0; x < headA - 3; x++)
                Assert.AreEqual(IntroCell.Wall, intro.CellAt(x, 0), $"marco que dejó A en la columna {x}");

            for (int x = headA + 1; x < Columns; x++)
                Assert.AreEqual(IntroCell.Blank, intro.CellAt(x, 0), $"todavía no llegó a la columna {x}");

            // B baja por la izquierda.
            int headB = HeadInColumn(intro, 0);
            Assert.That(headB, NUnit.Framework.Is.InRange(5, Rows - 2), "B baja por la izquierda");
            Assert.AreEqual(IntroCell.BuilderBody, intro.CellAt(0, headB - 1));
            Assert.AreEqual(IntroCell.Blank, intro.CellAt(0, headB + 1));

            Assert.AreEqual(IntroCell.Blank, intro.CellAt(10, 10), "el interior sigue negro");
        }

        // 📖 Ease-in: en cada tramo arranca lenta y acelera. En los primeros 200 ms del tramo
        //    recorre menos que en los 200 siguientes.
        [Test]
        public void LasConstructoras_AceleranEnCadaTramo()
        {
            IntroTimeline intro = Started(SpecTimings());

            AdvanceTo(intro, 0.641f);
            int first = HeadInRow(intro, 0);

            intro.Advance(0.2f, out _);
            int second = HeadInRow(intro, 0);

            Assert.Greater(second - first, first, $"primeros 200 ms: {first} celdas; siguientes: {second - first}");
        }

        [Test]
        public void EnLaEsquina_LaCabezaSeFrena()
        {
            // 📖 Sin negro ni anticipación, a velocidad pareja de 100 celdas/s y con un freno
            //    largo: A llega a la esquina de arriba a la derecha a los 0,41 s y espera ahí
            //    hasta los 0,81.
            MenuTimings timings = SpecTimings();
            timings.Black = 0f;
            timings.AnticipationBlinks = 0;
            timings.BuilderSpeed = 100f;
            timings.BuilderEaseStart = 1f;
            timings.BuilderEaseEnd = 1f;
            timings.CornerBrake = 0.4f;
            IntroTimeline intro = Started(timings);

            AdvanceTo(intro, 0.521f);
            Assert.AreEqual(IntroCell.BuilderHead, intro.CellAt(Columns - 1, 0), "llegó a la esquina");

            intro.Advance(0.24f, out _);
            Assert.AreEqual(IntroCell.BuilderHead, intro.CellAt(Columns - 1, 0), "sigue frenada");

            // 📖 A los 0,84 (el salto siguiente del reloj) ya bajó 3 celdas: la esquina es el
            //    último segmento del cuerpo que la sigue.
            intro.Advance(0.08f, out _);
            Assert.AreEqual(IntroCell.BuilderBody, intro.CellAt(Columns - 1, 0), "ya dobló y baja por la derecha");
            Assert.AreEqual(IntroCell.BuilderHead, intro.CellAt(Columns - 1, 3));
        }

        [Test]
        public void AlJuntarse_ElMarcoQuedaCerradoYDestellaAbajoALaDerecha()
        {
            IntroTimeline intro = Started(SpecTimings());
            MenuSound closeSound = MenuSound.None;

            while (intro.Stage != IntroStage.FrameClose)
                intro.Advance(0.01f, out closeSound);

            Assert.AreEqual(MenuSound.IntroFrameClose, closeSound, "suena al juntarse");

            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    IntroCell expected = !IsBorder(x, y) ? IntroCell.Blank
                        : x == Columns - 1 && y == Rows - 1 ? IntroCell.WallFlash
                        : IntroCell.Wall;

                    Assert.AreEqual(expected, intro.CellAt(x, y), $"({x}, {y})");
                }
            }

            intro.Advance(0.08f, out _);
            Assert.AreEqual(IntroCell.Wall, intro.CellAt(Columns - 1, Rows - 1), "a los 80 ms el destello se apaga");
        }

        [Test]
        public void ElTicDelMarco_SuenaMasOMenosCada4Celdas()
        {
            IntroTimeline intro = Started(SpecTimings());
            int ticks = 0;

            while (intro.Stage != IntroStage.FrameClose)
            {
                intro.Advance(0.01f, out MenuSound sound);
                if (sound == MenuSound.IntroFrameTick)
                    ticks++;
            }

            // 📖 67 celdas de A / 4 = 16 tics. Si en un salto de 40 ms pasa dos veces por un
            //    múltiplo de 4, suena uno solo.
            Assert.That(ticks, NUnit.Framework.Is.InRange(10, 16));
        }

        [Test]
        public void ConElTicEnCero_ElMarcoNoSuena()
        {
            MenuTimings timings = SpecTimings();
            timings.FrameTickEvery = 0;
            IntroTimeline intro = Started(timings);

            while (intro.Stage != IntroStage.FrameClose)
            {
                intro.Advance(0.01f, out MenuSound sound);
                Assert.AreNotEqual(MenuSound.IntroFrameTick, sound);
            }
        }

        [Test]
        public void EnUnCuadroChico_ElMarcoSeCierraIgual()
        {
            IntroTimeline intro = Started(SpecTimings(), columns: 10, rows: 6);

            while (intro.Stage != IntroStage.FrameClose)
                intro.Advance(0.01f, out _);

            for (int y = 0; y < 6; y++)
            {
                for (int x = 0; x < 10; x++)
                {
                    IntroCell cell = intro.CellAt(x, y);

                    if (IsBorder(x, y, 10, 6))
                        Assert.That(cell == IntroCell.Wall || cell == IntroCell.WallFlash, $"({x}, {y}) es {cell}");
                    else
                        Assert.AreEqual(IntroCell.Blank, cell, $"({x}, {y})");
                }
            }
        }

        // ---------------- piso ----------------

        [Test]
        public void ElPiso_SeBarreEnDiagonalConUnFrenteMagentaDeDos()
        {
            IntroTimeline intro = Started(SpecTimings());

            // 📖 El piso arranca a los 1428 ms: a los 1640 va por la mitad.
            AdvanceTo(intro, 1.641f);
            Assert.AreEqual(IntroStage.Floor, intro.Stage);

            int firstFront = -1;
            int fronts = 0;

            for (int diagonal = 0; diagonal <= (Columns - 3) + (Rows - 3); diagonal++)
            {
                IntroCell cell = CellOnDiagonal(intro, diagonal);

                if (cell == IntroCell.FloorFront)
                {
                    if (firstFront < 0)
                        firstFront = diagonal;
                    fronts++;
                }

                IntroCell expected = firstFront < 0 ? IntroCell.Floor
                    : diagonal < firstFront + 2 ? IntroCell.FloorFront
                    : IntroCell.Blank;

                Assert.AreEqual(expected, cell, $"diagonal {diagonal}");
            }

            Assert.AreEqual(2, fronts, "el frente tiene 2 diagonales");
            Assert.That(firstFront, NUnit.Framework.Is.InRange(20, 45), "va por la mitad");
            Assert.AreEqual(IntroCell.Wall, intro.CellAt(0, 5), "el marco sigue entero");
        }

        /// <summary>Lo que hay en una diagonal del interior; falla si no es igual en toda la diagonal.</summary>
        private static IntroCell CellOnDiagonal(IntroTimeline intro, int diagonal)
        {
            IntroCell? found = null;

            for (int y = 1; y < Rows - 1; y++)
            {
                int x = diagonal - (y - 1) + 1;
                if (x < 1 || x > Columns - 2)
                    continue;

                IntroCell cell = intro.CellAt(x, y);
                if (found.HasValue)
                    Assert.AreEqual(found.Value, cell, $"la diagonal {diagonal} no es pareja en ({x}, {y})");

                found = cell;
            }

            return found ?? IntroCell.Blank;
        }

        // ---------------- final y saltear ----------------

        [Test]
        public void AlTerminar_MarcoYPisoCompletosYYaNoCorre()
        {
            IntroTimeline intro = Started(SpecTimings());

            AdvanceTo(intro, intro.Duration + 0.05f);

            Assert.IsFalse(intro.IsPlaying);
            Assert.AreEqual(IntroStage.Done, intro.Stage);
            AssertFinished(intro);
        }

        [Test]
        public void Saltear_DejaTodoConstruidoEnElActo()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceTo(intro, 0.641f);

            intro.Skip();

            Assert.IsFalse(intro.IsPlaying);
            Assert.AreEqual(IntroStage.Done, intro.Stage);
            AssertFinished(intro);
            Assert.IsFalse(intro.Advance(0.1f, out _), "terminada, no cambia más");
        }

        [Test]
        public void Parar_LaCortaDondeEste()
        {
            IntroTimeline intro = Started(SpecTimings());

            intro.Stop();

            Assert.IsFalse(intro.IsPlaying);
            Assert.IsFalse(intro.Advance(1f, out _));
        }

        private static void AssertFinished(IntroTimeline intro)
        {
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                    Assert.AreEqual(IsBorder(x, y) ? IntroCell.Wall : IntroCell.Floor, intro.CellAt(x, y), $"({x}, {y})");
        }

        // ---------------- redibujos ----------------

        [Test]
        public void ElReloj_AvanzaDeA40ms()
        {
            IntroTimeline intro = Started(SpecTimings());

            intro.Advance(0.05f, out _);
            Assert.AreEqual(0.04f, intro.ShownTime, 0.0001f);

            intro.Advance(0.02f, out _);
            Assert.AreEqual(0.04f, intro.ShownTime, 0.0001f, "70 ms: sigue mostrando 40");

            intro.Advance(0.02f, out _);
            Assert.AreEqual(0.08f, intro.ShownTime, 0.0001f);
        }

        [Test]
        public void EnElNegro_NoPideRedibujar()
        {
            IntroTimeline intro = Started(SpecTimings());

            Assert.IsFalse(intro.Advance(0.05f, out _));
            Assert.IsFalse(intro.Advance(0.05f, out _));
        }

        [Test]
        public void DentroDelMismoSalto_NoPideRedibujar()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceTo(intro, 0.641f);

            Assert.IsFalse(intro.Advance(0.01f, out _));
            Assert.IsFalse(intro.Advance(0.01f, out _));
            Assert.IsTrue(intro.Advance(0.02f, out _), "pasó al salto siguiente y las víboras avanzaron");
        }

        // 📖 Criterio 21 (la parte de la intro): 25 redibujos por segundo o menos.
        [Test]
        public void ComoMucho25RedibujosPorSegundo()
        {
            IntroTimeline intro = Started(SpecTimings());
            int redraws = 0;
            int frames = 0;

            while (intro.IsPlaying && frames < 10000)
            {
                if (intro.Advance(0.001f, out _))
                    redraws++;
                frames++;
            }

            Assert.IsFalse(intro.IsPlaying);
            Assert.LessOrEqual(redraws, (int)Math.Ceiling(intro.Duration * 25f) + 1);
            Assert.Greater(redraws, 20, "las víboras y el piso se mueven: algo se redibuja");
        }

        [Test]
        public void AvanzarYPreguntar_NoAlocaMemoria()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceTo(intro, 0.641f);

            TestDelegate frame = () =>
            {
                intro.Advance(0.04f, out _);
                intro.CellAt(3, 0);
                intro.CellAt(0, 3);
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // ---------------- panel (tarea 17) ----------------

        [Test]
        public void ElPanel_PrimeroLaLineaDespuesSeParte()
        {
            IntroTimeline intro = Started(SpecTimings());
            int splits = 0;

            Assert.AreEqual(0f, intro.PanelOpenness, "al empezar no hay panel");

            // 📖 2,0 s: la línea va creciendo (empezó a los 1928 ms).
            while (intro.ShownTime < 2.0f - 0.001f)
            {
                intro.Advance(0.01f, out MenuSound sound);
                splits += sound == MenuSound.IntroPanelSplit ? 1 : 0;
            }

            Assert.AreEqual(IntroStage.Panel, intro.Stage);
            Assert.That(intro.PanelOpenness, NUnit.Framework.Is.GreaterThan(0f).And.LessThan(MenuLayout.OpenLinePart));
            Assert.AreEqual(0, splits, "todavía no se partió");

            // 📖 2,2 s: los bordes se separan (se partió a los 2078).
            while (intro.ShownTime < 2.2f - 0.001f)
            {
                intro.Advance(0.01f, out MenuSound sound);
                splits += sound == MenuSound.IntroPanelSplit ? 1 : 0;
            }

            Assert.That(intro.PanelOpenness, NUnit.Framework.Is.GreaterThan(MenuLayout.OpenLinePart).And.LessThan(1f));
            Assert.AreEqual(1, splits, "suena una vez, al partirse");

            AdvanceUntil(intro, IntroStage.PanelPause);
            Assert.AreEqual(1f, intro.PanelOpenness);
        }

        // ---------------- título ----------------

        [Test]
        public void ElTitulo_SeTipeaLetraPorLetraConInterferenciaYUnBlipPorLetra()
        {
            IntroTimeline intro = Started(SpecTimings());

            // 📖 Desde la pausa de antes: el blip de la primera letra suena en el mismo salto
            //    en que empieza el título.
            AdvanceUntil(intro, IntroStage.PanelPause);

            int lastLength = intro.TitleLength;
            int noises = 0;
            int letters = 0;
            int lastVariant = -1;

            while (intro.Stage <= IntroStage.Title)
            {
                intro.Advance(0.01f, out MenuSound sound);

                Assert.GreaterOrEqual(intro.TitleLength, lastLength, "el título no se borra");
                lastLength = intro.TitleLength;

                if (intro.TitleNoise != CellKind.Empty)
                {
                    noises++;
                    CollectionAssert.Contains(
                        new[] { CellKind.Wall, CellKind.SnakeBody, CellKind.Food, CellKind.SnakeDead, CellKind.SnakeHead },
                        intro.TitleNoise, "la interferencia usa los glifos de la partida");
                    Assert.AreNotEqual(' ', MenuLayout.MainTitle[intro.TitleLength], "la interferencia cae donde va una letra");
                }

                if (sound == MenuSound.IntroTitleLetter)
                {
                    letters++;
                    Assert.AreEqual(lastVariant + 1, intro.SoundVariant, "cada blip es de la letra siguiente");
                    lastVariant = intro.SoundVariant;
                }
            }

            Assert.AreEqual(MenuLayout.MainTitle.Length, intro.TitleLength);
            Assert.AreEqual(CellKind.Empty, intro.TitleNoise);
            Assert.Greater(noises, 0, "se vio interferencia");
            Assert.AreEqual(10, letters, "un blip por cada una de las 10 letras");
        }

        [Test]
        public void ElGlitch_CorreElTituloUnaCeldaYVuelve()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceUntil(intro, IntroStage.TitleBreath);

            int glitchSounds = 0;
            bool shifted = false;

            while (intro.Stage == IntroStage.TitleBreath)
            {
                intro.Advance(0.01f, out MenuSound sound);
                glitchSounds += sound == MenuSound.IntroGlitch ? 1 : 0;
                shifted |= intro.TitleShift == IntroTimeline.GlitchShift;
            }

            Assert.IsTrue(shifted, "el título se corrió");
            Assert.AreEqual(0, intro.TitleShift, "y volvió");
            Assert.AreEqual(1, glitchSounds);
        }

        [Test]
        public void SinGlitches_ElTituloNoSeCorre()
        {
            MenuTimings timings = SpecTimings();
            timings.TitleGlitches = 0;
            IntroTimeline intro = Started(timings);

            while (intro.IsPlaying)
            {
                intro.Advance(0.01f, out MenuSound sound);
                Assert.AreEqual(0, intro.TitleShift);
                Assert.AreNotEqual(MenuSound.IntroGlitch, sound);
            }
        }

        // ---------------- víbora del título ----------------

        [Test]
        public void LaViboraDelTitulo_SaleDeLaParedYSeComeLaManzana()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceUntil(intro, IntroStage.TitleBreath);
            Assert.AreEqual(-1, intro.TitleSnakeHead, "todavía no salió");

            AdvanceUntil(intro, IntroStage.TitleSnake);
            Assert.AreEqual(28, intro.TitleSnakeHead, "la cabeza asoma junto a la pared izquierda del panel");
            Assert.IsTrue(intro.AppleVisible);

            int lastHead = intro.TitleSnakeHead;
            int eats = 0;

            while (intro.Stage == IntroStage.TitleSnake || intro.Stage == IntroStage.Reveal && eats == 0)
            {
                intro.Advance(0.01f, out MenuSound sound);

                int moved = intro.TitleSnakeHead - lastHead;
                Assert.IsTrue(moved == 0 || moved == 2 || moved == 4, $"avanza de a una celda (se movió {moved} columnas)");
                lastHead = intro.TitleSnakeHead;

                if (intro.JustAte)
                {
                    eats++;
                    Assert.AreEqual(MenuSound.IntroEat, sound);
                }
            }

            Assert.AreEqual(1, eats);
            Assert.AreEqual(50, intro.TitleSnakeHead, "terminó en su lugar: columnas 32 a 50");
            Assert.IsFalse(intro.AppleVisible, "se la comió");
        }

        // ---------------- revelado ----------------

        [Test]
        public void ElRevelado_VaEnOrdenYCadaParteDestellaAlAparecer()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceUntil(intro, IntroStage.Reveal);

            int parts = System.Enum.GetValues(typeof(IntroPart)).Length;
            float[] firstSeen = new float[parts];
            bool[] flashed = new bool[parts];
            System.Array.Fill(firstSeen, -1f);

            float elapsed = 0f;

            while (intro.IsPlaying)
            {
                for (int i = 0; i < parts; i++)
                {
                    IntroReveal reveal = intro.RevealOf((IntroPart)i);

                    if (reveal != IntroReveal.Hidden && firstSeen[i] < 0f)
                        firstSeen[i] = elapsed;

                    flashed[i] |= reveal == IntroReveal.Flashing;
                }

                intro.Advance(0.01f, out _);
                elapsed += 0.01f;
            }

            for (int i = 0; i < parts; i++)
            {
                Assert.GreaterOrEqual(firstSeen[i], 0f, $"{(IntroPart)i} apareció");
                Assert.IsTrue(flashed[i], $"{(IntroPart)i} destelló al aparecer");

                if (i > 0)
                    Assert.Greater(firstSeen[i], firstSeen[i - 1], $"{(IntroPart)i} aparece después de {(IntroPart)(i - 1)}");
            }

            for (int i = 0; i < parts; i++)
                Assert.AreEqual(IntroReveal.Shown, intro.RevealOf((IntroPart)i), "al terminar, todo en su color");
        }

        // 📖 Criterio 1: a los 3,8 s el menú responde.
        [Test]
        public void ElMenuResponde_CuandoEntraElCursor()
        {
            IntroTimeline intro = Started(SpecTimings());
            float elapsed = 0f;

            while (!intro.IsInteractive && elapsed < 10f)
            {
                intro.Advance(0.01f, out _);
                elapsed += 0.01f;
            }

            Assert.AreEqual(3.8f, elapsed, 0.06f);
            Assert.IsTrue(intro.IsPlaying, "todavía faltan el HUD y la ayuda");
            Assert.AreEqual(IntroReveal.Hidden, intro.RevealOf(IntroPart.Hud));
        }

        [Test]
        public void Saltear_DejaElMenuArmado()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceTo(intro, 2.5f);

            intro.Skip();

            Assert.AreEqual(1f, intro.PanelOpenness);
            Assert.AreEqual(MenuLayout.MainTitle.Length, intro.TitleLength);
            Assert.AreEqual(CellKind.Empty, intro.TitleNoise);
            Assert.AreEqual(0, intro.TitleShift);
            Assert.AreEqual(50, intro.TitleSnakeHead);
            Assert.IsFalse(intro.AppleVisible);
            Assert.IsFalse(intro.JustAte, "saltear no dispara el rayo");
            Assert.IsTrue(intro.IsInteractive);

            for (int i = 0; i < System.Enum.GetValues(typeof(IntroPart)).Length; i++)
                Assert.AreEqual(IntroReveal.Shown, intro.RevealOf((IntroPart)i));
        }

        [Test]
        public void LaSegundaParte_NoAlocaMemoria()
        {
            IntroTimeline intro = Started(SpecTimings());
            AdvanceTo(intro, 2.5f);

            TestDelegate frame = () =>
            {
                intro.Advance(0.04f, out _);
                intro.RevealOf(IntroPart.Item1);
                _ = intro.TitleLength + intro.TitleSnakeHead;
            };

            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }

        // ---------------- intro corta (tarea 18) ----------------
        // 📖 Con 600 ms: el panel que había se cierra hasta los 100, el barrido va de 100 a 300,
        //    el panel se abre de 300 a 450 y a los 450 aparece el menú, con el cursor a los 540.
        //    Con el reloj de 40 ms, cada cosa se ve en el primer salto después de su hora.

        private static IntroTimeline StartedShort(MenuScreen closing = MenuScreen.ConfirmQuitToMenu, MenuTimings? timings = null)
        {
            var intro = new IntroTimeline(timings ?? SpecTimings(), Columns, Rows);
            intro.StartShort(closing);
            return intro;
        }

        [Test]
        public void IntroCorta_Dura600msYTerminaSola()
        {
            IntroTimeline intro = StartedShort();

            Assert.AreEqual(0.6f, intro.Duration, 0.0001f, "la corta dura 600 ms o menos");

            AdvanceTo(intro, 0.59f);
            Assert.IsTrue(intro.IsPlaying);

            intro.Advance(0.02f, out _);
            Assert.IsFalse(intro.IsPlaying);
            Assert.AreEqual(IntroStage.Done, intro.Stage);
            Assert.IsFalse(intro.ShowsBoard);
        }

        [Test]
        public void IntroCorta_AlEmpezar_SeVeLaPartidaYElPanelQueHabia()
        {
            IntroTimeline intro = StartedShort(MenuScreen.ConfirmQuitToMenu);

            Assert.AreEqual(IntroStage.PanelClose, intro.Stage);
            Assert.IsTrue(intro.ShowsBoard, "detrás se ve la partida");
            Assert.AreEqual(MenuScreen.ConfirmQuitToMenu, intro.ClosingScreen);
            Assert.That(intro.ClosingOpenness, NUnit.Framework.Is.InRange(0.9f, 1f), "el cartel recién empieza a cerrarse");
            Assert.AreEqual(0f, intro.PanelOpenness, "el panel del menú todavía no está");
            Assert.AreEqual(IntroCell.Game, intro.CellAt(10, 10), "el interior es la partida");
            Assert.AreEqual(IntroCell.Wall, intro.CellAt(0, 5));
            Assert.AreEqual(IntroCell.Wall, intro.CellAt(20, 0));
            Assert.AreEqual(IntroReveal.Shown, intro.RevealOf(IntroPart.Hud), "el HUD pasa a BEST n en el primer cuadro");
            Assert.AreEqual(IntroReveal.Hidden, intro.RevealOf(IntroPart.Help));
            Assert.AreEqual(IntroReveal.Hidden, intro.RevealOf(IntroPart.Item1));
            Assert.AreEqual(0, intro.TitleLength);
            Assert.AreEqual(-1, intro.TitleSnakeHead);
            Assert.IsFalse(intro.IsInteractive);
        }

        [Test]
        public void IntroCorta_DesdeElFinDePartida_NoHayPanelQueCerrar()
        {
            IntroTimeline intro = StartedShort(MenuScreen.None);

            Assert.AreEqual(MenuScreen.None, intro.ClosingScreen);
            Assert.AreEqual(IntroStage.PanelClose, intro.Stage, "los tiempos son los mismos");
            Assert.IsTrue(intro.ShowsBoard);
        }

        [Test]
        public void IntroCorta_ElPanelQueHabia_SeCierraEnLos100msYDespuesNoSeVe()
        {
            IntroTimeline intro = StartedShort();
            float last = intro.ClosingOpenness;

            while (intro.Stage == IntroStage.PanelClose)
            {
                intro.Advance(0.01f, out _);

                if (intro.Stage == IntroStage.PanelClose)
                {
                    Assert.LessOrEqual(intro.ClosingOpenness, last, "se cierra, no se abre");
                    last = intro.ClosingOpenness;
                }
            }

            Assert.AreEqual(IntroStage.Floor, intro.Stage);
            Assert.AreEqual(0.12f, intro.ShownTime, 0.001f, "100 ms, en el primer salto del reloj después");
            Assert.AreEqual(0f, intro.ClosingOpenness);
            Assert.Less(last, 0.5f, "llegó a verse casi cerrado");
        }

        [Test]
        public void IntroCorta_ElBarrido_BorraLaPartidaYDejaPisoLimpio()
        {
            IntroTimeline intro = StartedShort();

            // 📖 El barrido va de 100 a 300: a los 200 va por la mitad.
            AdvanceTo(intro, 0.201f);
            Assert.AreEqual(IntroStage.Floor, intro.Stage);
            Assert.IsTrue(intro.ShowsBoard, "delante del barrido sigue la partida");

            int firstFront = -1;
            int fronts = 0;

            for (int diagonal = 0; diagonal <= (Columns - 3) + (Rows - 3); diagonal++)
            {
                IntroCell cell = CellOnDiagonal(intro, diagonal);

                if (cell == IntroCell.FloorFront)
                {
                    if (firstFront < 0)
                        firstFront = diagonal;
                    fronts++;
                }

                IntroCell expected = firstFront < 0 ? IntroCell.Floor
                    : diagonal < firstFront + 2 ? IntroCell.FloorFront
                    : IntroCell.Game;

                Assert.AreEqual(expected, cell, $"diagonal {diagonal}");
            }

            Assert.AreEqual(2, fronts, "el frente magenta tiene 2 diagonales, como el del piso");
            Assert.That(firstFront, NUnit.Framework.Is.InRange(20, 45), "va por la mitad");

            AdvanceTo(intro, 0.12f);
            Assert.AreEqual(IntroStage.Panel, intro.Stage);
            Assert.IsFalse(intro.ShowsBoard, "la partida ya se borró");

            for (int y = 1; y < Rows - 1; y++)
            {
                for (int x = 1; x < Columns - 1; x++)
                    Assert.AreEqual(IntroCell.Floor, intro.CellAt(x, y), $"piso limpio en ({x}, {y})");
            }
        }

        [Test]
        public void IntroCorta_ElPanelSeAbreYElMenuRespondeALos450ms()
        {
            IntroTimeline intro = StartedShort();

            // 📖 Criterio 13: usable a los 450 ms. Con el reloj de 40 ms se ve a los 480.
            AdvanceTo(intro, 0.321f);
            Assert.AreEqual(IntroStage.Panel, intro.Stage);
            Assert.That(intro.PanelOpenness, NUnit.Framework.Is.GreaterThan(0f).And.LessThan(MenuLayout.OpenLinePart),
                "primero la línea");

            float elapsed = 0.321f;
            float lastOpenness = intro.PanelOpenness;

            while (!intro.IsInteractive && elapsed < 1f)
            {
                intro.Advance(0.01f, out _);
                elapsed += 0.01f;

                Assert.GreaterOrEqual(intro.PanelOpenness, lastOpenness, "el panel solo se abre");
                lastOpenness = intro.PanelOpenness;
            }

            Assert.AreEqual(0.48f, intro.ShownTime, 0.001f, "responde en el primer salto después de los 450 ms");
            Assert.AreEqual(1f, intro.PanelOpenness);
            Assert.AreEqual(MenuLayout.MainTitle.Length, intro.TitleLength, "el título aparece de una");
            Assert.AreEqual(50, intro.TitleSnakeHead, "la víbora del título aparece en su lugar");
            Assert.IsFalse(intro.AppleVisible, "en la corta no hay manzana");
            Assert.AreEqual(CellKind.Empty, intro.TitleNoise);
            Assert.AreEqual(IntroReveal.Shown, intro.RevealOf(IntroPart.Item1));
            Assert.AreEqual(IntroReveal.Shown, intro.RevealOf(IntroPart.Help), "la ayuda aparece cuando el menú responde");
            Assert.AreEqual(IntroReveal.Hidden, intro.RevealOf(IntroPart.Cursor), "el cursor entra después");
            Assert.IsTrue(intro.IsPlaying);
        }

        [Test]
        public void IntroCorta_LosItemsAparecenEnOrdenYElCursorALos540ms()
        {
            IntroTimeline intro = StartedShort();
            var firstSeen = new float[System.Enum.GetValues(typeof(IntroPart)).Length];
            Array.Fill(firstSeen, -1f);
            int cursorEntries = 0;

            while (intro.IsPlaying)
            {
                intro.Advance(0.01f, out _);
                cursorEntries += intro.CursorJustEntered ? 1 : 0;

                for (int i = 0; i < firstSeen.Length; i++)
                {
                    IntroReveal reveal = intro.RevealOf((IntroPart)i);
                    Assert.AreNotEqual(IntroReveal.Flashing, reveal, "en la corta no destella nada: no hay rayo");

                    if (firstSeen[i] < 0f && reveal != IntroReveal.Hidden)
                        firstSeen[i] = intro.ShownTime;
                }
            }

            float item1 = firstSeen[(int)IntroPart.Item1];
            float item2 = firstSeen[(int)IntroPart.Item2];
            float item3 = firstSeen[(int)IntroPart.Item3];
            float cursor = firstSeen[(int)IntroPart.Cursor];

            Assert.AreEqual(0.48f, item1, 0.001f);
            Assert.LessOrEqual(item1, item2);
            Assert.Less(item2, item3, "SALIR después que OPCIONES");
            Assert.Less(item3, cursor, "el cursor al final");
            Assert.AreEqual(0.56f, cursor, 0.001f, "540 ms, en el primer salto después");
            Assert.AreEqual(1, cursorEntries, "el cursor entra una sola vez");
        }

        [Test]
        public void IntroCorta_NoSuenaNiDisparaElRayo()
        {
            IntroTimeline intro = StartedShort();

            while (intro.IsPlaying)
            {
                intro.Advance(0.01f, out MenuSound sound);

                Assert.AreEqual(MenuSound.None, sound, $"a los {intro.ShownTime:0.00} s");
                Assert.IsFalse(intro.JustAte, "no hay víbora que coma");
            }
        }

        [Test]
        public void IntroCorta_ComoMucho25RedibujosPorSegundo()
        {
            IntroTimeline intro = StartedShort();
            int redraws = 0;

            for (int frame = 0; frame < 60; frame++)
                redraws += intro.Advance(0.01f, out _) ? 1 : 0;

            Assert.LessOrEqual(redraws, 15, "600 ms a 25 por segundo");
        }

        [Test]
        public void IntroCorta_Saltear_DejaElMenuArmado()
        {
            IntroTimeline intro = StartedShort();
            AdvanceTo(intro, 0.2f);

            intro.Skip();

            Assert.IsFalse(intro.IsPlaying);
            Assert.IsFalse(intro.ShowsBoard);
            Assert.AreEqual(0f, intro.ClosingOpenness);
            Assert.AreEqual(1f, intro.PanelOpenness);
            Assert.IsTrue(intro.IsInteractive);
            Assert.AreEqual(IntroCell.Floor, intro.CellAt(10, 10));

            for (int i = 0; i < System.Enum.GetValues(typeof(IntroPart)).Length; i++)
                Assert.AreEqual(IntroReveal.Shown, intro.RevealOf((IntroPart)i));
        }

        [Test]
        public void IntroCorta_ConDuracionCero_NoEmpieza()
        {
            MenuTimings timings = SpecTimings();
            timings.ShortIntro = 0f;

            IntroTimeline intro = StartedShort(timings: timings);

            Assert.IsFalse(intro.IsPlaying);
            Assert.AreEqual(IntroStage.Done, intro.Stage);
        }

        [Test]
        public void DespuesDeLaCorta_LaCompletaEsIgualQueSiempre()
        {
            IntroTimeline fresh = Started(SpecTimings());
            IntroTimeline reused = StartedShort();
            AdvanceTo(reused, 0.3f);

            reused.Start();

            Assert.AreEqual(fresh.Duration, reused.Duration, 0.0001f);
            Assert.AreEqual(MenuScreen.None, reused.ClosingScreen);
            Assert.IsFalse(reused.ShowsBoard);

            for (int step = 0; step < 120; step++)
            {
                bool a = fresh.Advance(0.04f, out MenuSound soundA);
                bool b = reused.Advance(0.04f, out MenuSound soundB);

                Assert.AreEqual(a, b, $"redibujo en el paso {step}");
                Assert.AreEqual(soundA, soundB, $"sonido en el paso {step}");
                Assert.AreEqual(fresh.Stage, reused.Stage, $"etapa en el paso {step}");
                Assert.AreEqual(fresh.CellAt(41, 26), reused.CellAt(41, 26), $"celda en el paso {step}");
            }
        }

        [Test]
        public void IntroCorta_NoAlocaMemoria()
        {
            IntroTimeline intro = new IntroTimeline(SpecTimings(), Columns, Rows);

            TestDelegate frame = () =>
            {
                intro.StartShort(MenuScreen.Pause);

                for (int i = 0; i < 16; i++)
                {
                    intro.Advance(0.04f, out _);
                    _ = intro.CellAt(10, 10);
                    _ = intro.RevealOf(IntroPart.Item2);
                    _ = intro.ClosingOpenness + intro.PanelOpenness;
                }
            };

            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }
    }
}
