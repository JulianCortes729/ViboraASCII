using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Un destello que sale de una celda y viaja hacia afuera por su fila y su columna,
    /// como cuatro puntas que se alejan del origen y se apagan.
    /// </summary>
    /// <remarks>
    /// C# puro a propósito: recibe el tiempo por parámetro en vez de leer
    /// <c>Time.deltaTime</c>. Así la duración del efecto no depende de la velocidad del
    /// juego —que acelera con el score— y la clase se puede testear sin abrir Unity.
    /// </remarks>
    public sealed class RayEffect
    {
        private int _distanceMax;

        /// <summary>A qué velocidad se aleja el frente, en celdas por segundo.</summary>
        // 📖 En celdas y no en píxeles: como cada celda es cuadrada (2 caracteres de
        //    ancho, decisión de Fase 0), el rayo se ve igual de rápido en horizontal
        //    que en vertical sin tener que compensar nada.
        public const float DefaultSpeed = 50f;

        /// <summary>Cuántas celdas de ancho tiene el frente que se pinta.</summary>
        // 📖 Es una decisión estética: un frente ancho deja estela detrás de la punta,
        //    uno finito es una línea que pasa y ya. El piso —sea cual sea el gusto— es
        //    que tiene que cubrir más de lo que el frente avanza en un frame
        //    (la velocidad dividida los fps), o habría frames sin ninguna celda pintada y
        //    el rayo se vería entrecortado.
        public const int DefaultThickness = 10;

        private readonly float _speed;
        private readonly int _thickness;

        private float _timer;
        private GridPos _posRay;

        /// <summary>El rayo de la partida: 50 celdas por segundo y 10 de grosor.</summary>
        public RayEffect()
            : this(DefaultSpeed, DefaultThickness)
        {
        }

        /// <summary>Un rayo con otra velocidad o grosor (el de los menús sale del MenuConfig).</summary>
        public RayEffect(float speed, int thickness)
        {
            if (speed <= 0f)
                throw new ArgumentOutOfRangeException(nameof(speed), "Con velocidad 0 el rayo no se apagaría nunca.");

            if (thickness <= 0)
                throw new ArgumentOutOfRangeException(nameof(thickness), "Con grosor 0 el rayo no pinta nada.");

            _speed = speed;
            _thickness = thickness;
        }

        public bool IsActive { get; private set; }

        /// <summary>A qué distancia del origen llegó el frente en este instante.</summary>
        private float Front => _timer * _speed;

        /// <summary>Arranca un destello nuevo en <paramref name="origin"/>, pisando el anterior.</summary>
        public void Trigger(GridPos origin, int distance)
        {
            _timer = 0f;
            _posRay = origin;
            IsActive = true;
            _distanceMax = distance;
        }

        /// <summary>Lo apaga ya, sin terminar el recorrido (por ejemplo, al cerrar el menú).</summary>
        public void Stop() => IsActive = false;

        /// <summary>Le pasa el tiempo al destello. Se apaga solo al llegar al final del tablero </summary>
        public void Advance(float deltaTime)
        {
            // 📖 La guarda vive acá y no en el que llama: "pasó tiempo" es una frase
            //    válida siempre, aunque no haya nada que hacer con ella.
            if (!IsActive)
                return;

            _timer += deltaTime;

            if (Front - _thickness > _distanceMax)
                IsActive = false;
        }

        /// <summary>¿Esta celda es parte del frente del destello ahora mismo?</summary>
        /// <remarks>
        /// 🟡PERF Se llama para cada celda vacía del tablero, hasta 60 veces por segundo.
        /// Tiene que quedar en aritmética sobre structs: nada que aloque acá adentro.
        /// </remarks>
        public bool Covers(GridPos pos)
        {
            if (!IsActive)
                return false;

            // 📖 El rayo solo viaja por la fila y la columna del origen. Fuera de esa
            //    cruz no hay nada que calcular.
            if (pos.X != _posRay.X && pos.Y != _posRay.Y)
                return false;

            // 📖 Como la celda ya está sobre la cruz, una de las dos diferencias es cero:
            //    la suma de los dos valores absolutos es la distancia sobre el brazo.
            int distance = Math.Abs(pos.X - _posRay.X) + Math.Abs(pos.Y - _posRay.Y);

            float front = Front;

            // 📖 Las dos condiciones juntas son las que hacen que esto sea una ONDA que
            //    viaja y no un segmento que crece: la celda tiene que estar detrás del
            //    frente (ya le pasó por encima) pero todavía adentro del grosor.
            //    Sin la segunda, todo el recorrido quedaría encendido para siempre.
            return distance <= front && distance > front - _thickness;
        }
    }
}
