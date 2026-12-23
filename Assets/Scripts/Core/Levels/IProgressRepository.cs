namespace Vibora.Core
{
    /// <summary>Dónde se guarda el avance de la campaña. Existe para poder apagarlo en los tests.</summary>
    /// <remarks>
    /// 📖 Igual que <see cref="ISettingsRepository"/>: <see cref="TryLoad"/> avisa si encontró
    /// algo, y "sin progreso" lo decide quien lo llama.
    /// </remarks>
    public interface IProgressRepository
    {
        /// <summary>Lee el progreso guardado. Devuelve false si no hay o no se pudo leer.</summary>
        bool TryLoad(out LevelProgress progress);

        /// <summary>Guarda el progreso. Si ya había uno, lo reemplaza.</summary>
        void Save(LevelProgress progress);
    }
}
