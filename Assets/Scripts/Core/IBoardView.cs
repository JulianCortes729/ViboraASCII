namespace Vibora.Core
{
    /// <summary>
    /// El tablero visto por quien solo tiene derecho a mirarlo.
    /// </summary>
    /// <remarks>
    /// 🧩 Es una <b>interfaz de solo lectura</b>. El renderer recibe esto y no el
    /// <see cref="GameLoop"/> entero: así no tiene forma de llamar a Step() ni de
    /// modificar la víbora, ni por error ni por atajo apurado. La capa que dibuja
    /// queda incapaz de cambiar el juego — garantizado por el compilador, no por
    /// buena voluntad. ⚠️SOLID
    /// </remarks>
    public interface IBoardView
    {
        GridModel Grid { get; }

        GridPos SnakeHead { get; }

        int SnakeLength { get; }

        /// <summary>Segmento por posición: 0 es la cabeza y <see cref="SnakeLength"/> − 1 la cola.</summary>
        /// <remarks>📖 La ola de la celebración recorre la víbora en este orden (spec de niveles).</remarks>
        GridPos SnakeSegment(int index);

        bool SnakeOccupies(GridPos position);

        /// <summary>False si no hay manzana en el tablero (se ganó la partida).</summary>
        bool TryGetFood(out GridPos food);

        int Score { get; }

        bool IsOver { get; }

        /// <summary>Se cumplió el nivel (o, sin objetivo, se llenó el tablero).</summary>
        bool IsWon { get; }

        /// <summary>Manzanas para ganar el nivel. 0 = sin objetivo, el juego clásico.</summary>
        int FoodTarget { get; }
    }
}
