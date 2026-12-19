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
    /// 🔴GC No crea strings: los números se escriben con <see cref="AsciiCanvas.PutInt"/>.
    /// </remarks>
    public sealed class MenuLayer
    {
        private const int TitleSnakeSegments = 9;

        private readonly MenuLayout _layout;
        private readonly AsciiPalette _palette;

        public MenuLayer(MenuLayout layout, AsciiPalette palette)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));
        }

        public MenuLayout Layout => _layout;

        /// <param name="board">La partida, para el cartel de abandonar ("SE PIERDEN n PUNTOS").</param>
        public void Draw(AsciiCanvas canvas, IMenuView menu, IBoardView board, int highScore)
        {
            MenuScreen screen = menu.Screen;

            if (screen == MenuScreen.None)
                return;

            // 📖 La intro pinta el cuadro entero (también el negro): tapa el fondo que haya
            //    dibujado el tablero, y todavía no hay panel, HUD ni ayuda.
            if (menu.Intro != null)
            {
                DrawIntro(canvas, menu.Intro);
                return;
            }

            // 📖 Sin partida detrás no hay score que mostrar: el HUD dice solo el récord.
            if (!MenuLayout.ShowsBoard(menu))
                DrawBestOnly(canvas, highScore);

            DrawCentered(canvas, _layout.HelpRow, MenuLayout.HelpOf(screen), padded: true);

            // 📖 La forma del panel depende de la animación: abriéndose, cerrándose o
            //    cambiando de pantalla. Quieto es el panel completo de las tablas.
            PanelFrame frame = _layout.PanelFrameAt(screen, menu.SwitchedFrom, menu.PanelOpenness, menu.ScreenSwitchProgress);

            if (frame.IsVisible)
            {
                DrawPanel(canvas, screen, frame);
                DrawTitle(canvas, screen, frame.TitleLength);
            }

            if (frame.ShowContent)
            {
                if (screen == MenuScreen.Main)
                    DrawTitleSnake(canvas, menu.TitleSnakeDead);

                if (MenuLayout.IsConfirm(screen))
                    DrawLoss(canvas, board.Score, highScore);

                DrawItems(canvas, menu);

                if (screen == MenuScreen.Options)
                    DrawVolume(canvas, menu);
            }

            // 📖 Al final: el rayo solo pinta lo que quedó vacío (piso o interior del panel),
            //    nunca texto ni bordes. Por eso todo lo demás tiene que estar dibujado antes.
            DrawRay(canvas, menu);
        }

        // ---------------- intro ----------------

        /// <summary>
        /// La intro, celda por celda: lo que todavía no se construyó es negro, y lo demás usa
        /// los mismos glifos y colores que la partida (marco, piso, víbora, rayo).
        /// </summary>
        private void DrawIntro(AsciiCanvas canvas, IIntroView intro)
        {
            int columns = canvas.Width / BoardLayer.CharsPerCell;

            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    IntroCell cell = intro.CellAt(x, y);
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

        /// <summary>" BEST n " centrado sobre el marco de arriba.</summary>
        private void DrawBestOnly(AsciiCanvas canvas, int highScore)
        {
            int width = 1 + MenuLayout.BestLabel.Length + AsciiCanvas.DigitCount(highScore) + 1;
            int row = _layout.HudRow;

            int column = canvas.PutText(_layout.CenteredColumn(width), row, " ", CellKind.Hud);
            column = canvas.PutText(column, row, MenuLayout.BestLabel, CellKind.Hud);
            column = canvas.PutInt(column, row, highScore, CellKind.Hud);
            canvas.PutText(column, row, " ", CellKind.Hud);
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
        private void DrawTitle(AsciiCanvas canvas, MenuScreen screen, int length)
        {
            string title = MenuLayout.TitleOf(screen);
            int column = _layout.CenteredColumn(title.Length);
            int row = _layout.TitleRow(screen);
            int count = Math.Min(length, title.Length);

            for (int i = 0; i < count; i++)
                canvas.Put(column + i, row, title[i], CellKind.Hud);
        }

        /// <summary>La víbora del título: 9 segmentos y la cabeza, debajo de las letras.</summary>
        /// <param name="dead">Se eligió SALIR: toda la víbora es 'x' rojo oscuro, como al perder.</param>
        private void DrawTitleSnake(AsciiCanvas canvas, bool dead)
        {
            int length = TitleSnakeSegments * 2 + 1;
            int column = _layout.CenteredColumn(length);
            int row = _layout.TitleRow(MenuScreen.Main) + 1;

            if (dead)
            {
                char glyph = _palette.GlyphOf(CellKind.SnakeDead);

                for (int i = 0; i <= TitleSnakeSegments; i++)
                    canvas.Put(column + i * 2, row, glyph, CellKind.SnakeDead);

                return;
            }

            DrawSnake(canvas, column, row, TitleSnakeSegments);
        }

        /// <summary>La segunda línea del cartel: cuánto se pierde al abandonar.</summary>
        private void DrawLoss(AsciiCanvas canvas, int score, int highScore)
        {
            int row = _layout.TitleRow(MenuScreen.ConfirmRestart) + 1;

            // 📖 Abandonar no guarda el récord (regla 11): si el puntaje lo superaba, eso es
            //    lo que se pierde y hay que decirlo.
            if (score > highScore)
            {
                int width = MenuLayout.LoseRecordPrefix.Length + AsciiCanvas.DigitCount(score);
                int column = canvas.PutText(_layout.CenteredColumn(width), row, MenuLayout.LoseRecordPrefix, CellKind.Hud);
                canvas.PutInt(column, row, score, CellKind.Hud);
                return;
            }

            if (score == 1)
            {
                DrawCentered(canvas, row, MenuLayout.LoseOnePoint, padded: false);
                return;
            }

            int lossWidth = MenuLayout.LosePointsPrefix.Length + AsciiCanvas.DigitCount(score) + MenuLayout.LosePointsSuffix.Length;
            int next = canvas.PutText(_layout.CenteredColumn(lossWidth), row, MenuLayout.LosePointsPrefix, CellKind.Hud);
            next = canvas.PutInt(next, row, score, CellKind.Hud);
            canvas.PutText(next, row, MenuLayout.LosePointsSuffix, CellKind.Hud);
        }

        private void DrawItems(AsciiCanvas canvas, IMenuView menu)
        {
            MenuScreen screen = menu.Screen;
            int count = MenuFlow.ItemCountOf(screen);

            for (int i = 0; i < count; i++)
            {
                int row = _layout.ItemRow(screen, i);
                bool selected = i == menu.Selected;

                // 📖 La selección se marca por FORMA (el cursor-víbora) y además por color:
                //    blanco y amarillo tienen casi la misma luminancia. El cursor sale de la
                //    pared de a una parte: primero la cabeza contra la pared, después el cuerpo.
                if (selected)
                    DrawSnake(canvas, _layout.CursorColumnShifted, row, CursorSegmentsShown(menu));

                // 📖 Recién confirmado: el texto se ve magenta, el color del rayo.
                CellKind kind = selected && menu.ConfirmFlashing ? CellKind.Ray : ItemKind(selected);

                string label = MenuLayout.LabelOf(screen, MenuFlow.ItemAt(screen, i));
                canvas.PutText(_layout.ItemTextColumnShifted, row, label, kind);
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
        private void DrawCentered(AsciiCanvas canvas, int row, string text, bool padded)
        {
            int width = text.Length + (padded ? 2 : 0);
            int column = _layout.CenteredColumn(width);

            if (padded)
                column = canvas.PutText(column, row, " ", CellKind.Hud);

            column = canvas.PutText(column, row, text, CellKind.Hud);

            if (padded)
                canvas.PutText(column, row, " ", CellKind.Hud);
        }

        private static CellKind ItemKind(bool selected) => selected ? CellKind.Hud : CellKind.MenuText;
    }
}
