using System;
using System.Collections.Generic;

namespace Vibora.Core
{
    /// <summary>Qué pasa al completar un nivel.</summary>
    public readonly struct LevelAdvance
    {
        public LevelAdvance(int nextLevel, bool campaignCompleted)
        {
            NextLevel = nextLevel;
            CampaignCompleted = campaignCompleted;
        }

        /// <summary>Índice del nivel que sigue, o -1 si se completó el último.</summary>
        public int NextLevel { get; }

        /// <summary>true si el nivel completado era el último del catálogo.</summary>
        public bool CampaignCompleted { get; }
    }

    /// <summary>
    /// La campaña: en qué nivel se está, hasta cuál se llegó y si se completó. Guarda el avance.
    /// Reglas 19 a 24 de docs/specs/sistema-de-niveles.md.
    /// </summary>
    /// <remarks>
    /// 🧩 Solo sabe de posiciones en el catálogo y de guardar. No sabe de víboras, estados ni
    /// menús: <c>MenuFlow</c> la lee y <c>GameBootstrap</c> llama a <see cref="Select"/> y a
    /// <see cref="CompleteCurrent"/>. Al morir no se toca (regla 17).
    /// </remarks>
    public sealed class LevelProgression
    {
        private readonly IReadOnlyList<LevelDefinition> _levels;
        private readonly IProgressRepository _repository;

        /// <param name="levels">Los niveles en orden de juego, ya validados. Al menos uno.</param>
        /// <param name="repository">Dónde se lee y se guarda el avance.</param>
        public LevelProgression(IReadOnlyList<LevelDefinition> levels, IProgressRepository repository)
        {
            _levels = levels ?? throw new ArgumentNullException(nameof(levels));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));

            if (levels.Count == 0)
                throw new ArgumentException("La campaña necesita al menos un nivel.", nameof(levels));

            // 📖 Regla 23: lo del disco no es confiable. Un highest fuera de rango se recorta (un 99
            //    es el último; un negativo, el primero) en vez de romper el arranque.
            if (_repository.TryLoad(out LevelProgress progress))
            {
                Highest = Math.Clamp(progress.Highest, 0, levels.Count - 1);
                Completed = progress.Completed;
            }

            // 📖 Se arranca parado en el más lejano: es lo que ofrece CONTINUAR y lo que dice el
            //    HUD del menú (NIVEL n/8).
            Current = Highest;
        }

        /// <summary>Cuántos niveles tiene la campaña.</summary>
        public int Count => _levels.Count;

        /// <summary>Índice (desde 0) del nivel que se juega o se va a jugar.</summary>
        public int Current { get; private set; }

        /// <summary>Índice del nivel más lejano habilitado.</summary>
        public int Highest { get; private set; }

        /// <summary>Si alguna vez se completó el último nivel.</summary>
        public bool Completed { get; private set; }

        public LevelDefinition CurrentLevel => _levels[Current];

        /// <summary>Si el nivel actual es el último del catálogo.</summary>
        public bool IsLast => Current == _levels.Count - 1;

        /// <summary>
        /// Si hay algo que continuar: con progreso, JUGAR ofrece CONTINUAR o DESDE EL NIVEL 1
        /// (regla 22); sin progreso arranca el nivel 1 directamente.
        /// </summary>
        public bool HasProgress => Highest > 0;

        /// <summary>Elige el nivel a jugar: CONTINUAR, DESDE EL NIVEL 1 o el que sigue. No guarda nada.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Si el nivel no está habilitado.</exception>
        public void Select(int index)
        {
            if (index < 0 || index > Highest)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Hay que elegir un nivel habilitado: de 0 a {Highest}.");

            Current = index;
        }

        /// <summary>
        /// Marca el nivel actual como completado y guarda en el acto (regla 20: antes de la
        /// celebración, así cerrar en el cartel no pierde nada). No cambia <see cref="Current"/>:
        /// el siguiente se elige con <see cref="Select"/> cuando el jugador aprieta SEGUIR.
        /// </summary>
        public LevelAdvance CompleteCurrent()
        {
            if (IsLast)
            {
                // 📖 Regla 21: el último deja highest en el último y marca la campaña completa.
                SaveIfChanged(Current, completed: true);
                return new LevelAdvance(-1, campaignCompleted: true);
            }

            int next = Current + 1;
            SaveIfChanged(Math.Max(Highest, next), Completed);
            return new LevelAdvance(next, campaignCompleted: false);
        }

        // 📖 Rejugar un nivel ya pasado no cambia nada: no hace falta escribir el disco.
        private void SaveIfChanged(int highest, bool completed)
        {
            highest = Math.Max(Highest, highest);
            completed |= Completed;

            if (highest == Highest && completed == Completed)
                return;

            Highest = highest;
            Completed = completed;
            _repository.Save(new LevelProgress(Highest, Completed));
        }
    }
}
