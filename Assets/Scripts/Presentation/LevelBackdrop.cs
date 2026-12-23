using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>Cómo se ve una celda del fondo de un nivel.</summary>
    public enum BackdropCell : byte
    {
        /// <summary>Negro: ni piso ni contorno.</summary>
        Outside = 0,

        /// <summary>El contorno '#': no se pisa y toca el piso.</summary>
        Wall = 1,

        /// <summary>Se pisa.</summary>
        Floor = 2,
    }

    /// <summary>
    /// El fondo de un nivel: qué celdas son piso, cuáles contorno y cuáles negro. Cubre la
    /// caja del nivel más un anillo de una celda alrededor, donde va el contorno de afuera.
    /// </summary>
    /// <remarks>
    /// 📖 Regla 4 de docs/specs/sistema-de-niveles.md: el contorno no se dibuja a mano. Una
    /// celda que no se pisa y toca el piso (con los 8 vecinos, para cerrar las esquinas) se
    /// ve '#'; el resto, negro. En un rectángulo, el anillo entero es contorno: es el marco
    /// de siempre.
    /// 🔴GC Se calcula una vez por nivel; después <see cref="At"/> es un índice en un arreglo.
    /// </remarks>
    public sealed class LevelBackdrop
    {
        private readonly BackdropCell[] _cells;

        public LevelBackdrop(GridModel grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            Width = grid.Width + 2;
            Height = grid.Height + 2;
            _cells = new BackdropCell[Width * Height];

            for (int y = -1; y <= grid.Height; y++)
            {
                for (int x = -1; x <= grid.Width; x++)
                {
                    var cell = new GridPos(x, y);
                    _cells[IndexOf(x, y)] = grid.IsWalkable(cell) ? BackdropCell.Floor
                        : TouchesFloor(grid, cell) ? BackdropCell.Wall
                        : BackdropCell.Outside;
                }
            }
        }

        /// <summary>Ancho del fondo en celdas: el nivel más el anillo.</summary>
        public int Width { get; }

        /// <summary>Alto del fondo en celdas: el nivel más el anillo.</summary>
        public int Height { get; }

        /// <summary>La celda (x, y) del nivel; el anillo va de -1 a Width − 2. Más afuera, negro.</summary>
        public BackdropCell At(int x, int y)
        {
            if (x < -1 || y < -1 || x > Width - 2 || y > Height - 2)
                return BackdropCell.Outside;

            return _cells[IndexOf(x, y)];
        }

        private int IndexOf(int x, int y) => ((y + 1) * Width) + x + 1;

        private static bool TouchesFloor(GridModel grid, GridPos cell)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx != 0 || dy != 0) && grid.IsWalkable(new GridPos(cell.X + dx, cell.Y + dy)))
                        return true;
                }
            }

            return false;
        }
    }
}
