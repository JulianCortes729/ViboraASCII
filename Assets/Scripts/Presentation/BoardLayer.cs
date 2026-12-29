using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// La capa del tablero: el nivel centrado en el cuadro con su contorno, la víbora, la
    /// manzana, el rayo y el score escrito arriba. Escribe en un <see cref="AsciiCanvas"/>;
    /// no sabe nada de TMP.
    /// </summary>
    /// <remarks>
    /// Sale de <see cref="AsciiRenderer"/> (tarea 5 de la spec de menús). Antes el renderer
    /// armaba el string directo mientras recorría el tablero; ahora esta capa pinta celdas
    /// y el <see cref="AsciiSerializer"/> se encarga de los tags de color. Así el menú puede
    /// pintar encima sin saber nada del tablero.
    /// 🧩 Tarea 5 de la spec de niveles: la capa mide lo que mide el cuadro y el nivel se
    /// elige con <see cref="SetLevel"/>, centrado, con el contorno de <see cref="LevelBackdrop"/>
    /// y negro alrededor. Con un rectángulo del tamaño del cuadro, el contorno es el marco de
    /// siempre y el dibujo es idéntico al de antes (lo controla el golden).
    /// </remarks>
    public sealed class BoardLayer
    {
        // 📖 Medido en Fase 0: un glifo de Cascadia Mono da una celda de relación
        //    alto/ancho 1.98; dos glifos la dejan en 0.99, o sea cuadrada.
        public const int CharsPerCell = 2;

        // 📖 Los textos del HUD clásico (el del golden). Los del HUD de nivel están en MenuLayout,
        //    con todos los demás, para que el test de la regla 20 los revise.
        private const string ScoreLabel = "SCORE ";
        private const string BestScoreLabel = " BEST ";
        private const string LostLabel = "FIN";
        private const string WonLabel = "GANASTE";

        private readonly AsciiPalette _palette;
        private readonly RayEffect _rayEffect = new RayEffect();

        private GridModel? _grid;
        private LevelBackdrop? _backdrop;

        // 📖 Dónde cae la celda (-Border, -Border) del nivel en el cuadro, en celdas.
        private int _originX;
        private int _originY;

        /// <summary>Una capa del tamaño del cuadro. Antes de <see cref="Draw"/> hay que elegir un nivel con <see cref="SetLevel"/>.</summary>
        /// <param name="columns">Ancho del cuadro en caracteres: par, porque cada celda son 2.</param>
        /// <param name="rows">Alto del cuadro en filas.</param>
        /// <param name="drawBorder">Contorno alrededor del nivel y marco en el fondo del menú. Arriba lleva el score.</param>
        public BoardLayer(int columns, int rows, AsciiPalette palette, bool drawBorder)
        {
            if (columns <= 0 || columns % CharsPerCell != 0)
                throw new ArgumentOutOfRangeException(nameof(columns), columns, $"El ancho tiene que ser positivo y múltiplo de {CharsPerCell}.");
            if (rows <= 0)
                throw new ArgumentOutOfRangeException(nameof(rows), rows, "El alto tiene que ser positivo.");

            _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));
            Columns = columns;
            Rows = rows;
            Border = drawBorder ? 1 : 0;
        }

        /// <summary>
        /// Una capa justa para un tablero, con ese tablero ya elegido: el juego clásico, el
        /// golden y los tests que no necesitan un cuadro más grande.
        /// </summary>
        public BoardLayer(GridModel grid, AsciiPalette palette, bool drawBorder)
            : this(ColumnsFor(grid, drawBorder), RowsFor(grid, drawBorder), palette, drawBorder)
        {
            SetLevel(grid);
        }

        /// <summary>Cuántas celdas de contorno hay de cada lado: 1 o 0.</summary>
        public int Border { get; }

        /// <summary>Columnas de texto del cuadro. En el juego, 96.</summary>
        public int Columns { get; }

        /// <summary>Filas de texto del cuadro. En el juego, 27.</summary>
        public int Rows { get; }

        /// <summary>El nivel que se dibuja, o null si todavía no se eligió.</summary>
        public GridModel? Level => _grid;

        /// <summary>Columna del cuadro (en caracteres) donde empieza la celda 0 del nivel.</summary>
        public int LevelColumn => (_originX + Border) * CharsPerCell;

        /// <summary>Fila del cuadro donde empieza la fila 0 del nivel.</summary>
        public int LevelRow => _originY + Border;

        public bool HasActiveRay => _rayEffect.IsActive;

        /// <summary>
        /// Columna donde empieza el contador ("4/12") del HUD de nivel en el último <see cref="Draw"/>,
        /// o -1 si no se dibujó (HUD clásico o sin contorno). La celebración lo hace destellar.
        /// </summary>
        public int HudCounterColumn { get; private set; } = -1;

        /// <summary>Columna siguiente al último carácter del contador.</summary>
        public int HudCounterEnd { get; private set; } = -1;

        /// <summary>Dónde empieza el texto que va antes del contador ("MANZANAS"), o -1 si no hay.</summary>
        public int HudStateColumn { get; private set; } = -1;

        /// <summary>Columnas que ocupa un tablero con su contorno (o sin él).</summary>
        public static int ColumnsFor(GridModel grid, bool drawBorder)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            return (grid.Width + (drawBorder ? 2 : 0)) * CharsPerCell;
        }

        /// <summary>Filas que ocupa un tablero con su contorno (o sin él).</summary>
        public static int RowsFor(GridModel grid, bool drawBorder)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            return grid.Height + (drawBorder ? 2 : 0);
        }

        /// <summary>
        /// Elige el nivel: lo centra en el cuadro, calcula su fondo y apaga el rayo del nivel
        /// anterior. Reserva memoria: una vez por nivel, nunca por cuadro.
        /// </summary>
        public void SetLevel(GridModel grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _backdrop = new LevelBackdrop(grid);

            // 📖 Regla 5: la caja del nivel más el anillo del contorno, centrada con floor.
            //    La columna en caracteres sale siempre par porque se cuenta en celdas.
            int cellColumns = Columns / CharsPerCell;
            _originX = Math.Max(0, (cellColumns - (grid.Width + 2 * Border)) / 2);
            _originY = Math.Max(0, (Rows - (grid.Height + 2 * Border)) / 2);

            _rayEffect.Stop();
        }

        /// <summary>Dispara el destello desde una celda (la cabeza, al comer).</summary>
        /// <remarks>
        /// 📖 El juego ya no lo usa: al comer ahora corre <see cref="EatEffect"/>. El rayo queda en
        /// esta capa porque el golden lo dispara y fija su dibujo.
        /// </remarks>
        public void TriggerRay(GridPos origin)
        {
            if (_grid == null)
                return;

            // 📖 El rayo se apaga cuando su frente pasa el borde más lejano del tablero.
            int maxHorizontal = Math.Max(origin.X, _grid.Width - 1 - origin.X);
            int maxVertical = Math.Max(origin.Y, _grid.Height - 1 - origin.Y);

            _rayEffect.Trigger(origin, Math.Max(maxHorizontal, maxVertical));
        }

        public void AdvanceRay(float deltaTime) => _rayEffect.Advance(deltaTime);

        /// <summary>Pinta el nivel centrado en el cuadro, con el HUD arriba y la ayuda abajo.</summary>
        /// <param name="hud">Nivel, total y nombre. Con <see cref="HudInfo.Classic"/>, el HUD de antes y sin ayuda (el golden).</param>
        /// <param name="headVisible">
        /// false = la cabeza se dibuja como piso. Es el parpadeo de la pausa y de la gracia
        /// al continuar: la cabeza es lo único del tablero que se mueve con el juego frenado.
        /// </param>
        /// <exception cref="InvalidOperationException">Si no se eligió un nivel.</exception>
        public void Draw(AsciiCanvas canvas, IBoardView board, in HudInfo hud, bool headVisible)
        {
            if (_grid == null || _backdrop == null)
                throw new InvalidOperationException("No hay nivel: llamá a SetLevel antes de dibujar.");

            DrawLevel(canvas, _grid, _backdrop, board, headVisible);

            HudStateColumn = -1;
            HudCounterColumn = -1;
            HudCounterEnd = -1;

            if (Border == 0)
                return;

            if (hud.IsClassic)
            {
                DrawClassicHud(canvas, board, hud.Best);
                return;
            }

            DrawLevelHud(canvas, board, hud);

            // 📖 La ayuda cambia con el momento. Con un menú abierto (pausa, carteles) la pisa
            //    la del menú, que se dibuja después.
            DrawPadded(canvas, Rows - 1, board.IsOver && !board.IsWon ? MenuLayout.DeathHelp : MenuLayout.PlayHelp);
        }

        /// <summary>
        /// El fondo del menú principal, donde todavía no hay partida: el marco alrededor del
        /// cuadro entero y piso adentro. No depende del nivel.
        /// </summary>
        public void DrawEmpty(AsciiCanvas canvas)
        {
            int cellColumns = Columns / CharsPerCell;

            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < cellColumns; x++)
                {
                    bool edge = Border > 0 && (x == 0 || y == 0 || x == cellColumns - 1 || y == Rows - 1);
                    PutCell(canvas, x * CharsPerCell, y, edge ? CellKind.Wall : CellKind.Empty, outside: false);
                }
            }
        }

        /// <summary>
        /// Repinta una celda del nivel, con el relleno que la hace cuadrada. Es para las capas que
        /// van encima del tablero (la transición y los efectos de comer).
        /// </summary>
        public void PutLevelCell(AsciiCanvas canvas, GridPos cell, char glyph, CellKind kind)
        {
            int column = LevelColumn + cell.X * CharsPerCell;
            int row = LevelRow + cell.Y;

            canvas.Put(column, row, glyph, kind);

            for (int pad = 1; pad < CharsPerCell; pad++)
                canvas.Put(column + pad, row, ' ', kind);
        }

        private void DrawLevel(AsciiCanvas canvas, GridModel grid, LevelBackdrop backdrop, IBoardView board, bool headVisible)
        {
            GridPos food = default;
            bool hasFood = board.TryGetFood(out food);

            // 📖 Se recorre de -Border a Width+Border: el anillo de afuera es el contorno, y
            //    se pinta con la misma regla que el resto. El cuadro fuera de esta caja queda
            //    como lo dejó el Fill del AsciiFrame: negro.
            for (int y = -Border; y < grid.Height + Border; y++)
            {
                for (int x = -Border; x < grid.Width + Border; x++)
                {
                    BackdropCell cell = backdrop.At(x, y);
                    CellKind kind = cell switch
                    {
                        BackdropCell.Floor => KindAt(new GridPos(x, y), board, hasFood, food, headVisible),
                        BackdropCell.Wall => CellKind.Wall,
                        _ => CellKind.Empty,
                    };

                    PutCell(canvas, (_originX + x + Border) * CharsPerCell, _originY + y + Border, kind, cell == BackdropCell.Outside);
                }
            }
        }

        /// <summary>Una celda: su glifo y el relleno que la hace cuadrada.</summary>
        /// <param name="outside">true = negro: un espacio en vez del glifo del piso.</param>
        private void PutCell(AsciiCanvas canvas, int column, int row, CellKind kind, bool outside)
        {
            canvas.Put(column, row, outside ? ' ' : _palette.GlyphOf(kind), kind);

            // 📖 El relleno que hace la celda cuadrada: un espacio, del color de la celda.
            for (int pad = 1; pad < CharsPerCell; pad++)
                canvas.Put(column + pad, row, ' ', kind);
        }

        /// <summary>
        /// "NIVEL 3/8  LA DONA  MANZANAS 4/12" centrado en la fila de arriba. Al morir dice
        /// CHOCASTE y al ganar ¡COMPLETO!, en el lugar de MANZANAS.
        /// </summary>
        private void DrawLevelHud(AsciiCanvas canvas, IBoardView board, in HudInfo hud)
        {
            string state = !board.IsOver ? MenuLayout.HudApplesLabel
                         : board.IsWon ? MenuLayout.HudCompleteLabel
                         : MenuLayout.HudCrashedLabel;

            // 📖 Un espacio de cada lado, para que el texto no toque el contorno.
            int width = 1 + MenuLayout.HudLevelPrefix.Length + AsciiCanvas.DigitCount(hud.Level)
                      + MenuLayout.HudSeparator.Length + AsciiCanvas.DigitCount(hud.LevelCount)
                      + MenuLayout.HudGap.Length + hud.LevelName.Length + MenuLayout.HudGap.Length
                      + state.Length + AsciiCanvas.DigitCount(board.Score)
                      + MenuLayout.HudSeparator.Length + AsciiCanvas.DigitCount(board.FoodTarget) + 1;

            int column = canvas.PutText(Math.Max(0, (Columns - width) / 2), 0, " ", CellKind.Hud);
            column = canvas.PutText(column, 0, MenuLayout.HudLevelPrefix, CellKind.Hud);
            column = canvas.PutInt(column, 0, hud.Level, CellKind.Hud);
            column = canvas.PutText(column, 0, MenuLayout.HudSeparator, CellKind.Hud);
            column = canvas.PutInt(column, 0, hud.LevelCount, CellKind.Hud);
            column = canvas.PutText(column, 0, MenuLayout.HudGap, CellKind.Hud);
            column = canvas.PutText(column, 0, hud.LevelName, CellKind.Hud);
            column = canvas.PutText(column, 0, MenuLayout.HudGap, CellKind.Hud);
            HudStateColumn = column;
            column = canvas.PutText(column, 0, state, CellKind.Hud);
            HudCounterColumn = column;
            column = canvas.PutInt(column, 0, board.Score, CellKind.Hud);
            column = canvas.PutText(column, 0, MenuLayout.HudSeparator, CellKind.Hud);
            column = canvas.PutInt(column, 0, board.FoodTarget, CellKind.Hud);
            HudCounterEnd = column;
            canvas.PutText(column, 0, " ", CellKind.Hud);
        }

        /// <summary>Un texto centrado en el cuadro con un espacio de cada lado, en amarillo.</summary>
        private void DrawPadded(AsciiCanvas canvas, int row, string text)
        {
            int column = canvas.PutText(Math.Max(0, (Columns - text.Length - 2) / 2), row, " ", CellKind.Hud);
            column = canvas.PutText(column, row, text, CellKind.Hud);
            canvas.PutText(column, row, " ", CellKind.Hud);
        }

        /// <summary>El HUD de antes de los niveles: score y récord. Solo lo usa el golden.</summary>
        private void DrawClassicHud(AsciiCanvas canvas, IBoardView board, int highScore)
        {
            // 📖 Si el texto no entra, se prioriza el texto y el marco se pierde: mejor un
            //    score legible que un marco prolijo. Lo que se pase del ancho se recorta.
            int left = Math.Max(0, (Columns - HudWidth(board, highScore)) / 2);

            int column = canvas.PutText(left, 0, " ", CellKind.Hud);
            column = canvas.PutText(column, 0, ScoreLabel, CellKind.Hud);
            column = canvas.PutInt(column, 0, board.Score, CellKind.Hud);

            column = canvas.PutText(column, 0, " ", CellKind.Hud);
            column = canvas.PutText(column, 0, BestScoreLabel, CellKind.Hud);
            column = canvas.PutInt(column, 0, highScore, CellKind.Hud);

            if (board.IsOver)
            {
                column = canvas.PutText(column, 0, " ", CellKind.Hud);
                column = canvas.PutText(column, 0, board.IsWon ? WonLabel : LostLabel, CellKind.Hud);
            }

            canvas.PutText(column, 0, " ", CellKind.Hud);
        }

        /// <summary>Cuántos caracteres ocupa el score. Debe coincidir con lo que escribe <see cref="DrawClassicHud"/>.</summary>
        private static int HudWidth(IBoardView board, int highScore)
        {
            // Un espacio a cada lado para que el texto no toque el marco.
            int width = 1 + ScoreLabel.Length + AsciiCanvas.DigitCount(board.Score)
                      + 1 + BestScoreLabel.Length + AsciiCanvas.DigitCount(highScore) + 1;

            if (board.IsOver)
                width += 1 + (board.IsWon ? WonLabel.Length : LostLabel.Length);

            return width;
        }

        /// <summary>Qué hay en una celda del piso.</summary>
        private CellKind KindAt(GridPos position, IBoardView board, bool hasFood, GridPos food, bool headVisible)
        {
            if (board.SnakeOccupies(position))
            {
                // 📖 Toda la víbora cambia de color al perder. No es una decisión de juego:
                //    el "está muerta" ya lo decidió el Core, acá solo se elige cómo se ve.
                if (board.IsOver)
                    return CellKind.SnakeDead;

                if (position != board.SnakeHead)
                    return CellKind.SnakeBody;

                // 📖 Apagada se ve el piso, no un hueco: así se lee como un parpadeo y no
                //    como que a la víbora le falta la cabeza.
                return headVisible ? CellKind.SnakeHead : CellKind.Empty;
            }

            if (hasFood && position == food)
                return CellKind.Food;

            if (_rayEffect.Covers(position))
                return CellKind.Ray;

            return CellKind.Empty;
        }
    }
}
