using System;

namespace Vibora.Core
{
    /// <summary>
    /// Un nivel listo para jugar: su tablero, cómo arranca la víbora, cuántas manzanas hay
    /// que comer y a qué velocidad. Inmutable y sin reglas.
    /// </summary>
    /// <remarks>
    /// 📖 Quién lo arma: el <c>LevelAsset</c> del Inspector (tarea 7), después de que
    /// <see cref="LevelMapParser"/> lea el mapa y el validador (tarea 3) lo apruebe. Acá no
    /// se valida nada más que las referencias: un nivel que llega hasta acá ya es correcto.
    /// </remarks>
    public sealed class LevelDefinition
    {
        public LevelDefinition(
            string name,
            LevelMap map,
            Direction startDirection,
            int initialLength,
            int foodTarget,
            SpeedCurve speed)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            StartDirection = startDirection;
            InitialLength = initialLength;
            FoodTarget = foodTarget;
            Speed = speed ?? throw new ArgumentNullException(nameof(speed));
        }

        /// <summary>El nombre que ve el jugador, por ejemplo "EL PATIO".</summary>
        public string Name { get; }

        public LevelMap Map { get; }

        public GridModel Grid => Map.Grid;

        /// <summary>Dónde nace la cabeza.</summary>
        public GridPos Start => Map.Start;

        /// <summary>Dónde va la primera manzana, o null si sale al azar.</summary>
        public GridPos? FirstFood => Map.FirstFood;

        /// <summary>Hacia dónde mira la víbora al nacer. El cuerpo se arma hacia atrás.</summary>
        public Direction StartDirection { get; }

        /// <summary>Largo de la víbora al nacer, cabeza incluida.</summary>
        public int InitialLength { get; }

        /// <summary>Manzanas que hay que comer para pasar el nivel.</summary>
        public int FoodTarget { get; }

        public SpeedCurve Speed { get; }
    }
}
