using System;
using System.Security.Cryptography;
using System.Text;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// Quien sabe convertir un tablero en el texto que ve el jugador. El guion de abajo
    /// no sabe si atrás está el renderer viejo o las piezas nuevas: por eso sirve para
    /// comparar los dos.
    /// </summary>
    internal interface IFrameSource
    {
        /// <summary>Arranca con un tablero nuevo (y descarta el anterior).</summary>
        void Begin(GridModel grid, bool drawBorder);

        void TriggerRay(GridPos origin);

        void AdvanceRay(float deltaTime);

        string Render(IBoardView board, int highScore);
    }

    /// <summary>
    /// Una tanda fija de partidas jugadas solas, con semilla fija. Devuelve una línea por
    /// cuadro dibujado: nombre del cuadro y huella SHA-256 (recortada) de su texto.
    /// </summary>
    /// <remarks>
    /// 📖 Se guarda la huella y no el texto entero porque son miles de cuadros: el texto
    /// completo pesaría varios MB. Si dos textos difieren en UN carácter, sus huellas
    /// son totalmente distintas, así que la comparación sigue siendo carácter por carácter.
    /// </remarks>
    internal static class FrameGoldenScenario
    {
        public const int Seed = 12345;

        /// <summary>Un cuadro cada 1/60 s, como el juego a 60 fps.</summary>
        private const float FrameTime = 1f / 60f;

        /// <summary>Cuadros por paso: a 60 fps y 8 pasos por segundo, unos 7.</summary>
        private const int FramesPerTick = 7;

        private const int HashBytes = 8;

        public static string Run(IFrameSource source, Action<string, string>? onFrame = null)
        {
            var dump = new StringBuilder();

            void Frame(string label, IBoardView board, int best)
            {
                source.AdvanceRay(FrameTime);
                string text = source.Render(board, best);
                dump.Append(label).Append('\t').Append(Hash(text)).Append('\n');
                onFrame?.Invoke(label, text);
            }

            // Tablero chico con marco: partida entera y fin.
            PlayGame("chico", new GridModel(12, 8), drawBorder: true, best: 3, maxTicks: 400, source, Frame);

            // Tablero chico sin marco: sin marco no hay fila de score.
            PlayGame("sinmarco", new GridModel(12, 8), drawBorder: false, best: 0, maxTicks: 400, source, Frame);

            // El tamaño real del juego: 40×25, o sea un cuadro de 84×27.
            PlayGame("real", new GridModel(40, 25), drawBorder: true, best: 57, maxTicks: 300, source, Frame);

            // Casos que una partida jugada sola no alcanza: ganar y números enormes.
            var grid = new GridModel(40, 25);
            source.Begin(grid, drawBorder: true);
            Frame("ganada", FakeBoard.Won(grid, score: 997), 997);
            Frame("numeros-grandes", FakeBoard.Playing(grid, score: 1234567), int.MaxValue);
            Frame("numeros-grandes-fin", FakeBoard.Lost(grid, score: 0), 0);

            return dump.ToString();
        }

        private static void PlayGame(string name, GridModel grid, bool drawBorder, int best, int maxTicks,
            IFrameSource source, Action<string, IBoardView, int> frame)
        {
            source.Begin(grid, drawBorder);

            var input = new PilotInput();
            var snake = new SnakeModel(grid, new GridPos(grid.Width / 2, grid.Height / 2), Direction.Right, 3);
            var loop = new GameLoop(snake, input, new FoodSpawner(grid, new SystemRandom(Seed)));

            // 📖 Hasta la tarea 10 acá había un cuadro con el cartel viejo del menú. El cartel
            //    ya no existe, pero el cuadro también avanzaba el rayo: se conserva ese avance
            //    para que el resto del volcado siga dando idéntico al golden original.
            source.AdvanceRay(FrameTime);

            for (int tick = 0; tick < maxTicks && !loop.IsOver; tick++)
            {
                // 📖 Pasado el tope, el piloto deja de esquivar: así toda partida termina
                //    y siempre hay un cuadro de fin.
                input.Next = Pilot(loop, grid, snake.CurrentDirection, avoid: tick < maxTicks - 60);

                int scoreBefore = loop.Score;
                loop.Step();

                if (loop.Score > scoreBefore)
                    source.TriggerRay(loop.SnakeHead);

                frame($"{name}/paso{tick}", loop, best);

                // 📖 El juego redibuja cada cuadro mientras hay rayo. Acá se dibujan siempre 7 por
                //    paso, haya rayo o no: más cuadros comparados y el guion no depende del rayo.
                for (int extra = 1; extra < FramesPerTick && !loop.IsOver; extra++)
                    frame($"{name}/paso{tick}.{extra}", loop, best);

                // 📖 Lo mismo con el cuadro del cartel viejo de pausa (ver arriba).
                if (tick == 5)
                    source.AdvanceRay(FrameTime);
            }

            // Por si se terminó por tope sin chocar: el último cuadro queda en el volcado igual.
            frame($"{name}/final", loop, best);
        }

        /// <summary>Va hacia la manzana sin chocar, si puede. Determinista: mismo tablero, misma decisión.</summary>
        private static Direction Pilot(IBoardView board, GridModel grid, Direction current, bool avoid)
        {
            if (!avoid)
                return current;

            GridPos head = board.SnakeHead;
            Direction towardX = current;
            Direction towardY = current;

            if (board.TryGetFood(out GridPos food))
            {
                towardX = food.X > head.X ? Direction.Right : food.X < head.X ? Direction.Left : current;
                towardY = food.Y > head.Y ? Direction.Down : food.Y < head.Y ? Direction.Up : current;
            }

            Direction[] candidates =
            {
                towardX, towardY, current,
                (Direction)(((int)current + 1) % 4),
                (Direction)(((int)current + 3) % 4)
            };

            foreach (Direction candidate in candidates)
            {
                if (candidate.IsOpposite(current))
                    continue;

                GridPos next = head + candidate.Delta();

                if (grid.Contains(next) && !board.SnakeOccupies(next))
                    return candidate;
            }

            return current;
        }

        private static string Hash(string text)
        {
            using var sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));

            // 📖 Con los primeros 8 bytes alcanza: la chance de que dos cuadros distintos
            //    compartan huella es de una en 18 trillones, y el archivo pesa 4 veces menos.
            var hex = new StringBuilder(HashBytes * 2);
            for (int i = 0; i < HashBytes; i++)
                hex.Append(bytes[i].ToString("x2"));

            return hex.ToString();
        }

        /// <summary>Teclado del piloto: entrega la dirección que el guion decidió para este paso.</summary>
        private sealed class PilotInput : IInputReader
        {
            public Direction Next { get; set; }

            public bool TryConsumeDirection(out Direction direction)
            {
                direction = Next;
                return true;
            }

            public void Clear() { }
        }

        /// <summary>Tablero armado a mano, para estados que una partida corta no alcanza.</summary>
        private sealed class FakeBoard : IBoardView
        {
            private readonly bool _hasFood;
            private readonly GridPos _food;

            private FakeBoard(GridModel grid, int score, bool isOver, bool isWon, bool hasFood)
            {
                Grid = grid;
                Score = score;
                IsOver = isOver;
                IsWon = isWon;
                _hasFood = hasFood;
                _food = new GridPos(3, 2);
            }

            public static FakeBoard Won(GridModel grid, int score) => new FakeBoard(grid, score, true, true, false);

            public static FakeBoard Lost(GridModel grid, int score) => new FakeBoard(grid, score, true, false, true);

            public static FakeBoard Playing(GridModel grid, int score) => new FakeBoard(grid, score, false, false, true);

            public GridModel Grid { get; }

            // 📖 Una víbora en forma de L en la esquina, con la cabeza en (5,1).
            public GridPos SnakeHead => new GridPos(5, 1);

            public int SnakeLength => 6;

            // 📖 La misma L, de la cabeza a la cola.
            private static readonly GridPos[] Segments =
            {
                new GridPos(5, 1), new GridPos(4, 1), new GridPos(3, 1), new GridPos(2, 1), new GridPos(1, 1), new GridPos(1, 2),
            };

            public GridPos SnakeSegment(int index) => Segments[index];

            public bool SnakeOccupies(GridPos position)
                => (position.Y == 1 && position.X >= 1 && position.X <= 5) || (position.X == 1 && position.Y == 2);

            public bool TryGetFood(out GridPos food)
            {
                food = _food;
                return _hasFood;
            }

            public int Score { get; }

            public bool IsOver { get; }

            public bool IsWon { get; }

            // 📖 El golden es del juego clásico: sin objetivo.
            public int FoodTarget => 0;
        }
    }
}
