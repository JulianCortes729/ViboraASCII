using System;

namespace Vibora.Core
{
    /// <summary>
    /// Lo que sale de leer el mapa de texto de un nivel: la forma del tablero, dónde nace la
    /// cabeza y, si el mapa la marca, dónde va la primera manzana.
    /// </summary>
    /// <remarks>
    /// 📖 El tablero es la caja que encierra las celdas que se pisan (regla 3 de la spec de
    /// niveles): los '#' y espacios de alrededor no entran. Las posiciones son de ese tablero,
    /// no del texto.
    /// </remarks>
    public sealed class LevelMap
    {
        /// <param name="textOffset">Dónde cae la celda (0, 0) en el texto del mapa (línea y
        /// columna desde 0). Sirve para que los errores nombren la fila y la columna del texto.</param>
        public LevelMap(GridModel grid, GridPos start, GridPos? firstFood, GridPos textOffset = default)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Start = start;
            FirstFood = firstFood;
            TextOffset = textOffset;
        }

        /// <summary>Dónde cae la celda (0, 0) en el texto del mapa: X es la columna e Y la línea, desde 0.</summary>
        public GridPos TextOffset { get; }

        /// <summary>"Fila r, columna c" de una celda, contadas desde 1 en el texto tal como se escribió.</summary>
        public string WhereInText(GridPos cell)
            => $"Fila {cell.Y + TextOffset.Y + 1}, columna {cell.X + TextOffset.X + 1}";

        public GridModel Grid { get; }

        /// <summary>Dónde nace la cabeza: la '@' del mapa.</summary>
        public GridPos Start { get; }

        /// <summary>Dónde va la primera manzana: el '0' del mapa, o null si sale al azar.</summary>
        public GridPos? FirstFood { get; }
    }
}
