using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>Las partes de la barra de volumen que se pueden clickear.</summary>
    public enum VolumeControl
    {
        None,
        Minus,
        Plus,

        /// <summary>Una ranura: pone ese nivel exacto.</summary>
        Slot,
    }

    /// <summary>
    /// Dónde va cada cosa de los menús en el cuadro de texto: panel, títulos, ítems, cursor,
    /// barra de volumen y textos. Es la única fuente de posiciones: la usa el dibujo
    /// (<see cref="MenuLayer"/>) y la va a usar el mouse (<see cref="TryItemAt"/>).
    /// </summary>
    /// <remarks>
    /// 📖 Las posiciones son las de la sección "Pantallas" de docs/specs/sistema-de-menus.md,
    /// pensadas para el cuadro de 84×27. Si el tablero se configura más grande o más chico,
    /// todo se corre para quedar centrado (<see cref="OffsetX"/>, <see cref="OffsetY"/>); lo
    /// que no entra se recorta solo en el canvas, sin errores. El juego usa 96×27 (llena una
    /// pantalla 16:9), así que todo va 6 columnas más a la derecha que en la spec.
    /// Todos los textos viven acá, como constantes: el test de la regla 20 los revisa.
    /// </remarks>
    public sealed class MenuLayout
    {
        public const int ReferenceColumns = 84;
        public const int ReferenceRows = 27;

        // ---- posiciones en el cuadro de referencia (84×27) ----

        /// <summary>Bordes del panel: columnas pares 26 a 56.</summary>
        public const int PanelLeft = 26;
        public const int PanelRight = 56;

        /// <summary>Cursor-víbora: 'o' en 30 y 32, '@' en 34.</summary>
        public const int CursorColumn = 30;
        public const int ItemTextColumn = 36;

        /// <summary>Segmentos del cursor-víbora sin contar la cabeza: "o o @".</summary>
        public const int CursorSegments = 2;

        /// <summary>Segmentos de la víbora del título sin contar la cabeza: 9 'o' y la '@'.</summary>
        public const int TitleSnakeSegments = 9;

        /// <summary>Volumen: '-' en 30, ranuras 1 a 10 en 32..50 (columnas pares), '+' en 52.</summary>
        public const int VolumeMinusColumn = 30;
        public const int VolumeFirstSlotColumn = 32;
        public const int VolumePlusColumn = 52;

        /// <summary>El número del volumen termina en esta columna (52, o 51-52 si es 10).</summary>
        public const int VolumeNumberRightColumn = 52;

        // ---- textos (Latin-1 y sin '<': regla 20) ----

        public const string MainTitle = "V I B O R A S C I I";
        public const string PauseTitle = "P A U S A";
        public const string OptionsTitle = "O P C I O N E S";
        public const string ConfirmTitle = "¿ABANDONAR LA PARTIDA?";
        public const string RestartConfirmTitle = "¿REINICIAR EL NIVEL?";

        // 📖 Sin récord, lo que se pierde al abandonar son las manzanas del nivel.
        public const string LoseOneApple = "SE PIERDE 1 MANZANA";
        public const string LoseApplesPrefix = "SE PIERDEN ";
        public const string LoseApplesSuffix = " MANZANAS";

        // ---- HUD (fila 0) y ayuda (fila 26) de la partida: los dibuja BoardLayer ----

        /// <summary>"NIVEL 3/8": en el HUD de la partida y, con el más lejano, en el del menú.</summary>
        public const string HudLevelPrefix = "NIVEL ";
        public const string HudSeparator = "/";
        public const string HudGap = "  ";

        // 📖 El estado va antes del contador: "MANZANAS 4/12", "CHOCASTE  7/12", "¡COMPLETO!  12/12".
        public const string HudApplesLabel = "MANZANAS ";
        public const string HudCrashedLabel = "CHOCASTE  ";
        public const string HudCompleteLabel = "¡COMPLETO!  ";

        public const string HudCampaignComplete = "JUEGO COMPLETO";

        public const string PlayHelp = "FLECHAS MOVER  ESC PAUSA";
        public const string DeathHelp = "ENTER REINTENTAR  ESC MENÚ";

        public const string MainHelp = "FLECHAS MOVER  ENTER ELEGIR";
        public const string PauseHelp = "ENTER ELEGIR  ESC CONTINUAR";
        public const string OptionsHelp = "IZQ/DER CAMBIAR  ESC VOLVER";
        public const string ConfirmHelp = "ENTER ELEGIR  ESC CANCELAR";

        public const string PlayLabel = "JUGAR";
        public const string OptionsLabel = "OPCIONES";
        public const string QuitLabel = "SALIR";
        public const string ContinueLabel = "CONTINUAR";
        public const string RestartLabel = "REINICIAR NIVEL";
        public const string QuitToMenuLabel = "VOLVER AL MENÚ";
        public const string VolumeLabel = "VOLUMEN";
        public const string BackLabel = "VOLVER";
        public const string NoLabel = "NO, SEGUIR";
        public const string YesRestartLabel = "SÍ, REINICIAR";
        public const string YesQuitToMenuLabel = "SÍ, IR AL MENÚ";

        // ---- carteles de nivel (spec de niveles) ----

        /// <summary>Título del cartel de completado. El número lo agrega <see cref="MenuLayer"/>: "N I V E L   3".</summary>
        public const string LevelTitle = "N I V E L";

        /// <summary>Entre "N I V E L" y el número: tres espacios, como en la spec.</summary>
        public const string LevelTitleGap = "   ";

        public const string LevelCompleteLine = "C O M P L E T O";
        public const string NextLevelPrefix = "SIGUE: ";
        public const string NextLevelLabel = "SEGUIR";

        public const string CampaignTitle = "G A N A S T E";

        /// <summary>"8 DE 8 NIVELES": los números los pone <see cref="MenuLayer"/>.</summary>
        public const string LevelsOfInfix = " DE ";
        public const string LevelsSuffix = " NIVELES";
        public const string ThanksLine = "GRACIAS POR JUGAR";

        // ---- JUGAR con progreso (spec de niveles, regla 22) ----

        public const string PlayChoiceTitle = "J U G A R";

        /// <summary>"CONTINUAR · NIVEL 4": el número lo agrega <see cref="MenuLayer"/>, después de un espacio.</summary>
        public const string ContinueLevelLabel = "CONTINUAR · NIVEL";
        public const string FromFirstLevelLabel = "DESDE EL NIVEL 1";
        public const string PlayChoiceHelp = "ENTER ELEGIR  ESC VOLVER";

        public const string LevelEndHelp = "ENTER ELEGIR  ESC MENÚ";

        // ---- filas de cada pantalla: ítems, título y panel ----

        private static readonly int[] MainItemRows = { 12, 14, 16 };
        private static readonly int[] PauseItemRows = { 11, 13, 15, 17 };
        private static readonly int[] OptionsItemRows = { 12, 15 };
        private static readonly int[] ConfirmItemRows = { 14, 16 };

        // 📖 Los carteles de nivel usan el alto de la pausa: título en 9, sus líneas en 10 a 12
        //    y los ítems abajo, separados del texto por una fila más que en la pausa.
        private static readonly int[] LevelCompleteItemRows = { 15, 17 };
        private static readonly int[] CampaignCompleteItemRows = { 15 };

        // 📖 JUGAR con progreso se abre dentro del menú principal, como Opciones: título en 10
        //    y los dos ítems con una fila de aire, en un panel más bajo que el del menú.
        private static readonly int[] PlayChoiceItemRows = { 12, 14 };
        private static readonly int[] NoRows = Array.Empty<int>();

        public MenuLayout(int columns, int rows)
        {
            if (columns <= 0 || rows <= 0)
                throw new ArgumentOutOfRangeException(nameof(columns), "El cuadro tiene que tener tamaño positivo.");

            Columns = columns;
            Rows = rows;

            // 📖 El corrimiento horizontal se redondea a par: así los bordes del panel siguen
            //    cayendo en la mitad "glifo" de cada celda, igual que el marco del tablero.
            int offsetX = (columns - ReferenceColumns) / 2;
            OffsetX = offsetX - (offsetX % 2 != 0 ? 1 : 0);
            OffsetY = (rows - ReferenceRows) / 2;
        }

        public int Columns { get; }

        public int Rows { get; }

        /// <summary>Cuánto se corre todo a la derecha respecto del cuadro de 84. Siempre par.</summary>
        public int OffsetX { get; }

        /// <summary>Cuánto se corre todo hacia abajo respecto del cuadro de 27.</summary>
        public int OffsetY { get; }

        /// <summary>Fila del HUD (sobre el marco de arriba). No se corre.</summary>
        public int HudRow => 0;

        /// <summary>Fila de la ayuda de controles (sobre el marco de abajo). No se corre.</summary>
        public int HelpRow => Rows - 1;

        // ---------------- pantallas ----------------

        /// <summary>
        /// ¿Se ve la partida detrás del panel? En el menú principal (y en Opciones abierta
        /// desde ahí) solo hay marco y piso: no hay víbora ni manzana. Con una intro, decide
        /// ella: la corta empieza con la partida detrás y la borra con el barrido.
        /// </summary>
        public static bool ShowsBoard(IMenuView menu)
        {
            IIntroView? intro = menu.Intro;

            if (intro != null)
                return intro.ShowsBoard;

            return menu.Screen switch
            {
                MenuScreen.Main => false,
                MenuScreen.PlayChoice => false,
                MenuScreen.Options => menu.OptionsOrigin == MenuScreen.Pause,
                _ => true
            };
        }

        public static bool IsConfirm(MenuScreen screen)
            => screen == MenuScreen.ConfirmRestart || screen == MenuScreen.ConfirmQuitToMenu;

        /// <summary>Fila de arriba y de abajo del borde del panel, ya corridas.</summary>
        public (int top, int bottom) PanelRows(MenuScreen screen)
        {
            (int top, int bottom) = screen switch
            {
                MenuScreen.Main => (7, 18),
                MenuScreen.Pause => (7, 19),
                MenuScreen.Options => (8, 17),
                MenuScreen.ConfirmRestart or MenuScreen.ConfirmQuitToMenu => (9, 18),
                MenuScreen.LevelComplete => (7, 19),
                MenuScreen.CampaignComplete => (7, 17),
                MenuScreen.PlayChoice => (8, 16),
                _ => (0, -1)
            };

            return (top + OffsetY, bottom + OffsetY);
        }

        public int PanelLeftColumn => PanelLeft + OffsetX;

        public int PanelRightColumn => PanelRight + OffsetX;

        // ---------------- animaciones del panel ----------------

        /// <summary>
        /// Parte de la apertura que ocupa la línea central creciendo a lo ancho. El resto es
        /// la separación de los bordes: 40 + 80 ms de los 120 de abrir la pausa (spec, "Feedback").
        /// </summary>
        public const float OpenLinePart = 1f / 3f;

        /// <summary>
        /// Parte del cambio de pantalla en la que el borde cambia de alto. En el resto se
        /// tipea el título, y al final aparece el contenido.
        /// </summary>
        public const float SwitchBorderPart = 1f / 3f;

        /// <summary>
        /// La forma del panel en un instante de su animación.
        /// </summary>
        /// <param name="screen">La pantalla que se muestra (o se está mostrando).</param>
        /// <param name="from">De qué pantalla viene un cambio en curso (None si no hay).</param>
        /// <param name="openness">0 = cerrado, 1 = abierto (<see cref="PanelTransition.Openness"/>).</param>
        /// <param name="switchProgress">1 = sin cambio de pantalla en curso.</param>
        public PanelFrame PanelFrameAt(MenuScreen screen, MenuScreen from, float openness, float switchProgress)
        {
            if (screen == MenuScreen.None || openness <= 0f)
                return PanelFrame.Hidden;

            (int top, int bottom) = PanelRows(screen);
            int left = PanelLeftColumn;
            int right = PanelRightColumn;

            if (openness < 1f)
            {
                // 📖 Abriendo o cerrando: primero una línea de '#' en la fila del medio que
                //    crece desde el centro, de a una celda por lado; después los bordes de
                //    arriba y de abajo se separan de esa línea. Cerrar es lo mismo al revés.
                int center = (top + bottom) / 2;

                if (openness < OpenLinePart)
                {
                    int halfCells = ((right - left) / 2 + 1) / 2;
                    int shown = Math.Clamp((int)Math.Ceiling(openness / OpenLinePart * halfCells), 1, halfCells);
                    int middle = left + (halfCells - 1) * 2;

                    return new PanelFrame(center, center, middle - (shown - 1) * 2, middle + shown * 2, 0, false);
                }

                float spread = (openness - OpenLinePart) / (1f - OpenLinePart);
                return new PanelFrame(Lerp(center, top, spread), Lerp(center, bottom, spread), left, right, 0, false);
            }

            int titleLength = TitleOf(screen).Length;

            if (switchProgress < 1f && from != MenuScreen.None)
            {
                // 📖 Cambio de pantalla: el contenido se borra, el borde estira o encoge su alto
                //    hasta el de la pantalla nueva, se tipea el título y recién al final
                //    aparecen los ítems.
                if (switchProgress < SwitchBorderPart)
                {
                    (int fromTop, int fromBottom) = PanelRows(from);
                    float resize = switchProgress / SwitchBorderPart;

                    return new PanelFrame(Lerp(fromTop, top, resize), Lerp(fromBottom, bottom, resize), left, right, 0, false);
                }

                float typing = (switchProgress - SwitchBorderPart) / (1f - SwitchBorderPart);
                return new PanelFrame(top, bottom, left, right, (int)(typing * titleLength), false);
            }

            return new PanelFrame(top, bottom, left, right, titleLength, true);
        }

        /// <summary>De <paramref name="from"/> a <paramref name="to"/>, redondeado a la fila más cercana.</summary>
        private static int Lerp(int from, int to, float t)
            => from + (int)Math.Round((to - from) * Math.Clamp(t, 0f, 1f), MidpointRounding.AwayFromZero);

        public int TitleRow(MenuScreen screen) => OffsetY + screen switch
        {
            MenuScreen.Main => 9,
            MenuScreen.Pause => 9,
            MenuScreen.Options => 10,
            MenuScreen.PlayChoice => 10,
            MenuScreen.LevelComplete or MenuScreen.CampaignComplete => 9,
            _ => 11
        };

        /// <remarks>📖 En el cartel de completado es la parte fija: el número lo agrega quien dibuja.</remarks>
        public static string TitleOf(MenuScreen screen) => screen switch
        {
            MenuScreen.Main => MainTitle,
            MenuScreen.Pause => PauseTitle,
            MenuScreen.Options => OptionsTitle,
            MenuScreen.LevelComplete => LevelTitle,
            MenuScreen.CampaignComplete => CampaignTitle,
            MenuScreen.ConfirmRestart => RestartConfirmTitle,
            MenuScreen.PlayChoice => PlayChoiceTitle,
            _ => ConfirmTitle
        };

        /// <summary>
        /// Ancho de "N I V E L   3": el título, el hueco y el número con un espacio entre cifras
        /// (el 10 es "1 0"), así el número se lee con el mismo espaciado que las letras.
        /// </summary>
        public static int LevelTitleWidth(int level)
            => LevelTitle.Length + LevelTitleGap.Length + AsciiCanvas.DigitCount(level) * 2 - 1;

        /// <summary>La víbora del título va justo debajo de las letras del menú principal.</summary>
        public int TitleSnakeRow => TitleRow(MenuScreen.Main) + 1;

        /// <summary>Columna del último segmento (la cola): la víbora entera queda centrada (32 a 50).</summary>
        public int TitleSnakeColumn => CenteredColumn(TitleSnakeSegments * 2 + 1);

        /// <summary>Columna de la cabeza de la víbora del título, ya en su lugar (50).</summary>
        public int TitleSnakeHeadColumn => TitleSnakeColumn + TitleSnakeSegments * 2;

        /// <summary>Columna donde empieza un texto para quedar centrado en el cuadro.</summary>
        public int CenteredColumn(int textLength) => Math.Max(0, (Columns - textLength) / 2);

        public static string HelpOf(MenuScreen screen) => screen switch
        {
            MenuScreen.Main => MainHelp,
            MenuScreen.Pause => PauseHelp,
            MenuScreen.Options => OptionsHelp,
            MenuScreen.LevelComplete or MenuScreen.CampaignComplete => LevelEndHelp,
            MenuScreen.PlayChoice => PlayChoiceHelp,
            _ => ConfirmHelp
        };

        // ---------------- ítems ----------------

        public int ItemRow(MenuScreen screen, int index) => OffsetY + RowsOf(screen)[index];

        public int CursorColumnShifted => CursorColumn + OffsetX;

        /// <summary>De dónde sale el rayo al confirmar: la '@' del cursor (columna 34).</summary>
        public int CursorHeadColumnShifted => CursorColumnShifted + CursorSegments * 2;

        public int ItemTextColumnShifted => ItemTextColumn + OffsetX;

        public static string LabelOf(MenuScreen screen, MenuItem item) => item switch
        {
            MenuItem.Play => PlayLabel,
            MenuItem.Options => OptionsLabel,
            MenuItem.Quit => QuitLabel,
            MenuItem.Continue => ContinueLabel,
            MenuItem.Restart => RestartLabel,
            MenuItem.QuitToMenu => QuitToMenuLabel,
            MenuItem.Volume => VolumeLabel,
            MenuItem.Back => BackLabel,
            MenuItem.No => NoLabel,
            MenuItem.Yes => screen == MenuScreen.ConfirmRestart ? YesRestartLabel : YesQuitToMenuLabel,
            MenuItem.NextLevel => NextLevelLabel,
            MenuItem.ContinueLevel => ContinueLevelLabel,
            MenuItem.FromFirstLevel => FromFirstLevelLabel,
            _ => ""
        };

        /// <summary>
        /// ¿Qué ítem hay en esa fila y columna del cuadro? La zona de cada ítem es lo que se
        /// ve de él: desde donde aparece el cursor-víbora hasta la última letra del texto (en
        /// VOLUMEN, hasta el número). Los espacios vacíos del panel y las filas entre ítems
        /// no son de nadie.
        /// </summary>
        /// <remarks>
        /// 📖 Hasta el playtest de la tarea 13 la zona era la fila entera, de borde a borde del
        /// panel. Se sentía mal: un click en el vacío a la derecha de JUGAR empezaba la partida.
        /// </remarks>
        /// <param name="continueLevel">El número de CONTINUAR · NIVEL n (su zona llega hasta él). 0 = sin número.</param>
        public bool TryItemAt(MenuScreen screen, int row, int column, out int index, int continueLevel = 0)
        {
            index = -1;

            int[] rows = RowsOf(screen);

            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] + OffsetY != row)
                    continue;

                if (column < CursorColumnShifted || column > ItemLastColumn(screen, i, continueLevel))
                    return false;

                index = i;
                return true;
            }

            return false;
        }

        /// <summary>La última columna que ocupa el ítem: su última letra, o el número en VOLUMEN y en CONTINUAR.</summary>
        public int ItemLastColumn(MenuScreen screen, int index, int continueLevel = 0)
        {
            MenuItem item = MenuFlow.ItemAt(screen, index);
            int lastLetter = ItemTextColumnShifted + LabelOf(screen, item).Length - 1;

            if (item == MenuItem.Volume)
                return Math.Max(lastLetter, VolumeNumberRightColumn + OffsetX);

            if (item == MenuItem.ContinueLevel && continueLevel > 0)
                return ContinueNumberColumn + AsciiCanvas.DigitCount(continueLevel) - 1;

            return lastLetter;
        }

        /// <summary>Dónde empieza el número de CONTINUAR · NIVEL n: un espacio después del texto.</summary>
        public int ContinueNumberColumn => ItemTextColumnShifted + ContinueLevelLabel.Length + 1;

        // ---------------- volumen ----------------

        /// <summary>La barra va justo debajo de VOLUMEN.</summary>
        public int VolumeBarRow => ItemRow(MenuScreen.Options, 0) + 1;

        /// <summary>Columna de la ranura <paramref name="slot"/> (1 a 10).</summary>
        public int VolumeSlotColumn(int slot) => VolumeFirstSlotColumn + OffsetX + (slot - 1) * 2;

        public int VolumeMinusColumnShifted => VolumeMinusColumn + OffsetX;

        public int VolumePlusColumnShifted => VolumePlusColumn + OffsetX;

        public int VolumeNumberColumn(int level) => VolumeNumberRightColumn + OffsetX - (AsciiCanvas.DigitCount(level) - 1);

        /// <summary>
        /// ¿Qué parte de la barra de volumen hay en esa fila y columna? Cada control ocupa
        /// sus 2 caracteres (el glifo y el espacio de después), así no quedan huecos donde
        /// el click no haga nada: "- o o o @ . . +".
        /// </summary>
        /// <param name="slot">La ranura (1 a 10) si es <see cref="VolumeControl.Slot"/>; si no, 0.</param>
        public VolumeControl VolumeControlAt(int row, int column, out int slot)
        {
            slot = 0;

            if (row != VolumeBarRow)
                return VolumeControl.None;

            int minus = VolumeMinusColumnShifted;
            int firstSlot = VolumeSlotColumn(1);
            int plus = VolumePlusColumnShifted;

            if (column >= minus && column < firstSlot)
                return VolumeControl.Minus;

            if (column >= firstSlot && column < plus)
            {
                slot = (column - firstSlot) / 2 + 1;
                return VolumeControl.Slot;
            }

            if (column >= plus && column < plus + 2)
                return VolumeControl.Plus;

            return VolumeControl.None;
        }

        // ---------------- internos ----------------

        private static int[] RowsOf(MenuScreen screen) => screen switch
        {
            MenuScreen.Main => MainItemRows,
            MenuScreen.Pause => PauseItemRows,
            MenuScreen.Options => OptionsItemRows,
            MenuScreen.ConfirmRestart or MenuScreen.ConfirmQuitToMenu => ConfirmItemRows,
            MenuScreen.LevelComplete => LevelCompleteItemRows,
            MenuScreen.CampaignComplete => CampaignCompleteItemRows,
            MenuScreen.PlayChoice => PlayChoiceItemRows,
            _ => NoRows
        };
    }
}
