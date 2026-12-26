
namespace Vibora.Core
{
    public sealed class GameStateMachine
    {
        public GameState Current { get; private set; } = GameState.MainMenu;

        public StateChange Confirm()
        {
            switch (Current)
            {
                case GameState.MainMenu:
                    Current = GameState.Playing;
                    return StateChange.GameStarted;
                case GameState.Paused:
                    Current = GameState.Playing;
                    return StateChange.Resumed;
                case GameState.GameOver:
                    Current = GameState.Playing;
                    return StateChange.GameStarted;
                default:
                    return StateChange.None;
            }
        }

        public StateChange TogglePause()
        {
            switch (Current)
            {
                case GameState.Playing:
                    Current = GameState.Paused;
                    return StateChange.Paused;
                case GameState.Paused:
                    Current = GameState.Playing;
                    return StateChange.Resumed;
                default:
                    return StateChange.None;
            }
        }   
            

        public StateChange NotifyGameOver()
        {
            switch (Current)
            {
                case GameState.Playing:
                    Current = GameState.GameOver;
                    return StateChange.Ended;
                default:
                    return StateChange.None;
            }
        }

        // Los métodos de abajo los usa el menú: cada ítem dice qué quiere hacer, en vez de pasar
        // por Confirm(), que solo sabe "Enter en este estado".

        public StateChange StartGame()
        {
            switch (Current)
            {
                case GameState.MainMenu:
                    Current = GameState.Playing;
                    return StateChange.GameStarted;
                default:
                    return StateChange.None;
            }
        }

        public StateChange Resume()
        {
            switch (Current)
            {
                case GameState.Paused:
                    Current = GameState.Playing;
                    return StateChange.Resumed;
                default:
                    return StateChange.None;
            }
        }

        // 📖 Abandonar no es terminar: devuelve GameStarted y nunca Ended. Como el récord solo se
        //    guarda en el camino de Ended, abandonar no puede guardarlo aunque alguien se olvide.
        public StateChange Restart()
        {
            switch (Current)
            {
                case GameState.Paused:
                    Current = GameState.Playing;
                    return StateChange.GameStarted;
                default:
                    return StateChange.None;
            }
        }

        // Desde la pausa es abandonar; desde el fin de partida el récord ya se guardó al morir.
        // 📖 Desde los carteles de nivel el progreso ya se guardó al completar (regla 20).
        public StateChange QuitToMainMenu()
        {
            switch (Current)
            {
                case GameState.Paused:
                case GameState.GameOver:
                case GameState.LevelCompleted:
                case GameState.CampaignCompleted:
                    Current = GameState.MainMenu;
                    return StateChange.ReturnedToMenu;
                default:
                    return StateChange.None;
            }
        }

        // ---------------- niveles (spec de niveles) ----------------

        /// <summary>Se comió la última manzana de un nivel que no es el último.</summary>
        public StateChange NotifyLevelCompleted()
        {
            switch (Current)
            {
                case GameState.Playing:
                    Current = GameState.LevelCompleted;
                    return StateChange.LevelCompleted;
                default:
                    return StateChange.None;
            }
        }

        /// <summary>Se comió la última manzana del último nivel.</summary>
        public StateChange NotifyCampaignCompleted()
        {
            switch (Current)
            {
                case GameState.Playing:
                    Current = GameState.CampaignCompleted;
                    return StateChange.CampaignCompleted;
                default:
                    return StateChange.None;
            }
        }

        /// <summary>SEGUIR en el cartel de nivel completado.</summary>
        // 📖 Devuelve LevelStarted y no GameStarted: quien lo aplica tiene que cambiar de nivel,
        //    no reiniciar el mismo.
        public StateChange StartNextLevel()
        {
            switch (Current)
            {
                case GameState.LevelCompleted:
                    Current = GameState.Playing;
                    return StateChange.LevelStarted;
                default:
                    return StateChange.None;
            }
        }
    }
}