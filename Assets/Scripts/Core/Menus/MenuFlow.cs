using System;

namespace Vibora.Core
{
    /// <summary>
    /// La navegación de los menús: qué pantalla está abierta, qué ítem está elegido, a dónde
    /// vuelve Opciones y qué pasa con cada tecla. No dibuja, no suena y no toca la partida:
    /// cada método devuelve un <see cref="MenuCommand"/> que nombra el efecto.
    /// </summary>
    /// <remarks>
    /// 🧩 Es una máquina aparte de <see cref="GameStateMachine"/> a propósito: Opciones se
    /// abre desde dos lugares y tiene que recordar a dónde vuelve, y eso es historia de
    /// navegación, no estado de la partida. Las reglas son las de "Reglas" en
    /// docs/specs/sistema-de-menus.md (3 a 12).
    /// </remarks>
    public sealed class MenuFlow
    {
        private static readonly MenuItem[] MainItems = { MenuItem.Play, MenuItem.Options, MenuItem.Quit };

        private static readonly MenuItem[] PauseItems =
            { MenuItem.Continue, MenuItem.Restart, MenuItem.Options, MenuItem.QuitToMenu };

        private static readonly MenuItem[] OptionsItems = { MenuItem.Volume, MenuItem.Back };

        // 📖 NO primero: el cartel abre con NO elegido (índice 0), así un Enter de más no
        //    abandona la partida.
        private static readonly MenuItem[] ConfirmItems = { MenuItem.No, MenuItem.Yes };

        private static readonly MenuItem[] NoItems = Array.Empty<MenuItem>();

        private readonly SfxVolume _volume;

        public MenuFlow(SfxVolume volume)
        {
            _volume = volume ?? throw new ArgumentNullException(nameof(volume));
        }

        public MenuScreen Screen { get; private set; } = MenuScreen.None;

        /// <summary>Índice del ítem elegido dentro de la pantalla actual.</summary>
        public int Selected { get; private set; }

        /// <summary>Desde dónde se abrió Opciones (Main o Pause). Solo tiene sentido con Opciones abierta.</summary>
        public MenuScreen OptionsOrigin { get; private set; } = MenuScreen.None;

        public bool IsOpen => Screen != MenuScreen.None;

        public int ItemCount => ItemsOf(Screen).Length;

        /// <summary>El ítem elegido. Solo con un menú abierto: con <see cref="IsOpen"/> en false, lanza.</summary>
        public MenuItem SelectedItem => IsOpen
            ? ItemsOf(Screen)[Selected]
            : throw new InvalidOperationException("No hay menú abierto.");

        public SfxVolume Volume => _volume;

        /// <summary>
        /// ¿<see cref="Submit"/> haría algo con el ítem elegido? Todo menos VOLUMEN (que se
        /// cambia con izquierda y derecha). Sirve para saber si mostrar la confirmación
        /// (destello, rayo, sonido) antes de ejecutarla.
        /// </summary>
        public bool CanSubmit => IsOpen && SelectedItem != MenuItem.Volume;

        /// <summary>Los ítems de una pantalla, en orden de arriba a abajo. Lo usa también quien dibuja.</summary>
        public static int ItemCountOf(MenuScreen screen) => ItemsOf(screen).Length;

        public static MenuItem ItemAt(MenuScreen screen, int index) => ItemsOf(screen)[index];

        // ---------------- abrir y cerrar (lo decide la partida, no el menú) ----------------

        /// <summary>Menú principal con JUGAR elegido.</summary>
        public void OpenMain() => Show(MenuScreen.Main, 0);

        /// <summary>Pausa con CONTINUAR elegido.</summary>
        public void OpenPause() => Show(MenuScreen.Pause, 0);

        public void Close() => Show(MenuScreen.None, 0);

        // ---------------- input ----------------

        /// <summary>Una flecha (o WASD, o el stick).</summary>
        public MenuCommand Navigate(Direction direction)
        {
            if (!IsOpen)
                return MenuCommand.None;

            if (direction == Direction.Up)
                return Move(-1);

            if (direction == Direction.Down)
                return Move(+1);

            int sideways = direction == Direction.Right ? +1 : -1;

            // 📖 En el cartel, izquierda y derecha también alternan entre NO y SÍ (regla 10).
            if (IsConfirm(Screen))
                return Move(sideways);

            // 📖 En VOLUMEN, izquierda y derecha cambian el nivel de a 1, sin dar la vuelta (regla 7).
            if (Screen == MenuScreen.Options && SelectedItem == MenuItem.Volume)
                return _volume.Step(sideways) ? MenuCommand.VolumeChanged : MenuCommand.VolumeAtLimit;

            return MenuCommand.None;
        }

        /// <summary>
        /// Click en una ranura de la barra: pone el nivel exacto. Solo con VOLUMEN elegido en
        /// Opciones; quien hace el click elige VOLUMEN antes.
        /// </summary>
        /// <returns><see cref="MenuCommand.VolumeChanged"/>, o None si ya estaba en ese nivel.</returns>
        public MenuCommand SetVolume(int level)
        {
            if (Screen != MenuScreen.Options || SelectedItem != MenuItem.Volume)
                return MenuCommand.None;

            return _volume.SetLevel(level) ? MenuCommand.VolumeChanged : MenuCommand.None;
        }

        /// <summary>El mouse pasó sobre el ítem <paramref name="index"/>.</summary>
        public MenuCommand SelectAt(int index)
        {
            if (!IsOpen || index < 0 || index >= ItemCount || index == Selected)
                return MenuCommand.None;

            Selected = index;
            return MenuCommand.SelectionChanged;
        }

        /// <summary>Enter, Espacio o click: confirma el ítem elegido.</summary>
        public MenuCommand Submit()
        {
            if (!IsOpen)
                return MenuCommand.None;

            switch (SelectedItem)
            {
                case MenuItem.Play:
                    return MenuCommand.StartGame;
                case MenuItem.Quit:
                    return MenuCommand.Quit;
                case MenuItem.Continue:
                    return MenuCommand.Resume;

                case MenuItem.Options:
                    OptionsOrigin = Screen;
                    Show(MenuScreen.Options, 0);
                    return MenuCommand.OpenedOptions;

                case MenuItem.Restart:
                    Show(MenuScreen.ConfirmRestart, 0);
                    return MenuCommand.OpenedConfirm;
                case MenuItem.QuitToMenu:
                    Show(MenuScreen.ConfirmQuitToMenu, 0);
                    return MenuCommand.OpenedConfirm;

                case MenuItem.Back:
                case MenuItem.No:
                    return GoBack();

                case MenuItem.Yes:
                    return Screen == MenuScreen.ConfirmRestart ? MenuCommand.Restart : MenuCommand.QuitToMainMenu;

                // 📖 Enter sobre VOLUMEN no hace nada: el nivel se cambia con izquierda y derecha.
                default:
                    return MenuCommand.None;
            }
        }

        /// <summary>Escape (o el botón este del gamepad). La tabla está en la regla 12 de la spec.</summary>
        public MenuCommand Cancel()
        {
            switch (Screen)
            {
                // 📖 En el menú principal Escape NO sale: lleva el cursor a SALIR y hay que
                //    confirmar. Cerrar el juego por una tecla de más sería muy fácil.
                case MenuScreen.Main:
                    return SelectAt(Array.IndexOf(MainItems, MenuItem.Quit));

                case MenuScreen.Pause:
                    return MenuCommand.Resume;

                case MenuScreen.Options:
                case MenuScreen.ConfirmRestart:
                case MenuScreen.ConfirmQuitToMenu:
                    return GoBack();

                default:
                    return MenuCommand.None;
            }
        }

        // ---------------- internos ----------------

        /// <summary>Un ítem para arriba (-1) o para abajo (+1), dando la vuelta en los extremos.</summary>
        private MenuCommand Move(int delta)
        {
            int count = ItemCount;

            // 📖 El "+ count" evita el módulo negativo de C#: (-1) % 3 da -1, no 2.
            Selected = (Selected + delta + count) % count;
            return MenuCommand.SelectionChanged;
        }

        /// <summary>Vuelve una pantalla atrás, con el cursor en el ítem que abrió la actual.</summary>
        private MenuCommand GoBack()
        {
            switch (Screen)
            {
                case MenuScreen.Options:
                    Show(OptionsOrigin, Array.IndexOf(ItemsOf(OptionsOrigin), MenuItem.Options));
                    OptionsOrigin = MenuScreen.None;
                    return MenuCommand.WentBack;

                case MenuScreen.ConfirmRestart:
                    Show(MenuScreen.Pause, Array.IndexOf(PauseItems, MenuItem.Restart));
                    return MenuCommand.WentBack;

                case MenuScreen.ConfirmQuitToMenu:
                    Show(MenuScreen.Pause, Array.IndexOf(PauseItems, MenuItem.QuitToMenu));
                    return MenuCommand.WentBack;

                default:
                    return MenuCommand.None;
            }
        }

        private void Show(MenuScreen screen, int selected)
        {
            Screen = screen;
            Selected = selected;
        }

        private static bool IsConfirm(MenuScreen screen)
            => screen == MenuScreen.ConfirmRestart || screen == MenuScreen.ConfirmQuitToMenu;

        private static MenuItem[] ItemsOf(MenuScreen screen) => screen switch
        {
            MenuScreen.Main => MainItems,
            MenuScreen.Pause => PauseItems,
            MenuScreen.Options => OptionsItems,
            MenuScreen.ConfirmRestart => ConfirmItems,
            MenuScreen.ConfirmQuitToMenu => ConfirmItems,
            _ => NoItems
        };
    }
}
