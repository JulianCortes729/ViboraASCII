using System;
using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Core.Tests
{
    /// <summary>
    /// Mapas de prueba escritos a mano: '.' se pisa, cualquier otro carácter no. Todas las
    /// filas miden lo mismo. El parser de verdad es la tarea 2 de la spec de niveles.
    /// </summary>
    internal static class TestMaps
    {
        public static GridModel Grid(params string[] rows)
        {
            int width = rows[0].Length;
            var walkable = new bool[width * rows.Length];

            for (int y = 0; y < rows.Length; y++)
            {
                Assert.AreEqual(width, rows[y].Length, $"la fila {y} del mapa de prueba mide distinto");

                for (int x = 0; x < width; x++)
                    walkable[(y * width) + x] = rows[y][x] == '.';
            }

            return new GridModel(width, rows.Length, walkable);
        }

        // Una L: 5 de alto, el pie de 4 de ancho. 8 celdas.
        public static GridModel L() => Grid(
            ".###",
            ".###",
            ".###",
            ".###",
            "....");

        // Una cruz de 7×7 con brazos de 3 de ancho: 3×7 + 2×(2×3) = 33 celdas.
        public static GridModel Cross() => Grid(
            "##...##",
            "##...##",
            ".......",
            ".......",
            ".......",
            "##...##",
            "##...##");

        // Un rectángulo de 6×5 con un hueco de 2×1 en el medio: 30 − 2 = 28 celdas.
        public static GridModel WithHole() => Grid(
            "......",
            "......",
            "..##..",
            "......",
            "......");
    }

    [TestFixture]
    public sealed class GridModelTests
    {
        [Test]
        public void Rectangular_TodasLasCeldasSePisan()
        {
            var grid = new GridModel(7, 4);

            Assert.AreEqual(grid.CellCount, grid.WalkableCount);

            for (int i = 0; i < grid.CellCount; i++)
            {
                Assert.IsTrue(grid.IsWalkable(grid.FromIndex(i)), $"celda {i}");
                Assert.AreEqual(grid.FromIndex(i), grid.WalkableAt(i), "en un rectángulo, la transitable i es la celda i");
            }
        }

        [Test]
        public void ConMascara_SoloSePisanLasMarcadas()
        {
            GridModel grid = TestMaps.L();

            Assert.AreEqual(20, grid.CellCount);
            Assert.AreEqual(8, grid.WalkableCount);
            Assert.IsTrue(grid.IsWalkable(new GridPos(0, 0)), "el palo de la L");
            Assert.IsTrue(grid.IsWalkable(new GridPos(3, 4)), "la punta del pie");
            Assert.IsFalse(grid.IsWalkable(new GridPos(1, 0)), "al lado del palo");
            Assert.IsFalse(grid.IsWalkable(new GridPos(3, 3)), "sobre el pie");
        }

        [Test]
        public void WalkableAt_RecorreLasTransitablesEnOrdenDeFilas()
        {
            GridModel grid = TestMaps.L();

            var expected = new[]
            {
                new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2), new GridPos(0, 3),
                new GridPos(0, 4), new GridPos(1, 4), new GridPos(2, 4), new GridPos(3, 4),
            };

            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], grid.WalkableAt(i), $"transitable {i}");
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(4, 0)]
        [TestCase(0, 5)]
        public void AfueraDelTablero_NoSePisa(int x, int y)
        {
            Assert.IsFalse(TestMaps.L().IsWalkable(new GridPos(x, y)));
            Assert.IsFalse(new GridModel(4, 5).IsWalkable(new GridPos(x, y)));
        }

        [Test]
        public void UnaMascaraDeOtroTamano_Explota()
        {
            Assert.Throws<ArgumentException>(() => new GridModel(4, 5, new bool[19]));
            Assert.Throws<ArgumentException>(() => new GridModel(4, 5, new bool[21]));
        }

        [Test]
        public void LaMascaraSeCopia_CambiarlaDespuesNoCambiaElTablero()
        {
            var walkable = new[] { true, true, false, true };
            var grid = new GridModel(2, 2, walkable);

            walkable[2] = true;
            walkable[0] = false;

            Assert.IsFalse(grid.IsWalkable(new GridPos(0, 1)));
            Assert.IsTrue(grid.IsWalkable(new GridPos(0, 0)));
            Assert.AreEqual(3, grid.WalkableCount);
        }

        [Test]
        public void SinCeldasQueSePisen_NoHayTransitables()
        {
            var grid = new GridModel(3, 2, new bool[6]);

            Assert.AreEqual(0, grid.WalkableCount);
            Assert.Throws<IndexOutOfRangeException>(() => grid.WalkableAt(0));
        }
    }
}
