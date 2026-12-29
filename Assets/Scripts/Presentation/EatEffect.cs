using System;
using Vibora.Core;

namespace Vibora.Presentation
{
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
    /// tablero. Dice con qué fuerza se ve cada efecto, de 0 a 1; cómo y dónde se pinta lo decide la capa.
    /// 📖 Fuerzas y no sí o no: las celdas son pocas, y si solo se prendieran y apagaran el efecto
    /// iría a los saltos. Con el degradé cambia algo en cada cuadro.
    /// 🔴GC Arreglos fijos de structs: comer no reserva memoria.
    /// </remarks>
    public sealed class EatEffect
    {
        /// <summary>Cuántas comidas pueden tener sus anillos a la vez. La siguiente pisa a la más vieja.</summary>
        public const int MaxRingPairs = 3;

        /// <summary>Cuántos bocados pueden bajar a la vez. El siguiente pisa al más viejo.</summary>
        public const int MaxBites = 4;

        /// <summary>
        /// Qué parte de la duración del anillo tarda su frente en llegar al radio; el resto es lo
        /// que tarda cada celda en apagarse.
        /// </summary>
        // 📖 Con una estela más larga (0,6) los dos anillos se funden en una mancha llena.
        private const float RingTravelFraction = 0.75f;

        /// <summary>Con cuánta fuerza llega el anillo a su radio. Al lado del centro llega con 1.</summary>
        private const float RingHeatAtRadius = 0.5f;

        private readonly int _ringRadius;
        private readonly float _ringCellTime;
        private readonly float _ringFade;
        private readonly float _echoDelay;
        private readonly float _pairDuration;
        private readonly float _biteDuration;
        private readonly float _digestFraction;
        private readonly float _headFlash;
        private readonly float _foodPopStep;
        private readonly int _foodRingRadius;
        private readonly float _foodRingDuration;
        private readonly float _foodRingCellTime;
        private readonly float _foodRingFade;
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
        private float _stepProgress;

        public EatEffect(MenuTimings timings)
        {
            // 📖 Con duración o radio en 0 no hay anillos, como todo lo que queda en 0 en MenuTimings.
            _ringRadius = Math.Max(0, timings.EatRingRadius);
            float ringDuration = _ringRadius > 0 ? Math.Max(0f, timings.EatRing) : 0f;
            _ringCellTime = _ringRadius > 0 ? ringDuration * RingTravelFraction / _ringRadius : 0f;
            _ringFade = ringDuration * (1f - RingTravelFraction);
            _echoDelay = Math.Max(0f, timings.EatRingEcho);
            _pairDuration = ringDuration > 0f ? ringDuration + _echoDelay : 0f;

            _biteDuration = Math.Max(0f, timings.EatBite);
            _digestFraction = timings.EatDigestFraction;
            _headFlash = timings.EatHeadFlash;
            _foodPopStep = timings.EatFoodPopStep;
            _foodRingRadius = Math.Max(0, timings.EatFoodRingRadius);
            _foodRingDuration = _foodRingRadius > 0 ? Math.Max(0f, timings.EatFoodRing) : 0f;
            _foodRingCellTime = _foodRingRadius > 0 ? _foodRingDuration * RingTravelFraction / _foodRingRadius : 0f;
            _foodRingFade = _foodRingDuration * (1f - RingTravelFraction);
            _counterFlash = timings.EatCounterFlash;
        }

        /// <summary>
        /// Qué parte del paso actual de la víbora ya pasó, de 0 a 1. Se actualiza antes de dibujar.
        /// </summary>
        /// <remarks>
        /// 📖 La víbora avanza de a una celda entera y arrastra al bocado con ella. Descontando esto,
        /// el bocado se desliza parejo sobre el tablero en vez de ir para adelante en cada paso y
        /// para atrás entre paso y paso.
        /// </remarks>
        public float StepProgress
        {
            get => _stepProgress;
            set => _stepProgress = Math.Max(0f, Math.Min(1f, value));
        }

        /// <summary>¿Queda algún efecto por terminar?</summary>
        public bool IsActive
        {
            get
            {
                if (HeadFlash > 0f || CounterFlash > 0f || FoodStage != EatFoodStage.Normal || _sinceMeal < _foodRingDuration)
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

        /// <summary>Cuánto de rojo tiene la cabeza: 1 al comer, 0 cuando ya es la de siempre.</summary>
        public float HeadFlash => _headCanFlash ? FlashAt(_headFlash) : 0f;

        /// <summary>Cuánto destella el contador de manzanas, de 1 a 0.</summary>
        public float CounterFlash => FlashAt(_counterFlash);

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

        /// <summary>
        /// Cuánto destella la manzana nueva: 1 cuando termina de crecer, 0 cuando se apaga el anillo
        /// que se cierra sobre ella.
        /// </summary>
        public float FoodFlash
        {
            get
            {
                float grown = _foodPopStep * 2f;

                if (_sinceMeal < grown || _sinceMeal >= _foodRingDuration)
                    return 0f;

                float progress = (_sinceMeal - grown) / (_foodRingDuration - grown);
                return 1f - progress * progress;
            }
        }

        /// <summary>Se comió una manzana: arrancan todos sus efectos.</summary>
        /// <param name="origin">La celda donde se comió: el centro de los anillos.</param>
        /// <param name="snakeLength">El largo de la víbora después de comer. 📖 Solo cambia al comer.</param>
        public void Trigger(GridPos origin, int snakeLength)
        {
            _snakeLength = snakeLength;
            _sinceMeal = 0f;
            _headCanFlash = true;

            // 📖 Todos los pares duran lo mismo, así que en ronda el siguiente lugar es
            //    siempre uno libre o el del par más viejo: no hace falta buscarlo. Lo mismo
            //    pasa con los bocados.
            if (_pairDuration > 0f)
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

        /// <summary>
        /// Le pasa el tiempo a los efectos. Devuelve true mientras haya que redibujar: con algo vivo
        /// cambia en cada cuadro, y el último es el que lo borra.
        /// </summary>
        public bool Advance(float deltaTime)
        {
            if (!IsActive)
                return false;

            _sinceMeal += deltaTime;

            for (int i = 0; i < _pairs.Length; i++)
            {
                ref RingPair pair = ref _pairs[i];
                pair.Age += deltaTime;
                pair.IsActive &= pair.Age < _pairDuration;
            }

            for (int i = 0; i < _bites.Length; i++)
            {
                ref Bite bite = ref _bites[i];
                bite.Age += deltaTime;
                bite.IsActive &= bite.Age < _biteDuration;
            }

            return true;
        }

        /// <summary>
        /// Con cuánta fuerza se ve el anillo en la celda: 1 es recién salido, 0 que no hay. Si pasan
        /// varios, el más fuerte.
        /// </summary>
        /// <remarks>🟡PERF Se llama por celda: solo aritmética sobre structs.</remarks>
        public float RingAt(GridPos pos)
        {
            float strongest = 0f;

            for (int i = 0; i < _pairs.Length; i++)
            {
                ref readonly RingPair pair = ref _pairs[i];

                if (!pair.IsActive)
                    continue;

                // 📖 Manhattan: los puntos a la misma distancia forman un rombo, como la onda del final.
                int distance = Math.Abs(pos.X - pair.Origin.X) + Math.Abs(pos.Y - pair.Origin.Y);

                if (distance > _ringRadius)
                    continue;

                strongest = Math.Max(strongest, RingHeat(distance, pair.Age));

                if (_echoDelay > 0f)
                    strongest = Math.Max(strongest, RingHeat(distance, pair.Age - _echoDelay));
            }

            return strongest;
        }

        /// <summary>
        /// Con cuánta fuerza se ve el anillo que se cierra sobre la manzana nueva, a esa distancia de
        /// ella: al revés que los de comer, viene de afuera y llega con toda.
        /// </summary>
        public float FoodRingAt(int distance)
        {
            if (distance < 1 || distance > _foodRingRadius || _sinceMeal >= _foodRingDuration)
                return 0f;

            // 📖 La celda más lejana es la primera a la que llega el frente.
            int order = _foodRingRadius - distance + 1;
            return WaveAt(order, _sinceMeal, _foodRingCellTime, _foodRingFade) * ArrivalAt(distance, _foodRingRadius);
        }

        /// <summary>Con cuánta fuerza se ve el bocado en el segmento (0 es la cabeza, que nunca tiene).</summary>
        /// <param name="digested">false = todavía se ve como la manzana.</param>
        /// <remarks>
        /// 📖 El bocado casi siempre está entre dos segmentos: se reparte entre los dos según lo cerca
        /// que esté de cada uno, y por eso se ve deslizarse y no saltar.
        /// </remarks>
        public float BiteAt(int segment, out bool digested)
        {
            float strongest = 0f;
            digested = false;

            // 📖 Una víbora de solo cabeza no tiene por dónde bajar el bocado.
            if (segment < 1 || segment >= _snakeLength)
                return 0f;

            for (int i = 0; i < _bites.Length; i++)
            {
                ref readonly Bite bite = ref _bites[i];

                if (!bite.IsActive)
                    continue;

                float strength = 1f - Math.Abs(segment - PositionOf(bite));

                if (strength <= strongest)
                    continue;

                strongest = strength;
                digested = bite.Age >= _biteDuration * _digestFraction;
            }

            return strongest;
        }

        /// <summary>Un destello que empieza en 1 y se apaga cada vez más rápido: se nota y no se corta de golpe.</summary>
        private float FlashAt(float duration)
        {
            if (_sinceMeal >= duration)
                return 0f;

            float progress = _sinceMeal / duration;
            return 1f - progress * progress;
        }

        /// <summary>La fuerza del anillo de una comida que salió hace <paramref name="age"/> segundos.</summary>
        private float RingHeat(int distance, float age)
            => WaveAt(distance, age, _ringCellTime, _ringFade) * ArrivalAt(distance, _ringRadius);

        /// <summary>Una onda que pasa por celdas en orden: 0 lejos del frente, 1 cuando llega.</summary>
        /// <param name="order">En qué lugar del recorrido del frente está la celda.</param>
        private static float WaveAt(int order, float age, float cellTime, float fade)
        {
            // 📖 El frente avanza a velocidad pareja. Cada celda se enciende mientras él se le acerca
            //    desde la anterior y se apaga por su cuenta cuando pasa: siempre hay varias
            //    encendidas a la vez, cada una en otro punto de su degradé.
            float sinceFront = age - order * cellTime;

            if (age < 0f || sinceFront <= -cellTime || sinceFront >= fade)
                return 0f;

            if (sinceFront < 0f)
                return 1f + sinceFront / cellTime;

            float left = 1f - sinceFront / fade;
            return left * left;
        }

        /// <summary>El tope de la fuerza a esa distancia: 1 al lado del centro, menos en el radio.</summary>
        private static float ArrivalAt(int distance, int radius)
            => radius > 1 ? 1f - (1f - RingHeatAtRadius) * Math.Max(0, distance - 1) / (radius - 1) : 1f;

        /// <summary>
        /// Por dónde va el bocado, en segmentos y con decimales: sale del 1, detrás de la cabeza, y
        /// se va por la punta de la cola.
        /// </summary>
        private float PositionOf(in Bite bite)
        {
            // 📖 Llega hasta el largo + 1 porque se le descuenta hasta un paso entero, y al terminar
            //    ya tiene que haber salido del todo por la cola (que es el segmento largo − 1).
            float position = 1f + _snakeLength * (bite.Age / _biteDuration) - _stepProgress;
            return Math.Max(1f, position);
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

        /// <summary>Un bocado bajando por el cuerpo.</summary>
        private struct Bite
        {
            public float Age;
            public bool IsActive;
        }
    }
}
