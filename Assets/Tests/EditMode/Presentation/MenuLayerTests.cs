using System.Text;
using NUnit.Framework;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// <see cref="MenuLayer"/> en el cuadro de 84×27, con la paleta por defecto: marco '#',
    /// piso '.', cuerpo 'o', cabeza '@', víbora muerta 'x'. Las posiciones son las de la spec.
    /// </summary>
    [TestFixture]
    public sealed class MenuLayerTests
    {
        private AsciiPalette _palette = null!;
        private AsciiCanvas _canvas = null!;
        private MenuLayer _layer = null!;
        private StubBoard _board = null!;

        [SetUp]
        public void SetUp()
        {
            _palette = ScriptableObject.CreateInstance<AsciiPalette>();
            _canvas = new AsciiCanvas(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows);
            _canvas.Fill('.', CellKind.Empty);
            _layer = new MenuLayer(new MenuLayout(_canvas.Width, _canvas.Height), _palette);
            _board = new StubBoard(new GridModel(40, 25)) { Score = 5 };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        // 📖 Jugando LA DONA (nivel 3 de 8), con el 4 ya habilitado: el menú dice "NIVEL 4/8".
        private static readonly HudInfo Progress = new HudInfo(3, 8, "LA DONA", 4, false);

        private void Draw(IMenuView menu) => Draw(menu, Progress);

        private void Draw(IMenuView menu, in HudInfo hud) => _layer.Draw(_canvas, menu, _board, hud);

        private string Text(int column, int row, int length)
        {
            var text = new StringBuilder(length);
            for (int i = 0; i < length; i++)
                text.Append(_canvas.GlyphAt(column + i, row));
            return text.ToString();
        }

        /// <summary>El texto de una fila sin el piso de los costados (el canvas de prueba está lleno de '.').</summary>
        private string Trimmed(int row) => Text(0, row, _canvas.Width).Trim('.').Trim();

        /// <summary>El texto del interior del panel (columnas 27 a 55) en esa fila.</summary>
        private string Inner(int row) => Text(MenuLayout.PanelLeft + 1, row, MenuLayout.PanelRight - MenuLayout.PanelLeft - 1).Trim();

        // ---------------- menú principal ----------------

        [Test]
        public void MenuPrincipal_PanelConBordeDelMarcoEInteriorVacio()
        {
            Draw(new StubMenuView(MenuScreen.Main));

            Assert.AreEqual('#', _canvas.GlyphAt(26, 7));
            Assert.AreEqual('#', _canvas.GlyphAt(56, 18));
            Assert.AreEqual(CellKind.Wall, _canvas.KindAt(26, 7));
            Assert.AreEqual(' ', _canvas.GlyphAt(27, 7), "el borde de arriba va con paso 2: '# # #'");
            Assert.AreEqual('#', _canvas.GlyphAt(26, 8), "el lateral es continuo");
            Assert.AreEqual(' ', _canvas.GlyphAt(40, 8), "el piso del interior se borra");
            Assert.AreEqual('.', _canvas.GlyphAt(24, 8), "afuera del panel queda el piso");
        }

        [Test]
        public void MenuPrincipal_TituloYViboraDelTitulo()
        {
            Draw(new StubMenuView(MenuScreen.Main));

            Assert.AreEqual("V I B O R A S C I I", Text(32, 9, 19));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(32, 9));
            Assert.AreEqual("o o o o o o o o o @", Text(32, 10, 19));
            Assert.AreEqual(CellKind.SnakeBody, _canvas.KindAt(32, 10));
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(50, 10));
        }

        [Test]
        public void MenuPrincipal_ElElegidoTieneCursorYVaEnAmarillo()
        {
            Draw(new StubMenuView(MenuScreen.Main) { Selected = 0 });

            Assert.AreEqual("o o @ JUGAR", Text(30, 12, 11));
            Assert.AreEqual(CellKind.SnakeBody, _canvas.KindAt(30, 12));
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(34, 12));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(36, 12));

            Assert.AreEqual("      OPCIONES", Text(30, 14, 14), "sin cursor");
            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(36, 14));
            Assert.AreEqual("SALIR", Text(36, 16, 5));
        }

        [Test]
        public void MenuPrincipal_ElCursorSigueALaSeleccion()
        {
            Draw(new StubMenuView(MenuScreen.Main) { Selected = 2 });

            Assert.AreEqual("o o @ SALIR", Text(30, 16, 11));
            Assert.AreEqual(' ', _canvas.GlyphAt(34, 12), "JUGAR ya no tiene cursor");
            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(36, 12));
        }

        [Test]
        public void MenuPrincipal_HudConElNivelMasLejanoYAyuda()
        {
            Draw(new StubMenuView(MenuScreen.Main));

            // " NIVEL 4/8 " mide 11: (84 - 11) / 2 = 36.
            Assert.AreEqual(" NIVEL 4/8 ", Text(36, 0, 11));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(37, 0));
            Assert.AreEqual(" FLECHAS MOVER  ENTER ELEGIR ", Text(27, 26, 29));
        }

        // Criterio 17: después del final, el menú dice JUEGO COMPLETO.
        [Test]
        public void MenuPrincipal_ConLaCampanaCompleta_DiceJuegoCompleto()
        {
            Draw(new StubMenuView(MenuScreen.Main), new HudInfo(8, 8, "LA FORTALEZA", 8, campaignCompleted: true));

            Assert.AreEqual("JUEGO COMPLETO", Trimmed(0));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(_canvas.Width / 2, 0));
        }

        [Test]
        public void MenuPrincipal_ConDosCifras_SigueCentrado()
        {
            Draw(new StubMenuView(MenuScreen.Main), new HudInfo(1, 12, "X", 10, false));

            Assert.AreEqual("NIVEL 10/12", Trimmed(0));
        }

        // ---------------- pausa ----------------

        [Test]
        public void Pausa_CuatroItemsYTitulo()
        {
            Draw(new StubMenuView(MenuScreen.Pause));

            Assert.AreEqual("P A U S A", Text(37, 9, 9));
            Assert.AreEqual("o o @ CONTINUAR", Text(30, 11, 15));
            Assert.AreEqual("REINICIAR NIVEL", Text(36, 13, 15));
            Assert.AreEqual("OPCIONES", Text(36, 15, 8));
            Assert.AreEqual("VOLVER AL MENÚ", Text(36, 17, 14));
            Assert.AreEqual('#', _canvas.GlyphAt(26, 19), "el panel de la pausa baja hasta la fila 19");
            Assert.AreEqual("ENTER ELEGIR  ESC CONTINUAR", Trimmed(26));
        }

        // 📖 En la pausa el HUD lo pone el tablero (nivel y manzanas): el menú no lo pisa.
        [Test]
        public void Pausa_NoTocaElHud()
        {
            Draw(new StubMenuView(MenuScreen.Pause));

            Assert.AreEqual(new string('.', 84), Text(0, 0, 84));
        }

        // ---------------- carteles de nivel (spec de niveles, tarea 12) ----------------

        [Test]
        public void CartelDeNivel_TituloLineasEItems()
        {
            Draw(new StubMenuView(MenuScreen.LevelComplete) { CompletedLevel = 3, NextLevelName = "LA ESCUADRA" });

            Assert.AreEqual("N I V E L   3", Inner(9));
            Assert.AreEqual("C O M P L E T O", Inner(10));
            Assert.AreEqual("SIGUE: LA ESCUADRA", Inner(12));
            Assert.AreEqual("o o @ SEGUIR", Text(30, 15, 12));
            Assert.AreEqual("VOLVER AL MENÚ", Text(36, 17, 14));
            Assert.AreEqual("ENTER ELEGIR  ESC MENÚ", Trimmed(26));
        }

        [Test]
        public void CartelDeNivel_PanelConElAltoDeLaPausaYBordeDelMarco()
        {
            Draw(new StubMenuView(MenuScreen.LevelComplete));

            Assert.AreEqual('#', _canvas.GlyphAt(26, 7));
            Assert.AreEqual('#', _canvas.GlyphAt(56, 19));
            Assert.AreEqual(CellKind.Wall, _canvas.KindAt(26, 7), "no es el borde de víbora muerta del cartel de abandonar");
        }

        [Test]
        public void CartelDeNivel_ElNombreDelSiguienteVaEnAmarillo()
        {
            Draw(new StubMenuView(MenuScreen.LevelComplete) { NextLevelName = "LA ESCUADRA" });

            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(33, 12), "\"SIGUE:\" en blanco");
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(40, 12), "el nombre en amarillo");
        }

        // 📖 El número va con un espacio entre cifras, como las letras del título.
        [Test]
        public void CartelDeNivel_ConDosCifras_LasSepara()
        {
            Draw(new StubMenuView(MenuScreen.LevelComplete) { CompletedLevel = 12 });

            Assert.AreEqual("N I V E L   1 2", Inner(9));
        }

        // 📖 Mientras el panel se abre no hay contenido, igual que en la pausa.
        [Test]
        public void CartelDeNivel_AbriendoseNoMuestraElTexto()
        {
            Draw(new StubMenuView(MenuScreen.LevelComplete) { PanelOpenness = 0.5f });

            Assert.IsFalse(Trimmed(10).Contains("C O M P L E T O"));
            Assert.IsFalse(Trimmed(15).Contains("SEGUIR"));
        }

        [Test]
        public void CartelDelFinal_TituloLineasEItem()
        {
            Draw(new StubMenuView(MenuScreen.CampaignComplete) { LevelCount = 8 });

            Assert.AreEqual("G A N A S T E", Inner(9));
            Assert.AreEqual("8 DE 8 NIVELES", Inner(11));
            Assert.AreEqual("GRACIAS POR JUGAR", Inner(12));
            Assert.AreEqual("o o @ VOLVER AL MENÚ", Text(30, 15, 20));
            Assert.AreEqual('#', _canvas.GlyphAt(26, 17), "el panel baja hasta la fila 17");
            Assert.AreEqual("ENTER ELEGIR  ESC MENÚ", Trimmed(26));
        }

        // ---------------- JUGAR con progreso (spec de niveles, tarea 14) ----------------

        [Test]
        public void PantallaDeJugar_TituloItemsYAyuda()
        {
            Draw(new StubMenuView(MenuScreen.PlayChoice) { ContinueLevel = 4 });

            Assert.AreEqual("J U G A R", Inner(10));
            Assert.AreEqual("o o @ CONTINUAR · NIVEL 4", Text(30, 12, 25));
            Assert.AreEqual("DESDE EL NIVEL 1", Inner(14));
            Assert.AreEqual('#', _canvas.GlyphAt(26, 8), "el panel arranca en la fila 8");
            Assert.AreEqual('#', _canvas.GlyphAt(26, 16), "y baja hasta la 16");
            Assert.AreEqual("ENTER ELEGIR  ESC VOLVER", Trimmed(26));
        }

        // 📖 El número va del color del texto: amarillo elegido, y magenta al confirmar.
        [Test]
        public void PantallaDeJugar_ElNumeroVaDelColorDelTexto()
        {
            Draw(new StubMenuView(MenuScreen.PlayChoice) { ContinueLevel = 12 });

            Assert.AreEqual("12", Text(54, 12, 2), "dos cifras siguen adentro del panel (borde en 56)");
            Assert.AreEqual(_canvas.KindAt(36, 12), _canvas.KindAt(54, 12));

            Draw(new StubMenuView(MenuScreen.PlayChoice) { ContinueLevel = 4, ConfirmFlashing = true });

            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(54, 12));
        }

        // 📖 Se abre desde el menú principal: sin partida detrás y con el nivel más lejano arriba.
        [Test]
        public void PantallaDeJugar_SinPartidaDetrasYConElHudDelMenu()
        {
            Draw(new StubMenuView(MenuScreen.PlayChoice));

            Assert.AreEqual("NIVEL 4/8", Trimmed(0));
            Assert.IsFalse(MenuLayout.ShowsBoard(new StubMenuView(MenuScreen.PlayChoice)));
        }

        // 📖 Detrás queda la partida congelada con su HUD: el cartel no lo pisa.
        [Test]
        public void CartelDeNivel_NoTocaElHud()
        {
            Draw(new StubMenuView(MenuScreen.LevelComplete));

            Assert.AreEqual(new string('.', 84), Text(0, 0, 84));
        }

        // ---------------- opciones ----------------

        [Test]
        public void Opciones_NivelSieteEsUnaViboraDeSieteSegmentos()
        {
            Draw(new StubMenuView(MenuScreen.Options) { VolumeLevel = 7, Selected = 0 });

            Assert.AreEqual("O P C I O N E S", Text(34, 10, 15));
            Assert.AreEqual("o o @ VOLUMEN", Text(30, 12, 13));
            Assert.AreEqual('7', _canvas.GlyphAt(52, 12));
            Assert.AreEqual("- o o o o o o @ . . . +", Text(30, 13, 23));
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(44, 13));
            Assert.AreEqual(CellKind.Empty, _canvas.KindAt(46, 13));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(30, 13), "'-' en amarillo con VOLUMEN elegido");
            Assert.AreEqual("VOLVER", Text(36, 15, 6));
        }

        [Test]
        public void Opciones_NivelDiezLlenaLaBarraYElNumeroOcupaDosColumnas()
        {
            Draw(new StubMenuView(MenuScreen.Options) { VolumeLevel = 10 });

            Assert.AreEqual("10", Text(51, 12, 2));
            Assert.AreEqual("- o o o o o o o o o @ +", Text(30, 13, 23));
        }

        [Test]
        public void Opciones_NivelCeroDejaTodasLasRanurasVacias()
        {
            Draw(new StubMenuView(MenuScreen.Options) { VolumeLevel = 0 });

            Assert.AreEqual('0', _canvas.GlyphAt(52, 12));
            Assert.AreEqual("- . . . . . . . . . . +", Text(30, 13, 23));
        }

        [Test]
        public void Opciones_ConVolverElegido_LasFlechasVanEnBlanco()
        {
            Draw(new StubMenuView(MenuScreen.Options) { VolumeLevel = 5, Selected = 1 });

            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(30, 13));
            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(52, 13));
            Assert.AreEqual("o o @ VOLVER", Text(30, 15, 12));
        }

        [Test]
        public void Opciones_DesdeElMenu_HudConElNivelMasLejano()
        {
            Draw(new StubMenuView(MenuScreen.Options) { OptionsOrigin = MenuScreen.Main });

            Assert.AreEqual("NIVEL 4/8", Trimmed(0));
        }

        // ---------------- cartel de abandonar ----------------

        [Test]
        public void Cartel_BordeDeViboraMuertaYNoElegido()
        {
            Draw(new StubMenuView(MenuScreen.ConfirmRestart));

            Assert.AreEqual('x', _canvas.GlyphAt(26, 9));
            Assert.AreEqual(CellKind.SnakeDead, _canvas.KindAt(26, 9));
            Assert.AreEqual('x', _canvas.GlyphAt(56, 18));
            Assert.AreEqual("¿REINICIAR EL NIVEL?", Inner(11));
            Assert.AreEqual("o o @ NO, SEGUIR", Text(30, 14, 16));
            Assert.AreEqual("SÍ, REINICIAR", Text(36, 16, 13));
            Assert.AreEqual("ENTER ELEGIR  ESC CANCELAR", Trimmed(26));
        }

        [Test]
        public void Cartel_DesdeVolverAlMenu_ElSiLoDice()
        {
            Draw(new StubMenuView(MenuScreen.ConfirmQuitToMenu));

            Assert.AreEqual("SÍ, IR AL MENÚ", Text(36, 16, 14));
            Assert.AreEqual("¿ABANDONAR LA PARTIDA?", Inner(11), "volver al menú sigue preguntando por la partida");
        }

        // 📖 Sin récord, lo que se pierde son las manzanas del nivel (singular con 1).
        [TestCase(MenuScreen.ConfirmRestart, 4, "SE PIERDEN 4 MANZANAS")]
        [TestCase(MenuScreen.ConfirmRestart, 1, "SE PIERDE 1 MANZANA")]
        [TestCase(MenuScreen.ConfirmRestart, 0, "SE PIERDEN 0 MANZANAS")]
        [TestCase(MenuScreen.ConfirmQuitToMenu, 12, "SE PIERDEN 12 MANZANAS")]
        public void Cartel_DiceCuantasManzanasSePierden(MenuScreen screen, int apples, string expected)
        {
            _board.Score = apples;

            Draw(new StubMenuView(screen));

            Assert.AreEqual(expected, Inner(12));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(_canvas.Width / 2, 12));
        }

        // ---------------- casos límite ----------------

        [Test]
        public void SinMenu_NoDibujaNada()
        {
            Draw(new StubMenuView(MenuScreen.None));

            for (int row = 0; row < _canvas.Height; row++)
                Assert.AreEqual(new string('.', 84), Text(0, row, 84), $"fila {row}");
        }

        // 📖 El tablero se puede configurar tan chico como 8×8 (cuadro de 20×10): el menú no
        //    entra, pero tiene que recortarse sin romper nada.
        [TestCase(MenuScreen.Main)]
        [TestCase(MenuScreen.Pause)]
        [TestCase(MenuScreen.Options)]
        [TestCase(MenuScreen.ConfirmRestart)]
        public void EnUnCuadroChico_NoExplota(MenuScreen screen)
        {
            var canvas = new AsciiCanvas(20, 10);
            var layer = new MenuLayer(new MenuLayout(canvas.Width, canvas.Height), _palette);

            Assert.DoesNotThrow(() => layer.Draw(canvas, new StubMenuView(screen) { VolumeLevel = 10 }, _board, new HudInfo(99, 99, "ABCDEFGHIJKLMN", 99, false)));
        }

        [Test]
        public void EnUnCuadroGrande_ElPanelQuedaCentrado()
        {
            var canvas = new AsciiCanvas(100, 31);
            var layer = new MenuLayer(new MenuLayout(canvas.Width, canvas.Height), _palette);

            layer.Draw(canvas, new StubMenuView(MenuScreen.Main), _board, Progress);

            Assert.AreEqual('#', canvas.GlyphAt(26 + 8, 7 + 2));
            Assert.AreEqual('@', canvas.GlyphAt(34 + 8, 12 + 2));
        }

        // ---------------- feedback (tarea 14) ----------------

        // 📖 El cursor sale de la pared: primero la cabeza pegada a la pared, después el cuerpo.
        [TestCase(1, "@     JUGAR")]
        [TestCase(2, "o @   JUGAR")]
        [TestCase(3, "o o @ JUGAR")]
        public void ElCursor_SaleDeLaParedDeAUnaParte(int parts, string expected)
        {
            Draw(new StubMenuView(MenuScreen.Main) { CursorParts = parts });

            Assert.AreEqual(expected, Text(30, 12, 11));
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(30 + (parts - 1) * 2, 12));
        }

        [Test]
        public void AlConfirmar_ElTextoElegidoSeVeMagenta()
        {
            Draw(new StubMenuView(MenuScreen.Main) { Selected = 1, ConfirmFlashing = true });

            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(36, 14), "OPCIONES, el elegido");
            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(36, 12), "JUGAR sigue blanco");
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(34, 14), "el cursor no cambia");
        }

        [TestCase(VolumeControl.Minus, 30, 52)]
        [TestCase(VolumeControl.Plus, 52, 30)]
        public void ElTopeDeVolumen_PoneRojaLaFlechaDeEseLado(VolumeControl side, int redColumn, int otherColumn)
        {
            Draw(new StubMenuView(MenuScreen.Options) { VolumeLevel = 10, VolumeLimitFlash = side });

            Assert.AreEqual(CellKind.SnakeDead, _canvas.KindAt(redColumn, 13));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(otherColumn, 13), "la otra sigue amarilla (VOLUMEN elegido)");
            Assert.AreEqual("- o o o o o o o o o @ +", Text(30, 13, 23), "los glifos no cambian");
        }

        [Test]
        public void AlSalir_LaViboraDelTituloMuere()
        {
            Draw(new StubMenuView(MenuScreen.Main) { TitleSnakeDead = true });

            Assert.AreEqual("x x x x x x x x x x", Text(32, 10, 19));
            Assert.AreEqual(CellKind.SnakeDead, _canvas.KindAt(50, 10));
        }

        // 📖 El rayo cubre la fila 12 entera y la columna 34 entera: solo pinta lo vacío.
        [Test]
        public void ElRayo_SoloPintaCeldasVacias()
        {
            Draw(new StubMenuView(MenuScreen.Main) { Ray = (row, column) => row == 12 || column == 34 });

            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(44, 12), "el interior vacío del panel, a la derecha de JUGAR");
            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(10, 12), "el piso de afuera");
            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(34, 3), "el piso de arriba, por la columna");
            Assert.AreEqual(CellKind.Wall, _canvas.KindAt(26, 12), "el borde del panel no");
            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(36, 14), "el texto no");
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(34, 12), "el cursor no");
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(36, 9), "el título no");
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(34, 26), "la ayuda no");
        }

        // ---------------- animaciones del panel (tarea 15) ----------------

        [Test]
        public void PanelAbriendose_EsUnaLineaYNoHayContenido()
        {
            Draw(new StubMenuView(MenuScreen.Pause) { PanelOpenness = 0.01f });

            Assert.AreEqual("# #", Text(40, 13, 3), "la línea del medio, dos celdas");
            Assert.AreEqual('.', _canvas.GlyphAt(38, 13), "todavía no llegó al ancho entero");
            Assert.AreEqual('.', _canvas.GlyphAt(40, 12), "arriba de la línea se sigue viendo lo de atrás");
            Assert.AreEqual('.', _canvas.GlyphAt(36, 11), "CONTINUAR no está");
            Assert.AreEqual("ENTER ELEGIR  ESC CONTINUAR", Trimmed(26), "la ayuda sí");
        }

        [Test]
        public void PanelCerrado_SoloQuedaLaAyuda()
        {
            Draw(new StubMenuView(MenuScreen.Pause) { PanelOpenness = 0f });

            for (int row = 1; row < 26; row++)
                Assert.AreEqual(new string('.', 84), Text(0, row, 84), $"fila {row}");
        }

        [Test]
        public void CambiandoDePantalla_SeTipeaElTituloSinElContenido()
        {
            Draw(new StubMenuView(MenuScreen.Options)
            {
                OptionsOrigin = MenuScreen.Pause,
                SwitchedFrom = MenuScreen.Pause,
                ScreenSwitchProgress = 2f / 3f,
            });

            Assert.AreEqual("O P C I", Inner(10));
            Assert.AreEqual("", Inner(12), "VOLUMEN todavía no");
            Assert.AreEqual("", Inner(13), "la barra tampoco");
            Assert.AreEqual('#', _canvas.GlyphAt(26, 8), "el borde ya tiene el alto de Opciones");
        }

        [Test]
        public void CambiandoAlCartel_ElBordeYaEsDeViboraMuerta()
        {
            Draw(new StubMenuView(MenuScreen.ConfirmRestart)
            {
                SwitchedFrom = MenuScreen.Pause,
                ScreenSwitchProgress = 0.01f,
            });

            Assert.AreEqual('x', _canvas.GlyphAt(26, 7), "arranca con el alto de la pausa, con el borde nuevo");
            Assert.AreEqual("", Inner(14), "NO, SEGUIR todavía no");
        }

        [Test]
        public void ElRayo_NoPintaLasColumnasDeRelleno()
        {
            Draw(new StubMenuView(MenuScreen.Main) { Ray = (row, column) => row == 12 });

            Assert.AreEqual(CellKind.Empty, _canvas.KindAt(41, 12));
        }

        // ---------------- intro (tarea 16) ----------------

        /// <summary>Una intro armada a mano: cada test dice qué hay en cada celda y qué se reveló.</summary>
        private sealed class StubIntro : IIntroView
        {
            private readonly System.Func<int, int, IntroCell> _cells;

            public StubIntro(System.Func<int, int, IntroCell> cells) => _cells = cells;

            public IntroStage Stage { get; set; } = IntroStage.Frame;

            public IntroCell CellAt(int x, int y) => _cells(x, y);

            public float PanelOpenness { get; set; }

            public int TitleLength { get; set; }

            public CellKind TitleNoise { get; set; }

            public int TitleShift { get; set; }

            public int TitleSnakeHead { get; set; } = -1;

            public bool AppleVisible { get; set; }

            public IntroReveal[] Reveals { get; } = new IntroReveal[System.Enum.GetValues(typeof(IntroPart)).Length];

            public IntroReveal RevealOf(IntroPart part) => Reveals[(int)part];

            public bool ShowsBoard { get; set; }

            public MenuScreen ClosingScreen { get; set; }

            public float ClosingOpenness { get; set; }
        }

        /// <summary>
        /// La intro corta al empezar: el marco, la partida detrás (no se pinta) y el HUD ya con
        /// el récord. Sin panel del menú todavía.
        /// </summary>
        private static StubIntro ShortIntroOverGame()
        {
            var intro = new StubIntro((x, y) => x == 0 || y == 0 || x == 41 || y == 26 ? IntroCell.Wall : IntroCell.Game)
            {
                Stage = IntroStage.PanelClose,
                ShowsBoard = true,
            };

            intro.Reveals[(int)IntroPart.Hud] = IntroReveal.Shown;
            return intro;
        }

        /// <summary>Una intro con el fondo ya construido (marco y piso) y el panel abierto.</summary>
        private static StubIntro OpenPanelIntro() => new StubIntro(
            (x, y) => x == 0 || y == 0 || x == 41 || y == 26 ? IntroCell.Wall : IntroCell.Floor)
        {
            Stage = IntroStage.Title,
            PanelOpenness = 1f,
        };

        private static MenuTimings IntroTimings() => new MenuTimings
        {
            Black = 0.2f,
            AnticipationBlinks = 2,
            AnticipationBlink = 0.08f,
            BuilderSpeed = 84f,
            BuilderEaseStart = 0.6f,
            BuilderEaseEnd = 1.4f,
            BuilderLength = 4,
            FloorSweep = 0.4f,
            FloorSweepThickness = 2,
            ShortIntro = 0.6f,
        };

        [Test]
        public void Intro_EnElNegro_TapaTodoYNoHayPanelNiHudNiAyuda()
        {
            var intro = new IntroTimeline(IntroTimings(), 42, 27);
            intro.Start();

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            for (int row = 0; row < _canvas.Height; row++)
            {
                for (int column = 0; column < _canvas.Width; column++)
                {
                    Assert.AreEqual(' ', _canvas.GlyphAt(column, row), $"({column}, {row})");
                    Assert.AreEqual(CellKind.Empty, _canvas.KindAt(column, row));
                }
            }
        }

        [Test]
        public void Intro_CadaCeldaConSuGlifoYSuColor()
        {
            var intro = new StubIntro((x, y) => (x, y) switch
            {
                (5, 0) => IntroCell.BuilderHead,
                (4, 0) => IntroCell.BuilderBody,
                (3, 0) => IntroCell.Wall,
                (41, 26) => IntroCell.WallFlash,
                (10, 10) => IntroCell.Floor,
                (11, 10) => IntroCell.FloorFront,
                _ => IntroCell.Blank,
            });

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            Assert.AreEqual("# o @ ", Text(6, 0, 6));
            Assert.AreEqual(CellKind.Wall, _canvas.KindAt(6, 0));
            Assert.AreEqual(CellKind.SnakeBody, _canvas.KindAt(8, 0));
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(10, 0));
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(11, 0), "el relleno va del color de la celda");

            Assert.AreEqual('#', _canvas.GlyphAt(82, 26), "el cierre del marco es un '#'...");
            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(82, 26), "...magenta");

            Assert.AreEqual(". . ", Text(20, 10, 4));
            Assert.AreEqual(CellKind.Empty, _canvas.KindAt(20, 10));
            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(22, 10), "el frente del piso es magenta");

            Assert.AreEqual(' ', _canvas.GlyphAt(0, 0), "lo que no se construyó es negro");
        }

        // 📖 Lo último que muestra la intro tiene que ser idéntico al menú armado: si no, al
        //    terminar se vería un salto.
        // 📖 46 es el tablero del juego desde el cuadro de 96×27 (tarea 0 de la spec de niveles);
        //    40 es el de 84×27, con el que se armaron los menús.
        [TestCase(40)]
        [TestCase(46)]
        public void Intro_AlTerminar_EsIgualAlMenuArmado(int boardWidth)
        {
            AssertIntroEndsLikeBuiltMenu(boardWidth, intro => intro.Start());
        }

        /// <summary>
        /// Arma un cuadro del tamaño del tablero, salta la intro hasta el final y la compara con
        /// el menú armado, carácter por carácter.
        /// </summary>
        private void AssertIntroEndsLikeBuiltMenu(int boardWidth, System.Action<IntroTimeline> start)
        {
            var board = new BoardLayer(new GridModel(boardWidth, 25), _palette, drawBorder: true);
            var layout = new MenuLayout(board.Columns, board.Rows);
            var layer = new MenuLayer(layout, _palette);

            var intro = new IntroTimeline(IntroTimings(), layout);
            start(intro);
            intro.Skip();
            var actual = new AsciiCanvas(board.Columns, board.Rows);
            layer.Draw(actual, new StubMenuView(MenuScreen.Main) { Intro = intro }, _board, Progress);

            var expected = new AsciiCanvas(board.Columns, board.Rows);
            board.DrawEmpty(expected);
            layer.Draw(expected, new StubMenuView(MenuScreen.Main), _board, Progress);

            for (int row = 0; row < expected.Height; row++)
            {
                for (int column = 0; column < expected.Width; column++)
                {
                    Assert.AreEqual(expected.GlyphAt(column, row), actual.GlyphAt(column, row), $"glifo en ({column}, {row})");
                    Assert.AreEqual(expected.KindAt(column, row), actual.KindAt(column, row), $"color en ({column}, {row})");
                }
            }
        }

        [Test]
        public void Intro_ElPanelEmpiezaComoUnaLinea_SinHudNiAyuda()
        {
            StubIntro intro = OpenPanelIntro();
            intro.PanelOpenness = 0.1f;

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            Assert.AreEqual('#', _canvas.GlyphAt(40, 12), "la línea crece desde el centro, en la fila del medio");
            Assert.AreEqual('.', _canvas.GlyphAt(26, 12), "todavía no llegó al ancho del panel");
            Assert.AreEqual('.', _canvas.GlyphAt(26, 7), "todavía no hay bordes");
            StringAssert.DoesNotContain("NIVEL", Text(0, 0, _canvas.Width));
            StringAssert.DoesNotContain("FLECHAS", Text(0, 26, _canvas.Width));
        }

        [Test]
        public void Intro_ElTituloAMedioTipear_ConLaInterferenciaEnMagenta()
        {
            StubIntro intro = OpenPanelIntro();
            intro.TitleLength = 4;
            intro.TitleNoise = CellKind.SnakeHead;

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            Assert.AreEqual("V I @", Text(32, 9, 5));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(32, 9));
            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(36, 9), "la interferencia es magenta");
            Assert.AreEqual("", Inner(10), "la víbora del título todavía no salió");
            Assert.AreEqual("", Inner(12), "los ítems todavía no");
        }

        [Test]
        public void Intro_ElGlitch_CorreElTituloUnaCelda()
        {
            StubIntro intro = OpenPanelIntro();
            intro.TitleLength = MenuLayout.MainTitle.Length;
            intro.TitleShift = IntroTimeline.GlitchShift;

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            Assert.AreEqual(MenuLayout.MainTitle, Text(34, 9, MenuLayout.MainTitle.Length));
            Assert.AreEqual(' ', _canvas.GlyphAt(32, 9));
        }

        [Test]
        public void Intro_LaViboraDelTituloSaleDeLaPared_YLaManzanaEspera()
        {
            StubIntro intro = OpenPanelIntro();
            intro.TitleLength = MenuLayout.MainTitle.Length;
            intro.TitleSnakeHead = 32;
            intro.AppleVisible = true;

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            Assert.AreEqual("o o @", Text(28, 10, 5), "solo se ve lo que ya salió de la pared");
            Assert.AreEqual('#', _canvas.GlyphAt(26, 10), "la pared sigue entera");
            Assert.AreEqual(CellKind.SnakeHead, _canvas.KindAt(32, 10));
            Assert.AreEqual(' ', _canvas.GlyphAt(34, 10));
            Assert.AreEqual(_palette.GlyphOf(CellKind.Food), _canvas.GlyphAt(50, 10));
            Assert.AreEqual(CellKind.Food, _canvas.KindAt(50, 10));
        }

        [Test]
        public void Intro_LosItemsAparecenDeAUno_YElElegidoSeMarcaCuandoEntraElCursor()
        {
            StubIntro intro = OpenPanelIntro();
            intro.TitleLength = MenuLayout.MainTitle.Length;
            intro.TitleSnakeHead = 50;
            intro.Reveals[(int)IntroPart.Item1] = IntroReveal.Shown;
            intro.Reveals[(int)IntroPart.Item2] = IntroReveal.Flashing;
            var menu = new StubMenuView(MenuScreen.Main) { Intro = intro, Selected = 0 };

            Draw(menu);

            Assert.AreEqual("      JUGAR", Text(30, 12, 11), "sin cursor todavía");
            Assert.AreEqual(CellKind.MenuText, _canvas.KindAt(36, 12), "blanco: el elegido se marca cuando entra el cursor");
            Assert.AreEqual("OPCIONES", Text(36, 14, 8));
            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(36, 14), "recién revelado: magenta");
            Assert.AreEqual("", Inner(16), "SALIR todavía no");
            StringAssert.DoesNotContain("NIVEL", Text(0, 0, _canvas.Width));

            intro.Reveals[(int)IntroPart.Cursor] = IntroReveal.Shown;
            intro.Reveals[(int)IntroPart.Hud] = IntroReveal.Flashing;
            _canvas.Fill('.', CellKind.Empty);
            Draw(menu);

            Assert.AreEqual("o o @ JUGAR", Text(30, 12, 11));
            Assert.AreEqual(CellKind.Hud, _canvas.KindAt(36, 12));
            StringAssert.Contains("NIVEL 4/8", Text(0, 0, _canvas.Width));
            Assert.AreEqual(CellKind.Ray, _canvas.KindAt(_canvas.Width / 2, 0), "el HUD recién revelado es magenta");
            StringAssert.DoesNotContain("FLECHAS", Text(0, 26, _canvas.Width), "la ayuda es lo último");
        }

        // ---------------- intro corta (tarea 18) ----------------

        [Test]
        public void IntroCorta_LaPartidaSigueDetras_YElHudDiceElNivelMasLejano()
        {
            // 📖 El canvas de prueba hace de tablero: una víbora en el interior y el HUD de la
            //    partida en el marco de arriba.
            _canvas.Put(20, 5, 'o', CellKind.SnakeBody);
            _canvas.PutText(24, 0, "LA DONA  MANZANAS 5/12", CellKind.Hud);

            Draw(new StubMenuView(MenuScreen.Main) { Intro = ShortIntroOverGame() });

            Assert.AreEqual('o', _canvas.GlyphAt(20, 5), "la partida no se pinta encima");
            Assert.AreEqual(CellKind.SnakeBody, _canvas.KindAt(20, 5));
            Assert.AreEqual('.', _canvas.GlyphAt(40, 12), "sin panel del menú todavía");

            string hud = Text(0, 0, _canvas.Width);
            StringAssert.DoesNotContain("MANZANAS", hud, "el marco de arriba se repinta");
            StringAssert.Contains(" NIVEL 4/8 ", hud, "el HUD del menú desde el primer cuadro");
            StringAssert.DoesNotContain("ENTER", Text(0, 26, _canvas.Width), "la ayuda todavía no");
        }

        [Test]
        public void IntroCorta_ElCartelQueHabia_SeCierraConSuBordeDeViboraMuerta()
        {
            StubIntro intro = ShortIntroOverGame();
            intro.ClosingScreen = MenuScreen.ConfirmQuitToMenu;
            intro.ClosingOpenness = 0.5f;

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            PanelFrame closing = _layer.Layout.PanelFrameAt(MenuScreen.ConfirmQuitToMenu, MenuScreen.None, 0.5f, 1f);
            Assert.Greater(closing.Top, 9, "a la mitad, el borde de arriba ya bajó");

            Assert.AreEqual('x', _canvas.GlyphAt(closing.Left, closing.Top));
            Assert.AreEqual(CellKind.SnakeDead, _canvas.KindAt(closing.Left, closing.Top));
            Assert.AreEqual('x', _canvas.GlyphAt(closing.Right, closing.Bottom));
            Assert.AreEqual('.', _canvas.GlyphAt(closing.Left, 9), "arriba de donde ya se cerró sigue la partida");

            for (int row = 0; row < _canvas.Height; row++)
                StringAssert.DoesNotContain("ABANDONAR", Text(0, row, _canvas.Width), "cerrándose no tiene título");
        }

        [Test]
        public void IntroCorta_ElCartelYaCerrado_NoSeVe()
        {
            StubIntro intro = ShortIntroOverGame();
            intro.ClosingScreen = MenuScreen.ConfirmQuitToMenu;
            intro.ClosingOpenness = 0f;

            Draw(new StubMenuView(MenuScreen.Main) { Intro = intro });

            for (int row = 1; row < _canvas.Height - 1; row++)
                StringAssert.DoesNotContain("x", Text(2, row, _canvas.Width - 4), $"fila {row}");
        }

        [TestCase(40)]
        [TestCase(46)]
        public void IntroCorta_AlTerminar_EsIgualAlMenuArmado(int boardWidth)
        {
            AssertIntroEndsLikeBuiltMenu(boardWidth, intro => intro.StartShort(MenuScreen.ConfirmQuitToMenu));
        }
    }
}
