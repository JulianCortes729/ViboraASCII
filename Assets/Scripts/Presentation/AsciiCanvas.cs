using System;

namespace Vibora.Presentation
{
    /// <summary>
    /// Un cuadro de texto en memoria: un carácter y un <see cref="CellKind"/> por posición.
    /// Las capas (tablero, menús) escriben acá y después <see cref="AsciiSerializer"/> lo
    /// convierte en el texto con tags de color que muestra TMP.
    /// </summary>
    /// <remarks>
    /// 🧩 Separar "qué va en cada posición" de "cómo se escribe el string" permite que una capa
    ///    pise a otra (el panel del menú encima del tablero) sin que ninguna sepa de la otra ni
    ///    de tags de color. Y se testea sin TMP: alcanza con preguntar qué hay en (columna, fila).
    /// 📖 Coordenadas en CARACTERES, no en celdas del tablero: columna 0 a Width-1 de izquierda
    ///    a derecha, fila 0 a Height-1 de arriba abajo. Todo lo que cae afuera se ignora en
    ///    silencio, así una animación puede empezar fuera de pantalla sin chequear bordes.
    /// </remarks>
    public sealed class AsciiCanvas
    {
        private readonly char[] _glyphs;
        private readonly CellKind[] _kinds;

        // 📖 Buffer fijo para pasar un int a dígitos sin crear strings: un int tiene como
        //    mucho 10 dígitos. 🔴GC
        private readonly char[] _digits = new char[10];

        /// <exception cref="ArgumentOutOfRangeException">Si el ancho o el alto no son positivos.</exception>
        public AsciiCanvas(int width, int height)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), width, "El ancho tiene que ser positivo.");
            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height), height, "El alto tiene que ser positivo.");

            Width = width;
            Height = height;
            _glyphs = new char[width * height];
            _kinds = new CellKind[width * height];
            Fill(' ', CellKind.Empty);
        }

        public int Width { get; }

        public int Height { get; }

        public bool Contains(int column, int row) =>
            column >= 0 && column < Width && row >= 0 && row < Height;

        /// <summary>El carácter en una posición. Afuera del cuadro devuelve un espacio.</summary>
        public char GlyphAt(int column, int row) =>
            Contains(column, row) ? _glyphs[row * Width + column] : ' ';

        /// <summary>El color (tipo de celda) en una posición. Afuera devuelve <see cref="CellKind.Empty"/>.</summary>
        public CellKind KindAt(int column, int row) =>
            Contains(column, row) ? _kinds[row * Width + column] : CellKind.Empty;

        /// <summary>Pinta todo el cuadro con un carácter y un color. Es el "borrar" del cuadro.</summary>
        public void Fill(char glyph, CellKind kind)
        {
            // 📖 Array.Fill y no un for: lo vectoriza el runtime y no reserva memoria.
            Array.Fill(_glyphs, glyph);
            Array.Fill(_kinds, kind);
        }

        /// <summary>Copia todo el contenido de otro cuadro del mismo tamaño.</summary>
        /// <remarks>🔴GC Copia entre arreglos ya reservados: no crea nada.</remarks>
        /// <exception cref="ArgumentException">Si los tamaños no coinciden.</exception>
        public void CopyFrom(AsciiCanvas source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (source.Width != Width || source.Height != Height)
                throw new ArgumentException($"El cuadro mide {source.Width}×{source.Height} y este {Width}×{Height}.", nameof(source));

            Array.Copy(source._glyphs, _glyphs, _glyphs.Length);
            Array.Copy(source._kinds, _kinds, _kinds.Length);
        }

        /// <summary>Copia un carácter de otro cuadro del mismo tamaño, con su color.</summary>
        public void CopyCell(AsciiCanvas source, int column, int row)
        {
            if (Contains(column, row))
                Put(column, row, source.GlyphAt(column, row), source.KindAt(column, row));
        }

        /// <summary>Escribe un carácter. Afuera del cuadro no hace nada.</summary>
        public void Put(int column, int row, char glyph, CellKind kind)
        {
            if (!Contains(column, row))
                return;

            int index = row * Width + column;
            _glyphs[index] = glyph;
            _kinds[index] = kind;
        }

        /// <summary>
        /// Escribe un texto de izquierda a derecha desde (columna, fila). Lo que se sale del
        /// cuadro se recorta. Devuelve la columna siguiente al último carácter, para encadenar.
        /// </summary>
        public int PutText(int column, int row, string text, CellKind kind)
        {
            for (int i = 0; i < text.Length; i++)
                Put(column + i, row, text[i], kind);

            return column + text.Length;
        }

        /// <summary>
        /// Escribe un entero sin crear strings. Devuelve la columna siguiente al último dígito.
        /// </summary>
        public int PutInt(int column, int row, int value, CellKind kind)
        {
            // 📖 long y no int: -int.MinValue no entra en un int y daría negativo otra vez.
            long remaining = value;

            if (remaining < 0)
            {
                Put(column++, row, '-', kind);
                remaining = -remaining;
            }

            int count = 0;

            // 📖 do/while y no while: el 0 también tiene que escribir un dígito.
            //    Los dígitos salen al revés (unidades primero), por eso se guardan y
            //    después se escriben de atrás para adelante.
            do
            {
                _digits[count++] = (char)('0' + (int)(remaining % 10));
                remaining /= 10;
            }
            while (remaining > 0);

            for (int i = count - 1; i >= 0; i--)
                Put(column++, row, _digits[i], kind);

            return column;
        }

        /// <summary>Cuántos caracteres ocupa un entero escrito con <see cref="PutInt"/>.</summary>
        public static int DigitCount(int value)
        {
            long remaining = value;
            int digits = 1;

            if (remaining < 0)
            {
                digits++;
                remaining = -remaining;
            }

            while (remaining >= 10)
            {
                remaining /= 10;
                digits++;
            }

            return digits;
        }

        /// <summary>Pinta un rectángulo entero. Lo que se sale del cuadro se recorta.</summary>
        public void FillRect(int column, int row, int width, int height, char glyph, CellKind kind)
        {
            for (int y = row; y < row + height; y++)
                for (int x = column; x < column + width; x++)
                    Put(x, y, glyph, kind);
        }

        /// <summary>
        /// Dibuja solo el borde de un rectángulo; el interior no se toca.
        /// </summary>
        /// <param name="horizontalStep">
        /// Cada cuántas columnas va el glifo en los bordes de arriba y de abajo; en las demás
        /// va un espacio del mismo color. Con 2 sale el "# # #" del marco del tablero, donde
        /// cada celda mide dos caracteres.
        /// </param>
        public void DrawBox(int column, int row, int width, int height, char glyph, CellKind kind, int horizontalStep = 1)
        {
            if (width <= 0 || height <= 0)
                return;
            if (horizontalStep < 1)
                throw new ArgumentOutOfRangeException(nameof(horizontalStep), horizontalStep, "El paso tiene que ser 1 o más.");

            int right = column + width - 1;
            int bottom = row + height - 1;

            for (int x = column; x <= right; x++)
            {
                char edge = (x - column) % horizontalStep == 0 ? glyph : ' ';
                Put(x, row, edge, kind);
                Put(x, bottom, edge, kind);
            }

            for (int y = row + 1; y < bottom; y++)
            {
                Put(column, y, glyph, kind);
                Put(right, y, glyph, kind);
            }
        }
    }
}
