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
    /// 📖 Tarea 10: navegación con teclado. Tarea 11: parpadeo de la cabeza en la pausa.
    /// Las tareas 12 a 18 le van sumando cosas sin cambiar su forma: entra un
    /// <see cref="MenuInputFrame"/> y el tiempo, sale un <see cref="MenuStep"/>.
    /// </remarks>
    public sealed class MenuDirector : IMenuView
    {
        private readonly MenuFlow _flow;
        private readonly MenuTimings _timings;

        // 📖 Tiempo desde que se abrió la pausa. Sigue corriendo en Opciones y en el cartel
        //    abiertos desde la pausa: la partida se sigue viendo detrás.
        private float _pauseElapsed;

        public MenuDirector(MenuFlow flow, MenuTimings timings)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _timings = timings;
        }

        public MenuScreen Screen => _flow.Screen;

        public int Selected => _flow.Selected;

        public MenuScreen OptionsOrigin => _flow.OptionsOrigin;

        public int VolumeLevel => _flow.Volume.Level;

        public bool IsOpen => _flow.IsOpen;

        /// <summary>
        /// Si se dibuja la cabeza de la víbora real. Con la partida detrás del menú, parpadea
        /// lento (prendida el 70 % de cada segundo, por defecto) para que se sepa dónde está.
        /// </summary>
        public bool HeadVisible => !ShowsBoard || IsHeadOn(_pauseElapsed, _timings.HeadBlinkPeriod, _timings.HeadBlinkOnFraction);

        private bool ShowsBoard => _flow.IsOpen && MenuLayout.ShowsBoard(this);

        public void OpenMain() => _flow.OpenMain();

        public void OpenPause()
        {
            _flow.OpenPause();

            // 📖 Arranca prendida: lo primero que se ve al pausar es la partida tal cual quedó.
            _pauseElapsed = 0f;
        }

        public void Close() => _flow.Close();

        /// <summary>Procesa la entrada de un cuadro.</summary>
        /// <param name="deltaTime">Tiempo real del cuadro (sin escalar), en segundos.</param>
        public MenuStep Update(in MenuInputFrame input, float deltaTime)
        {
            if (!_flow.IsOpen)
                return new MenuStep(MenuCommand.None);

            bool headChanged = AdvanceHeadBlink(deltaTime);

            // 📖 Una sola acción por cuadro, con prioridad Volver > Confirmar > Flecha. Si
            //    llegaran Enter y Escape juntos, procesar los dos aplicaría el Escape a la
            //    pantalla que acaba de abrir el Enter.
            MenuCommand command = MenuCommand.None;

            if (input.Back)
                command = _flow.Cancel();
            else if (input.Submit)
                command = _flow.Submit();
            else if (input.HasDirection)
                command = _flow.Navigate(input.Direction);

            return new MenuStep(command, headChanged);
        }

        /// <returns>true si la cabeza se prendió o se apagó en este cuadro.</returns>
        private bool AdvanceHeadBlink(float deltaTime)
        {
            if (!ShowsBoard)
                return false;

            bool before = HeadVisible;
            _pauseElapsed += deltaTime;

            // 📖 Se recorta a un período para que el float no pierda precisión en una pausa
            //    de horas. El resto de la división da el mismo punto del ciclo.
            float period = _timings.HeadBlinkPeriod;
            if (period > 0f && _pauseElapsed >= period)
                _pauseElapsed %= period;

            return HeadVisible != before;
        }

        /// <summary>Prendida al principio de cada período, apagada al final.</summary>
        /// <param name="onFraction">Parte del período prendida, de 0 a 1.</param>
        public static bool IsHeadOn(float elapsed, float period, float onFraction)
        {
            // 📖 Período 0 o 100 % prendida = no parpadea.
            if (period <= 0f || onFraction >= 1f)
                return true;

            float phase = elapsed % period;
            return phase < period * onFraction;
        }
    }
}
