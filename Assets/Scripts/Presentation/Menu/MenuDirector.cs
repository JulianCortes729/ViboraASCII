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
    /// Tarea 13: mouse (hover, click y barra de volumen). Las tareas 14 a 18 le van sumando cosas sin cambiar su forma: entra un
    /// <see cref="MenuInputFrame"/> y el tiempo, sale un <see cref="MenuStep"/>.
    /// </remarks>
    public sealed class MenuDirector : IMenuView
    {
        private readonly MenuFlow _flow;
        private readonly MenuTimings _timings;
        private readonly MenuLayout _layout;

        // 📖 Tiempo desde que se abrió la pausa. Sigue corriendo en Opciones y en el cartel
        //    abiertos desde la pausa: la partida se sigue viendo detrás.
        private float _pauseElapsed;

        // 📖 Lo que había bajo el puntero al apretar el botón, y en qué pantalla. El click
        //    cuenta al SOLTAR sobre lo mismo: si el jugador se arrepiente, se corre y suelta.
        private PointerTarget _pressed;
        private MenuScreen _pressedScreen;

        /// <param name="layout">Las posiciones del menú en el cuadro: las mismas con las que se dibuja.</param>
        public MenuDirector(MenuFlow flow, MenuTimings timings, MenuLayout layout)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _timings = timings;
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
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

        public void OpenMain()
        {
            _flow.OpenMain();
            ForgetPress();
        }

        public void OpenPause()
        {
            _flow.OpenPause();
            ForgetPress();

            // 📖 Arranca prendida: lo primero que se ve al pausar es la partida tal cual quedó.
            _pauseElapsed = 0f;
        }

        public void Close()
        {
            _flow.Close();

            // 📖 Un click que se apretó en un menú y se suelta en otro (por ejemplo, después
            //    de jugar una partida) no tiene que activar nada.
            ForgetPress();
        }

        /// <summary>Procesa la entrada de un cuadro.</summary>
        /// <param name="deltaTime">Tiempo real del cuadro (sin escalar), en segundos.</param>
        public MenuStep Update(in MenuInputFrame input, float deltaTime)
        {
            if (!_flow.IsOpen)
                return new MenuStep(MenuCommand.None);

            bool headChanged = AdvanceHeadBlink(deltaTime);

            MenuPointer pointer = input.Pointer;
            PointerTarget under = pointer.HasCell ? TargetAt(pointer.Row, pointer.Column) : PointerTarget.Nothing;

            if (pointer.Pressed)
            {
                _pressed = under;
                _pressedScreen = _flow.Screen;
            }

            // 📖 Una sola acción por cuadro, con prioridad Volver > Confirmar > Flecha >
            //    click > hover. Si llegaran Enter y Escape juntos, procesar los dos aplicaría
            //    el Escape a la pantalla que acaba de abrir el Enter. Enter y click juntos son
            //    una sola confirmación, y una flecha le gana al movimiento del mouse.
            MenuCommand command = MenuCommand.None;

            if (input.Back)
                command = _flow.Cancel();
            else if (input.Submit)
                command = _flow.Submit();
            else if (input.HasDirection)
                command = _flow.Navigate(input.Direction);
            else if (pointer.Released)
                command = Release(under);
            else if (pointer.Moved)
                command = Hover(under);

            // 📖 Al soltar, el click termina siempre, haya hecho algo o no.
            if (pointer.Released)
                ForgetPress();

            return new MenuStep(command, headChanged);
        }

        // ---------------- mouse ----------------

        /// <summary>
        /// El puntero se movió: elige lo que tiene debajo. Quieto no elige nada, así no le
        /// roba la selección al teclado (criterio 17). Las filas vacías no cambian nada.
        /// </summary>
        private MenuCommand Hover(PointerTarget under) => under.Kind switch
        {
            PointerTargetKind.Item => _flow.SelectAt(under.Index),
            PointerTargetKind.Volume => SelectVolumeItem(),
            _ => MenuCommand.None,
        };

        /// <summary>Se soltó el botón: si es sobre lo mismo que se apretó, se activa.</summary>
        private MenuCommand Release(PointerTarget under)
        {
            if (under.Kind == PointerTargetKind.None || !under.Equals(_pressed) || _pressedScreen != _flow.Screen)
                return MenuCommand.None;

            if (under.Kind == PointerTargetKind.Item)
            {
                MenuCommand selection = _flow.SelectAt(under.Index);
                MenuCommand submit = _flow.Submit();

                // 📖 Click en VOLUMEN: Submit no hace nada, pero el cursor sí pudo moverse.
                return submit != MenuCommand.None ? submit : selection;
            }

            MenuCommand selected = SelectVolumeItem();
            MenuCommand volume = under.Volume switch
            {
                VolumeControl.Minus => _flow.Navigate(Direction.Left),
                VolumeControl.Plus => _flow.Navigate(Direction.Right),
                _ => _flow.SetVolume(under.Index),
            };

            return volume != MenuCommand.None ? volume : selected;
        }

        /// <summary>La barra de volumen es parte de VOLUMEN: tocarla lo elige.</summary>
        private MenuCommand SelectVolumeItem()
        {
            for (int i = 0; i < _flow.ItemCount; i++)
            {
                if (MenuFlow.ItemAt(_flow.Screen, i) == MenuItem.Volume)
                    return _flow.SelectAt(i);
            }

            return MenuCommand.None;
        }

        private PointerTarget TargetAt(int row, int column)
        {
            MenuScreen screen = _flow.Screen;

            if (_layout.TryItemAt(screen, row, column, out int index))
                return new PointerTarget(PointerTargetKind.Item, index, VolumeControl.None);

            if (screen == MenuScreen.Options)
            {
                VolumeControl control = _layout.VolumeControlAt(row, column, out int slot);

                if (control != VolumeControl.None)
                    return new PointerTarget(PointerTargetKind.Volume, slot, control);
            }

            return PointerTarget.Nothing;
        }

        private void ForgetPress()
        {
            _pressed = PointerTarget.Nothing;
            _pressedScreen = MenuScreen.None;
        }

        private enum PointerTargetKind : byte
        {
            None,
            Item,
            Volume,
        }

        /// <summary>Qué hay bajo el puntero: un ítem, una parte de la barra de volumen o nada.</summary>
        private readonly struct PointerTarget : IEquatable<PointerTarget>
        {
            public static PointerTarget Nothing => default;

            public PointerTarget(PointerTargetKind kind, int index, VolumeControl volume)
            {
                Kind = kind;
                Index = index;
                Volume = volume;
            }

            public PointerTargetKind Kind { get; }

            /// <summary>El índice del ítem, o la ranura de la barra de volumen.</summary>
            public int Index { get; }

            public VolumeControl Volume { get; }

            public bool Equals(PointerTarget other) => Kind == other.Kind && Index == other.Index && Volume == other.Volume;

            public override bool Equals(object? obj) => obj is PointerTarget other && Equals(other);

            public override int GetHashCode() => ((int)Kind * 397) ^ (Index * 31) ^ (int)Volume;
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
