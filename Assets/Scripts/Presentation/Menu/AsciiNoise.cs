namespace Vibora.Presentation
{
    /// <summary>
    /// Ruido determinista para la interferencia de la intro: el mismo (fila, columna,
    /// cuadro) da siempre el mismo número. Sin <c>System.Random</c>.
    /// </summary>
    /// <remarks>
    /// 📖 Por qué un hash y no <c>System.Random</c>: la intro es una función del tiempo, así
    /// que volver a dibujar el mismo cuadro tiene que dar lo mismo (si no, la interferencia
    /// "titila" de más cuando algo pide redibujar), y los tests pueden fijar qué glifo sale.
    /// Además no guarda estado ni crea objetos. 🔴GC
    /// El mezclado es el de "lowbias32" (Chris Wellons): unas multiplicaciones y corrimientos
    /// que reparten bien los bits aunque las entradas sean números chicos y seguidos.
    /// </remarks>
    public static class AsciiNoise
    {
        /// <summary>Un número entre 0 e <see cref="int.MaxValue"/>, siempre el mismo para las mismas entradas.</summary>
        public static int Hash(int row, int column, int frame)
        {
            // 📖 Se combinan las tres entradas con primos distintos antes de mezclar: así
            //    (1, 2, 0) y (2, 1, 0) no dan lo mismo.
            uint x = unchecked((uint)row * 73856093u ^ (uint)column * 19349663u ^ (uint)frame * 83492791u);

            x ^= x >> 16;
            x = unchecked(x * 0x7feb352du);
            x ^= x >> 15;
            x = unchecked(x * 0x846ca68bu);
            x ^= x >> 16;

            // 📖 Se descarta el bit de signo: el resultado nunca es negativo.
            return (int)(x & 0x7fffffffu);
        }

        /// <summary>Un índice entre 0 y <paramref name="count"/> - 1 (por ejemplo, qué glifo de interferencia).</summary>
        /// <returns>0 si <paramref name="count"/> es 0 o menos.</returns>
        public static int Pick(int row, int column, int frame, int count)
            => count <= 0 ? 0 : Hash(row, column, frame) % count;
    }
}
