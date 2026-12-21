using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Vibora.Core;
using Vibora.Infrastructure;

namespace Vibora.Core.Tests
{
    [TestFixture]
    public sealed class TryNavigateEdgeTests
    {
        private const float DeadZone = 0.5f;

        // 📖 El teclado con composite 2D normaliza: una diagonal llega como (0.71, 0.71).
        private const float Diagonal = 0.7071f;

        private static bool Edge(Vector2 raw, Vector2 previous, out Direction direction)
            => InputSystemReader.TryNavigateEdge(raw, previous, DeadZone, out direction);

        [TestCase(0f, 1f, Direction.Up)]
        [TestCase(0f, -1f, Direction.Down)]
        [TestCase(-1f, 0f, Direction.Left)]
        [TestCase(1f, 0f, Direction.Right)]
        public void ApretarDesdeQuieto_AvisaLaDireccion(float x, float y, Direction expected)
        {
            Assert.IsTrue(Edge(new Vector2(x, y), Vector2.zero, out Direction direction));
            Assert.AreEqual(expected, direction);
        }

        [Test]
        public void MantenerApretado_NoRepite()
        {
            Assert.IsFalse(Edge(Vector2.down, Vector2.down, out _));
        }

        [Test]
        public void Soltar_NoAvisaNada()
        {
            Assert.IsFalse(Edge(Vector2.zero, Vector2.down, out _));
        }

        [Test]
        public void SoltarYVolverAApretar_AvisaDeNuevo()
        {
            Assert.IsTrue(Edge(Vector2.down, Vector2.zero, out Direction direction));
            Assert.AreEqual(Direction.Down, direction);
        }

        [Test]
        public void CambiarDeDireccionSinSoltar_AvisaLaNueva()
        {
            Assert.IsTrue(Edge(Vector2.up, Vector2.down, out Direction direction));
            Assert.AreEqual(Direction.Up, direction);
        }

        [Test]
        public void SumarUnaTeclaEnDiagonal_AvisaLaQueSeApreto()
        {
            // Venía con abajo y aprieta izquierda sin soltar.
            Assert.IsTrue(Edge(new Vector2(-Diagonal, -Diagonal), Vector2.down, out Direction direction));
            Assert.AreEqual(Direction.Left, direction);
        }

        [Test]
        public void SoltarLaSegundaTeclaDeUnaDiagonal_NoMueve()
        {
            // De abajo+izquierda vuelve a solo abajo: abajo ya estaba apretada.
            Assert.IsFalse(Edge(Vector2.down, new Vector2(-Diagonal, -Diagonal), out _));
        }

        [Test]
        public void DiagonalDesdeQuieto_EsAmbiguaYNoAvisa()
        {
            Assert.IsFalse(Edge(new Vector2(Diagonal, Diagonal), Vector2.zero, out _));
        }

        [Test]
        public void StickQueCruzaLaZonaMuerta_AvisaUnaSolaVez()
        {
            Assert.IsFalse(Edge(new Vector2(0f, 0.3f), Vector2.zero, out _), "todavía adentro de la zona muerta");
            Assert.IsTrue(Edge(new Vector2(0f, 0.6f), new Vector2(0f, 0.3f), out Direction direction), "cruzó");
            Assert.AreEqual(Direction.Up, direction);
            Assert.IsFalse(Edge(new Vector2(0f, 0.9f), new Vector2(0f, 0.6f), out _), "sigue empujando: no repite");
        }
    }

    [TestFixture]
    public sealed class PointerMotionTests
    {
        [Test]
        public void LaPrimeraLectura_NoCuentaComoMovimiento()
        {
            var motion = new PointerMotion();

            Assert.IsFalse(motion.Update(new Vector2(300f, 200f)));
        }

        [Test]
        public void LaMismaPosicion_NoEsMovimiento()
        {
            var motion = new PointerMotion();
            motion.Update(new Vector2(300f, 200f));

            Assert.IsFalse(motion.Update(new Vector2(300f, 200f)));
        }

        [Test]
        public void OtraPosicion_EsMovimiento()
        {
            var motion = new PointerMotion();
            motion.Update(new Vector2(300f, 200f));

            Assert.IsTrue(motion.Update(new Vector2(301f, 200f)));
        }

        [Test]
        public void DespuesDeReset_LaPrimeraVuelveANoContar()
        {
            var motion = new PointerMotion();
            motion.Update(new Vector2(300f, 200f));

            motion.Reset();

            Assert.IsFalse(motion.Update(new Vector2(500f, 100f)));
            Assert.IsTrue(motion.Update(new Vector2(510f, 100f)));
        }
    }

    [TestFixture]
    public sealed class ExecutionOrderTests
    {
        private static int OrderOf(System.Type type)
            => type.GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0;

        // 📖 Caso límite "pausar en el mismo cuadro del tick fatal": gana la pausa solo si
        //    el bootstrap procesa el input antes de que el metrónomo dé el paso.
        [Test]
        public void TickDriver_CorreDespuesDeGameBootstrap()
        {
            Assert.Greater(OrderOf(typeof(TickDriver)), OrderOf(typeof(GameBootstrap)));
        }
    }

    /// <summary>Qué teclas saltean la intro (spec de menús, "Saltear").</summary>
    [TestFixture]
    public sealed class SkipKeyTests
    {
        [TestCase(Key.Enter)]
        [TestCase(Key.Space)]
        [TestCase(Key.Escape)]
        [TestCase(Key.A)]
        [TestCase(Key.DownArrow)]
        [TestCase(Key.LeftShift)]
        public void UnaTeclaComun_Saltea(Key key)
        {
            Assert.IsTrue(InputSystemReader.IsSkipKey(key, altHeld: false));
        }

        [TestCase(Key.LeftAlt)]
        [TestCase(Key.RightAlt)]
        [TestCase(Key.LeftMeta)]   // Win
        [TestCase(Key.RightMeta)]
        [TestCase(Key.ContextMenu)]
        public void AltWinYMenu_NoSaltean(Key key)
        {
            Assert.IsFalse(InputSystemReader.IsSkipKey(key, altHeld: false));
        }

        // 📖 Alt+Tab para cambiar de ventana no es "quiero ver el menú".
        [TestCase(Key.Tab)]
        [TestCase(Key.Enter)]
        public void ConAltApretado_NadaSaltea(Key key)
        {
            Assert.IsFalse(InputSystemReader.IsSkipKey(key, altHeld: true));
        }
    }

    /// <summary>La ventana del build (B02): se tiene que poder estirar, maximizar y pasar a pantalla completa.</summary>
    [TestFixture]
    public sealed class WindowSettingsTests
    {
        [Test]
        public void LaVentana_SePuedeRedimensionarYPasarAPantallaCompleta()
        {
            Assert.IsTrue(UnityEditor.PlayerSettings.resizableWindow, "Player Settings > Resizable Window");
            Assert.IsTrue(UnityEditor.PlayerSettings.allowFullscreenSwitch, "Player Settings > Allow Fullscreen Switch (Alt+Enter)");
        }
    }
}
