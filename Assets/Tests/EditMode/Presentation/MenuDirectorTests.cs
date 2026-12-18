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
    }
}
