using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Vibora.Core;
using Vibora.Presentation;

namespace Vibora.Infrastructure
{
    /// <summary>
    /// Un nivel editable desde el Inspector: el mapa en texto, cómo arranca la víbora, el
    /// objetivo de manzanas y la velocidad. Valores iniciales y rangos de la tabla "Por
    /// nivel" de docs/specs/sistema-de-niveles.md.
    /// </summary>
    /// <remarks>
    /// 🧩 Es solo datos: <see cref="ToDefinition"/> lo convierte en un <see cref="LevelDefinition"/>
    /// del Core, ya validado, como <c>MenuConfig.ToTimings()</c>. El juego nunca lee el asset
    /// mientras se juega.
    /// 📖 El mapa usa '.' piso, '#' pared, '@' cabeza, '0' primera manzana y espacio afuera.
    /// El contorno se dibuja solo (regla 4): los '#' y los espacios valen lo mismo, ayudan a
    /// leer el mapa en el Inspector.
    /// </remarks>
    [CreateAssetMenu(fileName = "Nivel", menuName = "Vibora/Nivel")]
    public sealed class LevelAsset : ScriptableObject
    {
        // 📖 La pantalla tiene lugar para 46×25 celdas con el contorno: el mapa por defecto
        //    es ese rectángulo, con la cabeza en el centro. Es el tablero clásico.
        private const int DefaultWidth = 46;
        private const int DefaultHeight = 25;

        [Tooltip("El nombre que ve el jugador. Hasta 14 caracteres, sin '<'.")]
        [SerializeField] private string _displayName = "NIVEL";

        [Tooltip("'.' piso, '#' pared, '@' cabeza (una sola), '0' primera manzana (opcional), espacio = afuera. Hasta 46×25 celdas transitables.")]
        [SerializeField, TextArea(10, 30)] private string _map = BuildDefaultMap();

        [Tooltip("Hacia dónde mira la víbora al nacer. El cuerpo se arma hacia atrás.")]
        [SerializeField] private Direction _startDirection = Direction.Right;

        [Tooltip("Largo de la víbora al nacer, cabeza incluida.")]
        [SerializeField, Range(1, 10)] private int _initialLength = 3;

        [Tooltip("Manzanas que hay que comer para pasar el nivel.")]
        [SerializeField, Min(1)] private int _foodTarget = 10;

        [Header("Velocidad (pasos por segundo)")]
        [SerializeField, Range(4f, 14f)] private float _baseTicksPerSecond = 8f;

        [Tooltip("Cuánto sube la velocidad por cada manzana comida en este nivel.")]
        [SerializeField, Range(0f, 1f)] private float _speedPerFood = 0.25f;

        [Tooltip("Techo de velocidad. No puede estar debajo de la base.")]
        [SerializeField, Range(4f, 20f)] private float _maxTicksPerSecond = 18f;

        /// <summary>El nombre que ve el jugador, tal como está en el Inspector.</summary>
        public string DisplayName => _displayName;

        /// <summary>
        /// Lee el mapa, arma el nivel y lo valida. Con algún error devuelve null y agrega
        /// todos a <paramref name="errors"/>, cada uno con el nombre del nivel y del asset.
        /// </summary>
        /// <param name="errors">Donde se agregan los errores. No se vacía.</param>
        public LevelDefinition? ToDefinition(List<string> errors)
        {
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            var own = new List<string>();
            LevelDefinition? level = Build(own);

            // 📖 Regla 10: el parser y el validador no saben de qué asset viene el mapa. El
            //    nombre del asset es el que se busca en la ventana Project.
            string label = string.IsNullOrWhiteSpace(_displayName) ? $"({name})" : $"{_displayName} ({name})";
            foreach (string error in own)
                errors.Add($"{label}: {error}");

            return own.Count == 0 ? level : null;
        }

        private LevelDefinition? Build(List<string> errors)
        {
            bool speedOk = CheckSpeed(errors);

            if (!LevelMapParser.TryParse(_map, out LevelMap? map, errors))
                return null;

            // 📖 El validador no mira la velocidad: con una velocidad que no sirve se valida
            //    igual el resto (con una curva cualquiera) para mostrar todos los errores juntos.
            SpeedCurve speed = speedOk
                ? new SpeedCurve(_baseTicksPerSecond, _speedPerFood, _maxTicksPerSecond)
                : new SpeedCurve(1f, 0f, 1f);

            var level = new LevelDefinition(_displayName ?? string.Empty, map, _startDirection, _initialLength, _foodTarget, speed);
            LevelValidator.Validate(level, AsciiFrame.MaxLevelWidth, AsciiFrame.MaxLevelHeight, errors);
            return level;
        }

        /// <summary>Lo que haría explotar a <see cref="SpeedCurve"/>, dicho como error del nivel.</summary>
        private bool CheckSpeed(List<string> errors)
        {
            int before = errors.Count;

            if (_baseTicksPerSecond <= 0f)
                errors.Add($"La velocidad base ({_baseTicksPerSecond}) tiene que ser mayor que 0.");
            if (_speedPerFood < 0f)
                errors.Add($"La aceleración por manzana ({_speedPerFood}) no puede ser negativa.");
            if (_maxTicksPerSecond < _baseTicksPerSecond)
                errors.Add($"El tope de velocidad ({_maxTicksPerSecond}) está debajo de la velocidad base ({_baseTicksPerSecond}).");

            return errors.Count == before;
        }

        private static string BuildDefaultMap()
        {
            var text = new StringBuilder((DefaultWidth + 3) * (DefaultHeight + 2));
            string wall = new string(LevelMapParser.Wall, DefaultWidth + 2);

            text.Append(wall).Append('\n');
            for (int y = 0; y < DefaultHeight; y++)
            {
                text.Append(LevelMapParser.Wall);
                for (int x = 0; x < DefaultWidth; x++)
                    text.Append(x == DefaultWidth / 2 && y == DefaultHeight / 2 ? LevelMapParser.Head : LevelMapParser.Floor);
                text.Append(LevelMapParser.Wall).Append('\n');
            }

            return text.Append(wall).ToString();
        }
    }
}
