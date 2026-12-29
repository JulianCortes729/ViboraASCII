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

    /// <summary>Cómo se ve un segmento de la víbora por el bocado que le pasa por adentro.</summary>
    public enum EatBiteCell : byte
    {
        /// <summary>Ningún bocado en el segmento.</summary>
        None,

        /// <summary>Todavía es la manzana.</summary>
        Whole,

        /// <summary>Ya se digirió.</summary>
        Digested,
    }

    /// <summary>Los pasos con los que aparece la manzana nueva.</summary>
    public enum EatFoodStage : byte
    {
        /// <summary>La manzana de siempre.</summary>
        Normal,

        /// <summary>Primer paso.</summary>
        Seed,

        /// <summary>Segundo paso.</summary>
        Sprout,
    }

    /// <summary>
    /// El tiempo de los efectos de comer una manzana (docs/specs/recoleccion-de-manzanas.md):
    /// los anillos en rombo que se abren desde la celda donde se comió, el bocado que baja por
    /// el cuerpo, la cabeza roja, el destello del contador y la aparición de la manzana nueva.
    /// </summary>
    /// <remarks>
    /// C# puro, como <see cref="RayEffect"/>: recibe el tiempo por parámetro y no conoce el
    /// tablero. Dice qué efecto hay en cada celda o segmento; dónde se puede pintar lo decide la capa.
    /// 🔴GC Arreglos fijos de structs: comer no reserva memoria.
    /// </remarks>
    public sealed class EatEffect
    {
        /// <summary>Cuántas comidas pueden tener sus anillos a la vez. La siguiente pisa a la más vieja.</summary>
        public const int MaxRingPairs = 3;

        /// <summary>Cuántos bocados pueden bajar a la vez. El siguiente pisa al más viejo.</summary>
        public const int MaxBites = 4;

        /// <summary>El "radio" de un anillo que todavía no salió o que ya se apagó.</summary>
        private const int NoRing = -1;

        /// <summary>El "segmento" de un bocado que ya terminó.</summary>
        private const int NoSegment = -1;

        private readonly float _ringDuration;
        private readonly int _ringRadius;
        private readonly float _echoDelay;
        private readonly float _pairDuration;
        private readonly float _biteDuration;
        private readonly float _digestFraction;
        private readonly float _headFlash;
        private readonly float _foodPopStep;
        private readonly float _counterFlash;

        private readonly RingPair[] _pairs = new RingPair[MaxRingPairs];
        private readonly Bite[] _bites = new Bite[MaxBites];
        private int _nextPair;
        private int _nextBite;

        // 📖 La cabeza, el contador y la manzana nueva empiezan juntos y cada comida los
        //    reinicia a los tres: alcanza con un solo reloj. Infinito = nunca se comió.
        private float _sinceMeal = float.PositiveInfinity;

        /// <summary>false desde que la víbora choca: la cabeza deja de estar roja.</summary>
        private bool _headCanFlash;

        private int _snakeLength;

        public EatEffect(MenuTimings timings)
        {
            // 📖 Con duración o radio en 0 no hay anillos, como todo lo que queda en 0 en MenuTimings.
            _ringRadius = Math.Max(0, timings.EatRingRadius);
            _ringDuration = _ringRadius > 0 ? Math.Max(0f, timings.EatRing) : 0f;
            _echoDelay = Math.Max(0f, timings.EatRingEcho);
            _pairDuration = _ringDuration + _echoDelay;

            _biteDuration = Math.Max(0f, timings.EatBite);
            _digestFraction = timings.EatDigestFraction;
            _headFlash = timings.EatHeadFlash;
            _foodPopStep = timings.EatFoodPopStep;
            _counterFlash = timings.EatCounterFlash;
        }

        /// <summary>¿Queda algún efecto por terminar?</summary>
        public bool IsActive
        {
            get
            {
                if (HeadFlashing || CounterFlashing || FoodStage != EatFoodStage.Normal)
                    return true;

                for (int i = 0; i < _pairs.Length; i++)
                {
                    if (_pairs[i].IsActive)
                        return true;
                }

                for (int i = 0; i < _bites.Length; i++)
                {
                    if (_bites[i].IsActive)
                        return true;
                }

                return false;
            }
        }

        /// <summary>¿La cabeza se ve roja?</summary>
        public bool HeadFlashing => _headCanFlash && _sinceMeal < _headFlash;

        /// <summary>¿Destella el contador de manzanas?</summary>
        public bool CounterFlashing => _sinceMeal < _counterFlash;

        /// <summary>En qué paso de su aparición está la manzana nueva.</summary>
        public EatFoodStage FoodStage
        {
            get
            {
                if (_sinceMeal < _foodPopStep)
                    return EatFoodStage.Seed;

                return _sinceMeal < _foodPopStep * 2f ? EatFoodStage.Sprout : EatFoodStage.Normal;
            }
        }

        /// <summary>Se comió una manzana: arrancan todos sus efectos.</summary>
        /// <param name="origin">La celda donde se comió: el centro de los anillos.</param>
        /// <param name="snakeLength">
        /// El largo de la víbora después de comer. 📖 Solo cambia al comer, así que con este
        /// dato <see cref="Advance"/> sabe cuándo un bocado pasa de segmento.
        /// </param>
        public void Trigger(GridPos origin, int snakeLength)
        {
            _snakeLength = snakeLength;
            _sinceMeal = 0f;
            _headCanFlash = true;

            // 📖 Todos los pares duran lo mismo, así que en ronda el siguiente lugar es
            //    siempre uno libre o el del par más viejo: no hace falta buscarlo. Lo mismo
            //    pasa con los bocados.
            if (_ringDuration > 0f)
            {
                _pairs[_nextPair] = new RingPair(origin);
                _nextPair = (_nextPair + 1) % _pairs.Length;
            }

            if (_biteDuration > 0f)
            {
                _bites[_nextBite] = new Bite { IsActive = true };
                _nextBite = (_nextBite + 1) % _bites.Length;
            }
        }

        /// <summary>La víbora chocó: se cortan los bocados y la cabeza roja. El resto termina solo.</summary>
        public void StopBites()
        {
            _headCanFlash = false;
            Array.Clear(_bites, 0, _bites.Length);
        }

        /// <summary>Apaga todo ya (otro nivel, otra partida, la celebración o el menú).</summary>
        public void Clear()
        {
            StopBites();
            Array.Clear(_pairs, 0, _pairs.Length);
            _sinceMeal = float.PositiveInfinity;
        }

        /// <summary>Le pasa el tiempo a los efectos. Devuelve true si cambió algo que se ve.</summary>
        /// <remarks>🟡PERF Avisar solo los cambios evita rearmar el texto en cada cuadro.</remarks>
        public bool Advance(float deltaTime)
        {
            bool changed = AdvanceFlashes(deltaTime);

            // 📖 "|" y no "||": tienen que avanzar todos, aunque ya haya un cambio.
            return changed | AdvanceRings(deltaTime) | AdvanceBites(deltaTime);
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

        /// <summary>Qué bocado hay en el segmento (0 es la cabeza, que nunca tiene).</summary>
        /// <remarks>📖 Si coinciden dos, gana el que todavía es manzana: es el más nuevo.</remarks>
        public EatBiteCell BiteAt(int segment)
        {
            EatBiteCell cell = EatBiteCell.None;

            // 📖 Sin esta guarda, preguntar por -1 encontraría a los que ya terminaron.
            if (segment < 1)
                return cell;

            for (int i = 0; i < _bites.Length; i++)
            {
                if (SegmentOf(_bites[i]) != segment)
                    continue;

                if (!IsDigested(_bites[i]))
                    return EatBiteCell.Whole;

                cell = EatBiteCell.Digested;
            }

            return cell;
        }

        private bool AdvanceFlashes(float deltaTime)
        {
            bool head = HeadFlashing;
            bool counter = CounterFlashing;
            EatFoodStage food = FoodStage;

            _sinceMeal += deltaTime;

            return head != HeadFlashing || counter != CounterFlashing || food != FoodStage;
        }

        private bool AdvanceRings(float deltaTime)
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

        private bool AdvanceBites(float deltaTime)
        {
            bool changed = false;

            for (int i = 0; i < _bites.Length; i++)
            {
                ref Bite bite = ref _bites[i];

                if (!bite.IsActive)
                    continue;

                int segment = SegmentOf(bite);
                bool digested = IsDigested(bite);

                bite.Age += deltaTime;

                if (bite.Age > _biteDuration)
                    bite.IsActive = false;

                changed |= segment != SegmentOf(bite) || digested != IsDigested(bite);
            }

            return changed;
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

        /// <summary>En qué segmento está el bocado: del 1, detrás de la cabeza, a la cola.</summary>
        /// <remarks>📖 Por índice y no por celda: así sigue al cuerpo aunque se mueva.</remarks>
        private int SegmentOf(in Bite bite)
        {
            // 📖 Una víbora de solo cabeza no tiene por dónde bajar el bocado.
            if (!bite.IsActive || _snakeLength < 2)
                return NoSegment;

            // 📖 easeInOut cuadrático: arranca suave detrás de la cabeza y frena al llegar.
            float progress = bite.Age / _biteDuration;
            float left = 1f - progress;
            float eased = progress < 0.5f ? 2f * progress * progress : 1f - 2f * left * left;

            return (int)(1f + (_snakeLength - 2) * eased + 0.5f);
        }

        private bool IsDigested(in Bite bite) => bite.IsActive && bite.Age / _biteDuration >= _digestFraction;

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

        /// <summary>Un bocado bajando por el cuerpo.</summary>
        private struct Bite
        {
            public float Age;
            public bool IsActive;
        }
    }
}
