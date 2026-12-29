using System;
using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Core.Tests
{
    [TestFixture]
    public sealed class MenuFlowTests
    {
        /// <summary>Repositorio en memoria que cuenta cuántas veces guardó.</summary>
        private sealed class MemorySettingsRepository : ISettingsRepository
        {
            public int SaveCount { get; private set; }

            public bool TryLoad(out GameSettings settings)
            {
                settings = default;
                return false;
            }

            public void Save(GameSettings settings) => SaveCount++;
        }

        private MemorySettingsRepository _repository = null!;
        private MenuFlow _flow = null!;

        [SetUp]
        public void SetUp() => _flow = FlowWithVolume(7);

        private MenuFlow FlowWithVolume(int level)
        {
            _repository = new MemorySettingsRepository();
            return new MenuFlow(new SfxVolume(_repository, level));
        }

        /// <summary>Deja el menú en la pantalla pedida, llegando como llegaría un jugador.</summary>
        private void GoTo(MenuScreen screen)
        {
            switch (screen)
            {
                case MenuScreen.Main:
                    _flow.OpenMain();
                    break;
                case MenuScreen.Pause:
                    _flow.OpenPause();
                    break;
                case MenuScreen.Options:
                    _flow.OpenMain();
                    _flow.SelectAt(1);
                    _flow.Submit();
                    break;
                case MenuScreen.ConfirmRestart:
                    _flow.OpenPause();
                    _flow.SelectAt(1);
                    _flow.Submit();
                    break;
                case MenuScreen.ConfirmQuitToMenu:
                    _flow.OpenPause();
                    _flow.SelectAt(3);
                    _flow.Submit();
                    break;
            }

            Assert.AreEqual(screen, _flow.Screen, "el helper no llegó a la pantalla pedida");
        }

        // ---------------- abrir y cerrar ----------------

        [Test]
        public void AlCrearse_NoHayMenuAbierto()
        {
            Assert.AreEqual(MenuScreen.None, _flow.Screen);
            Assert.IsFalse(_flow.IsOpen);
            Assert.AreEqual(0, _flow.ItemCount);
        }

        [Test]
        public void ElMenuPrincipal_ArrancaConJugar()
        {
            _flow.OpenMain();

            Assert.AreEqual(MenuScreen.Main, _flow.Screen);
            Assert.AreEqual(MenuItem.Play, _flow.SelectedItem);
        }

        [Test]
        public void LaPausa_ArrancaConContinuar()
        {
            _flow.OpenPause();

            Assert.AreEqual(MenuScreen.Pause, _flow.Screen);
            Assert.AreEqual(MenuItem.Continue, _flow.SelectedItem);
        }

        [Test]
        public void AbrirDeNuevo_VuelveAlPrimerItem()
        {
            _flow.OpenPause();
            _flow.Navigate(Direction.Down);

            _flow.OpenPause();

            Assert.AreEqual(MenuItem.Continue, _flow.SelectedItem);
        }

        [Test]
        public void ConElMenuCerrado_NadaHaceNada()
        {
            _flow.OpenMain();
            _flow.Close();

            Assert.AreEqual(MenuCommand.None, _flow.Navigate(Direction.Down));
            Assert.AreEqual(MenuCommand.None, _flow.Navigate(Direction.Right));
            Assert.AreEqual(MenuCommand.None, _flow.SelectAt(0));
            Assert.AreEqual(MenuCommand.None, _flow.Submit());
            Assert.AreEqual(MenuCommand.None, _flow.Cancel());
            Assert.AreEqual(7, _flow.Volume.Level);
        }

        [Test]
        public void SinVolumen_Lanza()
        {
            Assert.Throws<ArgumentNullException>(() => new MenuFlow(null!));
        }

        // ---------------- ítems de cada pantalla ----------------

        [TestCase(MenuScreen.Main, new[] { MenuItem.Play, MenuItem.Options, MenuItem.Quit })]
        [TestCase(MenuScreen.Pause, new[] { MenuItem.Continue, MenuItem.Restart, MenuItem.Options, MenuItem.QuitToMenu })]
        [TestCase(MenuScreen.Options, new[] { MenuItem.Volume, MenuItem.Back })]
        [TestCase(MenuScreen.ConfirmRestart, new[] { MenuItem.No, MenuItem.Yes })]
        [TestCase(MenuScreen.ConfirmQuitToMenu, new[] { MenuItem.No, MenuItem.Yes })]
        public void CadaPantalla_TieneSusItemsEnOrden(MenuScreen screen, MenuItem[] expected)
        {
            Assert.AreEqual(expected.Length, MenuFlow.ItemCountOf(screen));

            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], MenuFlow.ItemAt(screen, i), $"ítem {i}");
        }

        // ---------------- arriba y abajo (regla 6) ----------------

        [TestCase(MenuScreen.Main)]
        [TestCase(MenuScreen.Pause)]
        [TestCase(MenuScreen.Options)]
        [TestCase(MenuScreen.ConfirmRestart)]
        [TestCase(MenuScreen.ConfirmQuitToMenu)]
        public void AbajoDesdeElUltimo_VuelveAlPrimero(MenuScreen screen)
        {
            GoTo(screen);
            int last = _flow.ItemCount - 1;
            _flow.SelectAt(last);

            Assert.AreEqual(MenuCommand.SelectionChanged, _flow.Navigate(Direction.Down));
            Assert.AreEqual(0, _flow.Selected);
            Assert.AreEqual(screen, _flow.Screen);
        }

        [TestCase(MenuScreen.Main)]
        [TestCase(MenuScreen.Pause)]
        [TestCase(MenuScreen.Options)]
        [TestCase(MenuScreen.ConfirmRestart)]
        [TestCase(MenuScreen.ConfirmQuitToMenu)]
        public void ArribaDesdeElPrimero_VaAlUltimo(MenuScreen screen)
        {
            GoTo(screen);

            Assert.AreEqual(MenuCommand.SelectionChanged, _flow.Navigate(Direction.Up));
            Assert.AreEqual(_flow.ItemCount - 1, _flow.Selected);
        }

        [Test]
        public void AbajoMueveDeAUnItem()
        {
            _flow.OpenPause();

            _flow.Navigate(Direction.Down);
            Assert.AreEqual(MenuItem.Restart, _flow.SelectedItem);

            _flow.Navigate(Direction.Down);
            Assert.AreEqual(MenuItem.Options, _flow.SelectedItem);
        }

        // Criterio 5.
        [Test]
        public void MenuPrincipal_ArribaConJugar_EligeSalir()
        {
            _flow.OpenMain();

            _flow.Navigate(Direction.Up);

            Assert.AreEqual(MenuItem.Quit, _flow.SelectedItem);
        }

        [TestCase(MenuScreen.Main, Direction.Left)]
        [TestCase(MenuScreen.Main, Direction.Right)]
        [TestCase(MenuScreen.Pause, Direction.Left)]
        [TestCase(MenuScreen.Pause, Direction.Right)]
        public void IzquierdaYDerecha_NoHacenNadaEnMenusVerticales(MenuScreen screen, Direction direction)
        {
            GoTo(screen);

            Assert.AreEqual(MenuCommand.None, _flow.Navigate(direction));
            Assert.AreEqual(0, _flow.Selected);
        }

        // ---------------- mouse: SelectAt ----------------

        [TestCase(-1)]
        [TestCase(3)]
        [TestCase(99)]
        public void SelectAt_FueraDeRango_NoHaceNada(int index)
        {
            _flow.OpenMain();

            Assert.AreEqual(MenuCommand.None, _flow.SelectAt(index));
            Assert.AreEqual(0, _flow.Selected);
        }

        [Test]
        public void SelectAt_ElMismoItem_NoAvisaNada()
        {
            _flow.OpenMain();

            Assert.AreEqual(MenuCommand.None, _flow.SelectAt(0));
        }

        [Test]
        public void SelectAt_OtroItem_LoElige()
        {
            _flow.OpenMain();

            Assert.AreEqual(MenuCommand.SelectionChanged, _flow.SelectAt(2));
            Assert.AreEqual(MenuItem.Quit, _flow.SelectedItem);
        }

        // ---------------- Submit: la tabla ----------------

        [TestCase(MenuScreen.Main, 0, MenuCommand.StartGame, MenuScreen.Main)]
        [TestCase(MenuScreen.Main, 1, MenuCommand.OpenedOptions, MenuScreen.Options)]
        [TestCase(MenuScreen.Main, 2, MenuCommand.Quit, MenuScreen.Main)]
        [TestCase(MenuScreen.Pause, 0, MenuCommand.Resume, MenuScreen.Pause)]
        [TestCase(MenuScreen.Pause, 1, MenuCommand.OpenedConfirm, MenuScreen.ConfirmRestart)]
        [TestCase(MenuScreen.Pause, 2, MenuCommand.OpenedOptions, MenuScreen.Options)]
        [TestCase(MenuScreen.Pause, 3, MenuCommand.OpenedConfirm, MenuScreen.ConfirmQuitToMenu)]
        [TestCase(MenuScreen.Options, 0, MenuCommand.None, MenuScreen.Options)]
        [TestCase(MenuScreen.Options, 1, MenuCommand.WentBack, MenuScreen.Main)]
        [TestCase(MenuScreen.ConfirmRestart, 0, MenuCommand.WentBack, MenuScreen.Pause)]
        [TestCase(MenuScreen.ConfirmRestart, 1, MenuCommand.Restart, MenuScreen.ConfirmRestart)]
        [TestCase(MenuScreen.ConfirmQuitToMenu, 0, MenuCommand.WentBack, MenuScreen.Pause)]
        [TestCase(MenuScreen.ConfirmQuitToMenu, 1, MenuCommand.QuitToMainMenu, MenuScreen.ConfirmQuitToMenu)]
        public void Submit(MenuScreen screen, int item, MenuCommand expected, MenuScreen screenAfter)
        {
            GoTo(screen);
            _flow.SelectAt(item);

            Assert.AreEqual(expected, _flow.Submit());
            Assert.AreEqual(screenAfter, _flow.Screen);
        }

        // 📖 Las acciones de partida no cierran el menú: lo cierra quien aplica el cambio de
        //    estado (GameBootstrap.Apply), igual que hoy frena o suelta el metrónomo.
        [Test]
        public void LasAccionesDePartida_NoCierranElMenuSolas()
        {
            _flow.OpenMain();

            _flow.Submit();

            Assert.IsTrue(_flow.IsOpen);
        }

        // Criterio 4.
        [Test]
        public void MenuPrincipal_AbajoDosVecesYEnter_Sale()
        {
            _flow.OpenMain();

            _flow.Navigate(Direction.Down);
            _flow.Navigate(Direction.Down);

            Assert.AreEqual(MenuCommand.Quit, _flow.Submit());
        }

        // ---------------- Cancel (Escape): la tabla de la regla 12 ----------------

        [TestCase(MenuScreen.Pause, MenuCommand.Resume, MenuScreen.Pause)]
        [TestCase(MenuScreen.Options, MenuCommand.WentBack, MenuScreen.Main)]
        [TestCase(MenuScreen.ConfirmRestart, MenuCommand.WentBack, MenuScreen.Pause)]
        [TestCase(MenuScreen.ConfirmQuitToMenu, MenuCommand.WentBack, MenuScreen.Pause)]
        public void Cancel(MenuScreen screen, MenuCommand expected, MenuScreen screenAfter)
        {
            GoTo(screen);

            Assert.AreEqual(expected, _flow.Cancel());
            Assert.AreEqual(screenAfter, _flow.Screen);
        }

        // Criterio 6.
        [Test]
        public void MenuPrincipal_Escape_EligeSalirPeroNoSale()
        {
            _flow.OpenMain();

            Assert.AreEqual(MenuCommand.SelectionChanged, _flow.Cancel());
            Assert.AreEqual(MenuItem.Quit, _flow.SelectedItem);

            // Un segundo Escape ya no tiene a dónde mover el cursor, y tampoco sale.
            Assert.AreEqual(MenuCommand.None, _flow.Cancel());
            Assert.AreEqual(MenuScreen.Main, _flow.Screen);
        }

        // ---------------- Opciones vuelve a su origen (regla 5) ----------------

        [Test]
        public void Opciones_AbreConVolumenElegido()
        {
            GoTo(MenuScreen.Options);

            Assert.AreEqual(MenuItem.Volume, _flow.SelectedItem);
        }

        [Test]
        public void OpcionesDesdeElMenu_VolverRegresaAlMenuConElCursorEnOpciones()
        {
            _flow.OpenMain();
            _flow.SelectAt(1);
            _flow.Submit();
            Assert.AreEqual(MenuScreen.Main, _flow.OptionsOrigin);

            _flow.SelectAt(1);
            _flow.Submit();

            Assert.AreEqual(MenuScreen.Main, _flow.Screen);
            Assert.AreEqual(MenuItem.Options, _flow.SelectedItem);
        }

        [Test]
        public void OpcionesDesdeLaPausa_EscapeRegresaALaPausaConElCursorEnOpciones()
        {
            _flow.OpenPause();
            _flow.SelectAt(2);
            _flow.Submit();
            Assert.AreEqual(MenuScreen.Pause, _flow.OptionsOrigin);

            _flow.Cancel();

            Assert.AreEqual(MenuScreen.Pause, _flow.Screen);
            Assert.AreEqual(MenuItem.Options, _flow.SelectedItem);
        }

        // ---------------- cartel de abandonar (reglas 9 y 10) ----------------

        [TestCase(MenuScreen.ConfirmRestart)]
        [TestCase(MenuScreen.ConfirmQuitToMenu)]
        public void ElCartel_AbreConNoElegido(MenuScreen screen)
        {
            GoTo(screen);

            Assert.AreEqual(MenuItem.No, _flow.SelectedItem);
        }

        // Criterio 11.
        [TestCase(1, MenuItem.Restart)]
        [TestCase(3, MenuItem.QuitToMenu)]
        public void ElCartel_EnterSinMoverse_VuelveALaPausaEnElItemQueLoAbrio(int pauseItem, MenuItem opener)
        {
            _flow.OpenPause();
            _flow.SelectAt(pauseItem);
            _flow.Submit();

            Assert.AreEqual(MenuCommand.WentBack, _flow.Submit());
            Assert.AreEqual(MenuScreen.Pause, _flow.Screen);
            Assert.AreEqual(opener, _flow.SelectedItem);
        }

        [Test]
        public void ElCartel_EscapeVuelveAlItemQueLoAbrio()
        {
            GoTo(MenuScreen.ConfirmQuitToMenu);

            _flow.Cancel();

            Assert.AreEqual(MenuItem.QuitToMenu, _flow.SelectedItem);
        }

        [TestCase(Direction.Left)]
        [TestCase(Direction.Right)]
        [TestCase(Direction.Up)]
        [TestCase(Direction.Down)]
        public void ElCartel_CualquierFlechaAlternaEntreNoYSi(Direction direction)
        {
            GoTo(MenuScreen.ConfirmRestart);

            Assert.AreEqual(MenuCommand.SelectionChanged, _flow.Navigate(direction));
            Assert.AreEqual(MenuItem.Yes, _flow.SelectedItem);

            _flow.Navigate(direction);
            Assert.AreEqual(MenuItem.No, _flow.SelectedItem);
        }

        [Test]
        public void ElCartel_SpamDeEnter_NuncaAbandona()
        {
            _flow.OpenPause();
            _flow.SelectAt(1);

            // Enter, Enter, Enter, Enter: abre el cartel, vuelve, abre, vuelve.
            Assert.AreEqual(MenuCommand.OpenedConfirm, _flow.Submit());
            Assert.AreEqual(MenuCommand.WentBack, _flow.Submit());
            Assert.AreEqual(MenuCommand.OpenedConfirm, _flow.Submit());
            Assert.AreEqual(MenuCommand.WentBack, _flow.Submit());
        }

        // ---------------- volumen (regla 7, criterio 14) ----------------

        [Test]
        public void Volumen_DerechaSubeUnNivelYGuarda()
        {
            GoTo(MenuScreen.Options);

            Assert.AreEqual(MenuCommand.VolumeChanged, _flow.Navigate(Direction.Right));
            Assert.AreEqual(8, _flow.Volume.Level);
            Assert.AreEqual(1, _repository.SaveCount);
        }

        [Test]
        public void Volumen_IzquierdaBajaUnNivel()
        {
            GoTo(MenuScreen.Options);

            Assert.AreEqual(MenuCommand.VolumeChanged, _flow.Navigate(Direction.Left));
            Assert.AreEqual(6, _flow.Volume.Level);
        }

        [TestCase(10, Direction.Right)]
        [TestCase(0, Direction.Left)]
        public void Volumen_EnElTope_NoCambiaNiGuardaNiDaLaVuelta(int level, Direction direction)
        {
            _flow = FlowWithVolume(level);
            GoTo(MenuScreen.Options);

            Assert.AreEqual(MenuCommand.VolumeAtLimit, _flow.Navigate(direction));
            Assert.AreEqual(level, _flow.Volume.Level);
            Assert.AreEqual(0, _repository.SaveCount);
        }

        [TestCase(Direction.Left)]
        [TestCase(Direction.Right)]
        public void ConVolverElegido_IzquierdaYDerechaNoTocanElVolumen(Direction direction)
        {
            GoTo(MenuScreen.Options);
            _flow.SelectAt(1);

            Assert.AreEqual(MenuCommand.None, _flow.Navigate(direction));
            Assert.AreEqual(7, _flow.Volume.Level);
        }

        [Test]
        public void Volumen_ArribaYAbajoMuevenElCursorSinTocarElNivel()
        {
            GoTo(MenuScreen.Options);

            _flow.Navigate(Direction.Down);

            Assert.AreEqual(MenuItem.Back, _flow.SelectedItem);
            Assert.AreEqual(7, _flow.Volume.Level);
        }

        // ---------------- click en la barra de volumen ----------------

        [Test]
        public void SetVolume_PoneElNivelExactoYGuarda()
        {
            GoTo(MenuScreen.Options);

            Assert.AreEqual(MenuCommand.VolumeChanged, _flow.SetVolume(3));
            Assert.AreEqual(3, _flow.Volume.Level);
            Assert.AreEqual(1, _repository.SaveCount);
        }

        [Test]
        public void SetVolume_ElMismoNivel_NoHaceNadaNiGuarda()
        {
            GoTo(MenuScreen.Options);

            Assert.AreEqual(MenuCommand.None, _flow.SetVolume(7));
            Assert.AreEqual(0, _repository.SaveCount);
        }

        [Test]
        public void SetVolume_FueraDeRango_SeRecorta()
        {
            GoTo(MenuScreen.Options);

            _flow.SetVolume(50);

            Assert.AreEqual(SfxVolume.MaxLevel, _flow.Volume.Level);
        }

        [Test]
        public void SetVolume_ConVolverElegido_NoTocaElNivel()
        {
            GoTo(MenuScreen.Options);
            _flow.SelectAt(1);

            Assert.AreEqual(MenuCommand.None, _flow.SetVolume(2));
            Assert.AreEqual(7, _flow.Volume.Level);
        }

        [TestCase(MenuScreen.Main)]
        [TestCase(MenuScreen.Pause)]
        [TestCase(MenuScreen.ConfirmRestart)]
        public void SetVolume_FueraDeOpciones_NoTocaElNivel(MenuScreen screen)
        {
            GoTo(screen);

            Assert.AreEqual(MenuCommand.None, _flow.SetVolume(2));
            Assert.AreEqual(7, _flow.Volume.Level);
        }

        // ---------------- CanSubmit ----------------

        [TestCase(MenuScreen.Main, 0)]
        [TestCase(MenuScreen.Main, 2)]
        [TestCase(MenuScreen.Pause, 3)]
        [TestCase(MenuScreen.Options, 1)]           // VOLVER
        [TestCase(MenuScreen.ConfirmRestart, 0)]    // NO
        public void CanSubmit_ConUnItemQueHaceAlgo_EsTrue(MenuScreen screen, int index)
        {
            GoTo(screen);
            _flow.SelectAt(index);

            Assert.IsTrue(_flow.CanSubmit);
        }

        [Test]
        public void CanSubmit_ConVolumenElegido_EsFalse()
        {
            GoTo(MenuScreen.Options);

            Assert.IsFalse(_flow.CanSubmit);
            Assert.AreEqual(MenuCommand.None, _flow.Submit(), "coincide con lo que hace Submit");
        }

        [Test]
        public void CanSubmit_ConElMenuCerrado_EsFalse()
        {
            Assert.IsFalse(_flow.CanSubmit);
        }

        // ---------------- carteles de nivel (spec de niveles, tarea 12) ----------------

        [Test]
        public void CartelDeNivel_AbreConSeguirElegido()
        {
            _flow.OpenLevelComplete();

            Assert.AreEqual(MenuScreen.LevelComplete, _flow.Screen);
            Assert.AreEqual(MenuItem.NextLevel, _flow.SelectedItem);
            Assert.AreEqual(2, _flow.ItemCount);
        }

        [Test]
        public void CartelDeNivel_SeguirPideElNivelSiguiente()
        {
            _flow.OpenLevelComplete();

            Assert.AreEqual(MenuCommand.NextLevel, _flow.Submit());
            Assert.AreEqual(MenuScreen.LevelComplete, _flow.Screen, "el menú lo cierra quien aplica el comando");
        }

        // 📖 El progreso ya se guardó al ganar: volver al menú no tiene nada que perder.
        [Test]
        public void CartelDeNivel_VolverAlMenuNoPreguntaNada()
        {
            _flow.OpenLevelComplete();
            _flow.Navigate(Direction.Down);

            Assert.AreEqual(MenuItem.QuitToMenu, _flow.SelectedItem);
            Assert.AreEqual(MenuCommand.QuitToMainMenu, _flow.Submit());
            Assert.AreEqual(MenuScreen.LevelComplete, _flow.Screen, "no abre el cartel de abandonar");
        }

        [Test]
        public void CartelDeNivel_EscapeVaAlMenu()
        {
            _flow.OpenLevelComplete();

            Assert.AreEqual(MenuCommand.QuitToMainMenu, _flow.Cancel());
        }

        [Test]
        public void CartelDeNivel_LasFlechasDanLaVuelta()
        {
            _flow.OpenLevelComplete();

            Assert.AreEqual(MenuCommand.SelectionChanged, _flow.Navigate(Direction.Up));
            Assert.AreEqual(MenuItem.QuitToMenu, _flow.SelectedItem);
        }

        [Test]
        public void CartelDeNivel_IzquierdaYDerechaNoHacenNada()
        {
            _flow.OpenLevelComplete();

            Assert.AreEqual(MenuCommand.None, _flow.Navigate(Direction.Right));
            Assert.AreEqual(MenuItem.NextLevel, _flow.SelectedItem);
        }

        [Test]
        public void CartelDelFinal_SoloTieneVolverAlMenu()
        {
            _flow.OpenCampaignComplete();

            Assert.AreEqual(MenuScreen.CampaignComplete, _flow.Screen);
            Assert.AreEqual(1, _flow.ItemCount);
            Assert.AreEqual(MenuItem.QuitToMenu, _flow.SelectedItem);
            Assert.AreEqual(MenuCommand.QuitToMainMenu, _flow.Submit());
        }

        // 📖 Con un solo ítem, una flecha no mueve nada y no tiene que sonar.
        [Test]
        public void CartelDelFinal_LasFlechasNoHacenNada()
        {
            _flow.OpenCampaignComplete();

            Assert.AreEqual(MenuCommand.None, _flow.Navigate(Direction.Down));
            Assert.AreEqual(MenuCommand.None, _flow.Navigate(Direction.Up));
            Assert.AreEqual(0, _flow.Selected);
        }

        [Test]
        public void CartelDelFinal_EscapeVaAlMenu()
        {
            _flow.OpenCampaignComplete();

            Assert.AreEqual(MenuCommand.QuitToMainMenu, _flow.Cancel());
        }

        // 📖 VOLVER AL MENÚ de la pausa sigue preguntando: ahí sí se pierde la partida.
        [Test]
        public void VolverAlMenuDeLaPausa_SigueAbriendoElCartel()
        {
            _flow.OpenPause();
            _flow.SelectAt(3);

            Assert.AreEqual(MenuCommand.OpenedConfirm, _flow.Submit());
            Assert.AreEqual(MenuScreen.ConfirmQuitToMenu, _flow.Screen);
        }

        [TestCase(MenuScreen.LevelComplete, true)]
        [TestCase(MenuScreen.CampaignComplete, true)]
        [TestCase(MenuScreen.Pause, false)]
        [TestCase(MenuScreen.Main, false)]
        [TestCase(MenuScreen.None, false)]
        public void IsLevelEnd_SoloLosCartelesDeNivel(MenuScreen screen, bool expected)
        {
            Assert.AreEqual(expected, MenuFlow.IsLevelEnd(screen));
        }

        // ---------------- JUGAR con progreso (spec de niveles, tarea 14) ----------------

        /// <summary>Progreso guardado en memoria: nunca escribe a disco.</summary>
        private sealed class MemoryProgressRepository : IProgressRepository
        {
            private readonly LevelProgress _stored;

            public MemoryProgressRepository(int highest, bool completed = false) => _stored = new LevelProgress(highest, completed);

            public int SaveCount { get; private set; }

            public bool TryLoad(out LevelProgress progress)
            {
                progress = _stored;
                return true;
            }

            public void Save(LevelProgress progress) => SaveCount++;
        }

        /// <summary>Una campaña de 8 niveles con el más lejano en <paramref name="highest"/> (desde 0).</summary>
        private static LevelProgression Campaign(int highest, bool completed = false)
            => Campaign(new MemoryProgressRepository(highest, completed));

        private static LevelProgression Campaign(MemoryProgressRepository repository)
        {
            var levels = new System.Collections.Generic.List<LevelDefinition>(8);
            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(LevelMapParser.TryParse("@.......", out LevelMap? map, new System.Collections.Generic.List<string>()));
                levels.Add(new LevelDefinition($"N{i + 1}", map!, Direction.Right, 1, 1, new SpeedCurve(8f, 0f, 8f)));
            }

            return new LevelProgression(levels, repository);
        }

        private MenuFlow FlowWithProgress(int highest, bool completed = false)
        {
            var flow = new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7), Campaign(highest, completed));
            flow.OpenMain();
            return flow;
        }

        [TestCase(MenuScreen.PlayChoice, new[] { MenuItem.ContinueLevel, MenuItem.FromFirstLevel })]
        [TestCase(MenuScreen.LevelComplete, new[] { MenuItem.NextLevel, MenuItem.QuitToMenu })]
        public void LasPantallasDeNivel_TienenSusItemsEnOrden(MenuScreen screen, MenuItem[] expected)
        {
            CadaPantalla_TieneSusItemsEnOrden(screen, expected);
        }

        // 📖 Criterio 18, primera mitad: con highest 0 no hay nada que elegir.
        [Test]
        public void JugarSinProgreso_ArrancaDirecto()
        {
            MenuFlow flow = FlowWithProgress(highest: 0);

            Assert.AreEqual(0, flow.ContinueLevel);
            Assert.AreEqual(MenuCommand.StartGame, flow.Submit());
            Assert.AreEqual(MenuScreen.Main, flow.Screen, "no abre ninguna pantalla");
        }

        [Test]
        public void JugarSinProgresion_ArrancaDirecto()
        {
            _flow.OpenMain();

            Assert.AreEqual(0, _flow.ContinueLevel);
            Assert.AreEqual(MenuCommand.StartGame, _flow.Submit());
        }

        // 📖 Criterio 18: con highest 3, JUGAR pregunta, con CONTINUAR · NIVEL 4 elegido.
        [Test]
        public void JugarConProgreso_AbreLaPantallaConContinuarElegido()
        {
            MenuFlow flow = FlowWithProgress(highest: 3);

            Assert.AreEqual(MenuCommand.OpenedPlayChoice, flow.Submit());
            Assert.AreEqual(MenuScreen.PlayChoice, flow.Screen);
            Assert.AreEqual(MenuItem.ContinueLevel, flow.SelectedItem);
            Assert.AreEqual(4, flow.ContinueLevel, "CONTINUAR · NIVEL 4");
        }

        [Test]
        public void Continuar_ArrancaElMasLejano()
        {
            MenuFlow flow = FlowWithProgress(highest: 3);
            flow.Submit();

            Assert.AreEqual(MenuCommand.StartGame, flow.Submit());
        }

        [Test]
        public void DesdeElNivel1_PideEmpezarDelPrimero()
        {
            MenuFlow flow = FlowWithProgress(highest: 3);
            flow.Submit();
            flow.Navigate(Direction.Down);

            Assert.AreEqual(MenuItem.FromFirstLevel, flow.SelectedItem);
            Assert.AreEqual(MenuCommand.StartFromFirstLevel, flow.Submit());
        }

        // 📖 Criterio 18, segunda mitad: Escape vuelve con JUGAR elegido.
        [Test]
        public void EscapeEnLaPantallaDeJugar_VuelveConJugarElegido()
        {
            MenuFlow flow = FlowWithProgress(highest: 3);
            flow.Submit();
            flow.Navigate(Direction.Down);

            Assert.AreEqual(MenuCommand.WentBack, flow.Cancel());
            Assert.AreEqual(MenuScreen.Main, flow.Screen);
            Assert.AreEqual(MenuItem.Play, flow.SelectedItem);
        }

        [Test]
        public void LasFlechasEnLaPantallaDeJugar_DanLaVuelta()
        {
            MenuFlow flow = FlowWithProgress(highest: 3);
            flow.Submit();

            Assert.AreEqual(MenuCommand.SelectionChanged, flow.Navigate(Direction.Up));
            Assert.AreEqual(MenuItem.FromFirstLevel, flow.SelectedItem);
            Assert.AreEqual(MenuCommand.None, flow.Navigate(Direction.Right), "izquierda y derecha no hacen nada");
        }

        // 📖 Con la campaña completa, el más lejano es el último: CONTINUAR · NIVEL 8.
        [Test]
        public void ConLaCampanaCompleta_ContinuarEsElUltimo()
        {
            MenuFlow flow = FlowWithProgress(highest: 7, completed: true);

            Assert.AreEqual(MenuCommand.OpenedPlayChoice, flow.Submit());
            Assert.AreEqual(8, flow.ContinueLevel);
        }

        // 📖 Criterio 19: DESDE EL NIVEL 1 no borra nada. Completar el 1 deja highest en 3 y no escribe.
        [Test]
        public void DesdeElNivel1_CompletarElPrimero_NoBajaElProgreso()
        {
            var repository = new MemoryProgressRepository(highest: 3);
            LevelProgression progression = Campaign(repository);
            var flow = new MenuFlow(new SfxVolume(new MemorySettingsRepository(), 7), progression);
            flow.OpenMain();
            flow.Submit();
            flow.Navigate(Direction.Down);
            Assert.AreEqual(MenuCommand.StartFromFirstLevel, flow.Submit());

            // Lo que hace el bootstrap con StartFromFirstLevel.
            progression.Select(0);
            LevelAdvance advance = progression.CompleteCurrent();

            Assert.AreEqual(3, progression.Highest);
            Assert.AreEqual(0, repository.SaveCount);
            Assert.AreEqual(1, advance.NextLevel, "sigue con el 2");
            Assert.AreEqual(4, flow.ContinueLevel, "CONTINUAR sigue ofreciendo el 4");
        }
    }
}
