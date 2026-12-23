using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Core.Tests
{
    /// <summary>Teclado de mentira: entrega las teclas que le digamos, en orden.</summary>
    internal sealed class ScriptedInputReader : IInputReader
    {
        private readonly Queue<Direction> _scripted = new Queue<Direction>();

        public ScriptedInputReader(params Direction[] directions)
        {
            foreach (Direction direction in directions)
                _scripted.Enqueue(direction);
        }

        public bool TryConsumeDirection(out Direction direction)
        {
            if (_scripted.Count == 0)
            {
                direction = default;
                return false;
            }

            direction = _scripted.Dequeue();
            return true;
        }

        public void Clear() => _scripted.Clear();
    }

    /// <summary>Tablero sin manzanas: para probar el movimiento sin que la comida moleste.</summary>
    internal sealed class NoFoodSpawner : IFoodSpawner
    {
        public bool TryPlace(SnakeModel snake, out GridPos position)
        {
            position = default;
            return false;
        }
    }

    /// <summary>Pone las manzanas exactamente donde le decimos, en orden.</summary>
    internal sealed class ScriptedFoodSpawner : IFoodSpawner
    {
        private readonly Queue<GridPos> _positions = new Queue<GridPos>();

        public ScriptedFoodSpawner(params GridPos[] positions)
        {
            foreach (GridPos position in positions)
                _positions.Enqueue(position);
        }

        public bool TryPlace(SnakeModel snake, out GridPos position)
        {
            if (_positions.Count == 0)
            {
                position = default;
                return false;
            }

            position = _positions.Dequeue();
            return true;
        }
    }

    [TestFixture]
    public sealed class GameLoopTests
    {
        private static GameLoop Loop(IInputReader input, IFoodSpawner? spawner = null, int length = 3)
        {
            var grid = new GridModel(10, 10);
            var snake = new SnakeModel(grid, new GridPos(5, 5), Direction.Right, length);
            return new GameLoop(snake, input, spawner ?? new NoFoodSpawner());
        }

        // ---------- movimiento ----------

        [Test]
        public void SinInput_SigueDerecho()
        {
            var loop = Loop(new ScriptedInputReader());

            loop.Step();
            loop.Step();

            Assert.AreEqual(new GridPos(7, 5), loop.SnakeHead);
        }

        [Test]
        public void ConInput_AplicaUnGiroPorPaso()
        {
            var loop = Loop(new ScriptedInputReader(Direction.Down, Direction.Left));

            loop.Step();
            Assert.AreEqual(new GridPos(5, 6), loop.SnakeHead);

            loop.Step();
            Assert.AreEqual(new GridPos(4, 6), loop.SnakeHead, "la esquina en L salió entera");
        }

        // ---------- comer ----------

        [Test]
        public void ComerLaManzana_CreceYSuma()
        {
            // Manzana justo enfrente, y otra lejos para el respawn.
            var loop = Loop(
                new ScriptedInputReader(),
                new ScriptedFoodSpawner(new GridPos(6, 5), new GridPos(0, 0)));

            Assert.AreEqual(3, loop.SnakeLength);
            Assert.AreEqual(0, loop.Score);

            loop.Step();

            Assert.AreEqual(4, loop.SnakeLength, "la víbora creció");
            Assert.AreEqual(1, loop.Score);
        }

        [Test]
        public void ComerLaManzana_ApareceUnaNueva()
        {
            var loop = Loop(
                new ScriptedInputReader(),
                new ScriptedFoodSpawner(new GridPos(6, 5), new GridPos(0, 0)));

            loop.Step();

            Assert.IsTrue(loop.TryGetFood(out GridPos nueva));
            Assert.AreEqual(new GridPos(0, 0), nueva, "la manzana se mudó");
        }

        [Test]
        public void PasarAlLado_NoEsComer()
        {
            // Manzana en (6,6): la víbora pasa por (6,5), no la toca.
            var loop = Loop(new ScriptedInputReader(), new ScriptedFoodSpawner(new GridPos(6, 6)));

            loop.Step();

            Assert.AreEqual(3, loop.SnakeLength);
            Assert.AreEqual(0, loop.Score);
            Assert.IsTrue(loop.TryGetFood(out GridPos sigue));
            Assert.AreEqual(new GridPos(6, 6), sigue, "la manzana sigue donde estaba");
        }

        [Test]
        public void ComerVariasSeguidas_AcumulaScore()
        {
            var loop = Loop(
                new ScriptedInputReader(),
                new ScriptedFoodSpawner(new GridPos(6, 5), new GridPos(7, 5), new GridPos(8, 5), new GridPos(0, 0)));

            loop.Step();
            loop.Step();
            loop.Step();

            Assert.AreEqual(3, loop.Score);
            Assert.AreEqual(6, loop.SnakeLength, "3 iniciales + 3 comidas");
        }

        [Test]
        public void GiroDe180_IgnoradoTambienParaDecidirSiCome()
        {
            // La víbora va a la derecha, se pide un giro de 180° (que se ignora) y la
            // manzana está adelante. Si GameLoop calculara el destino con la dirección
            // PEDIDA en vez de la resuelta, miraría la celda de atrás y no comería.
            var loop = Loop(
                new ScriptedInputReader(Direction.Left),
                new ScriptedFoodSpawner(new GridPos(6, 5), new GridPos(0, 0)));

            loop.Step();

            Assert.AreEqual(new GridPos(6, 5), loop.SnakeHead, "siguió a la derecha");
            Assert.AreEqual(1, loop.Score, "comió la manzana que tenía adelante");
            Assert.AreEqual(4, loop.SnakeLength);
        }

        // ---------- fin de partida ----------

        [Test]
        public void ChocarLaPared_TerminaLaPartida()
        {
            var loop = Loop(new ScriptedInputReader());

            for (int i = 0; i < 4; i++)
                Assert.AreEqual(StepOutcome.Moved, loop.Step(), $"paso {i}");

            Assert.AreEqual(StepOutcome.HitWall, loop.Step());
            Assert.IsTrue(loop.IsOver);
            Assert.IsFalse(loop.IsWon, "chocar no es ganar");
        }

        [Test]
        public void DespuesDePerder_LosPasosNoHacenNada()
        {
            var loop = Loop(new ScriptedInputReader());

            while (!loop.IsOver)
                loop.Step();

            int pasos = loop.StepCount;
            var cabeza = loop.SnakeHead;

            loop.Step();
            loop.Step();

            Assert.AreEqual(pasos, loop.StepCount);
            Assert.AreEqual(cabeza, loop.SnakeHead);
        }

        [Test]
        public void LlenarElTablero_EsGanar()
        {
            // Tablero de 1x2 con el spawner de verdad: la víbora nace en (0,0),
            // la única celda libre es (0,1), se la come y no queda lugar para otra.
            var grid = new GridModel(1, 2);
            var snake = new SnakeModel(grid, new GridPos(0, 0), Direction.Down, 1);
            var loop = new GameLoop(snake, new ScriptedInputReader(), new FoodSpawner(grid, new SystemRandom(1)));

            Assert.IsTrue(loop.TryGetFood(out GridPos manzana));
            Assert.AreEqual(new GridPos(0, 1), manzana, "la única celda libre");

            Assert.AreEqual(StepOutcome.Moved, loop.Step());

            Assert.IsTrue(loop.IsWon, "llenó el tablero");
            Assert.IsTrue(loop.IsOver);
            Assert.AreEqual(2, loop.SnakeLength);
            Assert.IsFalse(loop.TryGetFood(out _), "ya no hay dónde poner una manzana");
        }

        // ---------- objetivo de manzanas (niveles, tarea 4) ----------

        private static GameLoop LevelLoop(int target, IFoodSpawner spawner, GridPos? firstFood = null)
        {
            var grid = new GridModel(10, 10);
            var snake = new SnakeModel(grid, new GridPos(5, 5), Direction.Right, 3);
            return new GameLoop(snake, new ScriptedInputReader(), spawner, target, firstFood);
        }

        // 📖 Criterio 8 de la spec de niveles.
        [Test]
        public void ConObjetivoDe3_LaTerceraGanaYNoApareceOtra()
        {
            var loop = LevelLoop(3, new ScriptedFoodSpawner(new GridPos(6, 5), new GridPos(7, 5), new GridPos(8, 5), new GridPos(0, 0)));

            loop.Step();
            loop.Step();
            Assert.IsFalse(loop.IsOver, "con 2 de 3 se sigue jugando");
            Assert.IsTrue(loop.TryGetFood(out _));

            Assert.AreEqual(StepOutcome.Moved, loop.Step());

            Assert.AreEqual(3, loop.Score);
            Assert.IsTrue(loop.IsWon, "cumplió el nivel");
            Assert.IsTrue(loop.IsOver);
            Assert.IsFalse(loop.TryGetFood(out _), "no aparece una cuarta manzana");
        }

        [Test]
        public void DespuesDeGanarElNivel_LosPasosNoHacenNada()
        {
            var loop = LevelLoop(1, new ScriptedFoodSpawner(new GridPos(6, 5), new GridPos(0, 0)));

            loop.Step();
            int steps = loop.StepCount;
            GridPos head = loop.SnakeHead;

            loop.Step();
            loop.Step();

            Assert.AreEqual(steps, loop.StepCount);
            Assert.AreEqual(head, loop.SnakeHead);
            Assert.AreEqual(1, loop.Score);
        }

        // 📖 Criterio 9: sin objetivo, el juego de siempre.
        [Test]
        public void SinObjetivo_ComerNoTerminaLaPartida()
        {
            var loop = LevelLoop(0, new ScriptedFoodSpawner(new GridPos(6, 5), new GridPos(7, 5), new GridPos(8, 5), new GridPos(0, 0)));

            loop.Step();
            loop.Step();
            loop.Step();

            Assert.AreEqual(0, loop.FoodTarget);
            Assert.AreEqual(3, loop.Score);
            Assert.IsFalse(loop.IsOver);
            Assert.IsTrue(loop.TryGetFood(out GridPos food));
            Assert.AreEqual(new GridPos(0, 0), food);
        }

        // 📖 Regla 14: si se llena el piso antes del objetivo, también se gana.
        [Test]
        public void ConObjetivo_LlenarElPisoAntes_TambienGana()
        {
            var grid = new GridModel(1, 2);
            var snake = new SnakeModel(grid, new GridPos(0, 0), Direction.Down, 1);
            var loop = new GameLoop(snake, new ScriptedInputReader(), new FoodSpawner(grid, new SystemRandom(1)), foodTarget: 5);

            loop.Step();

            Assert.AreEqual(1, loop.Score);
            Assert.IsTrue(loop.IsWon);
            Assert.IsTrue(loop.IsOver);
        }

        [Test]
        public void ElObjetivo_SeVeDesdeElTablero()
        {
            IBoardView board = LevelLoop(12, new NoFoodSpawner());

            Assert.AreEqual(12, board.FoodTarget);
        }

        [Test]
        public void ObjetivoNegativo_Explota()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelLoop(-1, new NoFoodSpawner()));
        }

        // ---------- primera manzana (niveles, tarea 4) ----------

        // 📖 Criterio 7: la primera manzana va en el '0' del mapa; las demás, del spawner.
        [Test]
        public void ConPrimeraManzana_ArrancaAhiYLaSiguienteSaleDelSpawner()
        {
            var loop = LevelLoop(0, new ScriptedFoodSpawner(new GridPos(0, 0)), firstFood: new GridPos(8, 5));

            Assert.IsTrue(loop.TryGetFood(out GridPos first));
            Assert.AreEqual(new GridPos(8, 5), first, "la del mapa, sin pedirle nada al spawner");

            loop.Step();
            loop.Step();
            loop.Step();

            Assert.AreEqual(1, loop.Score);
            Assert.IsTrue(loop.TryGetFood(out GridPos second));
            Assert.AreEqual(new GridPos(0, 0), second, "la segunda es la primera del spawner");
        }

        [Test]
        public void ConPrimeraManzana_ElAzarNoSeGastaEnElla()
        {
            // Un azar de un solo número: si GameLoop lo usara para la primera, no quedaría para la segunda.
            var grid = new GridModel(10, 10);
            var snake = new SnakeModel(grid, new GridPos(5, 5), Direction.Right, 3);
            var loop = new GameLoop(snake, new ScriptedInputReader(), new FoodSpawner(grid, new ScriptedRandom(0)), 0, new GridPos(6, 5));

            loop.Step();

            Assert.IsTrue(loop.TryGetFood(out GridPos second));
            Assert.AreEqual(new GridPos(0, 0), second);
        }

        [TestCase(4, 5)]     // sobre el cuerpo
        [TestCase(5, 5)]     // sobre la cabeza
        [TestCase(10, 5)]    // fuera del tablero
        public void UnaPrimeraManzanaQueNoCaeEnUnaCeldaLibre_Explota(int x, int y)
        {
            Assert.Throws<ArgumentException>(() => LevelLoop(0, new NoFoodSpawner(), new GridPos(x, y)));
        }

        [Test]
        public void UnaPrimeraManzanaEnUnHueco_Explota()
        {
            GridModel grid = TestMaps.WithHole();
            var snake = new SnakeModel(grid, new GridPos(5, 0), Direction.Right, 1);

            Assert.Throws<ArgumentException>(
                () => new GameLoop(snake, new ScriptedInputReader(), new NoFoodSpawner(), 0, new GridPos(2, 2)));
        }

        // ---------- construcción ----------

        [Test]
        public void DependenciasNulas_Explotan()
        {
            var grid = new GridModel(10, 10);
            var snake = new SnakeModel(grid, new GridPos(5, 5), Direction.Right, 3);

            Assert.Throws<ArgumentNullException>(() => new GameLoop(snake, null!, new NoFoodSpawner()));
            Assert.Throws<ArgumentNullException>(() => new GameLoop(null!, new ScriptedInputReader(), new NoFoodSpawner()));
            Assert.Throws<ArgumentNullException>(() => new GameLoop(snake, new ScriptedInputReader(), null!));
        }

        [Test]
        public void AlEmpezar_YaHayUnaManzana()
        {
            var grid = new GridModel(10, 10);
            var snake = new SnakeModel(grid, new GridPos(5, 5), Direction.Right, 3);
            var loop = new GameLoop(snake, new ScriptedInputReader(), new FoodSpawner(grid, new SystemRandom(7)));

            Assert.IsTrue(loop.TryGetFood(out GridPos manzana), "la partida arranca con comida en el tablero");
            Assert.IsFalse(loop.SnakeOccupies(manzana), "y no debajo de la víbora");
        }
    }
}
