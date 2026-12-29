using NUnit.Framework;
namespace Vibora.Core.Tests
{
    [TestFixture]
    public sealed class GameStateMachineTests
    {

        [Test]
        public void Ciclo_Completo_De_Transiciones()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            // From MainMenu to Playing
            var result1 = stateMachine.Confirm();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.GameStarted, result1);
            // From Playing to Paused
            var result2 = stateMachine.TogglePause();
            Assert.AreEqual(GameState.Paused, stateMachine.Current);
            Assert.AreEqual(StateChange.Paused, result2);
            // From Paused to Playing
            var result3 = stateMachine.TogglePause();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.Resumed, result3);
            // From Playing to GameOver
            var result4 = stateMachine.NotifyGameOver();
            Assert.AreEqual(GameState.GameOver, stateMachine.Current);
            Assert.AreEqual(StateChange.Ended, result4);
        }


        [Test]
        public void Confirm_Desde_MainMenu_Transiciona_A_Playing()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            var result = stateMachine.Confirm();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.GameStarted, result);
        }

        [Test]
        public void Confirm_Desde_Paused_Transiciona_A_Playing()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            stateMachine.Confirm(); // Transition to Playing
            stateMachine.TogglePause(); // Transition to Paused
            var result = stateMachine.Confirm();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.Resumed, result);
        }

        [Test]
        public void Confirm_Desde_GameOver_Transiciona_A_Playing()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            stateMachine.Confirm(); // Transition to Playing
            stateMachine.NotifyGameOver(); // Transition to GameOver
            var result = stateMachine.Confirm();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.GameStarted, result);
        }

        [Test]
        public void Confirm_Desde_Playing_No_Cambia_Estado()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            stateMachine.Confirm(); // Transition to Playing
            var result = stateMachine.Confirm();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void TogglePause_Desde_Playing_Transiciona_A_Paused()
        {
            var stateMachine = MachineIn(GameState.Playing);
            var result = stateMachine.TogglePause();
            Assert.AreEqual(GameState.Paused, stateMachine.Current);
            Assert.AreEqual(StateChange.Paused, result);
        }

        [Test]
        public void TogglePause_Desde_Paused_Transiciona_A_Playing()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            stateMachine.Confirm(); // Transition to Playing
            stateMachine.TogglePause(); // Transition to Paused
            var result = stateMachine.TogglePause();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.Resumed, result);
        }

        [Test]
        public void TogglePause_Desde_MainMenu_No_Cambia_Estado()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            var result = stateMachine.TogglePause();
            Assert.AreEqual(GameState.MainMenu, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void TogglePause_Desde_GameOver_No_Cambia_Estado()
        {
            var stateMachine = MachineIn(GameState.GameOver);
            var result = stateMachine.TogglePause();
            Assert.AreEqual(GameState.GameOver, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void NotifyGameOver_Desde_Playing_Transiciona_A_GameOver()
        {
            var stateMachine = MachineIn(GameState.Playing);
            var result = stateMachine.NotifyGameOver();
            Assert.AreEqual(GameState.GameOver, stateMachine.Current);
            Assert.AreEqual(StateChange.Ended, result);
        }

        [Test]
        public void NotifyGameOver_Desde_Paused_No_Cambia_Estado()
        {
            var stateMachine = MachineIn(GameState.Paused);
            var result = stateMachine.NotifyGameOver();
            Assert.AreEqual(GameState.Paused, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void NotifyGameOver_Desde_MainMenu_No_Cambia_Estado()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            var result = stateMachine.NotifyGameOver();
            Assert.AreEqual(GameState.MainMenu, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void NotifyGameOver_Desde_GameOver_No_Cambia_Estado()
        {
            var stateMachine = MachineIn(GameState.GameOver);
            stateMachine.NotifyGameOver(); // Transition to GameOver
            var result = stateMachine.NotifyGameOver();
            Assert.AreEqual(GameState.GameOver, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void NotifyGameOver_DosVeces_Desde_Playing_Transiciona_A_GameOver_Una_Vez()
        {
            var stateMachine = MachineIn(GameState.Playing);
            var result1 = stateMachine.NotifyGameOver();
            var result2 = stateMachine.NotifyGameOver();

            Assert.AreEqual(GameState.GameOver, stateMachine.Current);
            Assert.AreEqual(StateChange.Ended, result1);
            Assert.AreEqual(StateChange.None, result2);
        }

        [Test]
        public void Estado_Inicial_Es_MainMenu()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            Assert.AreEqual(GameState.MainMenu, stateMachine.Current);
        }

        // --- Métodos del menú ---

        [Test]
        public void StartGame_Desde_MainMenu_Transiciona_A_Playing()
        {
            var stateMachine = MachineIn(GameState.MainMenu);
            var result = stateMachine.StartGame();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.GameStarted, result);
        }

        [TestCase(GameState.Playing)]
        [TestCase(GameState.Paused)]
        [TestCase(GameState.GameOver)]
        public void StartGame_Fuera_De_MainMenu_No_Cambia_Estado(GameState state)
        {
            var stateMachine = MachineIn(state);
            var result = stateMachine.StartGame();
            Assert.AreEqual(state, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void Resume_Desde_Paused_Transiciona_A_Playing()
        {
            var stateMachine = MachineIn(GameState.Paused);
            var result = stateMachine.Resume();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.Resumed, result);
        }

        [TestCase(GameState.MainMenu)]
        [TestCase(GameState.Playing)]
        [TestCase(GameState.GameOver)]
        public void Resume_Fuera_De_Paused_No_Cambia_Estado(GameState state)
        {
            var stateMachine = MachineIn(state);
            var result = stateMachine.Resume();
            Assert.AreEqual(state, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void Restart_Desde_Paused_Empieza_Partida_Nueva_Sin_Pasar_Por_Ended()
        {
            var stateMachine = MachineIn(GameState.Paused);
            var result = stateMachine.Restart();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.GameStarted, result);
        }

        [TestCase(GameState.MainMenu)]
        [TestCase(GameState.Playing)]
        [TestCase(GameState.GameOver)]
        public void Restart_Fuera_De_Paused_No_Cambia_Estado(GameState state)
        {
            var stateMachine = MachineIn(state);
            var result = stateMachine.Restart();
            Assert.AreEqual(state, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [TestCase(GameState.Paused)]
        [TestCase(GameState.GameOver)]
        public void QuitToMainMenu_Desde_Paused_O_GameOver_Vuelve_Al_Menu(GameState state)
        {
            var stateMachine = MachineIn(state);
            var result = stateMachine.QuitToMainMenu();
            Assert.AreEqual(GameState.MainMenu, stateMachine.Current);
            Assert.AreEqual(StateChange.ReturnedToMenu, result);
        }

        [TestCase(GameState.MainMenu)]
        [TestCase(GameState.Playing)]
        public void QuitToMainMenu_Desde_MainMenu_O_Playing_No_Cambia_Estado(GameState state)
        {
            var stateMachine = MachineIn(state);
            var result = stateMachine.QuitToMainMenu();
            Assert.AreEqual(state, stateMachine.Current);
            Assert.AreEqual(StateChange.None, result);
        }

        [Test]
        public void Volver_Al_Menu_Y_Jugar_De_Nuevo_Funciona_Como_La_Primera_Vez()
        {
            var stateMachine = MachineIn(GameState.Paused);
            stateMachine.QuitToMainMenu();
            var result = stateMachine.StartGame();
            Assert.AreEqual(GameState.Playing, stateMachine.Current);
            Assert.AreEqual(StateChange.GameStarted, result);
            Assert.AreEqual(StateChange.Ended, stateMachine.NotifyGameOver());
        }

        // ---------------- niveles (spec de niveles, tarea 10) ----------------

        [Test]
        public void CompletarUnNivel_EsperaASeguirYSeguirArrancaOtroNivel()
        {
            var machine = MachineIn(GameState.Playing);

            Assert.AreEqual(StateChange.LevelCompleted, machine.NotifyLevelCompleted());
            Assert.AreEqual(GameState.LevelCompleted, machine.Current);

            Assert.AreEqual(StateChange.LevelStarted, machine.StartNextLevel(), "cambia de nivel, no reinicia el mismo");
            Assert.AreEqual(GameState.Playing, machine.Current);
        }

        [Test]
        public void CompletarElUltimo_EsperaAVolverAlMenu()
        {
            var machine = MachineIn(GameState.Playing);

            Assert.AreEqual(StateChange.CampaignCompleted, machine.NotifyCampaignCompleted());
            Assert.AreEqual(GameState.CampaignCompleted, machine.Current);
            Assert.AreEqual(StateChange.None, machine.StartNextLevel(), "después del último no hay siguiente");

            Assert.AreEqual(StateChange.ReturnedToMenu, machine.QuitToMainMenu());
            Assert.AreEqual(GameState.MainMenu, machine.Current);
        }

        [Test]
        public void DesdeElCartelDeNivel_SePuedeVolverAlMenu()
        {
            var machine = MachineIn(GameState.LevelCompleted);

            Assert.AreEqual(StateChange.ReturnedToMenu, machine.QuitToMainMenu());
            Assert.AreEqual(GameState.MainMenu, machine.Current);
        }

        [TestCase(GameState.MainMenu)]
        [TestCase(GameState.Paused)]
        [TestCase(GameState.GameOver)]
        [TestCase(GameState.LevelCompleted)]
        [TestCase(GameState.CampaignCompleted)]
        public void CompletarFueraDeLaPartida_NoHaceNada(GameState state)
        {
            var machine = MachineIn(state);

            Assert.AreEqual(StateChange.None, machine.NotifyLevelCompleted());
            Assert.AreEqual(StateChange.None, machine.NotifyCampaignCompleted());
            Assert.AreEqual(state, machine.Current);
        }

        [TestCase(GameState.MainMenu)]
        [TestCase(GameState.Playing)]
        [TestCase(GameState.Paused)]
        [TestCase(GameState.GameOver)]
        public void SeguirSinNivelCompletado_NoHaceNada(GameState state)
        {
            var machine = MachineIn(state);

            Assert.AreEqual(StateChange.None, machine.StartNextLevel());
            Assert.AreEqual(state, machine.Current);
        }

        // 📖 En los carteles no hay pausa, ni reinicio, ni Confirm: cada tecla tiene su método.
        [TestCase(GameState.LevelCompleted)]
        [TestCase(GameState.CampaignCompleted)]
        public void EnLosCartelesDeNivel_LoDeAntesNoAplica(GameState state)
        {
            var machine = MachineIn(state);

            Assert.AreEqual(StateChange.None, machine.TogglePause());
            Assert.AreEqual(StateChange.None, machine.Confirm());
            Assert.AreEqual(StateChange.None, machine.StartGame());
            Assert.AreEqual(StateChange.None, machine.Restart());
            Assert.AreEqual(StateChange.None, machine.Resume());
            Assert.AreEqual(StateChange.None, machine.NotifyGameOver());
            Assert.AreEqual(state, machine.Current);
        }

        private static GameStateMachine MachineIn(GameState state)
        {
            var machine = new GameStateMachine();

            switch (state)
            {
                case GameState.Playing:
                    machine.Confirm();
                    break;
                case GameState.Paused:
                    machine.Confirm();
                    machine.TogglePause();
                    break;
                case GameState.GameOver:
                    machine.Confirm();
                    machine.NotifyGameOver();
                    break;
                case GameState.LevelCompleted:
                    machine.Confirm();
                    machine.NotifyLevelCompleted();
                    break;
                case GameState.CampaignCompleted:
                    machine.Confirm();
                    machine.NotifyCampaignCompleted();
                    break;
            }

            return machine;
        }
    }
}
