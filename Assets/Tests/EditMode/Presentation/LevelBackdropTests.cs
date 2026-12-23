using NUnit.Framework;
using Vibora.Core;

namespace Vibora.Presentation.Tests
{
    /// <summary>Mapas de prueba de la capa de dibujo: '.' se pisa, cualquier otro carácter no.</summary>
    internal static class LevelGrids
    {
        public static GridModel Grid(params string[] rows)
        {
            int width = rows[0].Length;
            var walkable = new bool[width * rows.Length];

            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < width; x++)
                    walkable[(y * width) + x] = rows[y][x] == '.';

            return new GridModel(width, rows.Length, walkable);
        }

        /// <summary>Una L: el palo a la izquierda y el pie abajo.</summary>
        public static GridModel L() => Grid(
            ".##",
            ".##",
            "...");

        /// <summary>Un cuadrado de 7×7 con un hueco de 3×3 en el medio.</summary>
        public static GridModel Ring() => Grid(
            ".......",
            ".......",
            "..###..",
            "..###..",
            "..###..",
            ".......",
            ".......");
    }

    /// <summary>El fondo de un nivel: piso, contorno '#' y negro (regla 4 de la spec de niveles).</summary>
    [TestFixture]
    public sealed class LevelBackdropTests
    {
        [Test]
        public void UnRectangulo_ElAnilloEnteroEsContorno()
        {
            var backdrop = new LevelBackdrop(new GridModel(3, 2));

            Assert.AreEqual((5, 4), (backdrop.Width, backdrop.Height), "el nivel más un anillo de una celda");

            for (int y = -1; y <= 2; y++)
            {
                for (int x = -1; x <= 3; x++)
                {
                    bool ring = x == -1 || y == -1 || x == 3 || y == 2;
                    Assert.AreEqual(ring ? BackdropCell.Wall : BackdropCell.Floor, backdrop.At(x, y), $"celda ({x},{y})");
                }
            }
        }

        [Test]
        public void LasEsquinasDelAnillo_SonContornoPorLaDiagonal()
        {
            var backdrop = new LevelBackdrop(new GridModel(1, 1));

            Assert.AreEqual(BackdropCell.Wall, backdrop.At(-1, -1));
            Assert.AreEqual(BackdropCell.Wall, backdrop.At(1, 1));
        }

        [Test]
        public void UnaL_ElRinconDeAfueraQuedaNegro()
        {
            var backdrop = new LevelBackdrop(LevelGrids.L());

            Assert.AreEqual(BackdropCell.Floor, backdrop.At(0, 0));
            Assert.AreEqual(BackdropCell.Wall, backdrop.At(1, 0), "toca el palo");
            Assert.AreEqual(BackdropCell.Wall, backdrop.At(2, 1), "toca el pie");
            Assert.AreEqual(BackdropCell.Outside, backdrop.At(2, 0), "no toca ningún piso");
            Assert.AreEqual(BackdropCell.Outside, backdrop.At(3, -1), "la esquina del anillo sobre el rincón");
            Assert.AreEqual(BackdropCell.Wall, backdrop.At(3, 1), "toca el pie por la diagonal");
        }

        [Test]
        public void UnHuecoInterior_TieneBordeYAdentroNegro()
        {
            var backdrop = new LevelBackdrop(LevelGrids.Ring());

            Assert.AreEqual(BackdropCell.Outside, backdrop.At(3, 3), "el centro del hueco no toca piso");

            for (int y = 2; y <= 4; y++)
            {
                for (int x = 2; x <= 4; x++)
                {
                    if (x != 3 || y != 3)
                        Assert.AreEqual(BackdropCell.Wall, backdrop.At(x, y), $"el borde del hueco en ({x},{y})");
                }
            }
        }

        [TestCase(-2, 0)]
        [TestCase(0, -2)]
        [TestCase(4, 0)]
        [TestCase(0, 4)]
        public void MasAllaDelAnillo_EsNegro(int x, int y)
        {
            Assert.AreEqual(BackdropCell.Outside, new LevelBackdrop(LevelGrids.L()).At(x, y));
        }

        [Test]
        public void SinTablero_Explota()
        {
            Assert.Throws<System.ArgumentNullException>(() => new LevelBackdrop(null!));
        }
    }
}
