using System;
using UnityEngine;

namespace Vibora.Presentation
{
    /// <summary>Un tono de onda cuadrada: nota, duración y volumen propio (0 a 1).</summary>
    [Serializable]
    public struct SfxTone
    {
        [SerializeField, Range(50f, 2000f)] private float _frequency;
        [SerializeField, Range(0.005f, 1f)] private float _duration;
        [SerializeField, Range(0f, 1f)] private float _volume;

        public SfxTone(float frequency, float duration, float volume)
        {
            _frequency = frequency;
            _duration = duration;
            _volume = volume;
        }

        /// <summary>La nota, en Hz.</summary>
        public float Frequency => _frequency;

        /// <summary>En segundos.</summary>
        public float Duration => _duration;

        /// <summary>Volumen propio del tono, que se multiplica por el del jugador.</summary>
        public float Volume => _volume;
    }

    /// <summary>Varias notas de onda cuadrada, una tras otra, en un solo clip: cada nota dura lo mismo.</summary>
    [Serializable]
    public struct SfxArpeggio
    {
        [SerializeField] private float[] _notes;
        [SerializeField, Range(0.01f, 0.3f)] private float _noteDuration;
        [SerializeField, Range(0f, 1f)] private float _volume;

        public SfxArpeggio(float[] notes, float noteDuration, float volume)
        {
            _notes = notes;
            _noteDuration = noteDuration;
            _volume = volume;
        }

        /// <summary>Las notas en Hz, de la primera a la última.</summary>
        public float[] Notes => _notes ?? Array.Empty<float>();

        /// <summary>Cuánto dura cada nota, en segundos.</summary>
        public float NoteDuration => _noteDuration;

        public float Volume => _volume;
    }

    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public sealed class SfxPlayer : MonoBehaviour
    {
        private AudioSource _audioSource = null!;

        // 📖 Fuente aparte para la prueba de volumen: una prueba nueva CORTA la anterior.
        //    Con PlayOneShot no se puede cortar un sonido suelto, y Stop() en la fuente
        //    principal cortaría todos los demás.
        private AudioSource _testSource = null!;

        private const int SampleRate = 44100;

        [Header("Frequency")]
        [Range(50f, 2000f)]
        [SerializeField] private float _frequencyClipEat = 880f;
        [Range(50f, 2000f)]
        [SerializeField] private float _frequencyClipRecord = 1320f;
        [Range(50f, 2000f)]
        [SerializeField] private float _frequencyClipDead = 160f;

        [Header("Duration")]
        [Range(0f, 1f)]
        [SerializeField] private float _durationClipEat = 0.06f;
        [Range(0f, 1f)]
        [SerializeField] private float _durationClipRecord = 0.25f;
        [Range(0f, 1f)]
        [SerializeField] private float _durationClipDead = 0.35f;

        // 📖 Valores de la tabla "Feedback" de docs/specs/sistema-de-menus.md. Confirmar,
        //    la prueba de volumen y SALIR reusan comer y morir, como dice la spec.
        [Header("Menús (Hz, segundos, volumen)")]
        [Tooltip("Cambiar el ítem elegido.")]
        [SerializeField] private SfxTone _toneMove = new SfxTone(660f, 0.02f, 0.5f);

        [Tooltip("Escape: volver a la pantalla anterior.")]
        [SerializeField] private SfxTone _toneBack = new SfxTone(440f, 0.05f, 0.8f);

        [SerializeField] private SfxTone _toneOpenPause = new SfxTone(330f, 0.05f, 0.8f);

        [Tooltip("Se abre el cartel de abandonar la partida.")]
        [SerializeField] private SfxTone _toneOpenConfirm = new SfxTone(260f, 0.10f, 0.8f);

        [Tooltip("Se quiso pasar del volumen 0 o 10.")]
        [SerializeField] private SfxTone _toneVolumeLimit = new SfxTone(220f, 0.03f, 0.6f);

        [Header("Intro (Hz, segundos, volumen)")]
        [Tooltip("Tic de las víboras que construyen el marco.")]
        [SerializeField] private SfxTone _toneIntroFrameTick = new SfxTone(1760f, 0.012f, 0.25f);

        [Tooltip("Las dos víboras se juntan y el marco queda cerrado.")]
        [SerializeField] private SfxTone _toneIntroFrameClose = new SfxTone(330f, 0.04f, 0.8f);

        [Tooltip("La línea central se parte en los dos bordes del panel.")]
        [SerializeField] private SfxTone _toneIntroPanelSplit = new SfxTone(440f, 0.04f, 0.8f);

        [Tooltip("Blip de la primera letra del título. Cada letra suma el paso de abajo.")]
        [SerializeField] private SfxTone _toneIntroLetter = new SfxTone(660f, 0.015f, 0.4f);

        [Tooltip("Cuántos Hz más aguda suena cada letra que la anterior.")]
        [SerializeField, Range(0f, 200f)] private float _introLetterStepHz = 44f;

        [Tooltip("El título se corre un instante.")]
        [SerializeField] private SfxTone _toneIntroGlitch = new SfxTone(110f, 0.03f, 0.8f);

        // 📖 Notas de las tablas "Celebración" y "Final" de docs/specs/sistema-de-niveles.md. Las
        //    duraciones y volúmenes no están en la spec: son un punto de partida para ajustar de oído.
        [Header("Niveles (Hz, segundos, volumen)")]
        [Tooltip("La ola de la celebración al completar un nivel.")]
        [SerializeField] private SfxArpeggio _levelCompleteArpeggio = new SfxArpeggio(new[] { 660f, 880f, 1320f }, 0.08f, 0.6f);

        [Tooltip("Destella la primera manzana del nivel nuevo, al terminar el barrido.")]
        [SerializeField] private SfxTone _toneLevelFirstFood = new SfxTone(660f, 0.03f, 0.6f);

        [Tooltip("El final de la campaña: la onda recorre el piso.")]
        [SerializeField] private SfxArpeggio _finaleArpeggio = new SfxArpeggio(new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.12f, 0.6f);

        private AudioClip _clipEat = null!;
        private AudioClip _clipRecord = null!;
        private AudioClip _clipDead = null!;
        private AudioClip _clipMove = null!;
        private AudioClip _clipBack = null!;
        private AudioClip _clipOpenPause = null!;
        private AudioClip _clipOpenConfirm = null!;
        private AudioClip _clipVolumeLimit = null!;
        private AudioClip _clipIntroFrameTick = null!;
        private AudioClip _clipIntroFrameClose = null!;
        private AudioClip _clipIntroPanelSplit = null!;
        private AudioClip _clipIntroGlitch = null!;
        private AudioClip _clipLevelComplete = null!;
        private AudioClip _clipLevelFirstFood = null!;
        private AudioClip _clipFinale = null!;

        // 📖 Un blip por letra del título, cada uno más agudo: se fabrican todos en Awake.
        private AudioClip[] _clipIntroLetters = null!;

        // 📖 No es [SerializeField]: el volumen lo elige el jugador en Opciones y llega por
        //    SetVolume desde el bootstrap. Un valor en el Inspector se pisaría en Start.
        private float _volume = 1f;

        /// <summary>Cuánto dura el sonido de morir: SALIR cierra la app cuando termina.</summary>
        public float QuitSoundDuration => _durationClipDead;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;

            _testSource = gameObject.AddComponent<AudioSource>();
            _testSource.playOnAwake = false;
            _testSource.outputAudioMixerGroup = _audioSource.outputAudioMixerGroup;

            // 📖 Todos los clips se fabrican una sola vez acá: en el menú no se crea nada.
            _clipEat = CrearTono("Eat", _frequencyClipEat, _durationClipEat);
            _clipRecord = CrearTono("Record", _frequencyClipRecord, _durationClipRecord);
            _clipDead = CrearTono("Dead", _frequencyClipDead, _durationClipDead);
            _clipMove = CrearTono("MenuMove", _toneMove.Frequency, _toneMove.Duration);
            _clipBack = CrearTono("MenuBack", _toneBack.Frequency, _toneBack.Duration);
            _clipOpenPause = CrearTono("MenuOpenPause", _toneOpenPause.Frequency, _toneOpenPause.Duration);
            _clipOpenConfirm = CrearTono("MenuOpenConfirm", _toneOpenConfirm.Frequency, _toneOpenConfirm.Duration);
            _clipVolumeLimit = CrearTono("MenuVolumeLimit", _toneVolumeLimit.Frequency, _toneVolumeLimit.Duration);
            _clipIntroFrameTick = CrearTono("IntroFrameTick", _toneIntroFrameTick.Frequency, _toneIntroFrameTick.Duration);
            _clipIntroFrameClose = CrearTono("IntroFrameClose", _toneIntroFrameClose.Frequency, _toneIntroFrameClose.Duration);
            _clipIntroPanelSplit = CrearTono("IntroPanelSplit", _toneIntroPanelSplit.Frequency, _toneIntroPanelSplit.Duration);
            _clipIntroGlitch = CrearTono("IntroGlitch", _toneIntroGlitch.Frequency, _toneIntroGlitch.Duration);
            _clipLevelComplete = CrearArpegio("LevelComplete", _levelCompleteArpeggio);
            _clipLevelFirstFood = CrearTono("LevelFirstFood", _toneLevelFirstFood.Frequency, _toneLevelFirstFood.Duration);
            _clipFinale = CrearArpegio("Finale", _finaleArpeggio);

            _clipIntroLetters = new AudioClip[TitleLetterCount()];
            for (int i = 0; i < _clipIntroLetters.Length; i++)
            {
                float frequency = _toneIntroLetter.Frequency + _introLetterStepHz * i;
                _clipIntroLetters[i] = CrearTono($"IntroLetter{i}", frequency, _toneIntroLetter.Duration);
            }
        }

        /// <summary>Cuántas letras tiene el título del menú principal (sin los espacios): una nota por letra.</summary>
        private static int TitleLetterCount()
        {
            int count = 0;
            foreach (char letter in MenuLayout.MainTitle)
                count += letter != ' ' ? 1 : 0;

            return count;
        }

        /// <summary>Ganancia de 0 a 1 para todos los efectos. Afecta a los que suenen desde ahora.</summary>
        public void SetVolume(float gain)
        {
            _volume = Mathf.Clamp01(gain);
        }

        [ContextMenu("Play Eat")]
        public void PlayEat()
        {
            PlayClip(_clipEat, 1f);
        }

        [ContextMenu("Play Record")]
        public void PlayRecord()
        {
            PlayClip(_clipRecord, 1f);
        }

        [ContextMenu("Play Dead")]
        public void PlayDead()
        {
            PlayClip(_clipDead, 1f);
        }

        /// <summary>Reproduce un sonido de los menús. <see cref="MenuSound.None"/> no hace nada.</summary>
        /// <param name="variant">Para el blip del título: qué letra (0 = la primera, la más grave).</param>
        public void Play(MenuSound sound, int variant = 0)
        {
            switch (sound)
            {
                case MenuSound.Move:
                    PlayClip(_clipMove, _toneMove.Volume);
                    break;
                case MenuSound.Confirm:
                    PlayClip(_clipEat, 1f);
                    break;
                case MenuSound.Back:
                    PlayClip(_clipBack, _toneBack.Volume);
                    break;
                case MenuSound.OpenPause:
                    PlayClip(_clipOpenPause, _toneOpenPause.Volume);
                    break;
                case MenuSound.OpenConfirm:
                    PlayClip(_clipOpenConfirm, _toneOpenConfirm.Volume);
                    break;
                case MenuSound.VolumeLimit:
                    PlayClip(_clipVolumeLimit, _toneVolumeLimit.Volume);
                    break;
                case MenuSound.VolumeTest:
                    PlayVolumeTest();
                    break;
                case MenuSound.Quit:
                    PlayClip(_clipDead, 1f);
                    break;
                case MenuSound.IntroFrameTick:
                    PlayClip(_clipIntroFrameTick, _toneIntroFrameTick.Volume);
                    break;
                case MenuSound.IntroFrameClose:
                    PlayClip(_clipIntroFrameClose, _toneIntroFrameClose.Volume);
                    break;
                case MenuSound.IntroPanelSplit:
                    PlayClip(_clipIntroPanelSplit, _toneIntroPanelSplit.Volume);
                    break;
                case MenuSound.IntroTitleLetter:
                    int letter = Mathf.Clamp(variant, 0, _clipIntroLetters.Length - 1);
                    PlayClip(_clipIntroLetters[letter], _toneIntroLetter.Volume);
                    break;
                case MenuSound.IntroGlitch:
                    PlayClip(_clipIntroGlitch, _toneIntroGlitch.Volume);
                    break;
                case MenuSound.IntroEat:
                    PlayClip(_clipEat, 1f);
                    break;
                case MenuSound.LevelCompleteArpeggio:
                    PlayClip(_clipLevelComplete, _levelCompleteArpeggio.Volume);
                    break;
                case MenuSound.LevelFirstFood:
                    PlayClip(_clipLevelFirstFood, _toneLevelFirstFood.Volume);
                    break;
                case MenuSound.FinaleArpeggio:
                    PlayClip(_clipFinale, _finaleArpeggio.Volume);
                    break;
            }
        }

        [ContextMenu("Play Level Complete")]
        private void PlayLevelCompleteFromMenu() => Play(MenuSound.LevelCompleteArpeggio);

        [ContextMenu("Play Level First Food")]
        private void PlayLevelFirstFoodFromMenu() => Play(MenuSound.LevelFirstFood);

        [ContextMenu("Play Finale")]
        private void PlayFinaleFromMenu() => Play(MenuSound.FinaleArpeggio);

        [ContextMenu("Play Menu Move")]
        private void PlayMoveFromMenu() => Play(MenuSound.Move);

        [ContextMenu("Play Menu Back")]
        private void PlayBackFromMenu() => Play(MenuSound.Back);

        [ContextMenu("Play Menu Open Pause")]
        private void PlayOpenPauseFromMenu() => Play(MenuSound.OpenPause);

        [ContextMenu("Play Menu Open Confirm")]
        private void PlayOpenConfirmFromMenu() => Play(MenuSound.OpenConfirm);

        [ContextMenu("Play Menu Volume Limit")]
        private void PlayVolumeLimitFromMenu() => Play(MenuSound.VolumeLimit);

        [ContextMenu("Play Intro Frame Tick")]
        private void PlayIntroFrameTickFromMenu() => Play(MenuSound.IntroFrameTick);

        [ContextMenu("Play Intro Frame Close")]
        private void PlayIntroFrameCloseFromMenu() => Play(MenuSound.IntroFrameClose);

        [ContextMenu("Play Intro Panel Split")]
        private void PlayIntroPanelSplitFromMenu() => Play(MenuSound.IntroPanelSplit);

        [ContextMenu("Play Intro Title Letters")]
        private void PlayIntroLettersFromMenu()
        {
            // 📖 Todas juntas suenan como un acorde; alcanza para oír el rango.
            for (int i = 0; i < _clipIntroLetters.Length; i++)
                Play(MenuSound.IntroTitleLetter, i);
        }

        [ContextMenu("Play Intro Glitch")]
        private void PlayIntroGlitchFromMenu() => Play(MenuSound.IntroGlitch);

        /// <summary>El de comer al volumen actual, cortando la prueba anterior si seguía sonando.</summary>
        private void PlayVolumeTest()
        {
            // 📖 En 0 no suena nada, pero se llama igual: la barra y el número cambian solos.
            _testSource.Stop();
            _testSource.clip = _clipEat;
            _testSource.volume = _volume;
            _testSource.Play();
        }

        private void PlayClip(AudioClip clip, float clipVolume)
        {
            _audioSource.PlayOneShot(clip, _volume * clipVolume);
        }

        /// <summary>Fabrica un clip con una onda cuadrada de la nota y la duración pedidas.</summary>
        private AudioClip CrearTono(string nombre, float notaHz, float segundos)
        {
            return CrearClip(nombre, SquareWave(new[] { notaHz }, segundos, SampleRate));
        }

        /// <summary>Fabrica un clip con las notas del arpegio una tras otra.</summary>
        private AudioClip CrearArpegio(string nombre, SfxArpeggio arpegio)
            => CrearClip(nombre, SquareWave(arpegio.Notes, arpegio.NoteDuration, SampleRate));

        private static AudioClip CrearClip(string nombre, float[] datos)
        {
            AudioClip clip = AudioClip.Create(nombre, datos.Length, 1, SampleRate, false);

            // 📖 Recién acá el sonido entra al clip. Sin esta línea, silencio.
            clip.SetData(datos, 0);

            return clip;
        }

        /// <summary>
        /// Las muestras de varias notas de onda cuadrada, una tras otra, cada una de
        /// <paramref name="noteDuration"/> segundos y apagándose en sus últimos 10 ms. Una sola
        /// nota es un tono. Pública y pura para testearla sin audio.
        /// </summary>
        /// <remarks>Se llama solo en Awake: el arreglo que crea no es basura por cuadro.</remarks>
        public static float[] SquareWave(float[] notes, float noteDuration, int sampleRate)
        {
            if (notes == null)
                throw new ArgumentNullException(nameof(notes));

            // 📖 Cuántas "fotos" necesitamos por nota. El Max con 1 evita que una duración muy
            //    chica redondee a 0 samples: AudioClip.Create con 0 falla.
            int noteSamples = Mathf.Max(1, (int)(sampleRate * noteDuration));
            float[] datos = new float[Mathf.Max(1, noteSamples * notes.Length)];

            // 📖 Los últimos 10 ms de cada nota se reservan para apagarla de a poco.
            int samplesDeFade = Mathf.Max(1, Mathf.Min(noteSamples, (int)(sampleRate * 0.01f)));

            for (int note = 0; note < notes.Length; note++)
            {
                int start = note * noteSamples;

                for (int i = 0; i < noteSamples; i++)
                {
                    // 📖 En qué punto del ciclo estamos, en radianes. Una vuelta entera son 2π.
                    //    Cada nota arranca su ciclo de cero.
                    float fase = 2f * Mathf.PI * notes[note] * i / sampleRate;

                    // 📖 El seno oscila SUAVE entre -1 y 1; quedarse con el signo lo convierte
                    //    en un salto seco entre -1 y +1. Eso es la onda cuadrada.
                    float onda = Mathf.Sign(Mathf.Sin(fase));

                    // 📖 Cuántos samples faltan para el final de la nota, llevado a un número
                    //    entre 0 y 1. Vale 1 durante casi toda la nota y cae a 0 en los últimos
                    //    milisegundos. Sin esto el parlante pasa de +1 a 0 de golpe: un CLICK.
                    float fade = Mathf.Min(1f, (noteSamples - i) / (float)samplesDeFade);

                    datos[start + i] = onda * fade;
                }
            }

            return datos;
        }
    }
}
