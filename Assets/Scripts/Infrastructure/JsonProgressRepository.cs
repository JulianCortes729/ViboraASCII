using System;
using System.IO;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Infrastructure
{
    /// <summary>
    /// Guarda el avance de la campaña en <c>progress.json</c>: <c>{"version":1,"highest":3,"completed":false}</c>.
    /// Es el adaptador de <see cref="IProgressRepository"/> contra el disco.
    /// </summary>
    /// <remarks>
    /// 🧩 Calcado de <see cref="JsonSettingsRepository"/>: archivo propio, tolera que falte, esté
    /// vacío o roto, y no recorta (recorta <see cref="LevelProgression"/>, que conoce el catálogo).
    /// 📖 Lleva versión porque es el formato que va a crecer (selección de niveles, récords por
    /// nivel). Hoy solo se escribe: un archivo de otra versión se lee igual con los campos que
    /// entiende.
    /// </remarks>
    public sealed class JsonProgressRepository : IProgressRepository
    {
        public const int FormatVersion = 1;

        // 📖 Un valor que ningún archivo razonable trae: si después de leer sigue acá, el campo
        //    no estaba. Sin esto, "{}" se leería como highest 0 y no avisaría que está roto.
        private const int Missing = int.MinValue;

        [Serializable]
        private sealed class Data
        {
            // 📖 El orden de los campos es el orden del JSON que escribe JsonUtility.
            public int version = FormatVersion;
            public int highest = Missing;
            public bool completed;
        }

        private readonly string _savePath;

        /// <param name="savePath">Ruta completa del archivo. La decide el composition root.</param>
        public JsonProgressRepository(string savePath)
        {
            if (string.IsNullOrWhiteSpace(savePath))
                throw new ArgumentException("La ruta del archivo de progreso no puede estar vacía.", nameof(savePath));

            _savePath = savePath;
        }

        public bool TryLoad(out LevelProgress progress)
        {
            progress = default;

            // 📖 Que no exista no es un error: es la primera partida.
            if (!File.Exists(_savePath))
                return false;

            try
            {
                var data = new Data();
                // 📖 FromJsonOverwrite y no FromJson: los campos que no aparecen conservan su valor,
                //    y así el centinela de highest sobrevive.
                JsonUtility.FromJsonOverwrite(File.ReadAllText(_savePath), data);

                if (data.highest == Missing)
                {
                    Debug.LogWarning($"[{nameof(JsonProgressRepository)}] El archivo no tiene highest ({_savePath}). Se arranca desde el nivel 1.");
                    return false;
                }

                progress = new LevelProgress(data.highest, data.completed);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{nameof(JsonProgressRepository)}] No se pudo leer el progreso ({_savePath}): {e.Message}");
                return false;
            }
        }

        public void Save(LevelProgress progress)
        {
            try
            {
                var data = new Data { highest = progress.Highest, completed = progress.Completed };
                File.WriteAllText(_savePath, JsonUtility.ToJson(data));
            }
            catch (Exception e)
            {
                // 📖 Corre al completar un nivel. Un progreso que no se guardó molesta; una
                //    excepción en medio de la celebración rompe el juego.
                Debug.LogWarning($"[{nameof(JsonProgressRepository)}] No se pudo guardar el progreso ({_savePath}): {e.Message}");
            }
        }
    }
}
