using TMPro;

namespace Vibora.Presentation
{
    /// <summary>
    /// Lee de TMP dónde quedó dibujada la grilla de caracteres, para el mouse.
    /// </summary>
    /// <remarks>
    /// 📖 No se calcula con "filas × alto de línea" a mano: TMP centra el bloque de texto
    /// usando la ascendente y la descendente de la fuente, y una cuenta propia quedaría
    /// corrida unos píxeles. Se mide lo que TMP realmente hizo (textInfo), después de
    /// generar la malla. Riesgo anotado en la spec: "el mouse queda corrido por cómo TMP
    /// mide las líneas".
    /// </remarks>
    public static class TmpGridGeometry
    {
        /// <summary>
        /// Saca la geometría del texto ya generado. Requiere que el texto tenga exactamente
        /// <paramref name="rows"/> líneas de al menos <paramref name="columns"/> caracteres.
        /// </summary>
        /// <returns>false si TMP todavía no generó ese texto (por ejemplo, antes del primer SetText).</returns>
        public static bool TryRead(TMP_TextInfo? textInfo, int columns, int rows, out AsciiGridGeometry geometry)
        {
            geometry = default;

            if (textInfo == null || columns <= 0 || rows <= 0 || textInfo.lineCount != rows)
                return false;

            TMP_LineInfo first = textInfo.lineInfo[0];
            TMP_LineInfo last = textInfo.lineInfo[rows - 1];

            // 📖 characterInfo no incluye los tags de color: cuenta solo los caracteres
            //    que se ven (y los espacios y el salto de línea).
            if (first.characterCount < columns)
                return false;

            int firstIndex = first.firstCharacterIndex;
            TMP_CharacterInfo firstChar = textInfo.characterInfo[firstIndex];
            TMP_CharacterInfo lastChar = textInfo.characterInfo[firstIndex + columns - 1];

            float ascent = first.ascender - first.baseline;

            geometry = AsciiGridGeometry.FromLines(
                firstChar.origin, lastChar.xAdvance, columns,
                first.baseline, last.baseline,
                ascent, first.baseline - first.descender,
                rows, CapHeight(textInfo, ascent));

            return geometry.IsValid;
        }

        /// <summary>
        /// Alto de las mayúsculas en las unidades del rect, para la banda del mouse (B04).
        /// </summary>
        /// <remarks>
        /// 📖 La fuente da el alto de las mayúsculas y la ascendente en sus propias unidades.
        /// La escala a las del rect sale de la ascendente que midió TMP en la línea, así no
        /// depende de cómo TMP escala el tamaño de fuente por dentro.
        /// </remarks>
        /// <returns>0 si la fuente no lo dice: el mouse cuenta la fila entera, como antes.</returns>
        private static float CapHeight(TMP_TextInfo textInfo, float ascent)
        {
            TMP_FontAsset? font = textInfo.textComponent != null ? textInfo.textComponent.font : null;

            if (font == null || font.faceInfo.ascentLine <= 0f || font.faceInfo.capLine <= 0f)
                return 0f;

            return font.faceInfo.capLine * ascent / font.faceInfo.ascentLine;
        }
    }
}
