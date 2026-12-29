using System;
using System.Collections.Generic;

namespace Vibora.Core
{
    /// <summary>
    /// Revisa que un nivel se pueda jugar (reglas 7 a 10 de docs/specs/sistema-de-niveles.md):
    /// todo el piso conectado, el cuerpo inicial adentro, lugar delante de la cabeza, un
    /// objetivo de manzanas posible, el tamaño y el nombre.
    /// </summary>
    /// <remarks>
    /// 📖 Junta todos los errores de una vez, en español, para arreglar el nivel en una sola
    /// pasada. No les pone el nombre del nivel: eso lo hace quien sabe de qué asset viene
    /// (el <c>LevelAsset</c>, tarea 7), igual que con los errores del parser.
    /// 📖 Corre una vez al cargar, no por cuadro: puede reservar memoria.
    /// </remarks>
    public static class LevelValidator
    {
        /// <summary>Celdas libres en línea recta que necesita la víbora delante de la cabeza al nacer.</summary>
        public const int MinFreeAhead = 6;

        /// <summary>Largo máximo del nombre: entra en el HUD junto al nivel y las manzanas.</summary>
        public const int MaxNameLength = 14;

        /// <summary>Revisa el nivel. Con algún error devuelve false y agrega todos a <paramref name="errors"/>.</summary>
        /// <param name="maxWidth">Ancho máximo en celdas (lo sabe quien conoce el cuadro: 46).</param>
        /// <param name="maxHeight">Alto máximo en celdas (25).</param>
        /// <param name="errors">Donde se agregan los errores encontrados. No se vacía.</param>
        public static bool Validate(LevelDefinition level, int maxWidth, int maxHeight, List<string> errors)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            int errorsBefore = errors.Count;

            CheckName(level.Name, errors);
            CheckSize(level.Grid, maxWidth, maxHeight, errors);

            // 📖 Con el parser no pasa (la '@' siempre se pisa), pero un LevelMap armado a
            //    mano podría traer la cabeza afuera: sin piso no hay nada más que revisar.
            if (!level.Grid.IsWalkable(level.Start))
            {
                errors.Add($"La cabeza ({Lower(level.Map.WhereInText(level.Start))}) no está sobre el piso.");
                return false;
            }

            CheckConnected(level.Map, errors);
            bool bodyFits = CheckBody(level, errors);
            CheckFreeAhead(level, errors);
            CheckFoodTarget(level, errors);

            if (bodyFits)
                CheckFirstFood(level, errors);

            return errors.Count == errorsBefore;
        }

        // ---------------- nombre ----------------

        private static void CheckName(string name, List<string> errors)
        {
            if (name.Trim().Length == 0)
            {
                errors.Add("El nivel no tiene nombre.");
                return;
            }

            if (name.Length > MaxNameLength)
                errors.Add($"El nombre \"{name}\" tiene {name.Length} caracteres; el máximo es {MaxNameLength}.");

            // 📖 Regla 20 de los menús: la fuente trae 32-126 y 160-255, y '<' abriría un tag
            //    de rich text en el TextMeshPro.
            foreach (char c in name)
            {
                bool printable = (c >= 32 && c <= 126) || (c >= 160 && c <= 255);

                if (!printable || c == '<')
                {
                    errors.Add($"El nombre \"{name}\" tiene el carácter '{c}', que no se puede mostrar. Van letras, números y signos de Latin-1, sin '<'.");
                    return;
                }
            }
        }

        // ---------------- tamaño ----------------

        private static void CheckSize(GridModel grid, int maxWidth, int maxHeight, List<string> errors)
        {
            if (grid.Width > maxWidth || grid.Height > maxHeight)
                errors.Add($"Lo que se pisa mide {grid.Width}×{grid.Height} celdas y el máximo es {maxWidth}×{maxHeight}.");
        }

        // ---------------- regla 7: todo conectado ----------------

        private static void CheckConnected(LevelMap map, List<string> errors)
        {
            GridModel grid = map.Grid;
            var reached = new bool[grid.CellCount];
            var pending = new Queue<GridPos>();

            reached[grid.ToIndex(map.Start)] = true;
            pending.Enqueue(map.Start);
            int count = 1;

            // 📖 Recorrido en anchura desde la cabeza, con 4 vecinos: la víbora no se mueve
            //    en diagonal, así que dos pisos que se tocan solo por la esquina no se conectan.
            while (pending.Count > 0)
            {
                GridPos cell = pending.Dequeue();

                for (int d = 0; d < 4; d++)
                {
                    GridPos next = cell + ((Direction)d).Delta();

                    if (!grid.IsWalkable(next) || reached[grid.ToIndex(next)])
                        continue;

                    reached[grid.ToIndex(next)] = true;
                    pending.Enqueue(next);
                    count++;
                }
            }

            if (count == grid.WalkableCount)
                return;

            for (int i = 0; i < grid.WalkableCount; i++)
            {
                GridPos cell = grid.WalkableAt(i);

                if (!reached[grid.ToIndex(cell)])
                {
                    errors.Add($"Hay {grid.WalkableCount - count} celdas que no se conectan con la '@' (la primera, en la {Lower(map.WhereInText(cell))}). La víbora no podría llegar.");
                    return;
                }
            }
        }

        // ---------------- regla 8: cuerpo inicial y lugar delante ----------------

        /// <returns>true si el cuerpo entero cae en el piso.</returns>
        private static bool CheckBody(LevelDefinition level, List<string> errors)
        {
            if (level.InitialLength < 1)
            {
                errors.Add($"El largo inicial es {level.InitialLength}; tiene que ser al menos 1.");
                return false;
            }

            GridPos backwards = Backwards(level.StartDirection);
            GridPos cell = level.Start;

            for (int segment = 1; segment < level.InitialLength; segment++)
            {
                cell += backwards;

                if (!level.Grid.IsWalkable(cell))
                {
                    errors.Add($"El cuerpo inicial (largo {level.InitialLength}, mirando {Name(level.StartDirection)}) se sale del piso en el segmento {segment + 1}, {Lower(level.Map.WhereInText(cell))}.");
                    return false;
                }
            }

            return true;
        }

        private static void CheckFreeAhead(LevelDefinition level, List<string> errors)
        {
            GridPos ahead = level.StartDirection.Delta();
            GridPos cell = level.Start;
            int free = 0;

            while (free < MinFreeAhead)
            {
                cell += ahead;

                if (!level.Grid.IsWalkable(cell))
                    break;

                free++;
            }

            if (free < MinFreeAhead)
                errors.Add($"Delante de la cabeza (mirando {Name(level.StartDirection)}) hay {free} celdas libres en línea recta; tienen que ser al menos {MinFreeAhead}, para que el jugador tenga tiempo de reaccionar.");
        }

        // ---------------- regla 9: objetivo y primera manzana ----------------

        private static void CheckFoodTarget(LevelDefinition level, List<string> errors)
        {
            int max = level.Grid.WalkableCount - level.InitialLength;

            if (level.FoodTarget < 1)
                errors.Add($"El objetivo es {level.FoodTarget} manzanas; tiene que ser al menos 1.");
            else if (level.FoodTarget > max)
                errors.Add($"El objetivo es {level.FoodTarget} manzanas, pero con {level.Grid.WalkableCount} celdas y una víbora de {level.InitialLength} entran como mucho {Math.Max(0, max)}.");
        }

        private static void CheckFirstFood(LevelDefinition level, List<string> errors)
        {
            if (!level.FirstFood.HasValue)
                return;

            GridPos food = level.FirstFood.Value;
            GridPos backwards = Backwards(level.StartDirection);
            GridPos cell = level.Start;

            for (int segment = 1; segment < level.InitialLength; segment++)
            {
                cell += backwards;

                if (cell == food)
                {
                    errors.Add($"La primera manzana '0' ({Lower(level.Map.WhereInText(food))}) cae sobre el cuerpo inicial de la víbora.");
                    return;
                }
            }
        }

        // ---------------- ayudas ----------------

        private static GridPos Backwards(Direction direction)
        {
            GridPos delta = direction.Delta();
            return new GridPos(-delta.X, -delta.Y);
        }

        private static string Name(Direction direction) => direction switch
        {
            Direction.Up => "arriba",
            Direction.Right => "a la derecha",
            Direction.Down => "abajo",
            Direction.Left => "a la izquierda",
            _ => direction.ToString()
        };

        // "Fila 3, columna 4" -> "fila 3, columna 4", para ponerlo en medio de una oración.
        private static string Lower(string where) => char.ToLowerInvariant(where[0]) + where.Substring(1);
    }
}
