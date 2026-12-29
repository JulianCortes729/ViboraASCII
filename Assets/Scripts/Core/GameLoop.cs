using System;

namespace Vibora.Core
{
    /// <summary>
    /// Una partida: leer el input, mover la víbora, resolver si comió y si perdió.
    /// </summary>
    /// <remarks>
    /// Recibe todas sus dependencias por constructor, así que una partida entera se
    /// simula en un test con teclas y azar de mentira, sin abrir Unity.
    /// Se expone hacia afuera como <see cref="IBoardView"/>: quien dibuja solo mira.
    /// </remarks>
    public sealed class GameLoop : IBoardView
    {
        private readonly SnakeModel _snake;
        private readonly IInputReader _input;
        private readonly IFoodSpawner _spawner;

        private GridPos _food;
        private bool _hasFood;

        /// <param name="foodTarget">Manzanas para ganar el nivel. 0 = el juego clásico: se gana
        /// llenando el tablero.</param>
        /// <param name="firstFood">Dónde va la primera manzana (el '0' del mapa). null = al azar,
        /// como las demás.</param>
        public GameLoop(SnakeModel snake, IInputReader input, IFoodSpawner spawner, int foodTarget = 0, GridPos? firstFood = null)
        {
            _snake = snake ?? throw new ArgumentNullException(nameof(snake));
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));

            if (foodTarget < 0)
                throw new ArgumentOutOfRangeException(nameof(foodTarget), foodTarget, "El objetivo no puede ser negativo.");

            FoodTarget = foodTarget;

            if (firstFood.HasValue)
            {
                // 📖 El validador del nivel ya lo garantiza; si igual llega mal, es un error de
                //    programación y conviene que salte acá y no como una manzana invisible.
                if (!_snake.Grid.IsWalkable(firstFood.Value) || _snake.Occupies(firstFood.Value))
                    throw new ArgumentException($"La primera manzana en {firstFood.Value} no cae en una celda libre del piso.", nameof(firstFood));

                _food = firstFood.Value;
                _hasFood = true;
            }
            else
            {
                SpawnFood();
            }
        }

        public int Score { get; private set; }

        public bool IsOver { get; private set; }

        /// <summary>
        /// Se cumplió el nivel: se comieron <see cref="FoodTarget"/> manzanas o, sin objetivo
        /// (o antes de llegar), la víbora llenó todo el piso.
        /// </summary>
        public bool IsWon { get; private set; }

        /// <summary>Manzanas para ganar el nivel. 0 = sin objetivo: se gana llenando el tablero.</summary>
        public int FoodTarget { get; }

        public StepOutcome LastOutcome { get; private set; } = StepOutcome.Moved;

        public int StepCount { get; private set; }

        // ---- IBoardView: solo lectura ----

        public GridModel Grid => _snake.Grid;

        public GridPos SnakeHead => _snake.Head;

        public int SnakeLength => _snake.Length;

        public GridPos SnakeSegment(int index) => _snake.GetSegment(index);

        public bool SnakeOccupies(GridPos position) => _snake.Occupies(position);

        public bool TryGetFood(out GridPos food)
        {
            food = _food;
            return _hasFood;
        }

        // ---- La partida ----

        /// <summary>Avanza un paso. Después de terminar, no hace nada más.</summary>
        public StepOutcome Step()
        {
            if (IsOver)
                return LastOutcome;

            // 📖 Sin input pendiente se sigue derecho. El juego nunca se queda quieto.
            Direction direction = _snake.CurrentDirection;

            if (_input.TryConsumeDirection(out Direction requested))
                direction = requested;

            // 📖 Hay que mirar el destino ANTES de mover, porque 'grow' se decide antes
            //    del paso. PeekNext aplica la misma regla de giro que TryAdvance.
            bool eats = _hasFood && _snake.PeekNext(direction) == _food;

            LastOutcome = _snake.TryAdvance(direction, grow: eats);
            StepCount++;

            if (LastOutcome != StepOutcome.Moved)
            {
                IsOver = true;
                return LastOutcome;
            }

            if (!eats)
                return LastOutcome;

            Score++;

            // 📖 Regla 13 de la spec de niveles: la manzana que cumple el objetivo gana el nivel
            //    en este mismo paso, sin hacer aparecer otra (el próximo Step ya no hace nada).
            if (FoodTarget > 0 && Score >= FoodTarget)
            {
                _hasFood = false;
                IsWon = true;
                IsOver = true;
                return LastOutcome;
            }

            // 📖 Respawn DESPUÉS de crecer, nunca antes: si no, la manzana nueva podría
            //    caer en la celda que la víbora acaba de ocupar y quedar inalcanzable.
            SpawnFood();

            if (!_hasFood)
            {
                // No quedó una sola celda libre: la víbora es el tablero. Con objetivo también
                // gana (regla 14): no hay dónde poner la manzana que falta.
                IsWon = true;
                IsOver = true;
            }

            return LastOutcome;
        }

        private void SpawnFood() => _hasFood = _spawner.TryPlace(_snake, out _food);
    }
}
