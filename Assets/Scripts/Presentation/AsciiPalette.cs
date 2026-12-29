using System;
using UnityEngine;

namespace Vibora.Presentation
{
    /// <summary>Qué puede haber en una celda, desde el punto de vista de quien dibuja.</summary>
    public enum CellKind : byte
    {
        Empty = 0,
        Wall = 1,
        SnakeBody = 2,
        SnakeHead = 3,
        Food = 4,

        /// <summary>La víbora después de perder. Es el único feedback visual del game over.</summary>
        SnakeDead = 5,

        /// <summary>El texto del score escrito sobre el marco.</summary>
        Hud = 6,

        Ray = 7,

        /// <summary>El texto de los menús que no está elegido. El elegido usa <see cref="Hud"/>.</summary>
        MenuText = 8,

        // 📖 Los efectos de comer (docs/specs/recoleccion-de-manzanas.md). Van al final: los
        //    valores de arriba no cambian.

        /// <summary>El anillo de comer, cerca de donde se comió la manzana.</summary>
        EatRingNear = 9,

        /// <summary>El anillo de comer, a media distancia.</summary>
        EatRingMid = 10,

        /// <summary>El anillo de comer, por apagarse.</summary>
        EatRingFar = 11,

        /// <summary>El bocado ya digerido. Sin digerir se dibuja como <see cref="Food"/>.</summary>
        EatDigest = 12,

        /// <summary>La cabeza en el instante en que come.</summary>
        EatHead = 13,

        /// <summary>La manzana nueva, primer paso de su aparición.</summary>
        FoodSeed = 14,

        /// <summary>La manzana nueva, segundo paso. Después es <see cref="Food"/>.</summary>
        FoodSprout = 15,

        /// <summary>El anillo que se cierra sobre la manzana nueva, al llegar a ella.</summary>
        FoodRingNear = 16,

        /// <summary>El anillo de la manzana nueva, a media fuerza.</summary>
        FoodRingMid = 17,

        /// <summary>El anillo de la manzana nueva, por apagarse.</summary>
        FoodRingFar = 18
    }

    /// <summary>Los degradés entre colores de la paleta, para los efectos que se apagan de a poco.</summary>
    public enum ColorRamp : byte
    {
        /// <summary>Del piso al anillo de comer: lejos, medio y cerca.</summary>
        EatRing = 0,

        /// <summary>Del cuerpo a la manzana.</summary>
        BiteWhole = 1,

        /// <summary>Del cuerpo al bocado digerido.</summary>
        BiteDigested = 2,

        /// <summary>De la cabeza a la cabeza que come.</summary>
        EatHead = 3,

        /// <summary>Del HUD a la manzana: el contador que destella.</summary>
        Counter = 4,

        /// <summary>De la manzana al HUD: la manzana nueva que destella.</summary>
        NewFood = 5,

        /// <summary>Del piso al anillo de la manzana nueva: lejos, medio y cerca.</summary>
        FoodRing = 6
    }

    /// <summary>Un carácter y su color.</summary>
    [Serializable]
    public struct GlyphStyle
    {
        // 📖 Unity NO serializa char. Por eso esto es string y se usa el primer carácter:
        //    es una limitación real del serializador, no una elección de diseño.
        [SerializeField] private string _glyph;
        [SerializeField] private Color _color;

        public GlyphStyle(string glyph, Color color)
        {
            _glyph = glyph;
            _color = color;
        }

        public char Glyph => string.IsNullOrEmpty(_glyph) ? ' ' : _glyph[0];

        public Color Color => _color;
    }

    /// <summary>
    /// La paleta del juego: qué carácter y qué color le toca a cada cosa.
    /// </summary>
    /// <remarks>
    /// ScriptableObject y no constantes en el código: podés cambiar la estética entera
    /// desde el Inspector, en pleno Play, sin recompilar ni reiniciar la partida.
    /// </remarks>
    [CreateAssetMenu(fileName = "AsciiPalette", menuName = "Vibora/Paleta ASCII")]
    public sealed class AsciiPalette : ScriptableObject
    {
        [SerializeField] private GlyphStyle _empty = new GlyphStyle(".", new Color(0.16f, 0.18f, 0.22f));
        [SerializeField] private GlyphStyle _wall = new GlyphStyle("#", new Color(0.35f, 0.38f, 0.45f));
        [SerializeField] private GlyphStyle _snakeBody = new GlyphStyle("o", new Color(0.18f, 0.80f, 0.44f));
        [SerializeField] private GlyphStyle _snakeHead = new GlyphStyle("@", new Color(0.60f, 1.00f, 0.60f));
        [SerializeField] private GlyphStyle _food = new GlyphStyle("*", new Color(1.00f, 0.25f, 0.21f));
        [SerializeField] private GlyphStyle _snakeDead = new GlyphStyle("x", new Color(0.55f, 0.14f, 0.14f));
        [SerializeField] private GlyphStyle _hud = new GlyphStyle(" ", new Color(1.00f, 0.90f, 0.40f));
        [SerializeField] private GlyphStyle _ray = new GlyphStyle(".", new Color(0.60f, 1.00f, 0.60f));

        // 📖 El glifo no se usa: las letras salen de los textos del menú. Solo importa el color.
        [SerializeField] private GlyphStyle _menuText = new GlyphStyle(" ", Color.white);

        [Header("Comer una manzana")]
        [Tooltip("Los anillos que se abren donde se comió: cerca, a media distancia y lejos.")]
        [SerializeField] private GlyphStyle _eatRingNear = new GlyphStyle("o", new Color(1.00f, 0.30f, 1.00f));
        [SerializeField] private GlyphStyle _eatRingMid = new GlyphStyle("°", new Color(1.00f, 0.00f, 0.80f));
        [SerializeField] private GlyphStyle _eatRingFar = new GlyphStyle("·", new Color(0.72f, 0.20f, 0.85f));

        [Tooltip("El anillo que se cierra sobre la manzana nueva: al llegar, a media fuerza y por apagarse.")]
        [SerializeField] private GlyphStyle _foodRingNear = new GlyphStyle("o", new Color(1.00f, 0.05f, 0.00f));
        [SerializeField] private GlyphStyle _foodRingMid = new GlyphStyle("°", new Color(1.00f, 0.45f, 0.20f));
        [SerializeField] private GlyphStyle _foodRingFar = new GlyphStyle("·", new Color(0.85f, 0.25f, 0.12f));

        [Tooltip("El bocado que baja por el cuerpo, ya digerido. Antes se ve como la manzana.")]
        [SerializeField] private GlyphStyle _eatDigest = new GlyphStyle("O", new Color(0.70f, 1.00f, 0.50f));

        [Tooltip("La cabeza en el instante en que come.")]
        [SerializeField] private GlyphStyle _eatHead = new GlyphStyle("@", new Color(1.00f, 0.05f, 0.00f));

        [Tooltip("La manzana nueva al aparecer: primero la semilla, después el brote.")]
        [SerializeField] private GlyphStyle _foodSeed = new GlyphStyle("·", new Color(1.00f, 0.05f, 0.00f));
        [SerializeField] private GlyphStyle _foodSprout = new GlyphStyle("+", new Color(1.00f, 0.05f, 0.00f));

        /// <summary>Cuántos <see cref="CellKind"/> hay. Sirve para dimensionar tablas indexadas por tipo.</summary>
        // 📖 Se calcula del enum y no se escribe a mano: antes era un 8 fijo, y agregar un
        //    tipo sin actualizarlo rompía el cache. Ahora no hay número que olvidarse.
        public static readonly int KindCount = Enum.GetValues(typeof(CellKind)).Length;

        /// <summary>Cuántos tonos tiene cada <see cref="ColorRamp"/>.</summary>
        public const int ShadeSteps = 12;

        private static readonly int RampCount = Enum.GetValues(typeof(ColorRamp)).Length;

        /// <summary>Cuántos colores hay: uno por <see cref="CellKind"/> más los tonos de los degradés.</summary>
        public static readonly int ColorCount = KindCount + RampCount * ShadeSteps;

        // 📖 Los strings de color se calculan UNA vez y se guardan. ColorUtility genera
        //    un string nuevo en cada llamada: hacerlo por celda serían 1000 strings por
        //    tick tirados a la basura. 🔴GC
        private string[]? _hexCache;

        public char GlyphOf(CellKind kind) => StyleOf(kind).Glyph;

        /// <summary>
        /// El tono de un degradé, para pintar una celda del canvas con él. No tiene glifo propio:
        /// lo elige quien pinta.
        /// </summary>
        /// <param name="amount">De 0 (el color de base) a 1 (el del efecto).</param>
        /// <remarks>
        /// 📖 Los tonos son valores de <see cref="CellKind"/> después del último con nombre: así el
        /// canvas y el serializador los tratan como un color más y no cambian.
        /// </remarks>
        public static CellKind Shade(ColorRamp ramp, float amount)
        {
            int step = Math.Max(0, Math.Min(ShadeSteps - 1, (int)Math.Ceiling(amount * ShadeSteps) - 1));
            return (CellKind)(KindCount + (int)ramp * ShadeSteps + step);
        }

        /// <summary>El color como "#RRGGBB", listo para meter en un tag de TMP.</summary>
        /// <param name="kind">Un tipo de celda o un tono de <see cref="Shade"/>.</param>
        public string HexOf(CellKind kind)
        {
            // 📖 Se chequea el LARGO, no solo si es null: si algún día se agrega un
            //    CellKind, un cache viejo del tamaño anterior explotaría al pedir el
            //    último. Pasó exactamente eso al agregar SnakeDead.
            if (_hexCache == null || _hexCache.Length != ColorCount)
                RebuildCache();

            return _hexCache![(int)kind];
        }

        private GlyphStyle StyleOf(CellKind kind) => kind switch
        {
            CellKind.Wall => _wall,
            CellKind.SnakeBody => _snakeBody,
            CellKind.SnakeHead => _snakeHead,
            CellKind.Food => _food,
            CellKind.SnakeDead => _snakeDead,
            CellKind.Hud => _hud,
            CellKind.Ray => _ray,
            CellKind.MenuText => _menuText,
            CellKind.EatRingNear => _eatRingNear,
            CellKind.EatRingMid => _eatRingMid,
            CellKind.EatRingFar => _eatRingFar,
            CellKind.FoodRingNear => _foodRingNear,
            CellKind.FoodRingMid => _foodRingMid,
            CellKind.FoodRingFar => _foodRingFar,
            CellKind.EatDigest => _eatDigest,
            CellKind.EatHead => _eatHead,
            CellKind.FoodSeed => _foodSeed,
            CellKind.FoodSprout => _foodSprout,
            _ => _empty
        };

        private void OnEnable() => RebuildCache();

        // 📖 Al tocar un color en el Inspector hay que rearmar el cache, o seguirías
        //    viendo el color viejo hasta reiniciar.
        private void OnValidate() => RebuildCache();

        private void RebuildCache()
        {
            // 📖 Mismo motivo: reasignar si el largo no corresponde, no solo si es null.
            if (_hexCache == null || _hexCache.Length != ColorCount)
                _hexCache = new string[ColorCount];

            for (int i = 0; i < KindCount; i++)
                _hexCache[i] = "#" + ColorUtility.ToHtmlStringRGB(StyleOf((CellKind)i).Color);

            for (int ramp = 0; ramp < RampCount; ramp++)
            {
                // 📖 El último tono es exactamente el color del efecto; el de base no hace falta.
                for (int step = 0; step < ShadeSteps; step++)
                    _hexCache[KindCount + ramp * ShadeSteps + step] =
                        "#" + ColorUtility.ToHtmlStringRGB(ShadeColor((ColorRamp)ramp, (step + 1f) / ShadeSteps));
            }
        }

        private Color ShadeColor(ColorRamp ramp, float amount) => ramp switch
        {
            ColorRamp.BiteWhole => Color.Lerp(_snakeBody.Color, _food.Color, amount),
            ColorRamp.BiteDigested => Color.Lerp(_snakeBody.Color, _eatDigest.Color, amount),
            ColorRamp.EatHead => Color.Lerp(_snakeHead.Color, _eatHead.Color, amount),
            // 📖 Rojo sobre amarillo y al revés: contrastan. Con blanco no se notaba, porque es casi
            //    igual de brillante que el amarillo del HUD y es el color del piso.
            ColorRamp.Counter => Color.Lerp(_hud.Color, _food.Color, amount),
            ColorRamp.NewFood => Color.Lerp(_food.Color, _hud.Color, amount),
            ColorRamp.FoodRing => RingColor(_foodRingFar.Color, _foodRingMid.Color, _foodRingNear.Color, amount),
            _ => RingColor(_eatRingFar.Color, _eatRingMid.Color, _eatRingNear.Color, amount)
        };

        /// <summary>Un anillo pasa por cuatro colores en partes iguales: piso, lejos, medio y cerca.</summary>
        private Color RingColor(Color far, Color mid, Color near, float amount)
        {
            float position = amount * 3f;

            if (position <= 1f)
                return Color.Lerp(_empty.Color, far, position);

            return position <= 2f
                ? Color.Lerp(far, mid, position - 1f)
                : Color.Lerp(mid, near, position - 2f);
        }
    }
}
