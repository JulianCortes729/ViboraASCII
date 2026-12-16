using System;
using System.Text;

namespace Vibora.Presentation
{
    /// <summary>
    /// Convierte un <see cref="AsciiCanvas"/> en el texto con tags de color que entiende TMP.
    /// </summary>
    public static class AsciiSerializer
    {
        private const string OpenTagStart = "<color=";
        private const string CloseTag = "</color>";

        /// <summary>
        /// Escribe el cuadro en <paramref name="output"/>, que se vacía primero. Filas separadas
        /// por '\n', sin salto al final.
        /// </summary>
        /// <param name="hexByKind">
        /// El color de cada <see cref="CellKind"/> como "#RRGGBB", indexado por el valor del enum.
        /// </param>
        /// <remarks>
        /// 📖 El tag se emite solo cuando CAMBIA el color, y el color se arrastra de una fila a la
        ///    siguiente. Uno por carácter serían ~23 KB por cuadro, casi todo repetido. Se compara
        ///    el VALOR del color y no el tipo de celda: el piso y el marco son los dos blancos y
        ///    comparten tag. 🟡PERF
        /// 📖 Sin allocations si <paramref name="output"/> ya tiene capacidad para el peor caso:
        ///    StringBuilder.Clear deja la longitud en 0 pero conserva la memoria reservada. 🔴GC
        /// </remarks>
        public static void Write(AsciiCanvas canvas, string[] hexByKind, StringBuilder output)
        {
            if (canvas == null) throw new ArgumentNullException(nameof(canvas));
            if (hexByKind == null) throw new ArgumentNullException(nameof(hexByKind));
            if (output == null) throw new ArgumentNullException(nameof(output));

            output.Clear();
            string? openHex = null;

            for (int row = 0; row < canvas.Height; row++)
            {
                if (row > 0)
                    output.Append('\n');

                for (int column = 0; column < canvas.Width; column++)
                {
                    string hex = hexByKind[(int)canvas.KindAt(column, row)];

                    // 📖 string.Equals ordinal: compara los 7 caracteres, no la referencia. Dos
                    //    CellKind distintos con el mismo color dan strings distintos con el
                    //    mismo contenido, y tienen que contar como el mismo color.
                    if (!string.Equals(hex, openHex, StringComparison.Ordinal))
                    {
                        if (openHex != null)
                            output.Append(CloseTag);

                        output.Append(OpenTagStart).Append(hex).Append('>');
                        openHex = hex;
                    }

                    output.Append(canvas.GlyphAt(column, row));
                }
            }

            if (openHex != null)
                output.Append(CloseTag);
        }

        /// <summary>
        /// Capacidad que necesita el StringBuilder en el peor caso (un cambio de color en cada
        /// carácter), para reservarla una vez y que Write nunca tenga que agrandarlo.
        /// </summary>
        /// <param name="longestHex">El largo del color más largo; "#RRGGBB" mide 7.</param>
        public static int WorstCaseLength(int width, int height, int longestHex = 7)
        {
            int perChar = CloseTag.Length + OpenTagStart.Length + longestHex + 1 + 1;
            return width * height * perChar + (height - 1);
        }
    }
}
