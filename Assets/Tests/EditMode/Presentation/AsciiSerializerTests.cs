using System;
using System.Text;
using NUnit.Framework;
// 📖 AllocatingGCMemory() es un método de extensión de este namespace, y este namespace
//    también trae su propio Is: el alias deja claro cuál se usa y evita la ambigüedad.
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class AsciiSerializerTests
    {
        private const string White = "#FFFFFF";
        private const string Green = "#2ECC70";

        /// <summary>
        /// Tabla de colores de prueba. Empty y Wall comparten color como en el asset real, pero
        /// con instancias de string DISTINTAS: así el test prueba que se compara el contenido.
        /// </summary>
        private static string[] Hexes()
        {
            var hexes = new string[8];
            for (int i = 0; i < hexes.Length; i++)
                hexes[i] = "#000000";

            hexes[(int)CellKind.Empty] = new string(White.ToCharArray());
            hexes[(int)CellKind.Wall] = new string(White.ToCharArray());
            hexes[(int)CellKind.SnakeBody] = Green;
            return hexes;
        }

        private static string Serialize(AsciiCanvas canvas)
        {
            var output = new StringBuilder();
            AsciiSerializer.Write(canvas, Hexes(), output);
            return output.ToString();
        }

        [Test]
        public void Un_Solo_Color_Es_Un_Solo_Tag_Y_Filas_Separadas_Sin_Salto_Final()
        {
            var canvas = new AsciiCanvas(3, 2);
            canvas.Fill('.', CellKind.Empty);

            Assert.AreEqual("<color=#FFFFFF>...\n...</color>", Serialize(canvas));
        }

        [Test]
        public void Cambio_De_Color_Cierra_Y_Abre_Tag()
        {
            var canvas = new AsciiCanvas(3, 1);
            canvas.Fill('.', CellKind.Empty);
            canvas.Put(1, 0, 'o', CellKind.SnakeBody);

            Assert.AreEqual(
                "<color=#FFFFFF>.</color><color=#2ECC70>o</color><color=#FFFFFF>.</color>",
                Serialize(canvas));
        }

        [Test]
        public void Dos_Tipos_Con_El_Mismo_Color_Comparten_Tag()
        {
            var canvas = new AsciiCanvas(3, 1);
            canvas.Put(0, 0, '#', CellKind.Wall);
            canvas.Put(1, 0, '.', CellKind.Empty);
            canvas.Put(2, 0, '#', CellKind.Wall);

            Assert.AreEqual("<color=#FFFFFF>#.#</color>", Serialize(canvas));
        }

        [Test]
        public void El_Color_Se_Arrastra_De_Una_Fila_A_La_Siguiente()
        {
            var canvas = new AsciiCanvas(2, 2);
            canvas.Fill('o', CellKind.SnakeBody);
            canvas.Put(0, 0, '.', CellKind.Empty);

            Assert.AreEqual("<color=#FFFFFF>.</color><color=#2ECC70>o\noo</color>", Serialize(canvas));
        }

        [Test]
        public void Vacia_Lo_Que_Hubiera_En_El_Buffer()
        {
            var canvas = new AsciiCanvas(1, 1);
            var output = new StringBuilder("basura vieja");

            AsciiSerializer.Write(canvas, Hexes(), output);

            Assert.AreEqual("<color=#FFFFFF> </color>", output.ToString());
        }

        [Test]
        public void Argumentos_Nulos_Lanzan()
        {
            var canvas = new AsciiCanvas(1, 1);
            var output = new StringBuilder();

            Assert.Throws<ArgumentNullException>(() => AsciiSerializer.Write(null!, Hexes(), output));
            Assert.Throws<ArgumentNullException>(() => AsciiSerializer.Write(canvas, null!, output));
            Assert.Throws<ArgumentNullException>(() => AsciiSerializer.Write(canvas, Hexes(), null!));
        }

        [Test]
        public void El_Peor_Caso_Entra_En_WorstCaseLength()
        {
            // 📖 Tablero de ajedrez: el color cambia en CADA carácter, que es el peor caso.
            var canvas = new AsciiCanvas(84, 27);
            for (int row = 0; row < canvas.Height; row++)
                for (int column = 0; column < canvas.Width; column++)
                    canvas.Put(column, row, 'x', (column + row) % 2 == 0 ? CellKind.Empty : CellKind.SnakeBody);

            string text = Serialize(canvas);

            Assert.LessOrEqual(text.Length, AsciiSerializer.WorstCaseLength(84, 27));
        }

        [Test]
        public void Con_Capacidad_Reservada_No_Reserva_Memoria()
        {
            var canvas = new AsciiCanvas(84, 27);
            for (int row = 0; row < canvas.Height; row++)
                for (int column = 0; column < canvas.Width; column++)
                    canvas.Put(column, row, 'x', (column + row) % 2 == 0 ? CellKind.Empty : CellKind.SnakeBody);

            string[] hexes = Hexes();
            var output = new StringBuilder(AsciiSerializer.WorstCaseLength(84, 27));
            AsciiSerializer.Write(canvas, hexes, output); // 📖 primera pasada: calienta el JIT

            // 📖 Confirma dos cosas que la spec dejaba "sin confirmar": que esta restricción de
            //    Unity funciona en EditMode y que StringBuilder.Clear conserva la capacidad.
            Assert.That(() => AsciiSerializer.Write(canvas, hexes, output), Is.Not.AllocatingGCMemory());
        }
    }
}
