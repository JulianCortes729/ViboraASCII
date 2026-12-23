using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Core.Tests
{
    /// <summary>
    /// El mapa de texto de un nivel (reglas 1, 2, 3 y 6 de docs/specs/sistema-de-niveles.md).
    /// </summary>
    [TestFixture]
    public sealed class LevelMapParserTests
    {
        private static string Lines(params string[] rows) => string.Join("\n", rows);

        private static LevelMap Parse(string text)
        {
            var errors = new List<string>();

            Assert.IsTrue(LevelMapParser.TryParse(text, out LevelMap? map, errors), "errores: " + string.Join(" | ", errors));
            Assert.IsEmpty(errors);
            return map!;
        }

        private static List<string> Errors(string? text)
        {
            var errors = new List<string>();

            Assert.IsFalse(LevelMapParser.TryParse(text, out LevelMap? map, errors), "el mapa tendría que estar mal");
            Assert.IsNull(map);
            Assert.IsNotEmpty(errors);
            return errors;
        }

        /// <summary>El mapa dibujado de nuevo con la máscara: '.' se pisa, '#' no, y la '@' y el '0'.</summary>
        private static string Draw(LevelMap map)
        {
            var rows = new string[map.Grid.Height];

            for (int y = 0; y < map.Grid.Height; y++)
            {
                var row = new char[map.Grid.Width];

                for (int x = 0; x < map.Grid.Width; x++)
                {
                    var cell = new GridPos(x, y);
                    row[x] = cell == map.Start ? '@'
                        : cell == map.FirstFood ? '0'
                        : map.Grid.IsWalkable(cell) ? '.' : '#';
                }

                rows[y] = new string(row);
            }

            return Lines(rows);
        }

        // ---------------- formas (criterio 1) ----------------

        [Test]
        public void UnaL_MarcaSoloLosPuntosYLaCabeza()
        {
            LevelMap map = Parse(Lines(
                "#####",
                "#@###",
                "#.###",
                "#...#",
                "#####"));

            Assert.AreEqual((3, 3), (map.Grid.Width, map.Grid.Height), "la caja de lo que se pisa, sin el contorno");
            Assert.AreEqual(5, map.Grid.WalkableCount);
            Assert.AreEqual(new GridPos(0, 0), map.Start);
            Assert.IsNull(map.FirstFood);
            Assert.AreEqual(Lines(
                "@##",
                ".##",
                "..."), Draw(map));
        }

        [Test]
        public void UnaCruz_SinDibujarElContorno()
        {
            LevelMap map = Parse(Lines(
                "  ...  ",
                "  .@.  ",
                ".......",
                ".......",
                "  ...  "));

            Assert.AreEqual((7, 5), (map.Grid.Width, map.Grid.Height));
            Assert.AreEqual(3 + 3 + 7 + 7 + 3, map.Grid.WalkableCount);
            Assert.AreEqual(new GridPos(3, 1), map.Start);
            Assert.IsFalse(map.Grid.IsWalkable(new GridPos(0, 0)), "el espacio no se pisa");
        }

        [Test]
        public void DibujarElContorno_DaLoMismoQueNoDibujarlo()
        {
            LevelMap withWalls = Parse(Lines(
                "#######",
                "#.@...#",
                "#.##..#",
                "#..0..#",
                "#######"));
            LevelMap bare = Parse(Lines(
                ".@...",
                ".  ..",
                "..0.."));

            Assert.AreEqual(Draw(bare), Draw(withWalls));
            Assert.AreEqual(bare.Start, withWalls.Start);
            Assert.AreEqual(bare.FirstFood, withWalls.FirstFood);
        }

        [Test]
        public void ElCero_EsLaPrimeraManzanaYSePisa()
        {
            LevelMap map = Parse(Lines(
                "@....",
                "....0"));

            Assert.AreEqual(new GridPos(4, 1), map.FirstFood);
            Assert.IsTrue(map.Grid.IsWalkable(new GridPos(4, 1)));
            Assert.IsTrue(map.Grid.IsWalkable(map.Start), "la cabeza también se pisa");
        }

        [Test]
        public void LasPosiciones_SonDelTableroRecortadoNoDelTexto()
        {
            LevelMap map = Parse(Lines(
                "",
                "      ",
                "   ##########",
                "   #..0.....#",
                "   #...@....#",
                "   ##########"));

            Assert.AreEqual((8, 2), (map.Grid.Width, map.Grid.Height));
            Assert.AreEqual(new GridPos(3, 1), map.Start);
            Assert.AreEqual(new GridPos(2, 0), map.FirstFood);
        }

        // ---------------- regla 2: líneas y saltos ----------------

        [Test]
        public void LasFilasMasCortas_SeCompletanConLoQueNoSePisa()
        {
            LevelMap map = Parse(Lines(
                "......",
                "@.",
                "....",
                "......"));

            Assert.AreEqual((6, 4), (map.Grid.Width, map.Grid.Height));
            Assert.AreEqual(Lines(
                "......",
                "@.####",
                "....##",
                "......"), Draw(map));
        }

        [Test]
        public void ConSaltosDeWindows_DaLoMismoQueConLosDeUnix()
        {
            string unix = Lines("#####", "#@..#", "#.0.#", "#####");

            Assert.AreEqual(Draw(Parse(unix)), Draw(Parse(unix.Replace("\n", "\r\n"))));
            Assert.AreEqual(Parse(unix).FirstFood, Parse(unix.Replace("\n", "\r\n")).FirstFood);
        }

        [Test]
        public void LasLineasVaciasDelPrincipioYDelFinal_SeIgnoran()
        {
            LevelMap map = Parse("\n\n\r\n@..\n...\n\n\n");

            Assert.AreEqual((3, 2), (map.Grid.Width, map.Grid.Height));
            Assert.AreEqual(new GridPos(0, 0), map.Start);
        }

        [Test]
        public void ElPatioDeLaSpec_MideLoQueDiceLaTabla()
        {
            string row = "#" + new string('.', 24) + "#";
            var rows = new List<string> { new string('#', 26) };

            for (int y = 0; y < 14; y++)
                rows.Add(y == 7 ? "#.......@........0.......#" : row);

            rows.Add(new string('#', 26));

            LevelMap map = Parse(Lines(rows.ToArray()));

            Assert.AreEqual((24, 14), (map.Grid.Width, map.Grid.Height));
            Assert.AreEqual(336, map.Grid.WalkableCount);
            Assert.AreEqual(new GridPos(7, 7), map.Start);
            Assert.AreEqual(new GridPos(16, 7), map.FirstFood);
        }

        // ---------------- errores (criterio 2) ----------------

        [Test]
        public void UnCaracterDesconocido_NombraLaFilaYLaColumna()
        {
            List<string> errors = Errors(Lines(
                "#####",
                "#@.x#",
                "#####"));

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("Fila 2, columna 4", errors[0]);
            StringAssert.Contains("'x'", errors[0]);
        }

        [Test]
        public void LaFilaDelError_CuentaLasLineasVaciasDelPrincipio()
        {
            List<string> errors = Errors("\n\n@.x");

            StringAssert.Contains("Fila 3, columna 3", errors[0]);
        }

        [Test]
        public void UnTabulador_SeMuestraPorSuCodigo()
        {
            List<string> errors = Errors("@.\t.");

            StringAssert.Contains("Fila 1, columna 3", errors[0]);
            StringAssert.Contains("U+0009", errors[0]);
        }

        [Test]
        public void SinCabeza_EsUnError()
        {
            List<string> errors = Errors(Lines("....", "..0."));

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("'@'", errors[0]);
        }

        [Test]
        public void DosCabezas_NombraLaQueSobra()
        {
            List<string> errors = Errors(Lines(
                "@...",
                "...@"));

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("Fila 2, columna 4", errors[0]);
            StringAssert.Contains("cabeza", errors[0]);
        }

        [Test]
        public void DosPrimerasManzanas_NombraLaQueSobra()
        {
            List<string> errors = Errors(Lines(
                "@.0.",
                "0..."));

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("Fila 2, columna 1", errors[0]);
            StringAssert.Contains("'0'", errors[0]);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("\n\r\n   \n")]
        [TestCase("####\n#  #\n####")]
        public void SinNadaQueSePise_EsUnError(string? text)
        {
            List<string> errors = Errors(text);

            Assert.AreEqual(1, errors.Count, "un solo error: no tiene sentido decir además que falta la cabeza");
            StringAssert.Contains("ninguna celda", errors[0]);
        }

        [Test]
        public void VariosErrores_SeInformanTodosJuntos()
        {
            List<string> errors = Errors(Lines(
                "@.x.",
                "..@.",
                "0.y0"));

            Assert.AreEqual(4, errors.Count, string.Join(" | ", errors));
        }

        [Test]
        public void LosErroresSeAgregan_NoBorranLosQueYaHabia()
        {
            var errors = new List<string> { "uno de antes" };

            Assert.IsFalse(LevelMapParser.TryParse("@x", out _, errors));
            Assert.AreEqual(2, errors.Count);
            Assert.AreEqual("uno de antes", errors[0]);
        }

        [Test]
        public void SinListaDeErrores_Explota()
        {
            Assert.Throws<ArgumentNullException>(() => LevelMapParser.TryParse("@", out _, null!));
        }

        // ---------------- LevelDefinition ----------------

        [Test]
        public void LevelDefinition_GuardaLoQueRecibeYMuestraElMapa()
        {
            LevelMap map = Parse(Lines("@...0"));
            var speed = new SpeedCurve(7f, 0.1f, 8f);
            var level = new LevelDefinition("EL PATIO", map, Direction.Right, 3, 6, speed);

            Assert.AreEqual("EL PATIO", level.Name);
            Assert.AreSame(map.Grid, level.Grid);
            Assert.AreEqual(map.Start, level.Start);
            Assert.AreEqual(map.FirstFood, level.FirstFood);
            Assert.AreEqual(Direction.Right, level.StartDirection);
            Assert.AreEqual(3, level.InitialLength);
            Assert.AreEqual(6, level.FoodTarget);
            Assert.AreSame(speed, level.Speed);
        }

        [Test]
        public void LevelDefinition_SinNombreMapaOVelocidad_Explota()
        {
            LevelMap map = Parse("@..");
            var speed = new SpeedCurve(7f, 0.1f, 8f);

            Assert.Throws<ArgumentNullException>(() => new LevelDefinition(null!, map, Direction.Right, 1, 1, speed));
            Assert.Throws<ArgumentNullException>(() => new LevelDefinition("A", null!, Direction.Right, 1, 1, speed));
            Assert.Throws<ArgumentNullException>(() => new LevelDefinition("A", map, Direction.Right, 1, 1, null!));
        }
    }
}
