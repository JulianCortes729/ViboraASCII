using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Orquesta el menú: recibe la entrada de cada cuadro, se la pasa a <see cref="MenuFlow"/>
    /// y devuelve un <see cref="MenuStep"/> que dice qué pasó. También es la vista que
    /// usa el <see cref="MenuLayer"/> para dibujar.
    /// </summary>
    /// <remarks>
    /// 📖 Versión 0 (tarea 10): sin intro, sin animaciones, sin mouse y sin sonidos. Las
    /// tareas 11 a 18 le van sumando cosas sin cambiar su forma: entra un
    /// <see cref="MenuInputFrame"/> y el tiempo, sale un <see cref="MenuStep"/>.
    /// </remarks>
    public sealed class MenuDirector : IMenuView
    {
        private readonly MenuFlow _flow;

        public MenuDirector(MenuFlow flow)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
        }

        public MenuScreen Screen => _flow.Screen;

        public int Selected => _flow.Selected;

        public MenuScreen OptionsOrigin => _flow.OptionsOrigin;

        public int VolumeLevel => _flow.Volume.Level;

        public bool IsOpen => _flow.IsOpen;

        public void OpenMain() => _flow.OpenMain();

        public void OpenPause() => _flow.OpenPause();

        public void Close() => _flow.Close();

        /// <summary>Procesa la entrada de un cuadro.</summary>
        /// <param name="deltaTime">Sin uso en la v0. Lo van a usar las animaciones y los bloqueos.</param>
        public MenuStep Update(in MenuInputFrame input, float deltaTime)
        {
            if (!_flow.IsOpen)
                return new MenuStep(MenuCommand.None);

            // 📖 Una sola acción por cuadro, con prioridad Volver > Confirmar > Flecha. Si
            //    llegaran Enter y Escape juntos, procesar los dos aplicaría el Escape a la
            //    pantalla que acaba de abrir el Enter.
            if (input.Back)
                return new MenuStep(_flow.Cancel());

            if (input.Submit)
                return new MenuStep(_flow.Submit());

            if (input.HasDirection)
                return new MenuStep(_flow.Navigate(input.Direction));

            return new MenuStep(MenuCommand.None);
        }
    }
}
