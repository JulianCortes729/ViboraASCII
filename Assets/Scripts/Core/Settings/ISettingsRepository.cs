namespace Vibora.Core
{
    /// <summary>
    /// Repositorio de la configuración del jugador. Existe para poder apagarlo en los tests.
    /// </summary>
    /// <remarks>
    /// 📖 A diferencia de IScoreRepository, acá "no hay nada guardado" no tiene un valor natural:
    ///    un récord ausente es 0, pero un volumen ausente no es 0 (sería silencio). Por eso TryLoad
    ///    avisa si encontró algo y el valor por defecto lo decide quien lo llama.
    /// </remarks>
    public interface ISettingsRepository
    {
        /// <summary>
        /// Lee la configuración guardada. Devuelve false si no hay ninguna o no se pudo leer.
        /// </summary>
        bool TryLoad(out GameSettings settings);

        /// <summary>
        /// Guarda la configuración. Si ya había una, la reemplaza.
        /// </summary>
        void Save(GameSettings settings);
    }
}
