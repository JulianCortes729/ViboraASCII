using System;

namespace Vibora.Core
{
    /// <summary>
    /// El volumen de los efectos que elige el jugador: un nivel de 0 a 10 que se guarda entre sesiones.
    /// </summary>
    public sealed class SfxVolume
    {
        public const int MinLevel = 0;
        public const int MaxLevel = 10;

        private readonly ISettingsRepository _repository;
        private readonly double _exponent;

        public int Level { get; private set; }

        /// <summary>
        /// Ganancia de 0 a 1 para el AudioSource: (nivel / 10) elevado al exponente.
        /// </summary>
        /// <remarks>
        /// 📖 El oído percibe el volumen de forma logarítmica: con una recta (exponente 1), los
        ///    niveles de 6 a 10 suenan casi iguales y todo el cambio queda abajo. Elevar al
        ///    cuadrado reparte mejor los pasos.
        /// </remarks>
        public float Gain => (float)Math.Pow((double)Level / MaxLevel, _exponent);

        /// <summary>
        /// Carga el nivel guardado o, si no hay, usa el nivel por defecto. No guarda nada al construirse.
        /// </summary>
        /// <param name="repository">Dónde se lee y se guarda la configuración.</param>
        /// <param name="defaultLevel">Nivel si no hay nada guardado. Se recorta a 0-10.</param>
        /// <param name="exponent">Curva de la ganancia. Tiene que ser mayor que 0.</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        public SfxVolume(ISettingsRepository repository, int defaultLevel, double exponent = 2.0)
        {
            if (repository == null)
                throw new ArgumentNullException(nameof(repository));
            // 📖 !(x > 0) en vez de x <= 0: así también rechaza NaN, que falla todas las comparaciones.
            if (!(exponent > 0))
                throw new ArgumentOutOfRangeException(nameof(exponent), exponent, "El exponente tiene que ser mayor que 0.");

            _repository = repository;
            _exponent = exponent;

            // 📖 Lo que viene del disco no es confiable: el JSON lo puede editar cualquiera.
            //    Un 50 se recorta a 10 en vez de romper el arranque o reventar los oídos.
            int loaded = _repository.TryLoad(out GameSettings settings) ? settings.SfxVolume : defaultLevel;
            Level = Clamp(loaded);
        }

        /// <summary>
        /// Sube o baja el nivel. Devuelve false si no cambió (ya estaba en el tope); en ese caso no guarda.
        /// </summary>
        /// <remarks>
        /// 🧩 El false es lo que necesita el menú para el feedback del tope: flecha roja y sonido grave.
        /// </remarks>
        public bool Step(int delta)
        {
            // 📖 Se recorta el delta antes de sumar: Level + int.MaxValue desbordaría a negativo.
            return SetLevel(Level + Math.Clamp(delta, -MaxLevel, MaxLevel));
        }

        /// <summary>
        /// Pone un nivel exacto (click en una ranura de la barra). Se recorta a 0-10.
        /// Devuelve false si no cambió; en ese caso no guarda.
        /// </summary>
        public bool SetLevel(int level)
        {
            int clamped = Clamp(level);
            if (clamped == Level) return false;

            Level = clamped;
            // 📖 Se guarda en cada cambio y no al salir de Opciones: un Alt+F4 con el menú
            //    abierto no pierde el volumen elegido. Son 10 escrituras como mucho.
            _repository.Save(new GameSettings(Level));
            return true;
        }

        private static int Clamp(int level) => Math.Clamp(level, MinLevel, MaxLevel);
    }
}
