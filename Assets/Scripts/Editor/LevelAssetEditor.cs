using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Vibora.Core;
using Vibora.Infrastructure;

namespace Vibora.Editor
{
    /// <summary>
    /// El Inspector de un <see cref="LevelAsset"/>: el mapa con la fuente del juego, para que los
    /// '.' y los '#' queden alineados como se van a ver, y debajo lo que dice el validador.
    /// </summary>
    /// <remarks>
    /// 📖 Tarea 18 de docs/specs/sistema-de-niveles.md. El <c>[TextArea]</c> de siempre usa una
    /// fuente proporcional: un '.' es más angosto que un '#' y las filas del mapa se desarman.
    /// 🧩 Valida con <see cref="LevelAsset.ToDefinition"/>, lo mismo que el juego al arrancar y que
    /// <c>LevelCatalogTests</c>: no hay una segunda copia de las reglas.
    /// 🟡PERF Validar arma el mapa entero: se hace al abrir el asset, al cambiar un campo y al
    /// deshacer, no en cada repintado del Inspector.
    /// </remarks>
    [CustomEditor(typeof(LevelAsset))]
    public sealed class LevelAssetEditor : UnityEditor.Editor
    {
        private const string MapField = "_map";
        private const string FontPath = "Assets/Fonts/CASCADIAMONO.TTF";
        private const int MapFontSize = 12;

        private readonly List<string> _errors = new List<string>();
        private string _report = "";
        private bool _valid;

        // 📖 Los estilos del Inspector solo existen mientras se dibuja: se arma en el primer OnInspectorGUI.
        private GUIStyle? _mapStyle;

        private void OnEnable()
        {
            Validate();
            Undo.undoRedoPerformed += Validate;
        }

        private void OnDisable() => Undo.undoRedoPerformed -= Validate;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            // 📖 Los campos en su orden de siempre; solo el mapa se dibuja distinto.
            SerializedProperty property = serializedObject.GetIterator();
            bool enterChildren = true;

            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;

                if (property.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.PropertyField(property);
                }
                else if (property.propertyPath == MapField)
                    DrawMap(property);
                else
                    EditorGUILayout.PropertyField(property, true);
            }

            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();

            if (changed)
                Validate();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(_report, _valid ? MessageType.Info : MessageType.Error);
        }

        /// <summary>
        /// Lo que dice el validador sobre el nivel: los errores, uno por línea, o un resumen si está bien.
        /// Pública y estática para comprobarla sin abrir el Inspector.
        /// </summary>
        /// <param name="errors">Se vacía y se llena con los errores del nivel.</param>
        /// <param name="valid">true si el nivel se puede jugar.</param>
        public static string Report(LevelAsset level, List<string> errors, out bool valid)
        {
            errors.Clear();
            LevelDefinition? definition = level.ToDefinition(errors);
            valid = definition != null;

            if (definition == null)
                return string.Join("\n", errors);

            GridModel grid = definition.Grid;
            return $"Nivel válido: {grid.Width}×{grid.Height} celdas, {grid.WalkableCount} transitables, " +
                   $"objetivo {definition.FoodTarget} manzanas, víbora de {definition.InitialLength}.";
        }

        private void Validate()
        {
            if (target is LevelAsset level)
                _report = Report(level, _errors, out _valid);
        }

        private void DrawMap(SerializedProperty map)
        {
            _mapStyle ??= CreateMapStyle();

            EditorGUILayout.LabelField(new GUIContent(map.displayName, map.tooltip));

            // 📖 Alto justo para todas las filas, más una de aire: sin barra de desplazamiento.
            string text = map.stringValue ?? "";
            int lines = 1;
            foreach (char character in text)
                lines += character == '\n' ? 1 : 0;

            float height = (lines + 1) * _mapStyle.lineHeight + _mapStyle.padding.vertical;

            EditorGUI.BeginChangeCheck();
            string edited = EditorGUILayout.TextArea(text, _mapStyle, GUILayout.Height(height));

            if (EditorGUI.EndChangeCheck())
                map.stringValue = edited;
        }

        private static GUIStyle CreateMapStyle()
        {
            var style = new GUIStyle(EditorStyles.textArea)
            {
                fontSize = MapFontSize,
                wordWrap = false,
            };

            // 📖 Sin la fuente (se movió o se renombró) queda la de siempre: se puede editar igual.
            Font? font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font != null)
                style.font = font;
            else
                Debug.LogWarning($"[{nameof(LevelAssetEditor)}] No encontré {FontPath}: el mapa se ve con la fuente del Inspector.");

            return style;
        }
    }
}
