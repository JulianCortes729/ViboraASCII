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
        public LevelMap(GridModel grid, GridPos start, GridPos? firstFood)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Start = start;
            FirstFood = firstFood;
        }

        public GridModel Grid { get; }

        /// <summary>Dónde nace la cabeza: la '@' del mapa.</summary>
        public GridPos Start { get; }

        /// <summary>Dónde va la primera manzana: el '0' del mapa, o null si sale al azar.</summary>
        public GridPos? FirstFood { get; }
    }
}
