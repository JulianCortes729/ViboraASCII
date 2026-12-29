namespace Vibora.Presentation
{
    /// <summary>Qué pidió el jugador en el fin de partida, ya pasado el bloqueo.</summary>
    public enum DeathCommand
    {
        None,

        /// <summary>Enter: el mismo nivel otra vez, al instante y con la gracia.</summary>
        Retry,

        /// <summary>Escape: al menú, con la intro corta.</summary>
        QuitToMenu,
    }

    /// <summary>
    /// El bloqueo después de morir: durante un rato (300 ms por defecto) Enter y Escape no
    /// hacen nada, para que la muerte se vea y un Enter apretado justo al chocar no reinicie
    /// sin querer (regla 17 de la spec de niveles).
    /// </summary>
    /// <remarks>
    /// C# puro: el tiempo entra por <see cref="Advance"/>, así se testea sin esperar.
    /// 📖 Quien lo usa consume las dos teclas en cada cuadro, haya bloqueo o no: una tecla
    /// apretada durante el bloqueo se descarta, no queda pendiente para cuando termina.
    /// </remarks>
    public sealed class DeathLock
    {
        private float _duration;
        private float _elapsed;

        /// <summary>Arranca el bloqueo. Se llama al morir.</summary>
        public void Begin(float duration)
        {
            _duration = duration;
            _elapsed = 0f;
        }

        public bool IsLocked => _elapsed < _duration;

        /// <param name="confirm">Si se apretó Enter en este cuadro.</param>
        /// <param name="back">Si se apretó Escape en este cuadro.</param>
        public DeathCommand Advance(float deltaTime, bool confirm, bool back)
        {
            // 📖 Primero corre el tiempo: el cuadro en que se cumplen los 300 ms ya acepta teclas.
            _elapsed += deltaTime;

            if (IsLocked)
                return DeathCommand.None;

            // 📖 Si llegan las dos en el mismo cuadro gana Enter, como antes del bloqueo.
            if (confirm)
                return DeathCommand.Retry;

            return back ? DeathCommand.QuitToMenu : DeathCommand.None;
        }
    }
}
