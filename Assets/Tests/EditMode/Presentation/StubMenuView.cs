using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>Menú armado a mano: cada test elige la pantalla, el ítem y el volumen.</summary>
    internal sealed class StubMenuView : IMenuView
    {
        public StubMenuView(MenuScreen screen) => Screen = screen;

        public MenuScreen Screen { get; set; }

        public int Selected { get; set; }

        public MenuScreen OptionsOrigin { get; set; } = MenuScreen.Main;

        public int VolumeLevel { get; set; }
    }
}
