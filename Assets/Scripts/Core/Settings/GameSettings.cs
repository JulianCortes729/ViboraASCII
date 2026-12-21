namespace Vibora.Core
{
    /// <summary>
    /// La configuración que el jugador elige y que se guarda entre sesiones.
    /// </summary>
    /// <remarks>
    /// 📖 Es un valor, no un objeto con identidad: dos GameSettings con los mismos números son la
    ///    misma configuración. Por eso es un readonly struct y no se modifica, se reemplaza.
    /// </remarks>
    public readonly struct GameSettings
    {
        public GameSettings(int sfxVolume)
        {
            SfxVolume = sfxVolume;
        }

        /// <summary>Volumen de los efectos, de 0 a 10. Tal cual vino: quien lo usa lo valida.</summary>
        public int SfxVolume { get; }
    }
}
