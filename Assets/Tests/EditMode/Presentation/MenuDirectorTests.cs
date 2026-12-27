using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class MenuDirectorTests
    {
        private sealed class MemorySettingsRepository : ISettingsRepository
        {
            public bool TryLoad(out GameSettings settings)
            {
                settings = default;
                return false;
            }

            public void Save(GameSettings settings) { }
        }

        // 📖 Los valores por defecto de MenuConfig: período de 1 s, prendida el 70 %.
        private static readonly MenuTimings Timings = new MenuTimings { HeadBlinkPeriod = 1f, HeadBlinkOnFraction = 0.7f };

        private MenuDirector _director = null!;

        [SetUp]
        public void SetUp()
        {
            _director = new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7)), Timings,
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));
        }

        private static MenuInputFrame Frame(bool submit = false, bool back = false)
            => new MenuInputFrame(false, default, submit, back);

        private static MenuInputFrame Arrow(Direction direction)
            => new MenuInputFrame(true, direction, false, false);

        private MenuStep Step(MenuInputFrame input) => _director.Update(input, 0.016f);

        [Test]
        public void ConElMenuCerrado_NoPasaNada()
        {
            MenuStep step = Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.None, step.Command);
            Assert.IsFalse(step.NeedsRedraw);
        }

        [Test]
        public void UnCuadroSinEntrada_NoPideRedibujar()
        {
            _director.OpenMain();

            Assert.IsFalse(Step(Frame()).NeedsRedraw);
        }

        [Test]
        public void EnterEnJugar_EmpiezaLaPartidaYPideRedibujar()
        {
            _director.OpenMain();

            MenuStep step = Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.StartGame, step.Command);
            Assert.IsTrue(step.NeedsRedraw);
        }

        [Test]
        public void UnaFlecha_MueveLaSeleccion()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.SelectionChanged, Step(Arrow(Direction.Down)).Command);
            Assert.AreEqual(1, _director.Selected);
        }

        // 📖 Escape y Enter en el mismo cuadro: gana Volver, y se procesa uno solo. Si se
        //    procesaran los dos, el Escape caería en la pantalla que acaba de abrir el Enter.
        [Test]
        public void VolverYConfirmarJuntos_SoloCuentaVolver()
        {
            _director.OpenMain();

            MenuStep step = Step(Frame(submit: true, back: true));

            Assert.AreEqual(MenuCommand.SelectionChanged, step.Command, "Escape lleva el cursor a SALIR");
            Assert.AreEqual(MenuScreen.Main, _director.Screen, "no empezó ninguna partida");
            Assert.AreEqual(2, _director.Selected);
        }

        [Test]
        public void ConfirmarYFlechaJuntos_SoloCuentaConfirmar()
        {
            _director.OpenMain();

            MenuStep step = _director.Update(new MenuInputFrame(true, Direction.Down, true, false), 0.016f);

            Assert.AreEqual(MenuCommand.StartGame, step.Command);
            Assert.AreEqual(0, _director.Selected, "la flecha del mismo cuadro no movió el cursor");
        }

        [Test]
        public void LaVista_ReflejaElFlujo()
        {
            _director.OpenPause();
            _director.Update(Arrow(Direction.Up), 0f);
            _director.Update(Arrow(Direction.Up), 0f);
            Step(Frame(submit: true));   // OPCIONES

            Assert.AreEqual(MenuScreen.Options, _director.Screen);
            Assert.AreEqual(MenuScreen.Pause, _director.OptionsOrigin);
            Assert.AreEqual(7, _director.VolumeLevel);

            Step(Arrow(Direction.Right));

            Assert.AreEqual(8, _director.VolumeLevel);
        }

        // Criterio 18 (parte de MenuDirector): desde Opciones abierta en la pausa, Escape
        // vuelve a la pausa y la pausa sigue abierta.
        [Test]
        public void OpcionesDesdeLaPausa_EscapeVuelveALaPausaSinCerrarla()
        {
            _director.OpenPause();
            _director.Update(Arrow(Direction.Down), 0f);
            _director.Update(Arrow(Direction.Down), 0f);
            Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.WentBack, Step(Frame(back: true)).Command);
            Assert.AreEqual(MenuScreen.Pause, _director.Screen);
            Assert.IsTrue(_director.IsOpen);
        }

        // ---------------- parpadeo de la cabeza en la pausa ----------------

        [Test]
        public void EnLaPausa_LaCabezaParpadeaLento()
        {
            _director.OpenPause();
            Assert.IsTrue(_director.HeadVisible, "arranca prendida");

            Assert.IsFalse(_director.Update(Frame(), 0.69f).NeedsRedraw);
            Assert.IsTrue(_director.HeadVisible);

            Assert.IsTrue(_director.Update(Frame(), 0.02f).NeedsRedraw, "se apagó a los 700 ms");
            Assert.IsFalse(_director.HeadVisible);

            Assert.IsTrue(_director.Update(Frame(), 0.3f).NeedsRedraw, "se prendió al empezar el segundo período");
            Assert.IsTrue(_director.HeadVisible);
        }

        // 📖 Criterio de rendimiento: en la pausa quieta, 2 redibujos por segundo y no 60.
        [Test]
        public void EnLaPausaQuieta_RedibujaDosVecesPorSegundo()
        {
            _director.OpenPause();
            int redraws = 0;

            for (int frame = 0; frame < 60 * 10; frame++)
                if (_director.Update(Frame(), 1f / 60f).NeedsRedraw)
                    redraws++;

            Assert.AreEqual(20, redraws, 1);
        }

        [Test]
        public void EnOpcionesDesdeLaPausa_SigueParpadeando()
        {
            _director.OpenPause();
            _director.Update(Arrow(Direction.Up), 0f);
            _director.Update(Arrow(Direction.Up), 0f);
            Step(Frame(submit: true));
            Assert.AreEqual(MenuScreen.Options, _director.Screen);

            _director.Update(Frame(), 0.8f);

            Assert.IsFalse(_director.HeadVisible);
        }

        // 📖 En el menú principal no hay partida detrás: nada que parpadee ni que redibujar.
        [Test]
        public void EnElMenuPrincipal_NoParpadeaNiRedibuja()
        {
            _director.OpenMain();

            for (int frame = 0; frame < 120; frame++)
                Assert.IsFalse(_director.Update(Frame(), 1f / 60f).NeedsRedraw);

            Assert.IsTrue(_director.HeadVisible);
        }

        [Test]
        public void AbrirLaPausaDeNuevo_ArrancaConLaCabezaPrendida()
        {
            _director.OpenPause();
            _director.Update(Frame(), 0.8f);
            _director.Close();

            _director.OpenPause();

            Assert.IsTrue(_director.HeadVisible);
        }

        [TestCase(0f, 1f, 0.7f, true)]
        [TestCase(0.69f, 1f, 0.7f, true)]
        [TestCase(0.7f, 1f, 0.7f, false)]
        [TestCase(1.05f, 1f, 0.7f, true)]
        [TestCase(0.9f, 0f, 0.7f, true)]   // período 0: no parpadea
        [TestCase(0.9f, 1f, 1f, true)]     // 100 % prendida: no parpadea
        public void IsHeadOn(float elapsed, float period, float onFraction, bool expected)
        {
            Assert.AreEqual(expected, MenuDirector.IsHeadOn(elapsed, period, onFraction));
        }

        [Test]
        public void Update_NoAlocaMemoria()
        {
            _director.OpenPause();
            var frame = Frame();

            TestDelegate update = () => _director.Update(frame, 0.016f);

            Assert.That(update, Is.Not.AllocatingGCMemory());
        }

        // ---------------- mouse ----------------
        // 📖 Posiciones del cuadro de 84×27: el interior del panel va de la columna 27 a la 55.
        //    Menú principal: JUGAR en la fila 12, OPCIONES en la 14, SALIR en la 16.
        //    Opciones: VOLUMEN en la 12, la barra en la 13 ("-" en 30, ranuras 32-51, "+" en 52)
        //    y VOLVER en la 15.

        private const int InsideColumn = 40;

        private static MenuInputFrame Move(int row, int column = InsideColumn)
            => new MenuInputFrame(false, default, false, false, new MenuPointer(true, true, row, column, false, false));

        private static MenuInputFrame Still(int row, int column = InsideColumn)
            => new MenuInputFrame(false, default, false, false, new MenuPointer(false, true, row, column, false, false));

        private static MenuInputFrame Press(int row, int column = InsideColumn)
            => new MenuInputFrame(false, default, false, false, new MenuPointer(false, true, row, column, true, false));

        private static MenuInputFrame Release(int row, int column = InsideColumn)
            => new MenuInputFrame(false, default, false, false, new MenuPointer(false, true, row, column, false, true));

        private MenuCommand Click(int row, int column = InsideColumn)
        {
            Step(Press(row, column));
            return Step(Release(row, column)).Command;
        }

        private void OpenOptions()
        {
            _director.OpenMain();
            _director.Update(Arrow(Direction.Down), 0f);
            Step(Frame(submit: true));
            Assert.AreEqual(MenuScreen.Options, _director.Screen);
        }

        // Criterio 17, primera parte.
        [Test]
        public void ElPunteroQueSeMueveSobreUnItem_LoElige()
        {
            _director.OpenMain();

            MenuStep step = Step(Move(16));

            Assert.AreEqual(MenuCommand.SelectionChanged, step.Command);
            Assert.AreEqual(2, _director.Selected);
        }

        // Criterio 17, segunda parte: un mouse quieto no le roba la selección al teclado.
        [Test]
        public void ElPunteroQuieto_NoLeGanaAlTeclado()
        {
            _director.OpenMain();
            Step(Move(16));

            Step(Arrow(Direction.Up));
            MenuStep still = Step(Still(16));

            Assert.AreEqual(MenuCommand.None, still.Command);
            Assert.AreEqual(1, _director.Selected, "lo decidió la flecha");
        }

        [Test]
        public void FlechaYMovimientoEnElMismoCuadro_GanaLaFlecha()
        {
            _director.OpenMain();

            var both = new MenuInputFrame(true, Direction.Down, false, false, new MenuPointer(true, true, 16, InsideColumn, false, false));
            Step(both);

            Assert.AreEqual(1, _director.Selected);
        }

        [TestCase(13)]   // entre JUGAR y OPCIONES
        [TestCase(9)]    // el título
        [TestCase(3)]    // afuera del panel
        public void LasFilasSinItem_NoCambianLaSeleccion(int row)
        {
            _director.OpenMain();
            Step(Move(14));

            Assert.AreEqual(MenuCommand.None, Step(Move(row)).Command);
            Assert.AreEqual(1, _director.Selected);
        }

        [TestCase(26)]   // el borde izquierdo del panel
        [TestCase(56)]   // el borde derecho
        [TestCase(10)]   // afuera
        public void FueraDelInteriorDelPanel_NoElige(int column)
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.None, Step(Move(16, column)).Command);
            Assert.AreEqual(0, _director.Selected);
        }

        // 📖 Regresión del playtest de la tarea 13: el vacío del panel a la derecha de un ítem
        //    (misma fila) no es del ítem. Antes un click ahí empezaba la partida.
        [TestCase(50)]
        [TestCase(28)]
        public void UnClickEnElVacioDeLaFilaDeUnItem_NoHaceNada(int column)
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.None, Click(12, column));
            Assert.AreEqual(MenuScreen.Main, _director.Screen);
        }

        [Test]
        public void ElPunteroEnElVacioDeLaFilaDeUnItem_NoLoElige()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.None, Step(Move(16, 50)).Command);
            Assert.AreEqual(0, _director.Selected);
        }

        [Test]
        public void ElPunteroFueraDelCuadro_NoElige()
        {
            _director.OpenMain();

            var outside = new MenuInputFrame(false, default, false, false, new MenuPointer(true, false, 16, InsideColumn, false, false));

            Assert.AreEqual(MenuCommand.None, Step(outside).Command);
        }

        [Test]
        public void UnClickEnUnItem_LoConfirma()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.StartGame, Click(12));
        }

        // 📖 El click puede llegar sin que el mouse se haya movido (el teclado movió la
        //    selección mientras el puntero estaba quieto): confirma lo que está bajo el puntero.
        [Test]
        public void UnClickSinMoverse_ConfirmaLoQueEstaBajoElPuntero()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.Quit, Click(16));
        }

        [Test]
        public void ApretarEnUnItemYSoltarEnOtro_NoHaceNada()
        {
            _director.OpenMain();

            Step(Press(12));
            MenuStep release = Step(Release(16));

            Assert.AreEqual(MenuCommand.None, release.Command);
            Assert.AreEqual(MenuScreen.Main, _director.Screen);
        }

        [Test]
        public void SoltarSinHaberApretado_NoHaceNada()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.None, Step(Release(12)).Command);
        }

        // 📖 En la pausa los ítems están en las filas 11, 13, 15 y 17.
        [TestCase(12, 40)]   // fila vacía entre CONTINUAR y REINICIAR
        [TestCase(11, 10)]   // la fila de CONTINUAR, pero afuera del panel
        [TestCase(7, 40)]    // el borde de arriba
        public void UnClickFueraDeLosItems_NoHaceNadaNiCierraElPanel(int row, int column)
        {
            _director.OpenPause();

            Assert.AreEqual(MenuCommand.None, Click(row, column));
            Assert.AreEqual(MenuScreen.Pause, _director.Screen);
        }

        [Test]
        public void EnterYClickEnElMismoCuadro_SonUnaSolaConfirmacion()
        {
            _director.OpenPause();
            Step(Press(13));   // REINICIAR PARTIDA, pero el cursor está en CONTINUAR

            var both = new MenuInputFrame(false, default, true, false, new MenuPointer(false, true, 13, InsideColumn, false, true));
            MenuStep step = Step(both);

            Assert.AreEqual(MenuCommand.Resume, step.Command, "gana Enter, sobre lo que estaba elegido");
            Assert.AreEqual(MenuCommand.None, Step(Release(13)).Command, "el click ya terminó");
        }

        // 📖 Fila 12, ítem 0 en las dos pantallas: VOLUMEN en Opciones y JUGAR en el menú.
        //    Apretar en uno y soltar en el otro no tiene que empezar una partida.
        [Test]
        public void SiCambiaLaPantallaEntreApretarYSoltar_NoHaceNada()
        {
            OpenOptions();
            Step(Press(12));
            Step(Frame(back: true));
            Assert.AreEqual(MenuScreen.Main, _director.Screen);

            Assert.AreEqual(MenuCommand.None, Step(Release(12)).Command);
            Assert.AreEqual(MenuScreen.Main, _director.Screen);
        }

        [Test]
        public void UnClickQueQuedoApretadoAlCerrar_NoSeActivaAlVolver()
        {
            _director.OpenPause();
            Step(Press(11));
            _director.Close();

            _director.OpenPause();

            Assert.AreEqual(MenuCommand.None, Step(Release(11)).Command);
        }

        // ---------------- mouse en la barra de volumen ----------------

        [Test]
        public void ClickEnUnaRanura_PoneEseNivel()
        {
            OpenOptions();

            Assert.AreEqual(MenuCommand.VolumeChanged, Click(13, 36));   // ranura 3
            Assert.AreEqual(3, _director.VolumeLevel);
        }

        [Test]
        public void ClickEnMasYMenos_SubeYBajaDeAUno()
        {
            OpenOptions();

            Assert.AreEqual(MenuCommand.VolumeChanged, Click(13, 52));
            Assert.AreEqual(8, _director.VolumeLevel);

            Assert.AreEqual(MenuCommand.VolumeChanged, Click(13, 30));
            Assert.AreEqual(7, _director.VolumeLevel);
        }

        [Test]
        public void ClickEnMasConElVolumenAlMaximo_AvisaElTope()
        {
            OpenOptions();
            Click(13, 50);   // ranura 10

            Assert.AreEqual(MenuCommand.VolumeAtLimit, Click(13, 52));
            Assert.AreEqual(10, _director.VolumeLevel);
        }

        [Test]
        public void ClickEnLaBarraConVolverElegido_EligeVolumenYCambiaElNivel()
        {
            OpenOptions();
            _director.Update(Arrow(Direction.Down), 0f);
            Assert.AreEqual(1, _director.Selected);

            Assert.AreEqual(MenuCommand.VolumeChanged, Click(13, 32));

            Assert.AreEqual(0, _director.Selected, "VOLUMEN");
            Assert.AreEqual(1, _director.VolumeLevel);
        }

        [Test]
        public void ClickEnLaRanuraDelNivelActual_SoloEligeVolumen()
        {
            OpenOptions();
            _director.Update(Arrow(Direction.Down), 0f);

            Assert.AreEqual(MenuCommand.SelectionChanged, Click(13, 44));   // ranura 7
            Assert.AreEqual(7, _director.VolumeLevel);
        }

        [Test]
        public void ElPunteroSobreLaBarra_EligeVolumen()
        {
            OpenOptions();
            _director.Update(Arrow(Direction.Down), 0f);

            Step(Move(13, 40));

            Assert.AreEqual(0, _director.Selected);
            Assert.AreEqual(7, _director.VolumeLevel, "pasar por encima no cambia el nivel");
        }

        [Test]
        public void ApretarEnUnaRanuraYSoltarEnOtra_NoCambiaElNivel()
        {
            OpenOptions();

            Step(Press(13, 34));
            Step(Release(13, 40));

            Assert.AreEqual(7, _director.VolumeLevel);
        }

        [Test]
        public void ClickEnVolver_VuelveAlMenu()
        {
            OpenOptions();

            Assert.AreEqual(MenuCommand.WentBack, Click(15));
            Assert.AreEqual(MenuScreen.Main, _director.Screen);
        }

        [Test]
        public void LaBarra_SoloExisteEnOpciones()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuCommand.None, Click(13, 36));
            Assert.AreEqual(7, _director.VolumeLevel);
        }

        [Test]
        public void ConMouse_UpdateNoAlocaMemoria()
        {
            OpenOptions();
            var frame = new MenuInputFrame(false, default, false, false, new MenuPointer(true, true, 13, 40, true, true));

            TestDelegate update = () => _director.Update(frame, 0.016f);

            Assert.That(update, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Cerrar_DejaElMenuSinPantalla()
        {
            _director.OpenPause();

            _director.Close();

            Assert.IsFalse(_director.IsOpen);
            Assert.AreEqual(MenuScreen.None, _director.Screen);
        }

        // ---------------- mapeo de sonidos (tarea 14) ----------------
        // 📖 Con los tiempos en 0 (el SetUp) la confirmación se ejecuta en el mismo cuadro y
        //    no hay límite de repetición: cada test ve un solo cuadro.

        [Test]
        public void SinEntrada_NoSuenaNada()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuSound.None, Step(Frame()).Sound);
        }

        [Test]
        public void MoverLaSeleccion_SuenaElTic()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuSound.Move, Step(Arrow(Direction.Down)).Sound);
        }

        [Test]
        public void ElegirConElMouse_SuenaElTic()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuSound.Move, Step(Move(14)).Sound);
        }

        [Test]
        public void ConfirmarJugar_SuenaElDeComer()
        {
            _director.OpenMain();

            MenuStep step = Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.StartGame, step.Command);
            Assert.AreEqual(MenuSound.Confirm, step.Sound);
        }

        [Test]
        public void ConfirmarConUnClick_SuenaElDeComer()
        {
            _director.OpenMain();
            Step(Press(14));

            Assert.AreEqual(MenuSound.Confirm, Step(Release(14)).Sound);
        }

        [Test]
        public void AbrirElCartel_SuenaElDelCartel()
        {
            _director.OpenPause();
            _director.Update(Arrow(Direction.Down), 0f);

            MenuStep step = Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.OpenedConfirm, step.Command);
            Assert.AreEqual(MenuSound.OpenConfirm, step.Sound);
        }

        [Test]
        public void EscapeDesdeOpciones_SuenaElDeVolver()
        {
            OpenOptions();

            Assert.AreEqual(MenuSound.Back, Step(Frame(back: true)).Sound);
        }

        [Test]
        public void VolverConEnter_SuenaElDeComerNoElDeVolver()
        {
            OpenOptions();
            _director.Update(Arrow(Direction.Down), 0f);   // VOLVER

            MenuStep step = Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.WentBack, step.Command);
            Assert.AreEqual(MenuSound.Confirm, step.Sound);
        }

        // 📖 Cerrar la pausa no tiene sonido (tabla "Feedback").
        [Test]
        public void EscapeEnLaPausa_ContinuaSinSonido()
        {
            _director.OpenPause();

            MenuStep step = Step(Frame(back: true));

            Assert.AreEqual(MenuCommand.Resume, step.Command);
            Assert.AreEqual(MenuSound.None, step.Sound);
        }

        [Test]
        public void EscapeEnElMenuPrincipal_LlevaASalirConElTic()
        {
            _director.OpenMain();

            Assert.AreEqual(MenuSound.Move, Step(Frame(back: true)).Sound);
        }

        [Test]
        public void CambiarElVolumen_HaceLaPrueba()
        {
            OpenOptions();

            Assert.AreEqual(MenuSound.VolumeTest, Step(Arrow(Direction.Right)).Sound);
        }

        [Test]
        public void ClickEnUnaRanura_HaceLaPrueba()
        {
            OpenOptions();

            Step(Press(13, 36));

            Assert.AreEqual(MenuSound.VolumeTest, Step(Release(13, 36)).Sound);
        }

        [Test]
        public void ChocarConElTope_SuenaElDelTope()
        {
            OpenOptions();
            Click(13, 50);   // nivel 10

            Assert.AreEqual(MenuSound.VolumeLimit, Step(Arrow(Direction.Right)).Sound);
        }

        [Test]
        public void EnterSobreVolumen_NoSuenaNada()
        {
            OpenOptions();

            MenuStep step = Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.None, step.Command);
            Assert.AreEqual(MenuSound.None, step.Sound);
            Assert.IsFalse(_director.ConfirmFlashing);
        }

        [Test]
        public void ConfirmarSalir_SuenaElDeMorirYLaViboraMuere()
        {
            _director.OpenMain();
            _director.Update(Arrow(Direction.Up), 0f);   // SALIR

            MenuStep step = Step(Frame(submit: true));

            Assert.AreEqual(MenuCommand.Quit, step.Command);
            Assert.AreEqual(MenuSound.Quit, step.Sound);
            Assert.IsTrue(_director.TitleSnakeDead);
        }

        // ---------------- feedback con los tiempos del MenuConfig ----------------

        // 📖 Los valores iniciales de la spec. El rayo va a 50 celdas por segundo.
        private static readonly MenuTimings FeedbackTimings = new MenuTimings
        {
            CursorStep = 0.025f,
            ConfirmFlash = 0.06f,
            ConfirmDelay = 0.1f,
            MenuRaySpeed = 50f,
            MenuRayThickness = 10,
            VolumeLimitFlash = 0.12f,
            SameSoundMinInterval = 0.035f,
            VolumeTestMinInterval = 0.06f,
        };

        private static MenuDirector FeedbackDirector(int volume = 7)
            => new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), volume)), FeedbackTimings,
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));

        [Test]
        public void Confirmar_DestelloYSonidoYa_LaAccionCienMsDespues()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();

            MenuStep confirm = director.Update(Frame(submit: true), 0.016f);

            Assert.AreEqual(MenuCommand.None, confirm.Command, "la acción todavía no");
            Assert.AreEqual(MenuSound.Confirm, confirm.Sound);
            Assert.IsTrue(confirm.NeedsRedraw);
            Assert.IsTrue(director.ConfirmFlashing);
            Assert.IsTrue(director.IsConfirming);

            Assert.AreEqual(MenuCommand.None, director.Update(Frame(), 0.05f).Command, "a los 50 ms tampoco");

            MenuStep action = director.Update(Frame(), 0.05f);

            Assert.AreEqual(MenuCommand.StartGame, action.Command, "a los 100 ms sí");
            Assert.AreEqual(MenuSound.None, action.Sound, "el de comer ya sonó");
            Assert.IsFalse(director.IsConfirming);
        }

        [Test]
        public void ElDestelloDeConfirmar_DuraSesentaMs()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Frame(submit: true), 0.016f);

            director.Update(Frame(), 0.05f);
            Assert.IsTrue(director.ConfirmFlashing, "a los 50 ms sigue");

            Assert.IsTrue(director.Update(Frame(), 0.02f).NeedsRedraw);
            Assert.IsFalse(director.ConfirmFlashing, "a los 70 ms ya no");
        }

        // 📖 Caso límite "Spam de Enter": durante la espera, nada más cuenta.
        [Test]
        public void MientrasEsperaLaAccion_IgnoraLaEntrada()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Frame(submit: true), 0.016f);

            MenuStep arrow = director.Update(Arrow(Direction.Down), 0.03f);
            MenuStep escape = director.Update(Frame(back: true), 0.03f);

            Assert.AreEqual(MenuSound.None, arrow.Sound);
            Assert.AreEqual(MenuSound.None, escape.Sound);
            Assert.AreEqual(0, director.Selected, "la flecha no movió el cursor");

            Assert.AreEqual(MenuCommand.StartGame, director.Update(Frame(submit: true), 0.05f).Command, "se ejecuta lo primero que se confirmó");
            Assert.AreEqual(MenuCommand.None, director.Update(Frame(), 0.2f).Command, "y una sola vez");
        }

        [Test]
        public void CerrarConUnaConfirmacionAMedias_LaDescarta()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenPause();
            director.Update(Frame(submit: true), 0.016f);

            director.Close();
            director.OpenPause();

            Assert.IsFalse(director.IsConfirming);
            Assert.AreEqual(MenuCommand.None, director.Update(Frame(), 0.2f).Command);
        }

        // 📖 JUGAR está en la fila 12 y la '@' del cursor en la columna 34.
        [Test]
        public void AlConfirmar_SaleElRayoDesdeLaCabezaDelCursor()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Frame(submit: true), 0.016f);

            director.Update(Frame(), 0.084f);   // a los 84 ms del disparo el frente va por la celda 4,2

            Assert.IsTrue(director.RayCovers(12, 34 + 2 * 3), "por la fila, a 3 celdas");
            Assert.IsTrue(director.RayCovers(12 - 4, 34), "por la columna, a 4 filas");
            Assert.IsFalse(director.RayCovers(12 + 2, 34 + 2 * 2), "fuera de la cruz");
            Assert.IsFalse(director.RayCovers(12, 34 + 1), "nunca la columna de relleno");
        }

        [Test]
        public void MientrasElRayoViaja_PideRedibujarCadaCuadro()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenPause();
            director.Update(Frame(submit: true), 0.016f);
            director.Update(Frame(), 0.1f);   // CONTINUAR se ejecuta; el menú sigue abierto en este test

            Assert.IsTrue(director.Update(Frame(), 0.016f).NeedsRedraw);

            // 📖 Del cursor al borde más lejano hay 24 celdas; con el grosor, ~0,7 s de rayo.
            for (int frame = 0; frame < 60; frame++)
                director.Update(Frame(), 0.016f);

            Assert.IsFalse(director.Update(Frame(), 0.016f).NeedsRedraw, "el rayo se apagó solo");
        }

        [Test]
        public void ElCursor_SaleDeLaParedEnTresPasos()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Frame(), 0.1f);
            Assert.AreEqual(3, director.CursorParts, "al abrir también sale, y a los 100 ms ya está entero");

            Assert.IsTrue(director.Update(Arrow(Direction.Down), 0.016f).NeedsRedraw);
            Assert.AreEqual(1, director.CursorParts, "en el ítem nuevo arranca con la cabeza sola");

            Assert.IsTrue(director.Update(Frame(), 0.026f).NeedsRedraw);
            Assert.AreEqual(2, director.CursorParts);

            Assert.IsTrue(director.Update(Frame(), 0.025f).NeedsRedraw);
            Assert.AreEqual(3, director.CursorParts);

            Assert.IsFalse(director.Update(Frame(), 0.5f).NeedsRedraw, "quieto, no redibuja más");
        }

        // 📖 Caso límite "Spam de flechas": la animación se reinicia sin encolarse.
        [Test]
        public void OtraFlechaAntesDeQueTermine_ReiniciaElCursor()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Arrow(Direction.Down), 0.1f);
            director.Update(Frame(), 0.03f);
            Assert.AreEqual(2, director.CursorParts);

            director.Update(Arrow(Direction.Down), 0.01f);

            Assert.AreEqual(1, director.CursorParts);
            Assert.AreEqual(2, director.Selected);
        }

        [TestCase(10, Direction.Right, VolumeControl.Plus)]
        [TestCase(0, Direction.Left, VolumeControl.Minus)]
        public void ElTopeDeVolumen_DestellaLaFlechaDeEseLado(int level, Direction direction, VolumeControl side)
        {
            MenuDirector director = FeedbackDirector(level);
            director.OpenMain();
            director.Update(Arrow(Direction.Down), 0.1f);
            director.Update(Frame(submit: true), 0.016f);
            director.Update(Frame(), 0.1f);
            Assert.AreEqual(MenuScreen.Options, director.Screen);

            MenuStep step = director.Update(Arrow(direction), 0.1f);

            Assert.AreEqual(MenuCommand.VolumeAtLimit, step.Command);
            Assert.AreEqual(side, director.VolumeLimitFlash);

            director.Update(Frame(), 0.1f);
            Assert.AreEqual(side, director.VolumeLimitFlash, "a los 100 ms sigue");

            Assert.IsTrue(director.Update(Frame(), 0.03f).NeedsRedraw);
            Assert.AreEqual(VolumeControl.None, director.VolumeLimitFlash, "a los 130 ms ya no");
        }

        [Test]
        public void ElMismoSonidoMuySeguido_SuenaUnaSolaVez()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Frame(), 0.1f);

            Assert.AreEqual(MenuSound.Move, director.Update(Arrow(Direction.Down), 0.016f).Sound);

            MenuStep second = director.Update(Arrow(Direction.Down), 0.016f);
            Assert.AreEqual(MenuSound.None, second.Sound, "a los 16 ms no repite");
            Assert.AreEqual(2, director.Selected, "pero el cursor sí se movió");

            Assert.AreEqual(MenuSound.Move, director.Update(Arrow(Direction.Down), 0.02f).Sound, "a los 36 ms sí");
        }

        [Test]
        public void LaPruebaDeVolumen_TieneSuPropioIntervalo()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Arrow(Direction.Down), 0.1f);
            director.Update(Frame(submit: true), 0.016f);
            director.Update(Frame(), 0.1f);

            Assert.AreEqual(MenuSound.VolumeTest, director.Update(Arrow(Direction.Right), 0.1f).Sound);
            Assert.AreEqual(MenuSound.None, director.Update(Arrow(Direction.Left), 0.04f).Sound, "a los 40 ms no");
            Assert.AreEqual(7, director.VolumeLevel, "el nivel cambió igual");
            Assert.AreEqual(MenuSound.VolumeTest, director.Update(Arrow(Direction.Right), 0.03f).Sound, "a los 70 ms sí");
        }

        [Test]
        public void SaliendoDelJuego_ElMenuNoResponde()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenMain();
            director.Update(Arrow(Direction.Up), 0.1f);   // SALIR
            director.Update(Frame(submit: true), 0.016f);

            Assert.AreEqual(MenuCommand.Quit, director.Update(Frame(), 0.1f).Command);

            MenuStep arrow = director.Update(Arrow(Direction.Up), 0.1f);
            Assert.AreEqual(MenuCommand.None, arrow.Command);
            Assert.AreEqual(2, director.Selected);
            Assert.IsTrue(director.TitleSnakeDead);
        }

        [Test]
        public void AbrirElMenuDeNuevo_LaViboraDelTituloRevive()
        {
            _director.OpenMain();
            _director.Update(Arrow(Direction.Up), 0f);
            Step(Frame(submit: true));

            _director.OpenMain();

            Assert.IsFalse(_director.TitleSnakeDead);
            Assert.AreEqual(MenuCommand.SelectionChanged, Step(Arrow(Direction.Down)).Command);
        }

        [Test]
        public void ConElRayoYElCursorAnimandose_UpdateNoAlocaMemoria()
        {
            MenuDirector director = FeedbackDirector();
            director.OpenPause();
            director.Update(Frame(submit: true), 0.016f);
            var frame = Arrow(Direction.Down);

            TestDelegate update = () => director.Update(frame, 0.016f);

            Assert.That(update, Is.Not.AllocatingGCMemory());
        }

        // ---------------- animaciones del panel y bloqueos (tarea 15) ----------------

        // 📖 Los valores iniciales de la spec para el panel y el bloqueo de Escape.
        private static readonly MenuTimings PanelTimings = new MenuTimings
        {
            PauseOpen = 0.12f,
            PauseClose = 0.1f,
            ScreenChange = 0.15f,
            EscapeIgnoreAfterSubpanel = 0.2f,
        };

        private static MenuDirector PanelDirector()
            => new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7)), PanelTimings,
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));

        /// <summary>Abre la pausa y espera a que el panel termine de abrirse.</summary>
        private static MenuDirector OpenedPause()
        {
            MenuDirector director = PanelDirector();
            director.OpenPause();
            director.Update(Frame(), 0.13f);
            Assert.IsTrue(director.IsSettled);
            return director;
        }

        [Test]
        public void LaPausa_SeAbreEnCientoVeinteMs()
        {
            MenuDirector director = PanelDirector();
            director.OpenPause();

            Assert.AreEqual(0f, director.PanelOpenness);
            Assert.IsTrue(director.Update(Frame(), 0.06f).NeedsRedraw, "abriéndose redibuja cada cuadro");
            Assert.AreEqual(0.5f, director.PanelOpenness, 0.01f);
            Assert.IsFalse(director.IsSettled);

            director.Update(Frame(), 0.07f);

            Assert.AreEqual(1f, director.PanelOpenness);
            Assert.IsTrue(director.IsSettled);
        }

        // 📖 Riesgo "Escape abre y cierra la pausa en el mismo cuadro": mientras se abre, nada cuenta.
        [Test]
        public void MientrasLaPausaSeAbre_IgnoraLaEntrada()
        {
            MenuDirector director = PanelDirector();
            director.OpenPause();

            Assert.AreEqual(MenuCommand.None, director.Update(Frame(back: true), 0.03f).Command);
            Assert.AreEqual(MenuCommand.None, director.Update(Frame(submit: true), 0.03f).Command);
            Assert.AreEqual(MenuCommand.None, director.Update(Arrow(Direction.Down), 0.03f).Command);

            Assert.AreEqual(0, director.Selected);
            Assert.IsFalse(director.IsConfirming);
            Assert.IsTrue(director.IsOpen);
        }

        [Test]
        public void EscapeEnLaPausa_CierraElPanelYDespuesContinua()
        {
            MenuDirector director = OpenedPause();

            MenuStep escape = director.Update(Frame(back: true), 0.016f);
            Assert.AreEqual(MenuCommand.None, escape.Command, "primero se cierra el panel");
            Assert.IsTrue(escape.NeedsRedraw);

            Assert.AreEqual(MenuCommand.None, director.Update(Frame(), 0.05f).Command);
            Assert.AreEqual(0.5f, director.PanelOpenness, 0.01f);

            Assert.AreEqual(MenuCommand.Resume, director.Update(Frame(), 0.05f).Command, "a los 100 ms, continúa");
            Assert.AreEqual(MenuCommand.None, director.Update(Frame(), 0.05f).Command, "una sola vez");
        }

        [Test]
        public void MientrasLaPausaSeCierra_IgnoraLaEntrada()
        {
            MenuDirector director = OpenedPause();
            director.Update(Frame(back: true), 0.016f);

            director.Update(Arrow(Direction.Down), 0.03f);
            director.Update(Frame(submit: true), 0.03f);

            Assert.AreEqual(0, director.Selected);
            Assert.AreEqual(MenuCommand.Resume, director.Update(Frame(), 0.05f).Command);
        }

        [Test]
        public void ContinuarConEnter_PrimeroConfirmaDespuesCierra()
        {
            var timings = PanelTimings;
            timings.ConfirmDelay = 0.1f;
            var director = new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7)), timings,
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));
            director.OpenPause();
            director.Update(Frame(), 0.13f);

            director.Update(Frame(submit: true), 0.016f);
            Assert.AreEqual(MenuCommand.None, director.Update(Frame(), 0.1f).Command, "confirmó: empieza a cerrarse");

            Assert.AreEqual(MenuCommand.None, director.Update(Frame(), 0.05f).Command);
            Assert.AreEqual(MenuCommand.Resume, director.Update(Frame(), 0.06f).Command);
        }

        [Test]
        public void AbrirOpciones_AnimaElCambioYNoRespondeHastaTerminar()
        {
            MenuDirector director = OpenedPause();
            director.Update(Arrow(Direction.Up), 0.016f);
            director.Update(Arrow(Direction.Up), 0.016f);   // OPCIONES

            Assert.AreEqual(MenuCommand.OpenedOptions, director.Update(Frame(submit: true), 0.016f).Command);
            Assert.AreEqual(MenuScreen.Options, director.Screen);
            Assert.AreEqual(MenuScreen.Pause, director.SwitchedFrom);
            Assert.AreEqual(0f, director.ScreenSwitchProgress);

            Assert.IsTrue(director.Update(Arrow(Direction.Down), 0.1f).NeedsRedraw, "se está animando");
            Assert.AreEqual(0, director.Selected, "la flecha no contó: el contenido no se ve");

            director.Update(Frame(), 0.06f);

            Assert.IsTrue(director.IsSettled);
            Assert.AreEqual(MenuScreen.None, director.SwitchedFrom);
            Assert.AreEqual(MenuCommand.SelectionChanged, director.Update(Arrow(Direction.Down), 0.016f).Command);
        }

        [Test]
        public void AlTerminarElCambio_ElCursorSaleDeLaPared()
        {
            var timings = PanelTimings;
            timings.CursorStep = 0.025f;
            var director = new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7)), timings,
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));
            director.OpenPause();
            director.Update(Frame(), 0.13f);
            Assert.AreEqual(1, director.CursorParts, "recién abierto, el cursor recién sale");

            director.Update(Frame(), 0.1f);
            Assert.AreEqual(3, director.CursorParts);
        }

        // Criterio 18, con los tiempos de la spec: desde Opciones abierta en la pausa, Escape
        // varias veces seguidas vuelve a la pausa y la pausa sigue abierta.
        [Test]
        public void EscapeRepetidoSaliendoDeOpciones_LaPausaSigueAbierta()
        {
            MenuDirector director = OpenedPause();
            director.Update(Arrow(Direction.Up), 0.016f);
            director.Update(Arrow(Direction.Up), 0.016f);
            director.Update(Frame(submit: true), 0.016f);
            director.Update(Frame(), 0.16f);
            Assert.IsTrue(director.IsSettled);

            Assert.AreEqual(MenuCommand.WentBack, director.Update(Frame(back: true), 0.016f).Command);

            // 📖 Un Escape cada 30 ms durante 180 ms (el bloqueo dura 200).
            for (int i = 0; i < 6; i++)
                Assert.AreEqual(MenuCommand.None, director.Update(Frame(back: true), 0.03f).Command, $"Escape {i + 2}");

            Assert.AreEqual(MenuScreen.Pause, director.Screen);
            Assert.IsFalse(director.IsConfirming);
            Assert.IsFalse(director.IsClosing, "ningún Escape empezó a cerrar la pausa");

            director.Update(Frame(), 0.05f);
            Assert.AreEqual(MenuCommand.None, director.Update(Frame(back: true), 0.016f).Command, "pasado el bloqueo, Escape vuelve a cerrar la pausa");
            Assert.IsTrue(director.IsClosing);
            Assert.AreEqual(MenuCommand.Resume, director.Update(Frame(), 0.1f).Command);
        }

        [Test]
        public void ElBloqueoDeEscape_NoFrenaLasFlechas()
        {
            MenuDirector director = OpenedPause();
            director.Update(Arrow(Direction.Up), 0.016f);
            director.Update(Arrow(Direction.Up), 0.016f);
            director.Update(Frame(submit: true), 0.016f);
            director.Update(Frame(), 0.16f);
            director.Update(Frame(back: true), 0.016f);
            director.Update(Frame(), 0.16f);   // termina el cambio de pantalla; el bloqueo sigue 40 ms más

            Assert.AreEqual(MenuCommand.SelectionChanged, director.Update(Arrow(Direction.Down), 0.016f).Command);
        }

        [Test]
        public void ElMenuPrincipal_ApareceArmado()
        {
            MenuDirector director = PanelDirector();

            director.OpenMain();

            Assert.IsTrue(director.IsSettled);
            Assert.AreEqual(MenuCommand.SelectionChanged, director.Update(Arrow(Direction.Down), 0.016f).Command);
        }

        // ---------------- intro (tareas 16 y 17) ----------------

        // 📖 Los valores iniciales de la spec. Con estos, el cursor entra a los 3833 ms y la
        //    intro termina a los 4053.
        private static MenuTimings IntroTimings() => new MenuTimings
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
            MenuRaySpeed = 50f,
            MenuRayThickness = 10,
            RevealItem1 = 0.04f,
            RevealItem2 = 0.08f,
            RevealItem3 = 0.12f,
            RevealCursor = 0.16f,
            RevealHud = 0.2f,
            RevealHelp = 0.32f,
            RevealFlash = 0.06f,
            ConfirmLockAfterSkip = 0.15f,
            CursorStep = 0.025f,
            SameSoundMinInterval = 0.035f,
            ShortIntro = 0.6f,
        };

        private static MenuDirector IntroDirector()
            => new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7)), IntroTimings(),
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));

        /// <summary>Avanza a 60 cuadros por segundo sin tocar nada hasta que se cumpla la condición. Devuelve el tiempo.</summary>
        private static float RunUntil(MenuDirector director, System.Func<bool> done)
        {
            float elapsed = 0f;

            while (!done() && elapsed < 10f)
            {
                director.Update(Frame(), 0.016f);
                elapsed += 0.016f;
            }

            return elapsed;
        }

        [Test]
        public void ConIntro_ElMenuTodaviaNoSeVe()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);

            Assert.IsTrue(director.IsIntroPlaying);
            Assert.IsNotNull(director.Intro);
            Assert.IsFalse(director.IsSettled);
        }

        // 📖 Criterio 2: Enter en la intro la saltea y NO empieza una partida.
        [Test]
        public void EnterDuranteLaIntro_LaSalteaYNoEmpiezaLaPartida()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);
            RunUntil(director, () => director.Intro!.Stage >= IntroStage.Floor);

            MenuStep step = director.Update(Frame(submit: true), 0.016f);

            Assert.AreEqual(MenuCommand.None, step.Command, "la tecla que saltea se consume");
            Assert.IsTrue(step.NeedsRedraw, "en el cuadro siguiente se ve el menú completo");
            Assert.AreEqual(MenuSound.None, step.Sound, "sin sonido");
            Assert.IsFalse(director.IsIntroPlaying);
            Assert.IsNull(director.Intro);
            Assert.IsTrue(director.IsSettled);
            Assert.IsFalse(director.IsConfirming);
            Assert.AreEqual(3, director.CursorParts, "el cursor ya está afuera");
            Assert.IsFalse(director.RayCovers(10, 50), "sin rayo");
        }

        // 📖 Caso límite "Spam de Enter tras saltear": 150 ms sin confirmar.
        [Test]
        public void DespuesDeSaltear_EnterNoConfirmaDurante150ms()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);
            director.Update(Frame(submit: true), 0.016f);

            Assert.AreEqual(MenuCommand.None, director.Update(Frame(submit: true), 0.05f).Command);
            Assert.AreEqual(MenuCommand.None, director.Update(Frame(submit: true), 0.05f).Command);
            Assert.AreEqual(MenuCommand.SelectionChanged, director.Update(Arrow(Direction.Down), 0.016f).Command,
                "las flechas sí responden");
            Assert.IsFalse(director.IsConfirming);

            director.Update(Frame(), 0.05f);
            director.Update(Frame(submit: true), 0.016f);

            // 📖 En estos tiempos la demora de confirmar es 0: OPCIONES se abre en el acto.
            Assert.AreEqual(MenuScreen.Options, director.Screen, "pasados los 150 ms, Enter confirma");
        }

        [TestCase("tecla")]
        [TestCase("click")]
        [TestCase("escape")]
        [TestCase("flecha")]
        public void CualquierTeclaOClick_SalteaLaIntro(string what)
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);
            director.Update(Frame(), 0.5f);

            MenuInputFrame input = what switch
            {
                "tecla" => new MenuInputFrame(false, default, false, false, MenuPointer.None, skip: true),
                "click" => Press(12),
                "escape" => Frame(back: true),
                _ => Arrow(Direction.Down),
            };

            Assert.AreEqual(MenuCommand.None, director.Update(input, 0.016f).Command);
            Assert.IsFalse(director.IsIntroPlaying);
            Assert.AreEqual(0, director.Selected, "la flecha que salteó no movió el cursor");
            Assert.AreEqual(MenuScreen.Main, director.Screen, "Escape no hizo nada más");
        }

        // 📖 Criterio 3: mover el mouse no saltea.
        [Test]
        public void MoverElMouseDuranteLaIntro_NoLaSaltea()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);

            director.Update(Move(12), 0.016f);
            director.Update(Move(14), 0.016f);

            Assert.IsTrue(director.IsIntroPlaying);
        }

        // 📖 Criterio 1: sin tocar nada, a los 3,8 s el menú está con JUGAR elegido y responde.
        [Test]
        public void SinTocarNada_A3Coma8SegundosElMenuResponde()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);

            float elapsed = RunUntil(director, () => director.IsSettled);

            Assert.AreEqual(3.8f, elapsed, 0.06f);
            Assert.IsTrue(director.IsIntroPlaying, "todavía faltan el HUD y la ayuda");
            Assert.AreEqual(0, director.Selected, "JUGAR elegido");
            Assert.AreEqual(1, director.CursorParts, "el cursor sale de la pared");

            Assert.AreEqual(MenuCommand.SelectionChanged, director.Update(Arrow(Direction.Down), 0.016f).Command);
            Assert.IsFalse(director.IsIntroPlaying, "lo que hace el jugador completa la intro");
        }

        [Test]
        public void SinTocarNada_LaIntroTerminaSola()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);

            float elapsed = RunUntil(director, () => !director.IsIntroPlaying);

            Assert.AreEqual(4.05f, elapsed, 0.06f);
            Assert.IsNull(director.Intro);
            Assert.IsTrue(director.IsSettled);
        }

        [Test]
        public void LaIntro_MandaSusSonidos()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);
            var counts = new int[System.Enum.GetValues(typeof(MenuSound)).Length];
            var letterVariants = new System.Collections.Generic.List<int>();

            for (int frame = 0; frame < 600 && director.IsIntroPlaying; frame++)
            {
                MenuStep step = director.Update(Frame(), 0.016f);
                counts[(int)step.Sound]++;

                if (step.Sound == MenuSound.IntroTitleLetter)
                    letterVariants.Add(step.SoundVariant);
            }

            Assert.Greater(counts[(int)MenuSound.IntroFrameTick], 5);
            Assert.AreEqual(1, counts[(int)MenuSound.IntroFrameClose]);
            Assert.AreEqual(1, counts[(int)MenuSound.IntroPanelSplit]);
            Assert.AreEqual(1, counts[(int)MenuSound.IntroGlitch]);
            Assert.AreEqual(1, counts[(int)MenuSound.IntroEat]);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, letterVariants, "un blip por letra, cada uno más agudo");
        }

        [Test]
        public void AlComer_SaleElRayoDesdeLaCabezaDeLaViboraDelTitulo()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);
            bool ate = false;

            for (int frame = 0; frame < 600 && !ate; frame++)
                ate = director.Update(Frame(), 0.016f).Sound == MenuSound.IntroEat;

            Assert.IsTrue(ate);
            Assert.IsTrue(director.RayCovers(10, 50), "el rayo nace en la cabeza (fila 10, columna 50)");
        }

        // 📖 Criterio 21, la parte que se puede contar acá: 25 redibujos por segundo o menos,
        //    también mientras viaja el rayo de comer.
        [Test]
        public void LaIntro_RedibujaComoMucho25VecesPorSegundo()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);
            int redraws = 0;
            float elapsed = 0f;

            while (director.IsIntroPlaying && elapsed < 10f)
            {
                if (director.Update(Frame(), 0.016f).NeedsRedraw)
                    redraws++;
                elapsed += 0.016f;
            }

            Assert.LessOrEqual(redraws, (int)System.Math.Ceiling(elapsed * 25f) + 2);
        }

        [Test]
        public void SinTiemposDeIntro_ElMenuApareceArmado()
        {
            _director.OpenMain(IntroKind.Full);

            Assert.IsFalse(_director.IsIntroPlaying);
            Assert.IsNull(_director.Intro);
            Assert.IsTrue(_director.IsSettled);
        }

        [Test]
        public void CerrarElMenuDuranteLaIntro_LaCorta()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);

            director.Close();
            Assert.IsFalse(director.IsIntroPlaying);

            director.OpenPause();
            Assert.IsNull(director.Intro, "la pausa no tiene intro");
        }

        // 📖 Sin intro (por ejemplo, SALIR en el editor) el menú aparece armado.
        [Test]
        public void AbrirElMenuSinIntro_NoLaReproduce()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);

            director.OpenMain();

            Assert.IsNull(director.Intro);
            Assert.IsTrue(director.IsSettled);
        }

        // ---------------- intro corta (tarea 18) ----------------
        // 📖 Con 600 ms: el menú responde a los 450 (480 con el reloj de 40 ms), el cursor
        //    entra a los 540 (560) y termina a los 600.

        /// <summary>Se vuelve al menú desde la pausa: el panel que estaba abierto se cierra en la intro corta.</summary>
        private static MenuDirector ReturnedFromPause()
        {
            MenuDirector director = IntroDirector();
            director.OpenPause();
            director.OpenMain(IntroKind.Short);
            return director;
        }

        [Test]
        public void VolverAlMenu_ReproduceLaIntroCortaConLaPartidaDetras()
        {
            MenuDirector director = ReturnedFromPause();

            Assert.IsTrue(director.IsIntroPlaying);
            Assert.IsNotNull(director.Intro);
            Assert.AreEqual(IntroStage.PanelClose, director.Intro!.Stage);
            Assert.AreEqual(MenuScreen.Pause, director.Intro.ClosingScreen, "se cierra el panel que estaba abierto");
            Assert.IsTrue(MenuLayout.ShowsBoard(director), "detrás se ve la partida");
            Assert.IsTrue(director.HeadVisible, "la cabeza no parpadea durante la intro");
            Assert.IsFalse(director.IsSettled, "todavía no responde");
        }

        [Test]
        public void DesdeElFinDePartida_LaIntroCortaNoTienePanelQueCerrar()
        {
            MenuDirector director = IntroDirector();
            director.Close();

            director.OpenMain(IntroKind.Short);

            Assert.IsNotNull(director.Intro);
            Assert.AreEqual(MenuScreen.None, director.Intro!.ClosingScreen);
        }

        // 📖 Criterio 13: el menú principal es usable a los 450 ms.
        [Test]
        public void IntroCorta_ElMenuRespondeALos450ms()
        {
            MenuDirector director = ReturnedFromPause();

            float elapsed = RunUntil(director, () => director.IsSettled);

            Assert.AreEqual(0.48f, elapsed, 0.02f, "450 ms, en el primer salto del reloj de 40 ms después");
            Assert.IsTrue(director.IsIntroPlaying, "todavía faltan SALIR y el cursor");

            MenuStep step = director.Update(Arrow(Direction.Down), 0.016f);

            Assert.AreEqual(MenuCommand.SelectionChanged, step.Command, "la flecha ya es input del menú");
            Assert.AreEqual(1, director.Selected);
            Assert.IsFalse(director.IsIntroPlaying, "hacer algo completa la intro");
        }

        [Test]
        public void IntroCorta_UnaTeclaAntesDeQueResponda_LaSaltea()
        {
            MenuDirector director = ReturnedFromPause();
            RunUntil(director, () => director.Intro!.Stage >= IntroStage.Floor);

            MenuStep step = director.Update(Frame(submit: true), 0.016f);

            Assert.AreEqual(MenuCommand.None, step.Command, "la tecla que saltea se consume");
            Assert.IsFalse(director.IsIntroPlaying);
            Assert.IsTrue(director.IsSettled);
            Assert.AreEqual(0, director.Selected, "JUGAR, sin empezar la partida");
        }

        [Test]
        public void IntroCorta_ElCursorSaleDeLaParedCuandoEntra()
        {
            MenuDirector director = ReturnedFromPause();

            float elapsed = RunUntil(director, () => director.Intro == null || director.Intro.RevealOf(IntroPart.Cursor) != IntroReveal.Hidden);

            Assert.AreEqual(0.56f, elapsed, 0.02f, "540 ms, en el primer salto después");
            Assert.AreEqual(1, director.CursorParts, "recién asoma la cabeza");

            RunUntil(director, () => director.CursorParts == 3);
            Assert.AreEqual(3, director.CursorParts);
        }

        [Test]
        public void IntroCorta_NoSuenaYTerminaSolaALos600ms()
        {
            MenuDirector director = ReturnedFromPause();
            float elapsed = 0f;

            while (director.IsIntroPlaying && elapsed < 2f)
            {
                MenuStep step = director.Update(Frame(), 0.016f);
                elapsed += 0.016f;

                Assert.AreEqual(MenuSound.None, step.Sound, $"a los {elapsed:0.000} s");
                Assert.AreEqual(MenuCommand.None, step.Command);
            }

            Assert.AreEqual(0.6f, elapsed, 0.02f);
            Assert.IsNull(director.Intro);
            Assert.IsTrue(director.IsSettled);
            Assert.IsFalse(MenuLayout.ShowsBoard(director), "el menú principal, sin partida detrás");
        }

        // ---------------- cuadros largos durante la intro (B01) ----------------

        // 📖 En el build, el primer cuadro dura lo que tardó en cargar el juego (2,84 s medidos)
        //    y el cuarto trae otro tirón. La intro saltaba del negro al título.
        [Test]
        public void ConLaCargaEnElPrimerCuadro_LaIntroSeVeEntera()
        {
            MenuDirector director = IntroDirector();
            director.OpenMain(IntroKind.Full);
            var seen = new System.Collections.Generic.HashSet<IntroStage>();

            foreach (float hitch in new[] { 2.844f, 0.017f, 0.008f, 0.325f })
            {
                director.Update(Frame(), hitch);
                Assert.IsNotNull(director.Intro, "un cuadro largo no termina la intro");
                seen.Add(director.Intro!.Stage);
            }

            Assert.AreEqual(IntroStage.Black, director.Intro!.Stage, "la carga no adelanta la intro");

            RunUntil(director, () =>
            {
                if (director.Intro != null)
                    seen.Add(director.Intro.Stage);

                return !director.IsIntroPlaying;
            });

            for (IntroStage stage = IntroStage.Black; stage < IntroStage.Done; stage++)
                CollectionAssert.Contains(seen, stage, $"no se vio la etapa {stage}");
        }

        [Test]
        public void UnTironEnLaIntroCorta_NoLaSaltea()
        {
            MenuDirector director = ReturnedFromPause();

            director.Update(Frame(), 1f);

            Assert.IsTrue(director.IsIntroPlaying);
            Assert.AreEqual(IntroStage.PanelClose, director.Intro!.Stage);
        }

        // ---------------- carteles de nivel (spec de niveles, tarea 12) ----------------

        // 📖 Los valores iniciales: el panel se abre como la pausa y Enter espera 250 ms.
        private static readonly MenuTimings LevelEndTimings = new MenuTimings
        {
            PauseOpen = 0.12f,
            LevelEndConfirmLock = 0.25f,
            HeadBlinkPeriod = 1f,
            HeadBlinkOnFraction = 0.7f,
        };

        private static MenuDirector LevelEndDirector()
            => new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7)), LevelEndTimings,
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));

        /// <summary>Abre el cartel de nivel 3 completado y espera a que el panel termine de abrirse.</summary>
        private static MenuDirector OpenedLevelComplete()
        {
            MenuDirector director = LevelEndDirector();
            director.OpenLevelComplete(3, "LA ESCUADRA");
            director.Update(Frame(), 0.13f);
            Assert.IsTrue(director.IsSettled);
            return director;
        }

        [Test]
        public void CartelDeNivel_DiceQueNivelSeCompletoYCualSigue()
        {
            MenuDirector director = LevelEndDirector();
            director.OpenLevelComplete(3, "LA ESCUADRA");

            Assert.AreEqual(MenuScreen.LevelComplete, director.Screen);
            Assert.AreEqual(3, director.CompletedLevel);
            Assert.AreEqual("LA ESCUADRA", director.NextLevelName);
            Assert.AreEqual(0, director.Selected, "SEGUIR elegido");
        }

        [Test]
        public void CartelDeNivel_SeAbreComoLaPausa()
        {
            MenuDirector director = LevelEndDirector();
            director.OpenLevelComplete(3, "LA ESCUADRA");

            Assert.AreEqual(0f, director.PanelOpenness);
            director.Update(Frame(), 0.06f);
            Assert.AreEqual(0.5f, director.PanelOpenness, 0.01f);
        }

        // Spec, "Bloqueo de Enter en el cartel": un Enter apretado al ganar no salta de nivel.
        [Test]
        public void CartelDeNivel_EnterEnLosPrimeros250ms_NoHaceNada()
        {
            MenuDirector director = OpenedLevelComplete();

            Assert.AreEqual(MenuCommand.None, director.Update(Frame(submit: true), 0.016f).Command);
            Assert.IsFalse(director.IsConfirming);
        }

        [Test]
        public void CartelDeNivel_EnterPasadoElBloqueo_Sigue()
        {
            MenuDirector director = OpenedLevelComplete();
            director.Update(Frame(), 0.15f);

            Assert.AreEqual(MenuCommand.NextLevel, director.Update(Frame(submit: true), 0.016f).Command);
        }

        [Test]
        public void CartelDeNivel_ClickEnSeguirPasadoElBloqueo_Sigue()
        {
            MenuDirector director = OpenedLevelComplete();
            director.Update(Frame(), 0.15f);

            director.Update(Press(15), 0.016f);
            Assert.AreEqual(MenuCommand.NextLevel, director.Update(Release(15), 0.016f).Command);
        }

        [Test]
        public void CartelDeNivel_ClickDuranteElBloqueo_NoHaceNada()
        {
            MenuDirector director = OpenedLevelComplete();

            director.Update(Press(15), 0.016f);
            Assert.AreEqual(MenuCommand.None, director.Update(Release(15), 0.016f).Command);
            Assert.IsFalse(director.IsConfirming);
        }

        // 📖 Escape no tiene bloqueo: ir al menú no pierde nada, el progreso ya está guardado.
        [Test]
        public void CartelDeNivel_EscapeVaAlMenuEnElActo()
        {
            MenuDirector director = OpenedLevelComplete();

            MenuStep step = director.Update(Frame(back: true), 0.016f);

            Assert.AreEqual(MenuCommand.QuitToMainMenu, step.Command);
            Assert.AreEqual(MenuSound.None, step.Sound);
        }

        [Test]
        public void CartelDeNivel_LaCabezaNoParpadea()
        {
            MenuDirector director = OpenedLevelComplete();

            director.Update(Frame(), 0.75f);

            Assert.IsTrue(director.HeadVisible, "a los 880 ms la pausa ya la tendría apagada");
        }

        [Test]
        public void CartelDelFinal_DiceCuantosNivelesYVuelveAlMenu()
        {
            MenuDirector director = LevelEndDirector();
            director.OpenCampaignComplete(8);
            director.Update(Frame(), 0.13f);
            director.Update(Frame(), 0.15f);

            Assert.AreEqual(MenuScreen.CampaignComplete, director.Screen);
            Assert.AreEqual(8, director.LevelCount);
            Assert.AreEqual(MenuCommand.QuitToMainMenu, director.Update(Frame(submit: true), 0.016f).Command);
        }

        // 📖 Desde el cartel, el menú vuelve con la intro corta, que cierra el panel del cartel.
        [Test]
        public void DesdeElCartel_LaIntroCortaCierraElCartel()
        {
            MenuDirector director = IntroDirector();
            director.OpenLevelComplete(3, "LA ESCUADRA");

            director.OpenMain(IntroKind.Short);

            Assert.IsTrue(director.IsIntroPlaying);
            Assert.AreEqual(MenuScreen.LevelComplete, director.Intro!.ClosingScreen);
        }

        // ---------------- JUGAR con progreso (spec de niveles, tarea 14) ----------------

        /// <summary>Progreso fijo en memoria: nunca escribe a disco.</summary>
        private sealed class FixedProgressRepository : IProgressRepository
        {
            private readonly int _highest;

            public FixedProgressRepository(int highest) => _highest = highest;

            public bool TryLoad(out LevelProgress progress)
            {
                progress = new LevelProgress(_highest, false);
                return true;
            }

            public void Save(LevelProgress progress)
            {
            }
        }

        /// <summary>Un director con 8 niveles y el más lejano en <paramref name="highest"/>, en el menú principal.</summary>
        private static MenuDirector DirectorWithProgress(int highest)
        {
            var levels = new System.Collections.Generic.List<LevelDefinition>(8);
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(LevelMapParser.TryParse("@.......", out LevelMap? map, new System.Collections.Generic.List<string>()));
                levels.Add(new LevelDefinition($"N{i + 1}", map!, Direction.Right, 1, 1, new SpeedCurve(8f, 0f, 8f)));
            }

            var progression = new LevelProgression(levels, new FixedProgressRepository(highest));
            var director = new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7), progression), Timings,
                new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows));
            director.OpenMain();
            return director;
        }

        [Test]
        public void JugarConProgreso_AbreLaPantallaYDiceElNivel()
        {
            MenuDirector director = DirectorWithProgress(highest: 3);

            Assert.AreEqual(MenuCommand.OpenedPlayChoice, director.Update(Frame(submit: true), 0.016f).Command);
            Assert.AreEqual(MenuScreen.PlayChoice, director.Screen);
            Assert.AreEqual(4, director.ContinueLevel);
        }

        // 📖 El número es parte del ítem: el puntero sobre el "4" elige CONTINUAR.
        [Test]
        public void ElPunteroSobreElNumero_EligeContinuar()
        {
            MenuDirector director = DirectorWithProgress(highest: 3);
            director.Update(Frame(submit: true), 0.016f);
            director.Update(Arrow(Direction.Down), 0.016f);
            Assert.AreEqual(1, director.Selected);

            MenuStep step = director.Update(Move(12, 54), 0.016f);

            Assert.AreEqual(MenuCommand.SelectionChanged, step.Command);
            Assert.AreEqual(0, director.Selected);
        }
    }
}
