using System;

namespace Vibora.Presentation
{
    /// <summary>Qué pasó con el panel en un cuadro.</summary>
    public enum PanelChange : byte
    {
        /// <summary>Quieto: nada que redibujar.</summary>
        None,

        /// <summary>Se está moviendo: hay que redibujar.</summary>
        Moved,

        /// <summary>Terminó de abrirse.</summary>
        Opened,

        /// <summary>Terminó de cerrarse.</summary>
        Closed,

        /// <summary>Terminó de cambiar de pantalla: el contenido nuevo ya se ve.</summary>
        Switched,
    }

    /// <summary>
    /// El tiempo de las animaciones del panel: cuánto está abierto (<see cref="Openness"/>,
    /// de 0 a 1) y cuánto avanzó un cambio de pantalla (<see cref="SwitchProgress"/>). La
    /// forma que eso dibuja la calcula <see cref="MenuLayout.PanelFrameAt"/>.
    /// </summary>
    /// <remarks>
    /// C# puro y sin dibujo, como <see cref="ResumeGrace"/>: se testea pasándole tiempos.
    /// Cerrar a mitad de una apertura arranca desde donde estaba, sin saltos.
    /// </remarks>
    public sealed class PanelTransition
    {
        // 📖 +1 abriendo, -1 cerrando, 0 quieto.
        private int _direction;
        private float _openRate;
        private float _switchRate;

        /// <summary>0 = cerrado (no se ve), 1 = abierto del todo.</summary>
        public float Openness { get; private set; }

        /// <summary>1 = no hay cambio de pantalla en curso.</summary>
        public float SwitchProgress { get; private set; } = 1f;

        public bool IsOpening => _direction > 0;

        public bool IsClosing => _direction < 0;

        public bool IsSwitching => SwitchProgress < 1f;

        /// <summary>Abierto y sin cambio de pantalla: el contenido se ve y el menú responde.</summary>
        public bool IsSettled => Openness >= 1f && !IsSwitching;

        /// <summary>Abierto del todo ya, sin animación (el menú principal, por ahora).</summary>
        public void ShowOpen()
        {
            Openness = 1f;
            SwitchProgress = 1f;
            _direction = 0;
        }

        /// <summary>Cerrado ya, sin animación (el menú se cerró).</summary>
        public void Hide()
        {
            Openness = 0f;
            SwitchProgress = 1f;
            _direction = 0;
        }

        /// <summary>Se abre desde donde esté. Con duración 0, se abre en el acto.</summary>
        public void Open(float duration) => Move(+1, duration);

        /// <summary>Se cierra desde donde esté. Con duración 0, se cierra en el acto.</summary>
        public void Close(float duration) => Move(-1, duration);

        /// <summary>Empieza un cambio de pantalla dentro del panel abierto.</summary>
        public void Switch(float duration)
        {
            if (duration <= 0f)
            {
                SwitchProgress = 1f;
                return;
            }

            SwitchProgress = 0f;
            _switchRate = 1f / duration;
        }

        /// <param name="deltaTime">Segundos de este cuadro.</param>
        public PanelChange Advance(float deltaTime)
        {
            deltaTime = Math.Max(0f, deltaTime);
            PanelChange change = PanelChange.None;

            if (_direction != 0)
            {
                Openness = Math.Clamp(Openness + _direction * _openRate * deltaTime, 0f, 1f);
                change = PanelChange.Moved;

                if (_direction > 0 && Openness >= 1f)
                {
                    _direction = 0;
                    change = PanelChange.Opened;
                }
                else if (_direction < 0 && Openness <= 0f)
                {
                    _direction = 0;
                    change = PanelChange.Closed;
                }
            }

            if (IsSwitching)
            {
                SwitchProgress = Math.Min(1f, SwitchProgress + _switchRate * deltaTime);
                change = SwitchProgress >= 1f ? PanelChange.Switched : PanelChange.Moved;
            }

            return change;
        }

        private void Move(int direction, float duration)
        {
            if (duration <= 0f)
            {
                Openness = direction > 0 ? 1f : 0f;
                _direction = 0;
                return;
            }

            _direction = direction;
            _openRate = 1f / duration;
        }
    }
}
