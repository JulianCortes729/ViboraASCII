using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class MenuLayoutTests
    {
        private static readonly MenuScreen[] Screens =
        {
            MenuScreen.Main, MenuScreen.Pause, MenuScreen.Options, MenuScreen.ConfirmRestart, MenuScreen.ConfirmQuitToMenu,
            MenuScreen.LevelComplete, MenuScreen.CampaignComplete, MenuScreen.PlayChoice
        };

        private readonly MenuLayout _layout = new MenuLayout(MenuLayout.ReferenceColumns, MenuLayout.ReferenceRows);

        // ---------------- corrimiento ----------------

        [Test]
        public void ConElCuadroDeReferencia_NoSeCorreNada()
        {
            Assert.AreEqual(0, _layout.OffsetX);
            Assert.AreEqual(0, _layout.OffsetY);
            Assert.AreEqual(26, _layout.PanelLeftColumn);
            Assert.AreEqual(56, _layout.PanelRightColumn);
            Assert.AreEqual(26, _layout.HelpRow);
        }

        [TestCase(96, 27, 6, 0)]   // el cuadro del juego desde la tarea 0 de la spec de niveles
        [TestCase(100, 31, 8, 2)]
        [TestCase(88, 27, 2, 0)]
        [TestCase(86, 28, 0, 0)]   // corrimiento impar (1): se redondea a par
        [TestCase(90, 27, 2, 0)]   // corrimiento impar (3): se redondea a par
        public void EnUnCuadroMasGrande_QuedaCentradoYEnColumnaPar(int columns, int rows, int offsetX, int offsetY)
        {
            var layout = new MenuLayout(columns, rows);

            Assert.AreEqual(offsetX, layout.OffsetX);
            Assert.AreEqual(offsetY, layout.OffsetY);
            Assert.AreEqual(0, layout.PanelLeftColumn % 2, "el borde tiene que caer en columna par");
        }

        // 📖 El panel ocupa de la columna PanelLeft a PanelRight + 1 (cada '#' son 2 caracteres):
        //    centrado es que sobre lo mismo a los dos lados.
        [TestCase(84)]
        [TestCase(96)]
        public void ElPanel_QuedaCentradoALoAncho(int columns)
        {
            var layout = new MenuLayout(columns, 27);

            int leftGap = layout.PanelLeftColumn;
            int rightGap = columns - 1 - (layout.PanelRightColumn + 1);

            Assert.AreEqual(leftGap, rightGap);
        }

        [Test]
        public void SinTamano_Lanza()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new MenuLayout(0, 27));
        }

        // ---------------- posiciones de la spec ----------------

        [TestCase(MenuScreen.Main, 7, 18)]
        [TestCase(MenuScreen.Pause, 7, 19)]
        [TestCase(MenuScreen.Options, 8, 17)]
        [TestCase(MenuScreen.ConfirmRestart, 9, 18)]
        [TestCase(MenuScreen.ConfirmQuitToMenu, 9, 18)]
        public void ElPanelDeCadaPantalla(MenuScreen screen, int top, int bottom)
        {
            Assert.AreEqual((top, bottom), _layout.PanelRows(screen));
        }

        [TestCase(MenuScreen.Main, new[] { 12, 14, 16 })]
        [TestCase(MenuScreen.Pause, new[] { 11, 13, 15, 17 })]
        [TestCase(MenuScreen.Options, new[] { 12, 15 })]
        [TestCase(MenuScreen.ConfirmRestart, new[] { 14, 16 })]
        public void LasFilasDeLosItems(MenuScreen screen, int[] rows)
        {
            for (int i = 0; i < rows.Length; i++)
                Assert.AreEqual(rows[i], _layout.ItemRow(screen, i), $"ítem {i}");
        }

        [Test]
        public void ElVolumen_RanurasEnColumnasPares32a50()
        {
            Assert.AreEqual(13, _layout.VolumeBarRow);
            Assert.AreEqual(32, _layout.VolumeSlotColumn(1));
            Assert.AreEqual(50, _layout.VolumeSlotColumn(10));
            Assert.AreEqual(52, _layout.VolumeNumberColumn(7));
            Assert.AreEqual(51, _layout.VolumeNumberColumn(10), "el 10 ocupa 51-52");
        }

        // ---------------- zonas del mouse ----------------

        [Test]
        public void CadaItem_SeEncuentraEnSuFila()
        {
            foreach (MenuScreen screen in Screens)
            {
                for (int i = 0; i < MenuFlow.ItemCountOf(screen); i++)
                {
                    Assert.IsTrue(_layout.TryItemAt(screen, _layout.ItemRow(screen, i), 40, out int index), $"{screen} ítem {i}");
                    Assert.AreEqual(i, index);
                }
            }
        }

        // 📖 "Sin solapes": cada casilla del cuadro es de un ítem o de ninguno, y las filas
        //    vacías entre ítems no son de nadie.
        [Test]
        public void LasZonas_NoSeSolapanYLasFilasEntreItemsNoSonDeNadie()
        {
            foreach (MenuScreen screen in Screens)
            {
                int count = MenuFlow.ItemCountOf(screen);
                int[] itemRows = Enumerable.Range(0, count).Select(i => _layout.ItemRow(screen, i)).ToArray();

                Assert.AreEqual(count, itemRows.Distinct().Count(), $"{screen}: dos ítems en la misma fila");

                for (int row = 0; row < MenuLayout.ReferenceRows; row++)
                {
                    bool hit = _layout.TryItemAt(screen, row, 40, out _);
                    Assert.AreEqual(itemRows.Contains(row), hit, $"{screen} fila {row}");
                }
            }
        }

        // 📖 "o o @ JUGAR" en la fila 12: cursor de la 30 a la 34, texto de la 36 a la 40.
        //    Regresión del playtest de la tarea 13: el vacío a la derecha no es de JUGAR.
        [TestCase(27, false)]   // interior del panel, antes del cursor
        [TestCase(29, false)]
        [TestCase(30, true)]    // donde empieza el cursor
        [TestCase(35, true)]    // entre el cursor y el texto
        [TestCase(40, true)]    // la última letra
        [TestCase(41, false)]   // justo después
        [TestCase(55, false)]   // el vacío de la derecha
        [TestCase(26, false)]   // borde izquierdo
        [TestCase(10, false)]   // afuera del panel
        public void LaZona_VaDelCursorALaUltimaLetra(int column, bool expected)
        {
            Assert.AreEqual(expected, _layout.TryItemAt(MenuScreen.Main, 12, column, out _));
        }

        [Test]
        public void LaZonaDeCadaItem_TerminaEnSuUltimaLetra()
        {
            foreach (MenuScreen screen in Screens)
            {
                for (int i = 0; i < MenuFlow.ItemCountOf(screen); i++)
                {
                    MenuItem item = MenuFlow.ItemAt(screen, i);
                    if (item == MenuItem.Volume)
                        continue;

                    int row = _layout.ItemRow(screen, i);
                    int last = MenuLayout.ItemTextColumn + MenuLayout.LabelOf(screen, item).Length - 1;

                    Assert.IsTrue(_layout.TryItemAt(screen, row, last, out _), $"{screen} {item}: última letra");
                    Assert.IsFalse(_layout.TryItemAt(screen, row, last + 1, out _), $"{screen} {item}: después de la última letra");
                }
            }
        }

        // 📖 En VOLUMEN la zona sigue hasta el número, que termina en la columna 52.
        [TestCase(42, true)]    // la última letra de VOLUMEN
        [TestCase(46, true)]    // entre el texto y el número
        [TestCase(52, true)]    // el número
        [TestCase(53, false)]
        public void LaZonaDeVolumen_LlegaHastaElNumero(int column, bool expected)
        {
            Assert.AreEqual(expected, _layout.TryItemAt(MenuScreen.Options, 12, column, out _));
        }

        // 📖 La barra en la fila 13: "- o o o o o o @ . . . +" desde la columna 30. Cada
        //    control ocupa su glifo y el espacio de después.
        [TestCase(29, VolumeControl.None, 0)]
        [TestCase(30, VolumeControl.Minus, 0)]
        [TestCase(31, VolumeControl.Minus, 0)]
        [TestCase(32, VolumeControl.Slot, 1)]
        [TestCase(33, VolumeControl.Slot, 1)]
        [TestCase(44, VolumeControl.Slot, 7)]
        [TestCase(50, VolumeControl.Slot, 10)]
        [TestCase(51, VolumeControl.Slot, 10)]
        [TestCase(52, VolumeControl.Plus, 0)]
        [TestCase(53, VolumeControl.Plus, 0)]
        [TestCase(54, VolumeControl.None, 0)]
        public void LaBarraDeVolumen_CadaColumnaEsDeUnControl(int column, VolumeControl expected, int expectedSlot)
        {
            Assert.AreEqual(expected, _layout.VolumeControlAt(13, column, out int slot));
            Assert.AreEqual(expectedSlot, slot);
        }

        [Test]
        public void LaBarraDeVolumen_CadaRanuraCaeDondeSeDibuja()
        {
            for (int slot = 1; slot <= SfxVolume.MaxLevel; slot++)
            {
                Assert.AreEqual(VolumeControl.Slot, _layout.VolumeControlAt(_layout.VolumeBarRow, _layout.VolumeSlotColumn(slot), out int hit));
                Assert.AreEqual(slot, hit);
            }
        }

        [TestCase(12)]
        [TestCase(14)]
        public void FueraDeLaFilaDeLaBarra_NoHayControl(int row)
        {
            Assert.AreEqual(VolumeControl.None, _layout.VolumeControlAt(row, 40, out _));
        }

        [Test]
        public void SinMenu_NoHayItems()
        {
            Assert.IsFalse(_layout.TryItemAt(MenuScreen.None, 12, 40, out _));
        }

        // ---------------- textos ----------------

        private static string[] AllTexts() => typeof(MenuLayout)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue())
            .ToArray();

        // Criterio 20: la fuente trae 32-126 y 160-255, y '<' abriría un tag de rich text.
        [Test]
        public void TodosLosTextos_UsanLatin1YNoTienenMenor()
        {
            string[] texts = AllTexts();
            Assert.Greater(texts.Length, 20, "el test no encontró los textos");

            foreach (string text in texts)
            {
                foreach (char c in text)
                {
                    bool printable = (c >= 32 && c <= 126) || (c >= 160 && c <= 255);
                    Assert.IsTrue(printable, $"'{c}' (U+{(int)c:X4}) en \"{text}\"");
                    Assert.AreNotEqual('<', c, $"'<' en \"{text}\"");
                }
            }
        }

        [Test]
        public void CadaItem_TieneTextoYEntraEnElPanel()
        {
            foreach (MenuScreen screen in Screens)
            {
                for (int i = 0; i < MenuFlow.ItemCountOf(screen); i++)
                {
                    string label = MenuLayout.LabelOf(screen, MenuFlow.ItemAt(screen, i));

                    Assert.IsNotEmpty(label, $"{screen} ítem {i}");
                    Assert.Less(MenuLayout.ItemTextColumn + label.Length - 1, MenuLayout.PanelRight, $"\"{label}\" pisa el borde");
                }
            }
        }

        // ---------------- carteles de nivel (spec de niveles, tarea 12) ----------------

        [Test]
        public void CartelDeNivel_ItemsEnLasFilas15Y17()
        {
            Assert.AreEqual(15, _layout.ItemRow(MenuScreen.LevelComplete, 0));
            Assert.AreEqual(17, _layout.ItemRow(MenuScreen.LevelComplete, 1));
            Assert.AreEqual(15, _layout.ItemRow(MenuScreen.CampaignComplete, 0));
            Assert.AreEqual("SEGUIR", MenuLayout.LabelOf(MenuScreen.LevelComplete, MenuItem.NextLevel));
        }

        [Test]
        public void CartelDeNivel_ElMouseEncuentraSeguirSoloSobreLoQueSeVe()
        {
            Assert.IsTrue(_layout.TryItemAt(MenuScreen.LevelComplete, 15, 41, out int index));
            Assert.AreEqual(0, index);
            Assert.IsFalse(_layout.TryItemAt(MenuScreen.LevelComplete, 15, 42, out _), "después de la última letra de SEGUIR");
            Assert.IsTrue(_layout.TryItemAt(MenuScreen.LevelComplete, 17, 49, out index));
            Assert.AreEqual(1, index);
            Assert.IsFalse(_layout.TryItemAt(MenuScreen.LevelComplete, 12, 40, out _), "la línea de SIGUE no es un ítem");
        }

        [TestCase(3, 13)]
        [TestCase(12, 15)]
        public void AnchoDelTituloDeNivel_SeparaLasCifras(int level, int width)
        {
            Assert.AreEqual(width, MenuLayout.LevelTitleWidth(level));
        }

        // 📖 El nombre más largo que acepta el validador entra en el interior del panel.
        [Test]
        public void SigueConElNombreMasLargo_EntraEnElPanel()
        {
            int width = MenuLayout.NextLevelPrefix.Length + LevelValidator.MaxNameLength;
            int column = _layout.CenteredColumn(width);

            Assert.Greater(column, MenuLayout.PanelLeft);
            Assert.Less(column + width - 1, MenuLayout.PanelRight);
        }

        [Test]
        public void CartelDelFinal_LasLineasEntranEnElPanel()
        {
            foreach (string line in new[] { MenuLayout.LevelCompleteLine, MenuLayout.ThanksLine, "88" + MenuLayout.LevelsOfInfix + "88" + MenuLayout.LevelsSuffix })
            {
                int column = _layout.CenteredColumn(line.Length);

                Assert.Greater(column, MenuLayout.PanelLeft, line);
                Assert.Less(column + line.Length - 1, MenuLayout.PanelRight, line);
            }
        }

        // ---------------- JUGAR con progreso (spec de niveles, tarea 14) ----------------

        [Test]
        public void PantallaDeJugar_ItemsEnLasFilas12Y14()
        {
            Assert.AreEqual(12, _layout.ItemRow(MenuScreen.PlayChoice, 0));
            Assert.AreEqual(14, _layout.ItemRow(MenuScreen.PlayChoice, 1));
            Assert.AreEqual((8, 16), _layout.PanelRows(MenuScreen.PlayChoice));
            Assert.AreEqual(10, _layout.TitleRow(MenuScreen.PlayChoice));
        }

        // 📖 "CONTINUAR · NIVEL 4": el texto de la 36 a la 52 y el número en la 54. La zona
        //    llega hasta el número, como en VOLUMEN.
        [TestCase(4, 54, true)]
        [TestCase(4, 55, false)]
        [TestCase(12, 55, true)]
        [TestCase(12, 56, false)]   // el borde del panel
        public void LaZonaDeContinuar_LlegaHastaElNumero(int level, int column, bool expected)
        {
            Assert.AreEqual(54, _layout.ContinueNumberColumn);
            Assert.AreEqual(expected, _layout.TryItemAt(MenuScreen.PlayChoice, 12, column, out _, level));
        }

        // 📖 Con dos cifras el número todavía entra en el interior del panel.
        [Test]
        public void ContinuarConDosCifras_EntraEnElPanel()
        {
            Assert.Less(_layout.ItemLastColumn(MenuScreen.PlayChoice, 0, 99), MenuLayout.PanelRight);
        }

        [Test]
        public void ElSiDelCartel_DiceAdondeVa()
        {
            Assert.AreEqual("SÍ, REINICIAR", MenuLayout.LabelOf(MenuScreen.ConfirmRestart, MenuItem.Yes));
            Assert.AreEqual("SÍ, IR AL MENÚ", MenuLayout.LabelOf(MenuScreen.ConfirmQuitToMenu, MenuItem.Yes));
        }

        [Test]
        public void LosTitulos_EntranEnElInteriorDelPanel()
        {
            foreach (MenuScreen screen in Screens)
            {
                string title = MenuLayout.TitleOf(screen);
                int column = _layout.CenteredColumn(title.Length);

                Assert.Greater(column, MenuLayout.PanelLeft, $"\"{title}\"");
                Assert.Less(column + title.Length - 1, MenuLayout.PanelRight, $"\"{title}\"");
            }
        }

        // ---------------- qué se ve detrás ----------------

        [TestCase(MenuScreen.Main, MenuScreen.None, false)]
        [TestCase(MenuScreen.Pause, MenuScreen.None, true)]
        [TestCase(MenuScreen.Options, MenuScreen.Main, false)]
        [TestCase(MenuScreen.Options, MenuScreen.Pause, true)]
        [TestCase(MenuScreen.ConfirmRestart, MenuScreen.None, true)]
        [TestCase(MenuScreen.ConfirmQuitToMenu, MenuScreen.None, true)]
        [TestCase(MenuScreen.PlayChoice, MenuScreen.None, false)]
        public void ShowsBoard(MenuScreen screen, MenuScreen origin, bool expected)
        {
            var menu = new StubMenuView(screen) { OptionsOrigin = origin };

            Assert.AreEqual(expected, MenuLayout.ShowsBoard(menu));
        }

        [Test]
        public void ShowsBoard_ConLaIntroCorta_SeVeLaPartidaHastaQueTermina()
        {
            var intro = new IntroTimeline(new MenuTimings { ShortIntro = 0.6f }, 42, 27);
            intro.StartShort(MenuScreen.Pause);
            var menu = new StubMenuView(MenuScreen.Main) { Intro = intro };

            Assert.IsTrue(MenuLayout.ShowsBoard(menu), "en el menú principal, pero la corta empieza con la partida detrás");

            intro.Skip();
            Assert.IsFalse(MenuLayout.ShowsBoard(menu));
        }

        // ---------------- animaciones del panel (tarea 15) ----------------
        // 📖 La pausa: bordes en las filas 7 y 19, línea del medio en la 13, columnas 26 a 56.

        [Test]
        public void PanelQuieto_EsElDeLasTablas()
        {
            PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Pause, MenuScreen.None, 1f, 1f);

            Assert.IsTrue(frame.IsVisible);
            Assert.AreEqual((7, 19, 26, 56), (frame.Top, frame.Bottom, frame.Left, frame.Right));
            Assert.AreEqual(MenuLayout.PauseTitle.Length, frame.TitleLength);
            Assert.IsTrue(frame.ShowContent);
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        public void PanelCerrado_NoSeVe(float openness)
        {
            Assert.IsFalse(_layout.PanelFrameAt(MenuScreen.Pause, MenuScreen.None, openness, 1f).IsVisible);
        }

        [Test]
        public void AlEmpezarAAbrir_EsUnaLineaDeDosCeldasEnElMedio()
        {
            PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Pause, MenuScreen.None, 0.01f, 1f);

            Assert.AreEqual((13, 13, 40, 42), (frame.Top, frame.Bottom, frame.Left, frame.Right));
            Assert.AreEqual(0, frame.TitleLength);
            Assert.IsFalse(frame.ShowContent);
        }

        [Test]
        public void AlTerminarLaLinea_OcupaTodoElAncho()
        {
            PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Pause, MenuScreen.None, 0.33f, 1f);

            Assert.AreEqual((13, 13, 26, 56), (frame.Top, frame.Bottom, frame.Left, frame.Right));
        }

        [Test]
        public void AMitadDeLaSeparacion_LosBordesVanPorLaMitad()
        {
            PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Pause, MenuScreen.None, 2f / 3f, 1f);

            Assert.AreEqual((10, 16, 26, 56), (frame.Top, frame.Bottom, frame.Left, frame.Right));
            Assert.IsFalse(frame.ShowContent, "el contenido aparece recién abierto del todo");
        }

        [Test]
        public void MientrasSeAbre_ElPanelNuncaSeAchica()
        {
            int lastHeight = 0;
            int lastWidth = 0;

            for (int step = 1; step < 100; step++)
            {
                PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Pause, MenuScreen.None, step / 100f, 1f);
                int height = frame.Bottom - frame.Top;
                int width = frame.Right - frame.Left;

                Assert.GreaterOrEqual(height, lastHeight, $"alto en {step} %");
                Assert.GreaterOrEqual(width, lastWidth, $"ancho en {step} %");
                Assert.AreEqual(0, frame.Left % 2, "el borde cae en columna par, como el marco");
                lastHeight = height;
                lastWidth = width;
            }
        }

        // 📖 De la pausa (7-19) a Opciones (8-17): el borde cambia de alto, se tipea
        //    "O P C I O N E S" (15 caracteres) y al final aparece el contenido.
        [Test]
        public void CambioDePantalla_AlEmpezarTieneElAltoDeLaAnterior()
        {
            PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Options, MenuScreen.Pause, 1f, 0f);

            Assert.AreEqual((7, 19), (frame.Top, frame.Bottom));
            Assert.AreEqual(0, frame.TitleLength);
            Assert.IsFalse(frame.ShowContent, "el contenido se borra");
        }

        [Test]
        public void CambioDePantalla_DespuesDelBordeSeTipeaElTitulo()
        {
            PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Options, MenuScreen.Pause, 1f, 2f / 3f);

            Assert.AreEqual((8, 17), (frame.Top, frame.Bottom), "ya tiene el alto nuevo");
            Assert.AreEqual(7, frame.TitleLength, "mitad del título");
            Assert.IsFalse(frame.ShowContent);
        }

        [Test]
        public void CambioDePantallaTerminado_EsElPanelCompleto()
        {
            PanelFrame frame = _layout.PanelFrameAt(MenuScreen.Options, MenuScreen.Pause, 1f, 1f);

            Assert.AreEqual((8, 17), (frame.Top, frame.Bottom));
            Assert.IsTrue(frame.ShowContent);
        }
    }
}
