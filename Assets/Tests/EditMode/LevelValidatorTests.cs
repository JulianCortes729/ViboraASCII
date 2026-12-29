using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Core.Tests
{
    /// <summary>
    /// Que un nivel se pueda jugar (reglas 7 a 10 de docs/specs/sistema-de-niveles.md, criterio 3).
    /// </summary>
    [TestFixture]
    public sealed class LevelValidatorTests
    {
        private const int MaxWidth = 46;
        private const int MaxHeight = 25;

        private static string Lines(params string[] rows) => string.Join("\n", rows);

        private static LevelDefinition Level(
            string map,
            Direction direction = Direction.Right,
            int length = 3,
            int target = 3,
            string name = "PRUEBA")
        {
            var parseErrors = new List<string>();

            Assert.IsTrue(LevelMapParser.TryParse(map, out LevelMap? parsed, parseErrors), string.Join(" | ", parseErrors));
            return new LevelDefinition(name, parsed!, direction, length, target, new SpeedCurve(8f, 0.25f, 18f));
        }

        private static List<string> Validate(LevelDefinition level)
        {
            var errors = new List<string>();
            bool valid = LevelValidator.Validate(level, MaxWidth, MaxHeight, errors);

            Assert.AreEqual(errors.Count == 0, valid, "devuelve true solo sin errores");
            return errors;
        }

        private static void AssertValid(LevelDefinition level)
        {
            List<string> errors = Validate(level);
            Assert.IsEmpty(errors, string.Join(" | ", errors));
        }

        private static string AssertOneError(LevelDefinition level)
        {
            List<string> errors = Validate(level);
            Assert.AreEqual(1, errors.Count, string.Join(" | ", errors));
            return errors[0];
        }

        // Una fila de 10: la cabeza en la 3ª mirando a la derecha, el cuerpo detrás y 7 libres delante.
        private const string Row = "..@.......";

        [Test]
        public void UnNivelBueno_NoTieneErrores()
        {
            AssertValid(Level(Row));
        }

        // ---------------- regla 7: todo conectado ----------------

        [Test]
        public void DosZonasSeparadas_NombraLaPrimeraCeldaSuelta()
        {
            string error = AssertOneError(Level(Row + "  ..."));

            StringAssert.Contains("3 celdas", error);
            StringAssert.Contains("fila 1, columna 13", error);
        }

        [Test]
        public void TocarseSoloPorLaEsquina_NoConecta()
        {
            string error = AssertOneError(Level(Lines(
                Row,
                "          .")));

            StringAssert.Contains("1 celdas", error);
            StringAssert.Contains("fila 2, columna 11", error);
        }

        [Test]
        public void LaFilaYLaColumna_SonLasDelTextoConSuContorno()
        {
            string error = AssertOneError(Level(Lines(
                "############",
                "#..@.......#",
                "############",
                "",
                "     ..")));

            StringAssert.Contains("fila 5, columna 6", error);
        }

        // ---------------- regla 8: cuerpo inicial ----------------

        [Test]
        public void ElCuerpoSeSaleDelTablero()
        {
            string error = AssertOneError(Level("@.........", Direction.Right, length: 3));

            StringAssert.Contains("segmento 2", error);
            StringAssert.Contains("a la derecha", error);
        }

        [Test]
        public void ElCuerpoPisaUnaCeldaQueNoSePisa()
        {
            // La fila de arriba conecta el '.' suelto de la izquierda: el único error es el cuerpo.
            string error = AssertOneError(Level(Lines(
                "..........",
                ".#@......."), Direction.Right, length: 3));

            StringAssert.Contains("fila 2, columna 2", error);
        }

        [TestCase(Direction.Up)]
        [TestCase(Direction.Down)]
        [TestCase(Direction.Left)]
        public void ElCuerpoVaHaciaAtrasDeLaDireccion(Direction direction)
        {
            // Una cruz con la cabeza en el medio y 7 libres para cada lado: entra mirando a donde sea.
            string column = "       .       ";
            var rows = new List<string>();

            for (int i = 0; i < 7; i++)
                rows.Add(column);

            rows.Add("       @       ".Replace(' ', '.'));

            for (int i = 0; i < 7; i++)
                rows.Add(column);

            AssertValid(Level(Lines(rows.ToArray()), direction, length: 4));
        }

        [Test]
        public void LargoInicialCero_EsUnError()
        {
            StringAssert.Contains("al menos 1", Validate(Level(Row, length: 0))[0]);
        }

        // ---------------- regla 8: lugar delante de la cabeza ----------------

        [Test]
        public void ConCincoLibresDelante_EsUnError()
        {
            string error = AssertOneError(Level("..@.....", target: 1));

            StringAssert.Contains("hay 5 celdas libres", error);
        }

        [Test]
        public void ConSeisLibresDelante_Alcanza()
        {
            AssertValid(Level("..@......"));
        }

        [Test]
        public void ElLugarDelanteSeCuentaHastaElPrimerHueco()
        {
            string error = AssertOneError(Level(Lines(
                "..@..#......",
                "............")));

            StringAssert.Contains("hay 2 celdas libres", error);
        }

        // ---------------- regla 9: objetivo y primera manzana ----------------

        [Test]
        public void ObjetivoCero_EsUnError()
        {
            StringAssert.Contains("al menos 1", AssertOneError(Level(Row, target: 0)));
        }

        [Test]
        public void ObjetivoQueNoEntra_EsUnError()
        {
            // 10 celdas y una víbora de 3: entran 7 manzanas como mucho.
            StringAssert.Contains("como mucho 7", AssertOneError(Level(Row, target: 8)));
        }

        [Test]
        public void ObjetivoJusto_Alcanza()
        {
            AssertValid(Level(Row, target: 7));
        }

        [Test]
        public void LaPrimeraManzanaSobreElCuerpo_EsUnError()
        {
            string error = AssertOneError(Level("0.@......."));

            StringAssert.Contains("cuerpo inicial", error);
            StringAssert.Contains("fila 1, columna 1", error);
        }

        [Test]
        public void LaPrimeraManzanaDelante_EstaBien()
        {
            AssertValid(Level("..@...0..."));
        }

        // ---------------- tamaño y nombre ----------------

        [Test]
        public void MasAnchoQueElMaximo_EsUnError()
        {
            string error = AssertOneError(Level("..@" + new string('.', MaxWidth - 2)));

            StringAssert.Contains($"{MaxWidth + 1}×1", error);
        }

        [Test]
        public void ElMaximoJusto_Entra()
        {
            var rows = new string[MaxHeight];

            for (int y = 0; y < MaxHeight; y++)
                rows[y] = y == 0 ? "..@" + new string('.', MaxWidth - 3) : new string('.', MaxWidth);

            AssertValid(Level(Lines(rows)));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void SinNombre_EsUnError(string name)
        {
            StringAssert.Contains("no tiene nombre", AssertOneError(Level(Row, name: name)));
        }

        [Test]
        public void UnNombreLargo_EsUnError()
        {
            StringAssert.Contains("máximo es 14", AssertOneError(Level(Row, name: "LA GRAN MURALLA")));
        }

        [TestCase("A<B")]
        [TestCase("EL €URO")]
        [TestCase("TAB\tTAB")]
        public void UnCaracterQueLaFuenteNoTrae_EsUnError(string name)
        {
            StringAssert.Contains("no se puede mostrar", AssertOneError(Level(Row, name: name)));
        }

        [TestCase("EL PATIO")]
        [TestCase("ÑANDÚ Y ÁRBOL")]
        [TestCase("NIVEL 8: ¡YA!")]
        public void UnNombreEnLatin1_EstaBien(string name)
        {
            AssertValid(Level(Row, name: name));
        }

        // ---------------- regla 10: todos juntos ----------------

        [Test]
        public void VariasReglasRotas_SeInformanTodasJuntas()
        {
            // Sin nombre, una celda suelta, 3 libres delante, objetivo imposible y el '0' sobre el cuerpo.
            List<string> errors = Validate(Level("0.@...  .", name: "", target: 50));

            Assert.AreEqual(5, errors.Count, string.Join(" | ", errors));
        }

        [Test]
        public void LosErroresSeAgregan_NoBorranLosQueYaHabia()
        {
            var errors = new List<string> { "uno de antes" };

            Assert.IsFalse(LevelValidator.Validate(Level(Row, target: 0), MaxWidth, MaxHeight, errors));
            Assert.AreEqual(2, errors.Count);
            Assert.AreEqual("uno de antes", errors[0]);
        }

        [Test]
        public void UnaCabezaArmadaAManoFueraDelPiso_EsUnErrorYNoExplota()
        {
            var grid = new GridModel(10, 1, new[] { false, true, true, true, true, true, true, true, true, true });
            var level = new LevelDefinition("A", new LevelMap(grid, new GridPos(0, 0), null), Direction.Right, 1, 1, new SpeedCurve(8f, 0f, 8f));

            StringAssert.Contains("no está sobre el piso", AssertOneError(level));
        }

        [Test]
        public void SinNivelOSinListaDeErrores_Explota()
        {
            Assert.Throws<ArgumentNullException>(() => LevelValidator.Validate(null!, MaxWidth, MaxHeight, new List<string>()));
            Assert.Throws<ArgumentNullException>(() => LevelValidator.Validate(Level(Row), MaxWidth, MaxHeight, null!));
        }

        // ---------------- niveles de la spec ----------------

        [Test]
        public void LaDonaDeLaSpec_EsValida()
        {
            LevelDefinition dona = Level(Lines(
                "##################################",
                "#................................#",
                "#................................#",
                "#....@...........................#",
                "#................................#",
                "#................................#",
                "#................................#",
                "#........################........#",
                "#........#              #........#",
                "#........#              #........#",
                "#........#              #........#",
                "#........#              #........#",
                "#........#              #........#",
                "#........#              #........#",
                "#........################........#",
                "#................................#",
                "#................................#",
                "#..........................0.....#",
                "#................................#",
                "#................................#",
                "#................................#",
                "##################################"),
                Direction.Right, length: 3, target: 12, name: "LA DONA");

            AssertValid(dona);
            Assert.AreEqual((32, 20), (dona.Grid.Width, dona.Grid.Height));
            Assert.AreEqual(512, dona.Grid.WalkableCount);
        }
    }
}
