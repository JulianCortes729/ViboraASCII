namespace Vibora.Presentation
{
    /// <summary>
    /// Lo que dicen el HUD y el menú además del tablero: qué nivel se juega, cuántos hay, cómo
    /// se llama y hasta dónde llegó el jugador.
    /// </summary>
    /// <remarks>
    /// 🧩 Reemplaza al <c>int highScore</c> que viajaba por <see cref="AsciiFrame.Compose"/>
    /// (tarea 13 de la spec de niveles). Con <see cref="Level"/> en 0 es el HUD clásico
    /// "SCORE n  BEST n": lo usa solo el golden, que no se regenera.
    /// 🔴GC Es un struct de solo lectura y el nombre es el string del nivel: armarlo en cada
    /// cuadro no reserva memoria.
    /// </remarks>
    public readonly struct HudInfo
    {
        private readonly string? _levelName;

        /// <param name="level">El nivel que se juega, contando desde 1.</param>
        /// <param name="levelCount">Cuántos niveles tiene la campaña.</param>
        /// <param name="levelName">El nombre del nivel que se juega.</param>
        /// <param name="progressLevel">El nivel más lejano habilitado, contando desde 1 (el menú dice "NIVEL n/8").</param>
        /// <param name="campaignCompleted">Si alguna vez se completó la campaña (el menú dice "JUEGO COMPLETO").</param>
        public HudInfo(int level, int levelCount, string levelName, int progressLevel, bool campaignCompleted)
        {
            Level = level;
            LevelCount = levelCount;
            _levelName = levelName;
            ProgressLevel = progressLevel;
            CampaignCompleted = campaignCompleted;
            Best = 0;
        }

        private HudInfo(int best)
        {
            Level = 0;
            LevelCount = 0;
            _levelName = null;
            ProgressLevel = 0;
            CampaignCompleted = false;
            Best = best;
        }

        /// <summary>El HUD de antes de los niveles, con el récord. Solo para el golden.</summary>
        public static HudInfo Classic(int best) => new HudInfo(best);

        /// <summary>El nivel que se juega, contando desde 1. 0 = HUD clásico.</summary>
        public int Level { get; }

        public int LevelCount { get; }

        public string LevelName => _levelName ?? "";

        public int ProgressLevel { get; }

        public bool CampaignCompleted { get; }

        /// <summary>El récord del HUD clásico. Con niveles no se usa.</summary>
        public int Best { get; }

        public bool IsClassic => Level == 0;
    }
}
