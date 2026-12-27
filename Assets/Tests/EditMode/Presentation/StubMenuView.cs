using System;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>Menú armado a mano: cada test elige la pantalla, el ítem, el volumen y el feedback.</summary>
    internal sealed class StubMenuView : IMenuView
    {
        public StubMenuView(MenuScreen screen) => Screen = screen;

        public MenuScreen Screen { get; set; }

        public int Selected { get; set; }

        public MenuScreen OptionsOrigin { get; set; } = MenuScreen.Main;

        public int VolumeLevel { get; set; }

        /// <summary>Por defecto el cursor ya salió entero.</summary>
        public int CursorParts { get; set; } = 3;

        public bool ConfirmFlashing { get; set; }

        public VolumeControl VolumeLimitFlash { get; set; }

        public bool TitleSnakeDead { get; set; }

        /// <summary>Qué caracteres cubre el rayo (fila, columna). null = sin rayo.</summary>
        public Func<int, int, bool>? Ray { get; set; }

        public bool RayCovers(int row, int column) => Ray != null && Ray(row, column);

        /// <summary>Por defecto el panel está abierto y quieto.</summary>
        public float PanelOpenness { get; set; } = 1f;

        public float ScreenSwitchProgress { get; set; } = 1f;

        public MenuScreen SwitchedFrom { get; set; }

        public IIntroView? Intro { get; set; }

        public int CompletedLevel { get; set; } = 3;

        public int LevelCount { get; set; } = 8;

        public string NextLevelName { get; set; } = "LA ESCUADRA";

        public int ContinueLevel { get; set; } = 4;
    }
}
