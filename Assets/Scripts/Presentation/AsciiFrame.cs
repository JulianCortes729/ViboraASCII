using System;
using System.Text;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Arma un cuadro completo: borra el canvas, pinta las capas en orden y lo pasa a
    /// texto con tags de color. El resultado queda en <see cref="Text"/>, listo para TMP.
    /// </summary>
    /// <remarks>
    /// C# puro y sin TMP a propósito: el <see cref="AsciiRenderer"/> solo le pasa el tiempo
    /// y copia el texto al label. Así el cuadro entero se puede testear en EditMode, que es
    /// lo que hace el test del volcado (criterio 22 de la spec de menús).
    /// 🔴GC Todo se crea en el constructor: <see cref="Compose"/> no aloca nada.
    /// </remarks>
    public sealed class AsciiFrame
    {
        public const char MarkerGlyph = '+';

        /// <summary>
        /// Ancho del cuadro del juego en caracteres: 48 celdas. Con 27 filas es la proporción
        /// de 16:9 con Cascadia Mono y llena una pantalla de 1920×1080 (tarea 0 de la spec de niveles).
        /// </summary>
        public const int GameColumns = 96;

        /// <summary>Alto del cuadro del juego en filas.</summary>
        public const int GameRows = 27;

        /// <summary>El nivel más ancho que entra en el cuadro del juego con su contorno: 46 celdas.</summary>
        public const int MaxLevelWidth = GameColumns / BoardLayer.CharsPerCell - 2;

        /// <summary>El nivel más alto que entra en el cuadro del juego con su contorno: 25 celdas.</summary>
        public const int MaxLevelHeight = GameRows - 2;

        private readonly AsciiPalette _palette;

        // 📖 Los colores se copian de la paleta en cada cuadro (son referencias a strings
        //    ya cacheados, no se crea nada). Así un cambio en el Inspector se ve enseguida.
        private readonly string[] _hexByKind;

        // 📖 Marcador de depuración: un '+' en la celda bajo el puntero. -1 = sin marcador.
        private int _markerRow = -1;
        private int _markerColumn = -1;

        /// <summary>
        /// Un cuadro de ese tamaño. El nivel se elige con <c>Board.SetLevel</c> y se dibuja
        /// centrado (tarea 5 de la spec de niveles).
        /// </summary>
        /// <param name="columns">Ancho en caracteres (par). En el juego, 96.</param>
        /// <param name="rows">Alto en filas. En el juego, 27.</param>
        public AsciiFrame(int columns, int rows, AsciiPalette palette, bool drawBorder)
        {
            _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));

            Board = new BoardLayer(columns, rows, palette, drawBorder);
            Canvas = new AsciiCanvas(Board.Columns, Board.Rows);
            Menu = new MenuLayer(new MenuLayout(Canvas.Width, Canvas.Height), palette);
            Transition = new LevelTransitionLayer(Canvas.Width, Canvas.Height, palette);
            Eat = new EatEffectLayer(palette);
            Text =new StringBuilder(AsciiSerializer.WorstCaseLength(Canvas.Width, Canvas.Height));
            _hexByKind = new string[AsciiPalette.ColorCount];
        }

        /// <summary>
        /// Un cuadro justo para un tablero, con ese tablero ya elegido. Es el juego clásico
        /// (el bootstrap hasta la tarea 6) y el helper del golden: el cuadro mide lo mismo que
        /// antes de los niveles, así que el dibujo es idéntico.
        /// </summary>
        public AsciiFrame(GridModel grid, AsciiPalette palette, bool drawBorder)
            : this(BoardLayer.ColumnsFor(grid, drawBorder), BoardLayer.RowsFor(grid, drawBorder), palette, drawBorder)
        {
            Board.SetLevel(grid);
        }

        public BoardLayer Board { get; }

        public MenuLayer Menu { get; }

        /// <summary>Las transiciones entre niveles: entre el tablero y el menú.</summary>
        public LevelTransitionLayer Transition { get; }

        /// <summary>Los efectos de comer: entre el tablero y las transiciones.</summary>
        public EatEffectLayer Eat { get; }

        public AsciiCanvas Canvas { get; }

        /// <summary>El último cuadro armado. Se reusa: no guardes la referencia esperando que no cambie.</summary>
        public StringBuilder Text { get; }

        /// <summary>Marcador de depuración: un '+' encima de todo en esa celda. Fila o columna negativas lo sacan.</summary>
        /// <returns>true si cambió (hay que redibujar).</returns>
        public bool SetMarker(int row, int column)
        {
            if (row < 0 || column < 0)
            {
                row = -1;
                column = -1;
            }

            if (row == _markerRow && column == _markerColumn)
                return false;

            _markerRow = row;
            _markerColumn = column;
            return true;
        }

        /// <param name="menu">El menú a dibujar encima, o null si no hay (jugando o fin de partida).</param>
        /// <param name="headVisible">false = la cabeza de la víbora está apagada en su parpadeo.</param>
        /// <param name="hud">Nivel, total y nombre para el HUD y el menú (<see cref="HudInfo.Classic"/> en el golden).</param>
        /// <param name="transition">La transición entre niveles, o null si no hay (el golden y los tests de antes).</param>
        /// <param name="eat">Los efectos de comer, o null si no hay (el golden y los tests de antes).</param>
        public void Compose(IBoardView board, in HudInfo hud, IMenuView? menu, bool headVisible,
                            LevelTransition? transition = null, EatEffect? eat = null)
        {
            DrawBackground(board, hud, menu, headVisible, transition, eat);

            if (menu != null)
                Menu.Draw(Canvas, menu, board, hud);

            // 📖 Encima de todo, en un color que no usa el tablero en el piso. Si está fuera
            //    del cuadro, el canvas lo recorta sin decir nada.
            if (_markerRow >= 0)
                Canvas.Put(_markerColumn, _markerRow, MarkerGlyph, CellKind.Hud);

            for (int kind = 0; kind < _hexByKind.Length; kind++)
                _hexByKind[kind] = _palette.HexOf((CellKind)kind);

            AsciiSerializer.Write(Canvas, _hexByKind, Text);
        }

        /// <summary>
        /// Empieza un barrido: guarda lo que se ve detrás del panel (el nivel que termina, o el
        /// fondo del menú) para dejarlo delante del frente. Se llama antes de cerrar el menú y de
        /// cambiar de nivel. No arma el texto.
        /// </summary>
        /// <param name="menu">El menú abierto (el cartel, el principal o JUGAR), o null.</param>
        public void CaptureSweepBackground(IBoardView board, in HudInfo hud, IMenuView? menu, LevelTransition? transition)
        {
            // 📖 Sin efectos de comer: al cambiar de nivel se apagan, y en la foto quedarían congelados.
            DrawBackground(board, hud, menu, headVisible: true, transition, eat: null);
            Transition.CaptureOld(Canvas, menu?.Screen ?? MenuScreen.None);
        }

        /// <summary>Todo lo que va debajo del menú: el tablero con su transición, o el fondo vacío.</summary>
        private void DrawBackground(IBoardView board, in HudInfo hud, IMenuView? menu, bool headVisible,
                                    LevelTransition? transition, EatEffect? eat)
        {
            Canvas.Fill(' ', CellKind.Empty);

            // 📖 En el menú principal todavía no hay partida: marco y piso, sin víbora ni
            //    manzana. En la pausa se ve la partida congelada detrás del panel.
            if (menu != null && !MenuLayout.ShowsBoard(menu))
            {
                Board.DrawEmpty(Canvas);
                return;
            }

            Board.Draw(Canvas, board, hud, headVisible);

            if (eat != null && eat.IsActive)
                Eat.Draw(Canvas, eat, board, Board, headVisible);

            // 📖 La transición solo va sobre el tablero: con el fondo del menú no hay víbora que
            //    festejar (el cartel ya se cerró).
            if (transition != null && transition.Kind != LevelTransitionKind.None)
                Transition.Draw(Canvas, transition, board, Board, Menu);
        }
    }
}
