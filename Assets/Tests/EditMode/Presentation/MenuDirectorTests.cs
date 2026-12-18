using NUnit.Framework;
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

        private MenuDirector _director = null!;

        [SetUp]
        public void SetUp()
        {
            _director = new MenuDirector(new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7)));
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
