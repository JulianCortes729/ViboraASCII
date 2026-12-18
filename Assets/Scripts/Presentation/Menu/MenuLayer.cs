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
    /// 📖 Versión estática (tarea 10): sin animaciones. 🔴GC No crea strings: los números
    /// se escriben con <see cref="AsciiCanvas.PutInt"/>.
    /// </remarks>
    public sealed class MenuLayer
    {
        private const int CursorSegments = 2;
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

            // 📖 Sin partida detrás no hay score que mostrar: el HUD dice solo el récord.
            if (!MenuLayout.ShowsBoard(menu))
                DrawBestOnly(canvas, highScore);

            DrawCentered(canvas, _layout.HelpRow, MenuLayout.HelpOf(screen), padded: true);
            DrawPanel(canvas, screen);
            DrawCentered(canvas, _layout.TitleRow(screen), MenuLayout.TitleOf(screen), padded: false);

            if (screen == MenuScreen.Main)
                DrawTitleSnake(canvas);

            if (MenuLayout.IsConfirm(screen))
                DrawLoss(canvas, board.Score, highScore);

            DrawItems(canvas, menu);

            if (screen == MenuScreen.Options)
                DrawVolume(canvas, menu);
        }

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

        private void DrawPanel(AsciiCanvas canvas, MenuScreen screen)
        {
            (int top, int bottom) = _layout.PanelRows(screen);
            int left = _layout.PanelLeftColumn;
            int width = _layout.PanelRightColumn - left + 1;
            int height = bottom - top + 1;

            // 📖 El cartel de abandonar se bordea con la víbora muerta: es la única pantalla
            //    que puede costarte la partida, y se tiene que notar.
            CellKind borderKind = MenuLayout.IsConfirm(screen) ? CellKind.SnakeDead : CellKind.Wall;

            // 📖 Primero se vacía el interior (el piso se borra para que el texto se lea) y
            //    después el borde, con paso 2: el mismo "# # #" del marco del tablero.
            canvas.FillRect(left, top, width, height, ' ', CellKind.Empty);
            canvas.DrawBox(left, top, width, height, _palette.GlyphOf(borderKind), borderKind, horizontalStep: 2);
        }

        /// <summary>La víbora del título: 9 segmentos y la cabeza, debajo de las letras.</summary>
        private void DrawTitleSnake(AsciiCanvas canvas)
        {
            int length = TitleSnakeSegments * 2 + 1;
            int column = _layout.CenteredColumn(length);
            int row = _layout.TitleRow(MenuScreen.Main) + 1;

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
                //    blanco y amarillo tienen casi la misma luminancia.
                if (selected)
                    DrawSnake(canvas, _layout.CursorColumnShifted, row, CursorSegments);

                string label = MenuLayout.LabelOf(screen, MenuFlow.ItemAt(screen, i));
                canvas.PutText(_layout.ItemTextColumnShifted, row, label, ItemKind(selected));
            }
        }

        /// <summary>El número a la derecha de VOLUMEN y la barra: una víbora de tantos segmentos como el nivel.</summary>
        private void DrawVolume(AsciiCanvas canvas, IMenuView menu)
        {
            int level = menu.VolumeLevel;
            bool selected = MenuFlow.ItemAt(MenuScreen.Options, menu.Selected) == MenuItem.Volume;
            CellKind textKind = ItemKind(selected);

            canvas.PutInt(_layout.VolumeNumberColumn(level), _layout.ItemRow(MenuScreen.Options, 0), level, textKind);

            int row = _layout.VolumeBarRow;
            canvas.Put(_layout.VolumeMinusColumnShifted, row, '-', textKind);
            canvas.Put(_layout.VolumePlusColumnShifted, row, '+', textKind);

            for (int slot = 1; slot <= SfxVolume.MaxLevel; slot++)
            {
                // 📖 Nivel 0: todas las ranuras vacías. Nivel 1: solo la cabeza en la ranura 1.
                CellKind kind = slot < level ? CellKind.SnakeBody
                              : slot == level ? CellKind.SnakeHead
                              : CellKind.Empty;

                canvas.Put(_layout.VolumeSlotColumn(slot), row, _palette.GlyphOf(kind), kind);
            }
        }

        // ---------------- ayudas ----------------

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
