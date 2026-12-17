using UnityEngine;

namespace Vibora.Infrastructure
{
    /// <summary>
    /// Decide si el puntero se movió desde la lectura anterior. La primera lectura después
    /// de un <see cref="Reset"/> no cuenta como movimiento.
    /// </summary>
    /// <remarks>
    /// 📖 Por qué la primera no cuenta: al terminar la intro el mouse ya está en algún lado.
    /// Si esa primera posición contara como movimiento, el menú elegiría lo que haya debajo
    /// del cursor sin que el jugador tocara nada, y le robaría la selección al teclado.
    /// Clase aparte y sin Input System para poder testearla sola.
    /// </remarks>
    public sealed class PointerMotion
    {
        private Vector2 _last;
        private bool _hasLast;

        /// <summary>Registra una posición. Devuelve true solo si es distinta de la anterior.</summary>
        public bool Update(Vector2 position)
        {
            bool moved = _hasLast && position != _last;

            _last = position;
            _hasLast = true;

            return moved;
        }

        /// <summary>Olvida la última posición: la próxima lectura vuelve a ser "la primera".</summary>
        public void Reset() => _hasLast = false;
    }
}
