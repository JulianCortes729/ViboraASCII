using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// La capa de los menús: dibuja un <see cref="IMenuView"/> encima de lo que ya hay en el
    /// canvas (el tablero o solo el marco y el piso). Las posiciones salen de <see cref="MenuLayout"/>.
    /// </summary>
    /// <remarks>
    /// Colores, de "Identidad visual" en la spec: ítem elegido, títulos, HUD y ayuda en
    /// amarillo (<see cref="CellKind.Hud"/>); ítems sin elegir en blanco
    /// (<see cref="CellKind.MenuText"/>); el cursor es una víbora; el borde del cartel de
    /// abandonar es la víbora muerta.
    /// 📖 Tarea 10: el dibujo estático. Tarea 14: el feedback que cuenta el director (cursor
    /// que sale de la pared, destello al confirmar, rayo, tope de volumen, víbora muerta).
    /// Tareas 16 y 17: la intro (fondo que se construye, panel, título y revelado). Tarea 18:
    /// la intro corta (la partida detrás, el panel que se cierra y el barrido).
    /// 🔴GC No crea strings: los números se escriben con <see cref="AsciiCanvas.PutInt"/>.
    /// </remarks>
    public sealed class MenuLayer
    {
        private readonly MenuLayout _layout;
        private readonly AsciiPalette _palette;

        public MenuLayer(MenuLayout layout, AsciiPalette palette)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));
        }

        public MenuLayout Layout => _layout;

        /// <param name="board">La partida, para el cartel de abandonar ("SE PIERDEN n MANZANAS").</param>
        /// <param name="hud">Hasta dónde llegó el jugador, para el HUD del menú ("NIVEL 4/8").</param>
        public void Draw(AsciiCanvas canvas, IMenuView menu, IBoardView board, in HudInfo hud)
        {
            MenuScreen screen = menu.Screen;

            if (screen == MenuScreen.None)
                return;

            IIntroView? intro = menu.Intro;

            if (intro != null)
                DrawIntro(canvas, menu, intro, hud);
            else
                DrawMenu(canvas, menu, board, hud);

            // 📖 Al final: el rayo solo pinta lo que quedó vacío (piso o interior del panel),
            //    nunca texto ni bordes. Por eso todo lo demás tiene que estar dibujado antes.
            DrawRay(canvas, menu);
        }

        /// <summary>
        /// El panel de <paramref name="screen"/> cerrándose: solo el borde, sin título ni contenido.
        /// Lo usan la intro corta y el barrido entre niveles.
        /// </summary>
        /// <param name="openness">Cuánto le falta cerrarse: 1 = abierto, 0 = ya no se ve.</param>
        public void DrawClosingPanel(AsciiCanvas canvas, MenuScreen screen, float openness)
        {
            if (screen == MenuScreen.None)
                return;

            PanelFrame frame = _layout.PanelFrameAt(screen, MenuScreen.None, openness, 1f);

            if (frame.IsVisible)
                DrawPanel(canvas, screen, frame);
        }

        /// <summary>El menú sin intro: HUD, ayuda y el panel según su animación.</summary>
        private void DrawMenu(AsciiCanvas canvas, IMenuView menu, IBoardView board, in HudInfo hud)
        {
            MenuScreen screen = menu.Screen;

            // 📖 Sin partida detrás, el HUD dice hasta dónde llegó el jugador.
            if (!MenuLayout.ShowsBoard(menu))
                DrawProgressHud(canvas, hud, CellKind.Hud);

            DrawCentered(canvas, _layout.HelpRow, MenuLayout.HelpOf(screen), padded: true);

            // 📖 La forma del panel depende de la animación: abriéndose, cerrándose o
            //    cambiando de pantalla. Quieto es el panel completo de las tablas.
            PanelFrame frame = _layout.PanelFrameAt(screen, menu.SwitchedFrom, menu.PanelOpenness, menu.ScreenSwitchProgress);

            if (frame.IsVisible)
            {
                DrawPanel(canvas, screen, frame);

                if (screen == MenuScreen.LevelComplete)
                    DrawLevelTitle(canvas, frame.TitleLength, menu.CompletedLevel);
                else
                    DrawTitle(canvas, screen, frame.TitleLength, shift: 0);
            }

            if (!frame.ShowContent)
                return;

            if (screen == MenuScreen.Main)
                DrawTitleSnake(canvas, menu.TitleSnakeDead);

            if (MenuLayout.IsConfirm(screen))
                DrawLoss(canvas, board.Score);

            if (screen == MenuScreen.LevelComplete)
                DrawLevelComplete(canvas, menu.NextLevelName);

            if (screen == MenuScreen.CampaignComplete)
                DrawCampaignComplete(canvas, menu.LevelCount);

            DrawItems(canvas, menu);

            if (screen == MenuScreen.Options)
                DrawVolume(canvas, menu);
        }

        // ---------------- intro ----------------

        /// <summary>
        /// La intro: el fondo celda por celda, el HUD y la ayuda cuando aparecen, el panel que se
        /// cierra (corta) y el panel del menú que se abre con su contenido.
        /// </summary>
        private void DrawIntro(AsciiCanvas canvas, IMenuView menu, IIntroView intro, in HudInfo progress)
        {
            MenuScreen screen = menu.Screen;

            // 📖 El fondo tapa lo que dibujó el tablero (también con negro), salvo las celdas
            //    donde la intro corta todavía deja ver la partida.
            DrawIntroBackground(canvas, intro);

            // 📖 En la completa el HUD y la ayuda aparecen al final, cada uno con su destello;
            //    en la corta el HUD dice "NIVEL n/8" desde el primer cuadro.
            IntroReveal hud = intro.RevealOf(IntroPart.Hud);
            if (hud != IntroReveal.Hidden)
                DrawProgressHud(canvas, progress, RevealKind(hud, CellKind.Hud));

            IntroReveal help = intro.RevealOf(IntroPart.Help);
            if (help != IntroReveal.Hidden)
                DrawCentered(canvas, _layout.HelpRow, MenuLayout.HelpOf(screen), padded: true, RevealKind(help, CellKind.Hud));

            // 📖 Corta: el panel que estaba abierto se cierra sobre la partida, al revés de
            //    como se abre. Cerrándose no tiene título ni contenido.
            DrawClosingPanel(canvas, intro.ClosingScreen, intro.ClosingOpenness);

            // 📖 El panel del menú se abre con la misma forma que la pausa, con sus propios tiempos.
            PanelFrame frame = _layout.PanelFrameAt(screen, MenuScreen.None, intro.PanelOpenness, 1f);

            if (!frame.IsVisible)
                return;

            DrawPanel(canvas, screen, frame);
            DrawIntroTitle(canvas, screen, intro);

            if (frame.ShowContent)
                DrawIntroContent(canvas, menu, intro);
        }

        /// <summary>
        /// El fondo de la intro, celda por celda: lo que todavía no se construyó es negro, y lo
        /// demás usa los mismos glifos y colores que la partida (marco, piso, víbora, rayo).
        /// </summary>
        private void DrawIntroBackground(AsciiCanvas canvas, IIntroView intro)
        {
            int columns = canvas.Width / BoardLayer.CharsPerCell;

            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    IntroCell cell = intro.CellAt(x, y);

                    // 📖 Intro corta: ahí sigue la partida que dibujó el tablero.
                    if (cell == IntroCell.Game)
                        continue;

                    CellKind kind = IntroKind(cell);

                    // 📖 El frente del piso y el destello del cierre son el piso y el marco de
                    //    siempre, pintados del color del rayo (magenta).
                    char glyph = cell switch
                    {
                        IntroCell.Blank => ' ',
                        IntroCell.FloorFront => _palette.GlyphOf(CellKind.Empty),
                        IntroCell.WallFlash => _palette.GlyphOf(CellKind.Wall),
                        _ => _palette.GlyphOf(kind),
                    };

                    int column = x * BoardLayer.CharsPerCell;
                    canvas.Put(column, y, glyph, kind);

                    // 📖 El relleno de la celda, igual que en el tablero: un espacio del mismo color.
                    for (int pad = 1; pad < BoardLayer.CharsPerCell; pad++)
                        canvas.Put(column + pad, y, ' ', kind);
                }
            }
        }

        /// <summary>El título a medio tipear, con la interferencia en magenta donde va la próxima letra.</summary>
        private void DrawIntroTitle(AsciiCanvas canvas, MenuScreen screen, IIntroView intro)
        {
            int shown = DrawTitle(canvas, screen, intro.TitleLength, intro.TitleShift);
            CellKind noise = intro.TitleNoise;

            if (noise == CellKind.Empty || shown >= MenuLayout.TitleOf(screen).Length)
                return;

            int column = _layout.CenteredColumn(MenuLayout.TitleOf(screen).Length) + intro.TitleShift + shown;
            canvas.Put(column, _layout.TitleRow(screen), _palette.GlyphOf(noise), CellKind.Ray);
        }

        /// <summary>La víbora del título (saliendo de la pared o ya en su lugar), la manzana y los ítems revelados.</summary>
        private void DrawIntroContent(AsciiCanvas canvas, IMenuView menu, IIntroView intro)
        {
            if (intro.TitleSnakeHead >= 0)
                DrawTitleSnakeAt(canvas, intro.TitleSnakeHead);

            if (intro.AppleVisible)
                canvas.Put(_layout.TitleSnakeHeadColumn, _layout.TitleSnakeRow, _palette.GlyphOf(CellKind.Food), CellKind.Food);

            DrawItems(canvas, menu);
        }

        /// <summary>
        /// La víbora del título con la cabeza en <paramref name="head"/>: lo que todavía está
        /// dentro de la pared del panel no se ve, así parece que sale de ahí.
        /// </summary>
        private void DrawTitleSnakeAt(AsciiCanvas canvas, int head)
        {
            int row = _layout.TitleSnakeRow;
            char body = _palette.GlyphOf(CellKind.SnakeBody);

            for (int i = 1; i <= MenuLayout.TitleSnakeSegments; i++)
            {
                int column = head - i * 2;
                if (column <= _layout.PanelLeftColumn)
                    break;

                canvas.Put(column, row, body, CellKind.SnakeBody);
            }

            canvas.Put(head, row, _palette.GlyphOf(CellKind.SnakeHead), CellKind.SnakeHead);
        }

        /// <summary>Sin intro, todo se ve.</summary>
        private static IntroReveal RevealOf(IIntroView? intro, IntroPart part)
            => intro != null ? intro.RevealOf(part) : IntroReveal.Shown;

        /// <summary>Lo que recién aparece se ve magenta un instante (el color del rayo que lo reveló).</summary>
        private static CellKind RevealKind(IntroReveal reveal, CellKind normal)
            => reveal == IntroReveal.Flashing ? CellKind.Ray : normal;

        private static CellKind IntroKind(IntroCell cell) => cell switch
        {
            IntroCell.Wall => CellKind.Wall,
            IntroCell.FloorFront => CellKind.Ray,
            IntroCell.WallFlash => CellKind.Ray,
            IntroCell.BuilderBody => CellKind.SnakeBody,
            IntroCell.BuilderHead => CellKind.SnakeHead,
            _ => CellKind.Empty,
        };

        // ---------------- partes ----------------

        /// <summary>
        /// " NIVEL 4/8 " centrado sobre el marco de arriba: el nivel más lejano habilitado. Con la
        /// campaña completa, " JUEGO COMPLETO ".
        /// </summary>
        private void DrawProgressHud(AsciiCanvas canvas, in HudInfo hud, CellKind kind)
        {
            int row = _layout.HudRow;

            if (hud.CampaignCompleted)
            {
                DrawCentered(canvas, row, MenuLayout.HudCampaignComplete, padded: true, kind);
                return;
            }

            int width = 1 + MenuLayout.HudLevelPrefix.Length + AsciiCanvas.DigitCount(hud.ProgressLevel)
                      + MenuLayout.HudSeparator.Length + AsciiCanvas.DigitCount(hud.LevelCount) + 1;

            int column = canvas.PutText(_layout.CenteredColumn(width), row, " ", kind);
            column = canvas.PutText(column, row, MenuLayout.HudLevelPrefix, kind);
            column = canvas.PutInt(column, row, hud.ProgressLevel, kind);
            column = canvas.PutText(column, row, MenuLayout.HudSeparator, kind);
            column = canvas.PutInt(column, row, hud.LevelCount, kind);
            canvas.PutText(column, row, " ", kind);
        }

        private void DrawPanel(AsciiCanvas canvas, MenuScreen screen, PanelFrame frame)
        {
            int left = frame.Left;
            int top = frame.Top;
            int width = frame.Right - left + 1;
            int height = frame.Bottom - top + 1;

            // 📖 El cartel de abandonar se bordea con la víbora muerta: es la única pantalla
            //    que puede costarte la partida, y se tiene que notar.
            CellKind borderKind = MenuLayout.IsConfirm(screen) ? CellKind.SnakeDead : CellKind.Wall;

            // 📖 Primero se vacía el interior (el piso se borra para que el texto se lea) y
            //    después el borde, con paso 2: el mismo "# # #" del marco del tablero.
            canvas.FillRect(left, top, width, height, ' ', CellKind.Empty);
            canvas.DrawBox(left, top, width, height, _palette.GlyphOf(borderKind), borderKind, horizontalStep: 2);
        }

        /// <summary>El título centrado, con solo las primeras <paramref name="length"/> letras (se está tipeando).</summary>
        /// <param name="shift">Columnas que se corre a la derecha (el glitch de la intro).</param>
        /// <returns>Cuántos caracteres se dibujaron.</returns>
        private int DrawTitle(AsciiCanvas canvas, MenuScreen screen, int length, int shift)
        {
            string title = MenuLayout.TitleOf(screen);
            int column = _layout.CenteredColumn(title.Length) + shift;
            int row = _layout.TitleRow(screen);
            int count = Math.Clamp(length, 0, title.Length);

            for (int i = 0; i < count; i++)
                canvas.Put(column + i, row, title[i], CellKind.Hud);

            return count;
        }

        /// <summary>
        /// "N I V E L   3" centrado, con las primeras <paramref name="length"/> letras de la parte
        /// fija. El número aparece con la última letra.
        /// </summary>
        private void DrawLevelTitle(AsciiCanvas canvas, int length, int level)
        {
            int row = _layout.TitleRow(MenuScreen.LevelComplete);
            int column = _layout.CenteredColumn(MenuLayout.LevelTitleWidth(level));
            int count = Math.Clamp(length, 0, MenuLayout.LevelTitle.Length);

            for (int i = 0; i < count; i++)
                canvas.Put(column + i, row, MenuLayout.LevelTitle[i], CellKind.Hud);

            if (count < MenuLayout.LevelTitle.Length)
                return;

            column += MenuLayout.LevelTitle.Length + MenuLayout.LevelTitleGap.Length;
            PutSpacedInt(canvas, column, row, level, CellKind.Hud);
        }

        /// <summary>"C O M P L E T O" debajo del título y "SIGUE: LA ESCUADRA" dos filas más abajo.</summary>
        private void DrawLevelComplete(AsciiCanvas canvas, string nextLevelName)
        {
            int row = _layout.TitleRow(MenuScreen.LevelComplete);
            DrawCentered(canvas, row + 1, MenuLayout.LevelCompleteLine, padded: false);

            // 📖 El nombre viene del nivel: es el string del asset, no se crea uno por cuadro.
            //    LevelValidator lo limita a 14 letras, así entra en el panel.
            int width = MenuLayout.NextLevelPrefix.Length + nextLevelName.Length;
            int column = canvas.PutText(_layout.CenteredColumn(width), row + 3, MenuLayout.NextLevelPrefix, CellKind.MenuText);
            canvas.PutText(column, row + 3, nextLevelName, CellKind.Hud);
        }

        /// <summary>"8 DE 8 NIVELES" y "GRACIAS POR JUGAR" debajo de "G A N A S T E".</summary>
        private void DrawCampaignComplete(AsciiCanvas canvas, int levelCount)
        {
            int row = _layout.TitleRow(MenuScreen.CampaignComplete) + 2;
            int digits = AsciiCanvas.DigitCount(levelCount);
            int width = digits * 2 + MenuLayout.LevelsOfInfix.Length + MenuLayout.LevelsSuffix.Length;

            // 📖 Se ganó la campaña entera: los dos números son el total.
            int column = canvas.PutInt(_layout.CenteredColumn(width), row, levelCount, CellKind.Hud);
            column = canvas.PutText(column, row, MenuLayout.LevelsOfInfix, CellKind.Hud);
            column = canvas.PutInt(column, row, levelCount, CellKind.Hud);
            canvas.PutText(column, row, MenuLayout.LevelsSuffix, CellKind.Hud);

            DrawCentered(canvas, row + 1, MenuLayout.ThanksLine, padded: false, CellKind.MenuText);
        }

        /// <summary>Un número con un espacio entre cifras ("1 0"), sin crear strings.</summary>
        private static void PutSpacedInt(AsciiCanvas canvas, int column, int row, int value, CellKind kind)
        {
            int digits = AsciiCanvas.DigitCount(value);
            int divisor = 1;

            for (int i = 1; i < digits; i++)
                divisor *= 10;

            for (int i = 0; i < digits; i++)
            {
                canvas.Put(column + i * 2, row, (char)('0' + value / divisor % 10), kind);
                divisor /= 10;
            }
        }

        /// <summary>La víbora del título: 9 segmentos y la cabeza, debajo de las letras.</summary>
        /// <param name="dead">Se eligió SALIR: toda la víbora es 'x' rojo oscuro, como al perder.</param>
        private void DrawTitleSnake(AsciiCanvas canvas, bool dead)
        {
            int column = _layout.TitleSnakeColumn;
            int row = _layout.TitleSnakeRow;

            if (dead)
            {
                char glyph = _palette.GlyphOf(CellKind.SnakeDead);

                for (int i = 0; i <= MenuLayout.TitleSnakeSegments; i++)
                    canvas.Put(column + i * 2, row, glyph, CellKind.SnakeDead);

                return;
            }

            DrawSnake(canvas, column, row, MenuLayout.TitleSnakeSegments);
        }

        /// <summary>La segunda línea del cartel: las manzanas del nivel que se pierden al abandonar.</summary>
        private void DrawLoss(AsciiCanvas canvas, int apples)
        {
            int row = _layout.TitleRow(MenuScreen.ConfirmRestart) + 1;

            if (apples == 1)
            {
                DrawCentered(canvas, row, MenuLayout.LoseOneApple, padded: false);
                return;
            }

            int width = MenuLayout.LoseApplesPrefix.Length + AsciiCanvas.DigitCount(apples) + MenuLayout.LoseApplesSuffix.Length;
            int next = canvas.PutText(_layout.CenteredColumn(width), row, MenuLayout.LoseApplesPrefix, CellKind.Hud);
            next = canvas.PutInt(next, row, apples, CellKind.Hud);
            canvas.PutText(next, row, MenuLayout.LoseApplesSuffix, CellKind.Hud);
        }

        private void DrawItems(AsciiCanvas canvas, IMenuView menu)
        {
            MenuScreen screen = menu.Screen;
            int count = MenuFlow.ItemCountOf(screen);

            // 📖 En la intro los ítems aparecen de a uno, y el elegido recién se marca cuando
            //    entra el cursor: antes, JUGAR se ve blanco como los demás.
            IIntroView? intro = menu.Intro;
            bool cursorShown = RevealOf(intro, IntroPart.Cursor) != IntroReveal.Hidden;

            for (int i = 0; i < count; i++)
            {
                IntroReveal reveal = RevealOf(intro, ItemPart(i));
                if (reveal == IntroReveal.Hidden)
                    continue;

                int row = _layout.ItemRow(screen, i);
                bool selected = i == menu.Selected && cursorShown;

                // 📖 La selección se marca por FORMA (el cursor-víbora) y además por color:
                //    blanco y amarillo tienen casi la misma luminancia. El cursor sale de la
                //    pared de a una parte: primero la cabeza contra la pared, después el cuerpo.
                if (selected)
                    DrawSnake(canvas, _layout.CursorColumnShifted, row, CursorSegmentsShown(menu));

                // 📖 Recién confirmado o recién revelado: el texto se ve magenta, el color del rayo.
                CellKind kind = reveal == IntroReveal.Flashing || (selected && menu.ConfirmFlashing)
                    ? CellKind.Ray
                    : ItemKind(selected);

                MenuItem item = MenuFlow.ItemAt(screen, i);
                canvas.PutText(_layout.ItemTextColumnShifted, row, MenuLayout.LabelOf(screen, item), kind);

                // 📖 El número de CONTINUAR va con el mismo color que su texto, también al destellar.
                if (item == MenuItem.ContinueLevel)
                    canvas.PutInt(_layout.ContinueNumberColumn, row, menu.ContinueLevel, kind);
            }
        }

        /// <summary>El número a la derecha de VOLUMEN y la barra: una víbora de tantos segmentos como el nivel.</summary>
        private void DrawVolume(AsciiCanvas canvas, IMenuView menu)
        {
            int level = menu.VolumeLevel;
            bool selected = MenuFlow.ItemAt(MenuScreen.Options, menu.Selected) == MenuItem.Volume;
            CellKind textKind = ItemKind(selected);

            canvas.PutInt(_layout.VolumeNumberColumn(level), _layout.ItemRow(MenuScreen.Options, 0), level, textKind);

            // 📖 La flecha que chocó con el tope se ve un instante del color de la víbora muerta.
            VolumeControl limit = menu.VolumeLimitFlash;
            CellKind minusKind = limit == VolumeControl.Minus ? CellKind.SnakeDead : textKind;
            CellKind plusKind = limit == VolumeControl.Plus ? CellKind.SnakeDead : textKind;

            int row = _layout.VolumeBarRow;
            canvas.Put(_layout.VolumeMinusColumnShifted, row, '-', minusKind);
            canvas.Put(_layout.VolumePlusColumnShifted, row, '+', plusKind);

            for (int slot = 1; slot <= SfxVolume.MaxLevel; slot++)
            {
                // 📖 Nivel 0: todas las ranuras vacías. Nivel 1: solo la cabeza en la ranura 1.
                CellKind kind = slot < level ? CellKind.SnakeBody
                              : slot == level ? CellKind.SnakeHead
                              : CellKind.Empty;

                canvas.Put(_layout.VolumeSlotColumn(slot), row, _palette.GlyphOf(kind), kind);
            }
        }

        /// <summary>
        /// El rayo de confirmar: recorre la fila y la columna del cursor y pinta solo las
        /// celdas vacías. Se pregunta por cada glifo del cuadro (~1100): sin rayo, cada
        /// pregunta corta en la primera línea.
        /// </summary>
        private void DrawRay(AsciiCanvas canvas, IMenuView menu)
        {
            char glyph = _palette.GlyphOf(CellKind.Ray);

            for (int row = 0; row < canvas.Height; row++)
            {
                for (int column = 0; column < canvas.Width; column += BoardLayer.CharsPerCell)
                {
                    if (canvas.KindAt(column, row) == CellKind.Empty && menu.RayCovers(row, column))
                        canvas.Put(column, row, glyph, CellKind.Ray);
                }
            }
        }

        // ---------------- ayudas ----------------

        /// <summary>Qué parte de la intro es el ítem <paramref name="index"/> (los ítems del menú principal).</summary>
        private static IntroPart ItemPart(int index) => index switch
        {
            0 => IntroPart.Item1,
            1 => IntroPart.Item2,
            _ => IntroPart.Item3,
        };

        /// <summary>Segmentos del cursor sin la cabeza, según cuánto salió de la pared.</summary>
        private static int CursorSegmentsShown(IMenuView menu)
            => Math.Clamp(menu.CursorParts - 1, 0, MenuLayout.CursorSegments);

        /// <summary>Una víbora horizontal mirando a la derecha: segmentos y cabeza, separados por espacios.</summary>
        private void DrawSnake(AsciiCanvas canvas, int column, int row, int segments)
        {
            char body = _palette.GlyphOf(CellKind.SnakeBody);

            for (int i = 0; i < segments; i++)
                canvas.Put(column + i * 2, row, body, CellKind.SnakeBody);

            canvas.Put(column + segments * 2, row, _palette.GlyphOf(CellKind.SnakeHead), CellKind.SnakeHead);
        }

        /// <param name="padded">Con un espacio de cada lado, para que el texto no toque el marco.</param>
        private void DrawCentered(AsciiCanvas canvas, int row, string text, bool padded, CellKind kind = CellKind.Hud)
        {
            int width = text.Length + (padded ? 2 : 0);
            int column = _layout.CenteredColumn(width);

            if (padded)
                column = canvas.PutText(column, row, " ", kind);

            column = canvas.PutText(column, row, text, kind);

            if (padded)
                canvas.PutText(column, row, " ", kind);
        }

        private static CellKind ItemKind(bool selected) => selected ? CellKind.Hud : CellKind.MenuText;
    }
}
