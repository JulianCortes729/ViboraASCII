using System.IO;
using NUnit.Framework;
using UnityEngine;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>
    /// Criterio 22 de la spec de menús: con semilla fija, el texto de cada cuadro es
    /// idéntico, carácter por carácter, al del renderer de antes de la tarea 5.
    /// </summary>
    /// <remarks>
    /// 📖 El archivo Golden/frames-golden.txt lo generó el renderer VIEJO, corriendo el
    /// mismo <see cref="FrameGoldenScenario"/>. Si este test falla, el dibujo cambió.
    /// Si el cambio es a propósito, hay que sacar esos cuadros del guion, no regenerar el
    /// golden a ciegas. Así se hizo en la tarea 10 con los carteles viejos de menú y pausa:
    /// el menú nuevo se prueba en MenuLayerTests.
    /// Diferencia conocida y aceptada: con un tablero tan angosto que el score no entra,
    /// el renderer viejo hacía esa fila más larga que las demás; el canvas la recorta.
    /// Por eso el guion no tiene ese caso.
    /// </remarks>
    [TestFixture]
    public sealed class AsciiFrameGoldenTests
    {
        private static string GoldenPath =>
            Path.Combine(Application.dataPath, "Tests/EditMode/Presentation/Golden/frames-golden.txt");

        private AsciiPalette _palette = null!;

        [SetUp]
        public void SetUp() => _palette = ScriptableObject.CreateInstance<AsciiPalette>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        [Test]
        public void CadaCuadro_EsIdenticoAlDelRendererViejo()
        {
            string[] expected = Lines(File.ReadAllText(GoldenPath));
            string[] actual = Lines(FrameGoldenScenario.Run(new FrameSource(_palette)));

            int count = Mathf.Min(expected.Length, actual.Length);

            for (int i = 0; i < count; i++)
            {
                if (expected[i] == actual[i])
                    continue;

                // 📖 Se vuelve a correr el guion solo para mostrar el cuadro que cambió:
                //    con la huella sola no se ve qué está mal.
                string label = actual[i].Split('\t')[0];
                string text = "";
                FrameGoldenScenario.Run(new FrameSource(_palette), (l, t) => { if (l == label) text = t; });

                Assert.Fail($"El cuadro {i} cambió.\nEsperado: {expected[i]}\nObtenido: {actual[i]}\nTexto nuevo:\n{text}");
            }

            Assert.AreEqual(expected.Length, actual.Length, "Cambió la cantidad de cuadros del guion.");
        }

        // 📖 Git puede sacar el archivo con CRLF en Windows: se corta por '\n' y se limpia el '\r'.
        private static string[] Lines(string dump)
        {
            string[] lines = dump.Replace("\r", "").TrimEnd('\n').Split('\n');
            return lines;
        }

        /// <summary>Las piezas nuevas, tal como las usa el <see cref="AsciiRenderer"/>.</summary>
        private sealed class FrameSource : IFrameSource
        {
            private readonly AsciiPalette _palette;
            private AsciiFrame _frame = null!;

            public FrameSource(AsciiPalette palette) => _palette = palette;

            public void Begin(GridModel grid, bool drawBorder) => _frame = new AsciiFrame(grid, _palette, drawBorder);

            public void TriggerRay(GridPos origin) => _frame.Board.TriggerRay(origin);

            public void AdvanceRay(float deltaTime) => _frame.Board.AdvanceRay(deltaTime);

            public string Render(IBoardView board, int highScore)
            {
                // 📖 El golden es de antes de los niveles: HUD clásico con SCORE y BEST.
                _frame.Compose(board, HudInfo.Classic(highScore), null, headVisible: true);
                return _frame.Text.ToString();
            }
        }
    }
}
