using Vibora.Core;

namespace Vibora.Presentation
{
    public static class OverlayText
    {
        private static readonly string[] MenuLines = new string[]
        {
            "V I B O R A S C I I",
            "",
            "ENTER PARA JUGAR"
        };

        private static readonly string[] PausedLines = new string[]
        {
            "P A U S A",
            "",
            "ENTER PARA SEGUIR"
        };


        /// <summary>
        /// Qué línea de cartel va en la fila <paramref name="y"/>, o <c>null</c> si esa fila
        /// se dibuja normal.
        /// </summary>
        public static string? LineFor(int y, GameState state, int gridHeight)
        {
            // 📖 Elegir el array primero deja una sola copia de la aritmética de centrado.
            //    Con un case por estado, agregar un cartel nuevo duplicaría las tres líneas.
            string[]? lines = state switch
            {
                GameState.MainMenu => MenuLines,
                GameState.Paused => PausedLines,
                _ => null
            };

            if (lines == null)
                return null;

            // 📖 Primera fila del bloque, para que quede centrado vertical.
            int first = (gridHeight - lines.Length) / 2;
            int index = y - first;

            // 📖 null = "esta fila no lleva cartel". Distinto de "", que es una línea
            //    de cartel en blanco — la del medio de los arrays de arriba.
            return index >= 0 && index < lines.Length ? lines[index] : null;
        }

        /// <summary>
        /// Pinta el cartel encima del tablero ya dibujado. Cada fila con cartel se rehace
        /// entera: marco, piso vacío y el texto centrado.
        /// </summary>
        /// <remarks>
        /// ⚠️ Capa provisoria (tarea 5): la reemplaza el <c>MenuLayer</c> en la tarea 10.
        /// 📖 La fila tapa a la víbora y a la manzana a propósito: así se veía antes del
        /// canvas, y el volcado tiene que salir idéntico.
        /// </remarks>
        /// <param name="border">Celdas de marco de cada lado (<see cref="BoardLayer.Border"/>).</param>
        public static void Draw(AsciiCanvas canvas, GameState state, int gridHeight, int border, AsciiPalette palette)
        {
            // 📖 El marco ocupa una celda entera de cada lado, o sea CharsPerCell columnas.
            int borderColumns = border * BoardLayer.CharsPerCell;
            char wallGlyph = palette.GlyphOf(CellKind.Wall);
            char emptyGlyph = palette.GlyphOf(CellKind.Empty);

            for (int y = 0; y < gridHeight; y++)
            {
                string? text = LineFor(y, state, gridHeight);

                if (text == null)
                    continue;

                int row = y + border;

                for (int column = 0; column < canvas.Width; column++)
                {
                    bool isBorder = column < borderColumns || column >= canvas.Width - borderColumns;
                    CellKind kind = isBorder ? CellKind.Wall : CellKind.Empty;
                    char glyph = isBorder ? wallGlyph : emptyGlyph;

                    // 📖 Columna par = primera mitad de la celda (ahí va el glifo), impar = relleno.
                    canvas.Put(column, row, column % BoardLayer.CharsPerCell == 0 ? glyph : ' ', kind);
                }

                // 📖 Con un texto más ancho que el tablero, gana el texto y lo que sobra se recorta.
                int left = (canvas.Width - text.Length) / 2;
                canvas.PutText(left < 0 ? 0 : left, row, text, CellKind.Hud);
            }
        }
    }
}
