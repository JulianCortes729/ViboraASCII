namespace Vibora.Presentation
{
    /// <summary>
    /// Cómo se ve el panel en un instante: dónde están sus bordes, cuánto del título está
    /// escrito y si se ve el contenido. Lo calcula <see cref="MenuLayout.PanelFrameAt"/> y
    /// lo dibuja <see cref="MenuLayer"/>.
    /// </summary>
    public readonly struct PanelFrame
    {
        /// <summary>Sin panel: cerrado del todo.</summary>
        public static PanelFrame Hidden => default;

        public PanelFrame(int top, int bottom, int left, int right, int titleLength, bool showContent)
        {
            IsVisible = true;
            Top = top;
            Bottom = bottom;
            Left = left;
            Right = right;
            TitleLength = titleLength;
            ShowContent = showContent;
        }

        public bool IsVisible { get; }

        /// <summary>Fila del borde de arriba. Igual a <see cref="Bottom"/> = el panel es una línea.</summary>
        public int Top { get; }

        public int Bottom { get; }

        /// <summary>Columna del borde izquierdo (par, como el marco).</summary>
        public int Left { get; }

        public int Right { get; }

        /// <summary>Cuántos caracteres del título ya están escritos.</summary>
        public int TitleLength { get; }

        /// <summary>Ítems, cursor, barra de volumen, víbora del título y lo que se pierde.</summary>
        public bool ShowContent { get; }
    }
}
