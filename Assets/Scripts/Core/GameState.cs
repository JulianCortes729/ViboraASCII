

namespace Vibora.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver,

        /// <summary>Se comió la última manzana de un nivel que no es el último: espera a SEGUIR.</summary>
        LevelCompleted,

        /// <summary>Se completó el último nivel: espera a VOLVER AL MENÚ.</summary>
        CampaignCompleted
    }

    public enum StateChange
    {
        None,        // la tecla no aplica en este estado
        GameStarted, // arrancar partida nueva y soltar el metrónomo
        Paused,      // frenar el metrónomo
        Resumed,     // soltarlo sin tocar la partida
        Ended,       // frenar, guardar récord, sonido
        ReturnedToMenu, // abandonar hacia el menú principal: NO guarda récord
        LevelCompleted,    // frenar; el progreso ya se guardó al completar
        CampaignCompleted, // ídem, con el último nivel
        LevelStarted       // armar el nivel que sigue y soltar el metrónomo después de la gracia
    }
}
