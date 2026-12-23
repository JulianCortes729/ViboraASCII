using System;
using System.Collections.Generic;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Infrastructure
{
    /// <summary>Los niveles en el orden en que se juegan.</summary>
    /// <remarks>
    /// 📖 Regla 24 de docs/specs/sistema-de-niveles.md: solo se agregan niveles al final. El
    /// progreso guarda una posición en esta lista, no un nombre: reordenarla cambia qué nivel
    /// "ya pasó" el jugador.
    /// </remarks>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Vibora/Catálogo de niveles")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [Tooltip("En orden de juego. Los nuevos van al final: el progreso guardado es una posición en esta lista.")]
        [SerializeField] private LevelAsset?[] _levels = Array.Empty<LevelAsset?>();

        public int Count => _levels.Length;

        /// <summary>El asset en la posición <paramref name="index"/> (desde 0); null si el lugar quedó vacío.</summary>
        public LevelAsset? this[int index] => _levels[index];

        /// <summary>
        /// Convierte todos los niveles. Devuelve false si alguno no sirve o el catálogo está
        /// vacío, con todos los errores juntos. Reserva memoria: una vez, al cargar.
        /// </summary>
        /// <param name="definitions">Donde se agregan los niveles que sirven, en orden.</param>
        /// <param name="errors">Donde se agregan los errores. No se vacía.</param>
        public bool TryGetDefinitions(List<LevelDefinition> definitions, List<string> errors)
        {
            if (definitions == null)
                throw new ArgumentNullException(nameof(definitions));
            if (errors == null)
                throw new ArgumentNullException(nameof(errors));

            int errorsBefore = errors.Count;

            if (_levels.Length == 0)
                errors.Add($"El catálogo {name} no tiene niveles.");

            for (int i = 0; i < _levels.Length; i++)
            {
                LevelAsset? asset = _levels[i];

                // 📖 Un lugar vacío correría todos los niveles de después: es un error, no se saltea.
                if (asset == null)
                {
                    errors.Add($"El lugar {i + 1} del catálogo {name} está vacío.");
                    continue;
                }

                LevelDefinition? level = asset.ToDefinition(errors);
                if (level != null)
                    definitions.Add(level);
            }

            return errors.Count == errorsBefore;
        }
    }
}
