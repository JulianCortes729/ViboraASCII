using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Pinta la <see cref="LevelTransition"/> encima del tablero y debajo del menú: la ola que
    /// recorre la víbora, el contador que destella, la onda del final y el barrido que deja el
    /// nivel nuevo detrás de su frente.
    /// </summary>
    /// <remarks>
    /// 📖 Tarea 16 de docs/specs/sistema-de-niveles.md. Usa solo los glifos y colores que ya
    /// existen: magenta es el color del rayo (<see cref="CellKind.Ray"/>) y el verde claro el de
    /// la cabeza (<see cref="CellKind.SnakeHead"/>).
    /// 🧩 "Lo de antes" del barrido es una foto del cuadro (<see cref="CaptureOld"/>), tomada al
    /// empezar: así sirve igual para el nivel anterior que para el fondo del menú, y la capa no
    /// tiene que saber cuál era.
    /// 🔴GC La foto se reserva en el constructor: <see cref="Draw"/> no crea nada.
    /// </remarks>
    public sealed class LevelTransitionLayer
    {
        private readonly AsciiPalette _palette;
        private readonly AsciiCanvas _old;
        private MenuScreen _closingScreen;

        /// <param name="width">Ancho del cuadro en caracteres (96).</param>
        /// <param name="height">Alto del cuadro (27).</param>
        public LevelTransitionLayer(int width, int height, AsciiPalette palette)
        {
            _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));
            _old = new AsciiCanvas(width, height);
        }

        /// <summary>La foto de lo que había antes del barrido.</summary>
        public AsciiCanvas Old => _old;

        /// <summary>
        /// Guarda lo que se ve antes del barrido: lo que queda delante del frente. Se llama una vez,
        /// al empezarlo, con el cuadro ya dibujado sin el panel.
        /// </summary>
        /// <param name="closingScreen">El panel que estaba abierto y se cierra primero, o None.</param>
        public void CaptureOld(AsciiCanvas canvas, MenuScreen closingScreen)
        {
            _old.CopyFrom(canvas);
            _closingScreen = closingScreen;
        }

        /// <summary>
        /// La distancia de <paramref name="from"/> a la celda del piso más lejana: hasta ahí llega
        /// la onda del final.
        /// </summary>
        /// <remarks>
        /// 📖 Distancia en línea recta por filas y columnas (Manhattan), no por el camino: la onda
        /// es un rombo que crece desde la cabeza, como el barrido diagonal. Una vez por campaña.
        /// </remarks>
        public static int FarthestFloorDistance(GridModel grid, GridPos from)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            int farthest = 0;

            for (int i = 0; i < grid.WalkableCount; i++)
                farthest = Math.Max(farthest, Distance(grid.WalkableAt(i), from));

            return farthest;
        }

        /// <param name="board">La partida que dibujó el tablero: el nivel que se celebra o el nuevo.</param>
        /// <param name="boardLayer">Dónde quedó el nivel en el cuadro y dónde está el contador del HUD.</param>
        /// <param name="menu">Para el panel que se cierra al empezar el barrido.</param>
        public void Draw(AsciiCanvas canvas, LevelTransition transition, IBoardView board, BoardLayer boardLayer, MenuLayer menu)
        {
            switch (transition.Kind)
            {
                case LevelTransitionKind.Celebrate:
                case LevelTransitionKind.Finale:
                    DrawCelebration(canvas, transition, board, boardLayer);
                    break;

                case LevelTransitionKind.Sweep:
                    DrawSweep(canvas, transition, board, boardLayer, menu);
                    break;
            }
        }

        // ---------------- celebración ----------------

        private void DrawCelebration(AsciiCanvas canvas, LevelTransition transition, IBoardView board, BoardLayer layer)
        {
            // 📖 El tablero pinta la víbora terminada como muerta ('x' rojo oscuro): eso es del
            //    fin de partida, y el golden lo fija. Acá se repinta entera, segmento por segmento.
            for (int i = 0; i < board.SnakeLength; i++)
            {
                CellKind normal = i == 0 ? CellKind.SnakeHead : CellKind.SnakeBody;
                CellKind kind = transition.WaveCellAt(i) switch
                {
                    LevelWaveCell.Flashing => CellKind.Ray,
                    LevelWaveCell.Settled => CellKind.SnakeHead,
                    _ => normal,
                };

                PutCell(canvas, layer, board.SnakeSegment(i), _palette.GlyphOf(normal), kind);
            }

            if (transition.CounterFlashing && layer.HudCounterColumn >= 0)
            {
                for (int column = layer.HudCounterColumn; column < layer.HudCounterEnd; column++)
                    canvas.Put(column, 0, canvas.GlyphAt(column, 0), CellKind.Ray);
            }

            if (transition.Kind == LevelTransitionKind.Finale)
                DrawRipple(canvas, transition, board, layer);
        }

        /// <summary>Cada '.' del piso destella cuando le llega la onda que sale de la cabeza.</summary>
        private void DrawRipple(AsciiCanvas canvas, LevelTransition transition, IBoardView board, BoardLayer layer)
        {
            GridModel grid = board.Grid;
            GridPos head = board.SnakeHead;
            char floor = _palette.GlyphOf(CellKind.Empty);

            // 🟡PERF Solo las celdas del piso (como mucho 46×25), con su lista precalculada.
            for (int i = 0; i < grid.WalkableCount; i++)
            {
                GridPos cell = grid.WalkableAt(i);

                if (board.SnakeOccupies(cell) || !transition.RippleFlashesAt(Distance(cell, head)))
                    continue;

                PutCell(canvas, layer, cell, floor, CellKind.Ray);
            }
        }

        // ---------------- barrido ----------------

        private void DrawSweep(AsciiCanvas canvas, LevelTransition transition, IBoardView board, BoardLayer layer, MenuLayer menu)
        {
            // 📖 Primero se cierra el panel sobre lo de antes. El nivel nuevo todavía no se ve.
            if (transition.Stage == LevelTransitionStage.PanelClose)
            {
                canvas.CopyFrom(_old);
                menu.DrawClosingPanel(canvas, _closingScreen, transition.ClosingOpenness);
                return;
            }

            HideWhatHasNotAppeared(canvas, transition, board, layer);

            if (transition.Stage != LevelTransitionStage.Sweep)
                return;

            // 🟡PERF 48×27 celdas, como mucho 25 veces por segundo, y solo mientras barre.
            int columns = canvas.Width / BoardLayer.CharsPerCell;
            char front = _palette.GlyphOf(CellKind.Empty);

            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    LevelSweepCell cell = transition.SweepCellAt(x, y);

                    if (cell == LevelSweepCell.New)
                        continue;

                    int column = x * BoardLayer.CharsPerCell;

                    for (int pad = 0; pad < BoardLayer.CharsPerCell; pad++)
                    {
                        if (cell == LevelSweepCell.Old)
                            canvas.CopyCell(_old, column + pad, y);
                        else
                            canvas.Put(column + pad, y, pad == 0 ? front : ' ', CellKind.Ray);
                    }
                }
            }
        }

        /// <summary>La víbora y la primera manzana aparecen después del barrido: hasta entonces, piso.</summary>
        private void HideWhatHasNotAppeared(AsciiCanvas canvas, LevelTransition transition, IBoardView board, BoardLayer layer)
        {
            char floor = _palette.GlyphOf(CellKind.Empty);

            if (!transition.BodyVisible)
            {
                for (int i = 1; i < board.SnakeLength; i++)
                    PutCell(canvas, layer, board.SnakeSegment(i), floor, CellKind.Empty);
            }

            if (!transition.HeadVisible)
                PutCell(canvas, layer, board.SnakeHead, floor, CellKind.Empty);

            if (transition.FoodReveal == IntroReveal.Shown || !board.TryGetFood(out GridPos food))
                return;

            if (transition.FoodReveal == IntroReveal.Flashing)
                PutCell(canvas, layer, food, _palette.GlyphOf(CellKind.Food), CellKind.Ray);
            else
                PutCell(canvas, layer, food, floor, CellKind.Empty);
        }

        // ---------------- celdas ----------------

        private static int Distance(GridPos a, GridPos b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        /// <summary>Una celda del nivel: su glifo y el relleno que la hace cuadrada, del mismo color.</summary>
        private static void PutCell(AsciiCanvas canvas, BoardLayer layer, GridPos cell, char glyph, CellKind kind)
        {
            int column = layer.LevelColumn + cell.X * BoardLayer.CharsPerCell;
            int row = layer.LevelRow + cell.Y;

            canvas.Put(column, row, glyph, kind);

            for (int pad = 1; pad < BoardLayer.CharsPerCell; pad++)
                canvas.Put(column + pad, row, ' ', kind);
        }
    }
}
