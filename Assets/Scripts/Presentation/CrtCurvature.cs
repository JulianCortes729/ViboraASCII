namespace Vibora.Presentation
{
    /// <summary>
    /// La curva del vidrio de la pantalla CRT: qué punto de la imagen se ve en cada punto de la
    /// pantalla. Es para el mouse, que tiene que elegir lo que se ve debajo del puntero.
    /// </summary>
    /// <remarks>
    /// C# puro. ⚠️ Es la misma cuenta que <c>ToImage</c> en <c>Assets/Shaders/CrtScreen.shader</c>
    /// (regla 3 de la spec de la pantalla CRT): si cambia una, cambia la otra. CrtShaderTests las
    /// compara punto por punto.
    /// 📖 El shader va de la pantalla a la imagen, porque cada píxel pregunta qué tiene que mostrar.
    /// El puntero también está en la pantalla, así que no hay que invertir nada.
    /// </remarks>
    public static class CrtCurvature
    {
        /// <param name="x">Posición en la pantalla: -1 es el borde izquierdo y 1, el derecho.</param>
        /// <param name="y">Posición en la pantalla: -1 y 1 son los bordes de abajo y de arriba.</param>
        /// <param name="curvature">Cuánto se corre la esquina, en partes de media pantalla. 0 = vidrio plano.</param>
        /// <param name="imageX">Posición en la imagen. Más allá de -1 o 1 no hay imagen: es la esquina negra.</param>
        /// <param name="imageY">Posición en la imagen, con las mismas unidades.</param>
        public static void ToImage(float x, float y, float curvature, out float imageX, out float imageY)
        {
            imageX = x * (1f + curvature * y * y);
            imageY = y * (1f + curvature * x * x);
        }
    }
}
