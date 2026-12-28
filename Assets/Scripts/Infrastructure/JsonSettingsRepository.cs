using System;
using System.IO;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Infrastructure
{
    /// <summary>
    /// Guarda la configuración del jugador en un archivo JSON. Es el adaptador del puerto
    /// <see cref="ISettingsRepository"/> contra el disco de verdad.
    /// </summary>
    /// <remarks>
    /// 🧩 Archivo propio y no un campo más en progress.json: tienen ciclos de vida distintos
    ///    (el progreso cambia al completar un nivel, el volumen en Opciones) y un archivo
    ///    corrupto no debe arrastrar al otro.
    /// </remarks>
    public sealed class JsonSettingsRepository : ISettingsRepository
    {
        // 📖 Un valor que ningún JSON razonable trae: si después de leer sigue acá, el campo
        //    no estaba en el archivo. Sin esto, "{}" se leería como volumen 0 (silencio).
        private const int Missing = int.MinValue;

        [Serializable]
        private sealed class Data
        {
            public int sfxVolume = Missing;
        }

        private readonly string _savePath;

        /// <param name="savePath">Ruta completa del archivo. La decide el composition root, no esta clase.</param>
        public JsonSettingsRepository(string savePath)
        {
            if (string.IsNullOrWhiteSpace(savePath))
                throw new ArgumentException("La ruta del archivo de configuración no puede estar vacía.", nameof(savePath));

            _savePath = savePath;
        }

        public bool TryLoad(out GameSettings settings)
        {
            settings = default;

            // 📖 Que no exista no es un error: nadie tocó Opciones todavía.
            if (!File.Exists(_savePath))
                return false;

            try
            {
                var data = new Data();
                // 📖 FromJsonOverwrite y no FromJson: la documentación garantiza que los campos
                //    que no aparecen en el JSON conservan su valor. Así el centinela sobrevive.
                JsonUtility.FromJsonOverwrite(File.ReadAllText(_savePath), data);

                if (data.sfxVolume == Missing)
                {
                    Debug.LogWarning($"[{nameof(JsonSettingsRepository)}] El archivo no tiene sfxVolume ({_savePath}). Se usa el volumen por defecto.");
                    return false;
                }

                // 📖 No se recorta acá: el rango 0-10 es una regla del juego y la aplica SfxVolume.
                settings = new GameSettings(data.sfxVolume);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{nameof(JsonSettingsRepository)}] No se pudo leer la configuración ({_savePath}): {e.Message}");
                return false;
            }
        }

        public void Save(GameSettings settings)
        {
            try
            {
                File.WriteAllText(_savePath, JsonUtility.ToJson(new Data { sfxVolume = settings.SfxVolume }));
            }
            catch (Exception e)
            {
                // 📖 Corre cuando el jugador mueve la barra de volumen. Un volumen que no se
                //    guardó molesta; una excepción en el menú lo rompe.
                Debug.LogWarning($"[{nameof(JsonSettingsRepository)}] No se pudo guardar la configuración ({_savePath}): {e.Message}");
            }
        }
    }
}
