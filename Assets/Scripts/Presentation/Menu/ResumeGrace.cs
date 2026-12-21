namespace Vibora.Presentation
{
    /// <summary>Qué cambió en la gracia en este cuadro.</summary>
    public enum GraceChange
    {
        None,

        /// <summary>La cabeza se prendió o se apagó: hay que redibujar.</summary>
        HeadChanged,

        /// <summary>Terminó la gracia: ya puede llegar el primer tick.</summary>
        Ended,
    }

    /// <summary>
    /// La gracia al continuar o al empezar una partida: la víbora espera quieta un momento
    /// (300 ms por defecto) con la cabeza parpadeando, para que el jugador vea dónde está
    /// antes de que se mueva.
    /// </summary>
    /// <remarks>
    /// C# puro: el tiempo entra por <see cref="Advance"/>, así se testea sin esperar.
    /// 📖 La gracia no frena nada por sí misma: devuelve <see cref="GraceChange.Ended"/> y
    /// quien la usa reanuda el metrónomo. Los giros apretados durante la gracia se encolan
    /// igual (el lector está en modo juego) y se aplican en el primer tick, a propósito.
    /// </remarks>
    public sealed class ResumeGrace
    {
        /// <summary>Cuántas veces parpadea la cabeza durante la gracia (regla 16 de la spec).</summary>
        public const int Blinks = 2;

        private float _duration;
        private float _elapsed;

        public bool IsActive { get; private set; }

        /// <summary>
        /// Si la cabeza se dibuja. Fuera de la gracia, siempre. Durante la gracia, cada
        /// parpadeo es "apagada y después prendida", así que termina prendida.
        /// </summary>
        public bool HeadVisible
        {
            get
            {
                if (!IsActive)
                    return true;

                // 📖 La gracia se parte en 2 parpadeos y cada uno en dos mitades: la primera
                //    apagada y la segunda prendida. Con 300 ms: 0-75 apagada, 75-150 prendida,
                //    150-225 apagada, 225-300 prendida.
                float half = _duration / (Blinks * 2);
                int halfIndex = (int)(_elapsed / half);
                return halfIndex % 2 == 1;
            }
        }

        /// <summary>Arranca (o reinicia) la gracia.</summary>
        /// <returns>false si la duración es 0: no hay gracia y el juego puede seguir ya.</returns>
        public bool Begin(float duration)
        {
            _duration = duration;
            _elapsed = 0f;
            IsActive = duration > 0f;
            return IsActive;
        }

        /// <summary>Corta la gracia sin que termine (por ejemplo, si se pausa durante la gracia).</summary>
        public void Stop() => IsActive = false;

        public GraceChange Advance(float deltaTime)
        {
            if (!IsActive)
                return GraceChange.None;

            bool headBefore = HeadVisible;
            _elapsed += deltaTime;

            if (_elapsed >= _duration)
            {
                IsActive = false;
                return GraceChange.Ended;
            }

            return HeadVisible != headBefore ? GraceChange.HeadChanged : GraceChange.None;
        }
    }
}
