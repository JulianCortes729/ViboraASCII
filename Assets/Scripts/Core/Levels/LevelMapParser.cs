using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Vibora.Core
{
    /// <summary>
    /// Convierte el mapa de texto de un nivel en un <see cref="LevelMap"/>, o explica en
    /// español qué tiene mal (reglas 1, 2, 3 y 6 de docs/specs/sistema-de-niveles.md).
    /// </summary>
    /// <remarks>
    /// El mapa, una fila por línea:
    /// <list type="bullet">
    /// <item><c>.</c> se pisa; <c>@</c> es la cabeza y <c>0</c> la primera manzana (opcional),
    /// los dos sobre una celda que se pisa;</item>
    /// <item><c>#</c> y el espacio no se pisan. Dibujar los <c>#</c> es opcional: el contorno
    /// lo calcula el dibujo;</item>
    /// <item>cualquier otro carácter es un error.</item>
    /// </list>
    /// 📖 Los errores nombran la fila y la columna contando desde 1 en el texto tal como se
    /// escribió (con sus líneas vacías), para que quien diseña el nivel lo encuentre.
    /// 📖 Corre una vez al cargar el nivel, no por cuadro: puede reservar memoria.
    /// </remarks>
    public static class LevelMapParser
    {
        public const char Floor = '.';
        public const char Head = '@';
        public const char FirstFood = '0';
        public const char Wall = '#';
        public const char Outside = ' ';

        /// <summary>Lee el mapa. Con algún error devuelve false y agrega todos a <paramref name="errors"/>.</summary>
        /// <param name="errors">Donde se agregan los errores encontrados. No se vacía.</param>
        public static bool TryParse(string? text, [NotNullWhen(true)] out LevelMap? map, List<string> errors)
        {
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            map = null;
            int errorsBefore = errors.Count;

            // 📖 Los '\r' se ignoran en cualquier lado: así da lo mismo si el mapa se escribió
            //    con saltos de Windows o de Unix.
            string[] lines = (text ?? string.Empty).Replace("\r", string.Empty).Split('\n');

            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            int heads = 0, foods = 0;
            var head = new GridPos(-1, -1);
            GridPos? food = null;

            for (int y = 0; y < lines.Length; y++)
            {
                string line = lines[y];

                for (int x = 0; x < line.Length; x++)
                {
                    char c = line[x];

                    if (c == Wall || c == Outside)
                        continue;

                    if (c != Floor && c != Head && c != FirstFood)
                    {
                        errors.Add($"{Where(y, x)}: el carácter {Show(c)} no vale en un mapa. Se usan '.', '@', '0', '#' y el espacio.");
                        continue;
                    }

                    if (c == Head)
                    {
                        heads++;

                        if (heads == 1)
                            head = new GridPos(x, y);
                        else
                            errors.Add($"{Where(y, x)}: sobra una cabeza '@'. El mapa tiene que tener una sola.");
                    }
                    else if (c == FirstFood)
                    {
                        foods++;

                        if (foods == 1)
                            food = new GridPos(x, y);
                        else
                            errors.Add($"{Where(y, x)}: sobra una primera manzana '0'. Puede haber una o ninguna.");
                    }

                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }

            if (maxX < 0)
                errors.Add("El mapa no tiene ninguna celda que se pise ('.', '@' o '0').");
            else if (heads == 0)
                errors.Add("Falta la cabeza: el mapa no tiene ninguna '@'.");

            if (errors.Count > errorsBefore)
                return false;

            // 📖 El tablero es la caja de las celdas que se pisan: lo de alrededor no entra.
            //    Una fila más corta que la caja se completa con celdas que no se pisan.
            int width = maxX - minX + 1;
            int height = maxY - minY + 1;
            var walkable = new bool[width * height];

            for (int y = 0; y < height; y++)
            {
                string line = lines[minY + y];

                for (int x = 0; x < width; x++)
                {
                    int column = minX + x;
                    walkable[(y * width) + x] = column < line.Length && IsWalkable(line[column]);
                }
            }

            var origin = new GridPos(-minX, -minY);
            map = new LevelMap(
                new GridModel(width, height, walkable),
                head + origin,
                food.HasValue ? food.Value + origin : (GridPos?)null,
                new GridPos(minX, minY));

            return true;
        }

        private static bool IsWalkable(char c) => c == Floor || c == Head || c == FirstFood;

        private static string Where(int line, int column) => $"Fila {line + 1}, columna {column + 1}";

        // 📖 Un tabulador o un salto raro no se ven entre comillas: se muestran por su código.
        private static string Show(char c) => c < ' ' || c == '\u007f' || char.IsWhiteSpace(c)
            ? $"U+{(int)c:X4}"
            : $"'{c}'";
    }
}
