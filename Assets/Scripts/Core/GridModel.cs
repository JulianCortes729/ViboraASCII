using System;

namespace Vibora.Core
{
    /// <summary>
    /// El tablero: sus dimensiones, qué celdas se pueden pisar y las cuentas para moverse
    /// entre coordenada e índice. No guarda quién ocupa cada celda — eso es de quien ocupa
    /// el tablero, no del tablero.
    /// </summary>
    /// <remarks>
    /// 🧩 La forma del nivel es una máscara de transitables (docs/specs/sistema-de-niveles.md,
    /// tarea 1). Una máscara y no un enum de terreno: un obstáculo estático ya es "no
    /// transitable", y un enemigo no es terreno. El rectángulo de siempre es una máscara
    /// toda en true.
    /// </remarks>
    public sealed class GridModel
    {
        private readonly bool[] _walkable;

        // 📖 Los índices de las transitables, en orden de filas, calculados una sola vez:
        //    el spawner los recorre en cada manzana sin mirar las celdas de afuera.
        private readonly int[] _walkableIndices;

        public int Width { get; }
        public int Height { get; }

        /// <summary>Cantidad total de celdas, transitables o no.</summary>
        public int CellCount { get; }

        /// <summary>Cantidad de celdas que se pueden pisar. Es el techo del largo de la víbora.</summary>
        public int WalkableCount => _walkableIndices.Length;

        /// <summary>Un tablero rectangular: todas las celdas son transitables.</summary>
        public GridModel(int width, int height)
            : this(width, height, null)
        {
        }

        /// <summary>Un tablero con forma: solo se pisan las celdas en true.</summary>
        /// <param name="walkable">Una entrada por celda, en orden de filas (<see cref="ToIndex"/>).
        /// Se copia: cambiarlo después no cambia el tablero.</param>
        public GridModel(int width, int height, bool[]? walkable)
        {
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width), width, "El ancho debe ser >= 1.");
            if (height < 1) throw new ArgumentOutOfRangeException(nameof(height), height, "El alto debe ser >= 1.");

            Width = width;
            Height = height;
            CellCount = width * height; // 📖 cacheado: se consulta seguido y nunca cambia.

            if (walkable != null && walkable.Length != CellCount)
                throw new ArgumentException($"La máscara tiene {walkable.Length} celdas y el tablero de {width}×{height} tiene {CellCount}.", nameof(walkable));

            _walkable = new bool[CellCount];
            int count = 0;

            for (int i = 0; i < CellCount; i++)
            {
                _walkable[i] = walkable == null || walkable[i];

                if (_walkable[i])
                    count++;
            }

            _walkableIndices = new int[count];
            int next = 0;

            for (int i = 0; i < CellCount; i++)
            {
                if (_walkable[i])
                    _walkableIndices[next++] = i;
            }
        }

        public bool Contains(GridPos position)
            => position.X >= 0 && position.X < Width
            && position.Y >= 0 && position.Y < Height;

        /// <summary>¿Se puede pisar esta celda? Afuera del tablero, no. O(1).</summary>
        // 🟡PERF Se llama en cada paso de la víbora: un índice en un arreglo.
        public bool IsWalkable(GridPos position) => Contains(position) && _walkable[ToIndex(position)];

        /// <summary>La transitable número <paramref name="i"/> (de 0 a WalkableCount − 1), en orden de filas.</summary>
        public GridPos WalkableAt(int i) => FromIndex(_walkableIndices[i]);

        /// <summary>Coordenada -> índice plano. Sin validar: los callers ya usaron Contains.</summary>
        // 📖 Aplanar la grilla a un solo array es más rápido que un array de arrays:
        //    una sola reserva de memoria y todo contiguo (mejor uso de la caché del CPU).
        public int ToIndex(GridPos position) => (position.Y * Width) + position.X;

        /// <summary>Índice plano -> coordenada.</summary>
        public GridPos FromIndex(int index) => new GridPos(index % Width, index / Width);
    }
}
