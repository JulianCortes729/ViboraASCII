namespace Vibora.Core
{
    /// <summary>Lo que se guarda del avance del jugador en la campaña.</summary>
    /// <remarks>
    /// 📖 Como <see cref="GameSettings"/>: un valor, tal cual vino del disco. Quien lo usa
    /// (<see cref="LevelProgression"/>) lo recorta al catálogo.
    /// </remarks>
    public readonly struct LevelProgress
    {
        public LevelProgress(int highest, bool completed)
        {
            Highest = highest;
            Completed = completed;
        }

        /// <summary>Índice (desde 0) del nivel más lejano habilitado.</summary>
        public int Highest { get; }

        /// <summary>Si alguna vez se completó el último nivel.</summary>
        public bool Completed { get; }
    }
}
