using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>Cómo se ve una celda por los anillos de comer. De más cerca a más lejos del centro.</summary>
    public enum EatRingCell : byte
    {
        /// <summary>Ningún anillo pasa por la celda.</summary>
        None,

        /// <summary>Primer tercio del radio.</summary>
        Near,

        /// <summary>Segundo tercio del radio.</summary>
        Mid,

        /// <summary>Último tercio: por apagarse.</summary>
        Far,
    }

    /// <summary>
    /// El tiempo de los efectos de comer una manzana: los anillos en rombo que se abren desde
    /// la celda donde se comió (docs/specs/recoleccion-de-manzanas.md).
    /// </summary>
    /// <remarks>
    /// C# puro, como <see cref="RayEffect"/>: recibe el tiempo por parámetro y no conoce el
    /// tablero. Dice qué anillo pasa por una celda; si esa celda se puede pintar lo decide la capa.
    /// 🔴GC Arreglo fijo de structs: comer no reserva memoria.
    /// </remarks>
    public sealed class EatEffect
    {
        /// <summary>Cuántas comidas pueden tener sus anillos a la vez. La siguiente pisa a la más vieja.</summary>
        public const int MaxRingPairs = 3;

        /// <summary>El "radio" de un anillo que todavía no salió o que ya se apagó.</summary>
        private const int NoRing = -1;

        private readonly float _ringDuration;
        private readonly int _ringRadius;
        private readonly float _echoDelay;
        private readonly float _pairDuration;

        private readonly RingPair[] _pairs = new RingPair[MaxRingPairs];
        private int _nextPair;

        public EatEffect(MenuTimings timings)
        {
            // 📖 Con duración o radio en 0 no hay anillos, como todo lo que queda en 0 en MenuTimings.
            _ringRadius = Math.Max(0, timings.EatRingRadius);
            _ringDuration = _ringRadius > 0 ? Math.Max(0f, timings.EatRing) : 0f;
            _echoDelay = Math.Max(0f, timings.EatRingEcho);
            _pairDuration = _ringDuration + _echoDelay;
        }

        /// <summary>¿Queda algún efecto por terminar?</summary>
        public bool IsActive
        {
            get
            {
                for (int i = 0; i < _pairs.Length; i++)
                {
                    if (_pairs[i].IsActive)
                        return true;
                }

                return false;
            }
        }

        /// <summary>Se comió una manzana en <paramref name="origin"/>: arrancan sus anillos.</summary>
        public void Trigger(GridPos origin)
        {
            if (_ringDuration <= 0f)
                return;

            _pairs[_nextPair] = new RingPair(origin);

            // 📖 Todos los pares duran lo mismo, así que en ronda el siguiente lugar es
            //    siempre uno libre o el del par más viejo: no hace falta buscarlo.
            _nextPair = (_nextPair + 1) % _pairs.Length;
        }

        /// <summary>Le pasa el tiempo a los efectos. Devuelve true si cambió algo que se ve.</summary>
        /// <remarks>🟡PERF Avisar solo los cambios evita rearmar el texto en cada cuadro.</remarks>
        public bool Advance(float deltaTime)
        {
            bool changed = false;

            for (int i = 0; i < _pairs.Length; i++)
            {
                ref RingPair pair = ref _pairs[i];

                if (!pair.IsActive)
                    continue;

                int first = FirstRadius(pair);
                int echo = EchoRadius(pair);

                pair.Age += deltaTime;

                if (pair.Age > _pairDuration)
                    pair.IsActive = false;

                changed |= first != FirstRadius(pair) || echo != EchoRadius(pair);
            }

            return changed;
        }

        /// <summary>Qué anillo pasa por la celda. Si pasan varios, el más cercano a su centro.</summary>
        /// <remarks>🟡PERF Se llama por celda: solo aritmética sobre structs.</remarks>
        public EatRingCell RingAt(GridPos pos)
        {
            int closest = int.MaxValue;

            for (int i = 0; i < _pairs.Length; i++)
            {
                ref readonly RingPair pair = ref _pairs[i];

                if (!pair.IsActive)
                    continue;

                // 📖 Manhattan: los puntos a la misma distancia forman un rombo, como la onda del final.
                int distance = Math.Abs(pos.X - pair.Origin.X) + Math.Abs(pos.Y - pair.Origin.Y);

                if (distance < closest && (distance == FirstRadius(pair) || distance == EchoRadius(pair)))
                    closest = distance;
            }

            return closest == int.MaxValue ? EatRingCell.None : CellAtDistance(closest);
        }

        private int FirstRadius(in RingPair pair) => pair.IsActive ? RadiusAt(pair.Age) : NoRing;

        private int EchoRadius(in RingPair pair)
            => pair.IsActive && _echoDelay > 0f ? RadiusAt(pair.Age - _echoDelay) : NoRing;

        /// <summary>El radio de un anillo que lleva <paramref name="age"/> segundos abriéndose.</summary>
        private int RadiusAt(float age)
        {
            if (age < 0f || age > _ringDuration)
                return NoRing;

            // 📖 easeOut cuadrático: sale rápido y frena al final, como una gota en el agua.
            float left = 1f - age / _ringDuration;
            float eased = 1f - left * left;

            return (int)(_ringRadius * eased + 0.5f);
        }

        /// <summary>El tercio del radio en el que cae la distancia, con enteros para no redondear.</summary>
        private EatRingCell CellAtDistance(int distance)
        {
            if (distance * 3 <= _ringRadius)
                return EatRingCell.Near;

            return distance * 3 <= _ringRadius * 2 ? EatRingCell.Mid : EatRingCell.Far;
        }

        /// <summary>Los dos anillos de una comida: el primero y su eco, con el mismo centro.</summary>
        private struct RingPair
        {
            public readonly GridPos Origin;
            public float Age;
            public bool IsActive;

            public RingPair(GridPos origin)
            {
                Origin = origin;
                Age = 0f;
                IsActive = true;
            }
        }
    }
}
