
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
        public StateChange QuitToMainMenu()
        {
            switch (Current)
            {
                case GameState.Paused:
                case GameState.GameOver:
                    Current = GameState.MainMenu;
                    return StateChange.ReturnedToMenu;
                default:
                    return StateChange.None;
            }
        }
    }
}