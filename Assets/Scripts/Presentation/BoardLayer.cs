using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// La capa del tablero: marco, celdas, víbora, manzana, rayo y el score escrito sobre
    /// el marco de arriba. Escribe en un <see cref="AsciiCanvas"/>; no sabe nada de TMP.
    /// </summary>
    /// <remarks>
    /// Sale de <see cref="AsciiRenderer"/> (tarea 5 de la spec de menús). Antes el renderer
    /// armaba el string directo mientras recorría el tablero; ahora esta capa pinta celdas
    /// y el <see cref="AsciiSerializer"/> se encarga de los tags de color. Así el menú puede
    /// pintar encima sin saber nada del tablero.
    /// </remarks>
    public sealed class BoardLayer
    {
        // 📖 Medido en Fase 0: un glifo de Cascadia Mono da una celda de relación
        //    alto/ancho 1.98; dos glifos la dejan en 0.99, o sea cuadrada.
        public const int CharsPerCell = 2;

        private const string ScoreLabel = "SCORE ";
        private const string BestScoreLabel = " BEST ";
        private const string LostLabel = "FIN";
        private const string WonLabel = "GANASTE";

        private readonly GridModel _grid;
        private readonly AsciiPalette _palette;
        private readonly RayEffect _rayEffect = new RayEffect();

        /// <param name="drawBorder">Marco alrededor del tablero, por fuera de la grilla jugable. Arriba lleva el score.</param>
        public BoardLayer(GridModel grid, AsciiPalette palette, bool drawBorder)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));
            Border = drawBorder ? 1 : 0;
        }

        /// <summary>Cuántas celdas de marco hay de cada lado: 1 o 0.</summary>
        public int Border { get; }

        /// <summary>Columnas de texto que ocupa la capa. Con el tablero del juego (46) y marco, 96.</summary>
        public int Columns => (_grid.Width + 2 * Border) * CharsPerCell;

        /// <summary>Filas de texto que ocupa la capa. Con el tablero de 25 y marco, 27.</summary>
        public int Rows => _grid.Height + 2 * Border;

        public bool HasActiveRay => _rayEffect.IsActive;

        /// <summary>Dispara el destello desde una celda (la cabeza, al comer).</summary>
        public void TriggerRay(GridPos origin)
        {
            // 📖 El rayo se apaga cuando su frente pasa el borde más lejano del tablero.
            int maxHorizontal = Math.Max(origin.X, _grid.Width - 1 - origin.X);
            int maxVertical = Math.Max(origin.Y, _grid.Height - 1 - origin.Y);

            _rayEffect.Trigger(origin, Math.Max(maxHorizontal, maxVertical));
        }

        public void AdvanceRay(float deltaTime) => _rayEffect.Advance(deltaTime);

        /// <summary>Pinta el tablero entero en el canvas, empezando en la esquina (0,0).</summary>
        /// <param name="headVisible">
        /// false = la cabeza se dibuja como piso. Es el parpadeo de la pausa y de la gracia
        /// al continuar: la cabeza es lo único del tablero que se mueve con el juego frenado.
        /// </param>
        public void Draw(AsciiCanvas canvas, IBoardView board, int highScore, bool headVisible)
        {
            DrawCells(canvas, board, headVisible);

            if (Border > 0)
                DrawHud(canvas, board, highScore);
        }

        /// <summary>
        /// Solo el marco y el piso: sin víbora, manzana, rayo ni score. Es el fondo del menú
        /// principal, donde todavía no hay partida.
        /// </summary>
        public void DrawEmpty(AsciiCanvas canvas) => DrawCells(canvas, null, headVisible: true);

        /// <param name="board">null = tablero vacío (solo marco y piso).</param>
        private void DrawCells(AsciiCanvas canvas, IBoardView? board, bool headVisible)
        {
            GridPos food = default;
            bool hasFood = board != null && board.TryGetFood(out food);

            // 📖 Se recorre de -Border a Width+Border: las celdas de afuera de la grilla
            //    son el marco, y se pintan con la misma regla que el resto.
            for (int y = -Border; y < _grid.Height + Border; y++)
            {
                for (int x = -Border; x < _grid.Width + Border; x++)
                {
                    var position = new GridPos(x, y);
                    CellKind kind = board != null
                        ? KindAt(position, board, hasFood, food, headVisible)
                        : _grid.Contains(position) ? CellKind.Empty : CellKind.Wall;

                    int column = (x + Border) * CharsPerCell;
                    int row = y + Border;

                    canvas.Put(column, row, _palette.GlyphOf(kind), kind);

                    // 📖 El relleno que hace la celda cuadrada: un espacio, del color de la celda.
                    for (int pad = 1; pad < CharsPerCell; pad++)
                        canvas.Put(column + pad, row, ' ', kind);
                }
            }
        }

        /// <summary>El score centrado sobre el marco de arriba, tapando el marco.</summary>
        private void DrawHud(AsciiCanvas canvas, IBoardView board, int highScore)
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

        /// <summary>Cuántos caracteres ocupa el score. Debe coincidir con lo que escribe <see cref="DrawHud"/>.</summary>
        private static int HudWidth(IBoardView board, int highScore)
        {
            // Un espacio a cada lado para que el texto no toque el marco.
            int width = 1 + ScoreLabel.Length + AsciiCanvas.DigitCount(board.Score)
                      + 1 + BestScoreLabel.Length + AsciiCanvas.DigitCount(highScore) + 1;

            if (board.IsOver)
                width += 1 + (board.IsWon ? WonLabel.Length : LostLabel.Length);

            return width;
        }

        private CellKind KindAt(GridPos position, IBoardView board, bool hasFood, GridPos food, bool headVisible)
        {
            // 📖 Fuera de la grilla = marco. La pared no ocupa celdas jugables, así que
            //    la víbora no puede caminar sobre ella: choca al intentar salir.
            if (!_grid.Contains(position))
                return CellKind.Wall;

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
