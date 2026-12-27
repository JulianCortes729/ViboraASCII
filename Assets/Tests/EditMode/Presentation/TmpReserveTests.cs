using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// La memoria que TMP reserva por el largo del texto (D10 del mapa). Se mira el arreglo
    /// characterInfo: si es otro objeto, TMP lo rehízo y dejó ~1,5 MB de basura.
    /// </summary>
    [TestFixture]
    public sealed class TmpReserveTests
    {
        private const string FontPath = "Assets/Fonts/CASCADIAMONO SDF.asset";
        private const string PalettePath = "Assets/Settings/AsciiPalette.asset";
        private const string ConfigPath = "Assets/Settings/MenuConfig.asset";

        private GameObject _canvasObject = null!;
        private TextMeshProUGUI _label = null!;
        private AsciiFrame _frame = null!;
        private StubBoard _board = null!;

        // 📖 El HUD de nivel más largo posible: el nombre con el máximo de letras y CHOCASTE.
        private static readonly HudInfo Hud = new HudInfo(8, 8, "ABCDEFGHIJKLMN", 8, false);

        [SetUp]
        public void SetUp()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var palette = AssetDatabase.LoadAssetAtPath<AsciiPalette>(PalettePath);
            Assert.IsNotNull(font, $"No se encontró {FontPath}");
            Assert.IsNotNull(palette, $"No se encontró {PalettePath}");

            _canvasObject = new GameObject("Canvas", typeof(Canvas));
            var textObject = new GameObject("Ascii", typeof(RectTransform));
            textObject.transform.SetParent(_canvasObject.transform, false);
            _label = textObject.AddComponent<TextMeshProUGUI>();
            _label.font = font;
            _label.rectTransform.sizeDelta = new Vector2(1920f, 1080f);
            AsciiRenderer.ConfigureLabel(_label);

            var grid = new GridModel(40, 25);
            _frame = new AsciiFrame(grid, palette, drawBorder: true);
            _board = new StubBoard(grid) { HasFood = true, Food = new GridPos(39, 24), Score = 999 };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvasObject);

        private void Reserve() => AsciiRenderer.ReserveCharacters(_label, _frame.Canvas.Width, _frame.Canvas.Height);

        private void Show()
        {
            _label.SetText(_frame.Text);
            _label.ForceMeshUpdate();
        }

        /// <summary>Pasa la intro completa, con los tiempos del juego, por el TMP. Cuenta cuántas veces rehízo el arreglo.</summary>
        private int CountGrowthsDuringIntro()
        {
            var config = AssetDatabase.LoadAssetAtPath<MenuConfig>(ConfigPath);
            Assert.IsNotNull(config, $"No se encontró {ConfigPath}");

            var intro = new IntroTimeline(config.ToTimings(), _frame.Menu.Layout);
            var menu = new StubMenuView(MenuScreen.Main) { Intro = intro };
            intro.Start();

            int growths = 0;
            TMP_CharacterInfo[] previous = _label.textInfo.characterInfo;

            while (intro.IsPlaying)
            {
                intro.Advance(IntroTimeline.FrameStep, out _);
                _frame.Compose(_board, Hud,menu, headVisible: true);
                Show();

                if (!ReferenceEquals(previous, _label.textInfo.characterInfo))
                    growths++;

                previous = _label.textInfo.characterInfo;
            }

            return growths;
        }

        [Test]
        public void ConLaReserva_LaIntroNoAgrandaElArreglo()
        {
            Reserve();

            Assert.AreEqual(0, CountGrowthsDuringIntro());
        }

        // 📖 Control: si una versión nueva de TMP dejara de crecer con los tags, este test
        //    avisa que ReserveCharacters ya no hace falta.
        [Test]
        public void SinLaReserva_LaIntroLoAgrandaVariasVeces()
        {
            Assert.Greater(CountGrowthsDuringIntro(), 5);
        }

        // 📖 Un peine: columnas de 25 celdas con una libre en el medio. Es de lo que más
        //    cambia de color por fila, así que da un texto más largo que una víbora común.
        [Test]
        public void ConLaReserva_UnaViboraDe100EnPeine_Entra()
        {
            var body = new List<GridPos>();

            for (int x = 0; body.Count < 100; x += 2)
                for (int y = 0; y < 25 && body.Count < 100; y++)
                    body.Add(new GridPos(x, y));

            _board.Body = body.ToArray();
            _board.SnakeHead = body[body.Count - 1];
            Reserve();
            TMP_CharacterInfo[] reserved = _label.textInfo.characterInfo;

            _frame.Compose(_board, Hud,null, headVisible: true);
            Show();

            Assert.Greater(_frame.Text.Length, 6000, "el cuadro es largo de verdad");
            Assert.AreSame(reserved, _label.textInfo.characterInfo);
        }

        [Test]
        public void ReservarDosVeces_NoRehaceElArreglo()
        {
            Reserve();
            TMP_CharacterInfo[] reserved = _label.textInfo.characterInfo;

            Reserve();

            Assert.AreSame(reserved, _label.textInfo.characterInfo);
        }
    }
}
