using System;

namespace Vibora.Presentation
{
    /// <summary>
    /// Dónde está dibujada la grilla de caracteres dentro del rect del texto: el borde de
    /// arriba a la izquierda y el tamaño de cada celda. Sirve para pasar de un punto (el
    /// puntero del mouse) a una fila y una columna del cuadro.
    /// </summary>
    /// <remarks>
    /// C# puro: los números salen de TMP (<see cref="TmpGridGeometry"/>), pero la cuenta se
    /// testea sola. Coordenadas locales del rect, con la Y hacia ARRIBA, como en Unity: la
    /// fila 0 es la de más arriba, así que las filas crecen hacia abajo mientras la Y baja.
    /// 📖 Una "columna" es un carácter, no una celda del tablero: el tablero usa 2
    /// caracteres por celda (<see cref="BoardLayer.CharsPerCell"/>).
    /// </remarks>
    public readonly struct AsciiGridGeometry
    {
        /// <param name="baselineDrop">Cuánto baja la línea base desde el borde de arriba de su fila.</param>
        /// <param name="capHeight">Alto de las mayúsculas sobre la línea base. 0 = sin banda:
        /// <see cref="TryHitLetters"/> da lo mismo que <see cref="TryHit"/>.</param>
        public AsciiGridGeometry(float left, float top, float columnWidth, float rowHeight, int columns, int rows,
            float baselineDrop = 0f, float capHeight = 0f)
        {
            Left = left;
            Top = top;
            ColumnWidth = columnWidth;
            RowHeight = rowHeight;
            Columns = columns;
            Rows = rows;
            BaselineDrop = baselineDrop;
            CapHeight = capHeight;
        }

        /// <summary>X del borde izquierdo de la columna 0.</summary>
        public float Left { get; }

        /// <summary>Y del borde de arriba de la fila 0.</summary>
        public float Top { get; }

        public float ColumnWidth { get; }

        public float RowHeight { get; }

        public int Columns { get; }

        public int Rows { get; }

        /// <summary>Cuánto baja la línea base desde el borde de arriba de su fila.</summary>
        public float BaselineDrop { get; }

        /// <summary>Alto de las mayúsculas sobre la línea base (0 si no se midió).</summary>
        public float CapHeight { get; }

        /// <summary>false en el valor por defecto, o si TMP todavía no midió nada.</summary>
        public bool IsValid => ColumnWidth > 0f && RowHeight > 0f && Columns > 0 && Rows > 0;

        /// <summary>
        /// Arma la geometría con lo que mide TMP de la primera y la última línea.
        /// </summary>
        /// <param name="firstOrigin">X donde empieza el primer carácter de la línea 0.</param>
        /// <param name="lastAdvance">X donde termina el último carácter de la línea 0.</param>
        /// <param name="firstBaseline">Línea base de la línea 0.</param>
        /// <param name="lastBaseline">Línea base de la última línea.</param>
        /// <param name="ascent">Cuánto sube la línea 0 sobre su línea base (positivo).</param>
        /// <param name="descent">Cuánto baja la línea 0 bajo su línea base (positivo).</param>
        /// <param name="capHeight">Alto de las mayúsculas sobre la línea base (0 = sin banda).</param>
        public static AsciiGridGeometry FromLines(
            float firstOrigin, float lastAdvance, int columns,
            float firstBaseline, float lastBaseline, float ascent, float descent, int rows,
            float capHeight = 0f)
        {
            if (columns <= 0 || rows <= 0)
                return default;

            float columnWidth = (lastAdvance - firstOrigin) / columns;

            // 📖 El alto de fila es la distancia entre líneas base, no el alto de las letras:
            //    entre línea y línea puede haber aire, y ese aire también es de alguna fila.
            float rowHeight = rows > 1 ? (firstBaseline - lastBaseline) / (rows - 1) : ascent + descent;

            // 📖 Cada fila se centra en la caja de sus letras (de la descendente a la
            //    ascendente). Así el aire entre líneas se reparte mitad y mitad, y apuntar
            //    al borde de una letra nunca cae en la fila de al lado.
            float glyphCenter = firstBaseline + (ascent - descent) / 2f;
            float top = glyphCenter + rowHeight / 2f;

            return new AsciiGridGeometry(firstOrigin, top, columnWidth, rowHeight, columns, rows, top - firstBaseline, capHeight);
        }

        /// <summary>
        /// Como <see cref="TryHit"/>, pero a lo alto cuenta solo la banda de las mayúsculas
        /// (de la línea base al alto de las mayúsculas), no el aire entre líneas. Es para el
        /// mouse de los menús: un ítem se elige cuando el puntero toca su palabra (B04).
        /// </summary>
        /// <returns>false si el punto cae fuera de la grilla o en el aire entre dos filas.</returns>
        public bool TryHitLetters(float x, float y, out int row, out int column)
        {
            if (!TryHit(x, y, out row, out column) || CapHeight <= 0f)
                return row >= 0;

            float baseline = Top - row * RowHeight - BaselineDrop;

            if (y >= baseline && y <= baseline + CapHeight)
                return true;

            row = -1;
            column = -1;
            return false;
        }

        /// <summary>La celda que contiene el punto (x, y), en coordenadas locales del rect.</summary>
        /// <returns>false si el punto cae fuera de la grilla.</returns>
        public bool TryHit(float x, float y, out int row, out int column)
        {
            row = -1;
            column = -1;

            if (!IsValid)
                return false;

            // 📖 Floor y no un cast a int: el cast redondea hacia el cero, y un punto
            //    apenas a la izquierda de la columna 0 (-0,5) daría columna 0 en vez de afuera.
            int hitColumn = (int)Math.Floor((x - Left) / ColumnWidth);
            int hitRow = (int)Math.Floor((Top - y) / RowHeight);

            if (hitColumn < 0 || hitColumn >= Columns || hitRow < 0 || hitRow >= Rows)
                return false;

            row = hitRow;
            column = hitColumn;
            return true;
        }

        /// <summary>X del centro de una columna.</summary>
        public float CenterX(int column) => Left + (column + 0.5f) * ColumnWidth;

        /// <summary>Y del centro de una fila.</summary>
        public float CenterY(int row) => Top - (row + 0.5f) * RowHeight;
    }
}
