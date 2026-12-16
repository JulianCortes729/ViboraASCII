using System;
using System.Text;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Arma un cuadro completo: borra el canvas, pinta las capas en orden y lo pasa a
    /// texto con tags de color. El resultado queda en <see cref="Text"/>, listo para TMP.
    /// </summary>
    /// <remarks>
    /// C# puro y sin TMP a propósito: el <see cref="AsciiRenderer"/> solo le pasa el tiempo
    /// y copia el texto al label. Así el cuadro entero se puede testear en EditMode, que es
    /// lo que hace el test del volcado (criterio 22 de la spec de menús).
    /// 🔴GC Todo se crea en el constructor: <see cref="Compose"/> no aloca nada.
    /// </remarks>
    public sealed class AsciiFrame
    {
        private readonly GridModel _grid;
        private readonly AsciiPalette _palette;

        // 📖 Los colores se copian de la paleta en cada cuadro (son referencias a strings
        //    ya cacheados, no se crea nada). Así un cambio en el Inspector se ve enseguida.
        private readonly string[] _hexByKind;

        public AsciiFrame(GridModel grid, AsciiPalette palette, bool drawBorder)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));

            Board = new BoardLayer(grid, palette, drawBorder);
            Canvas = new AsciiCanvas(Board.Columns, Board.Rows);
            Text = new StringBuilder(AsciiSerializer.WorstCaseLength(Canvas.Width, Canvas.Height));
            _hexByKind = new string[Enum.GetValues(typeof(CellKind)).Length];
        }

        public BoardLayer Board { get; }

        public AsciiCanvas Canvas { get; }

        /// <summary>El último cuadro armado. Se reusa: no guardes la referencia esperando que no cambie.</summary>
        public StringBuilder Text { get; }

        public void Compose(IBoardView board, int highScore, GameState state)
        {
            Canvas.Fill(' ', CellKind.Empty);
            Board.Draw(Canvas, board, highScore);
            OverlayText.Draw(Canvas, state, _grid.Height, Board.Border, _palette);

            for (int kind = 0; kind < _hexByKind.Length; kind++)
                _hexByKind[kind] = _palette.HexOf((CellKind)kind);

            AsciiSerializer.Write(Canvas, _hexByKind, Text);
        }
    }
}
