using NUnit.Framework;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class PanelTransitionTests
    {
        private PanelTransition _panel = null!;

        [SetUp]
        public void SetUp() => _panel = new PanelTransition();

        [Test]
        public void Arranca_CerradoYSinResponder()
        {
            Assert.AreEqual(0f, _panel.Openness);
            Assert.IsFalse(_panel.IsSettled);
            Assert.AreEqual(PanelChange.None, _panel.Advance(0.1f));
        }

        [Test]
        public void Abrir_AvanzaHastaUnoYAvisaUnaVez()
        {
            _panel.Open(0.12f);

            Assert.AreEqual(PanelChange.Moved, _panel.Advance(0.06f));
            Assert.AreEqual(0.5f, _panel.Openness, 0.001f);
            Assert.IsTrue(_panel.IsOpening);
            Assert.IsFalse(_panel.IsSettled);

            Assert.AreEqual(PanelChange.Opened, _panel.Advance(0.07f));
            Assert.AreEqual(1f, _panel.Openness);
            Assert.IsTrue(_panel.IsSettled);

            Assert.AreEqual(PanelChange.None, _panel.Advance(0.1f), "abierto y quieto: nada que redibujar");
        }

        [Test]
        public void AbrirConDuracionCero_QuedaAbiertoEnElActo()
        {
            _panel.Open(0f);

            Assert.IsTrue(_panel.IsSettled);
            Assert.AreEqual(PanelChange.None, _panel.Advance(0.016f));
        }

        // 📖 Cerrar a mitad de la apertura arranca desde donde estaba, sin saltar a 1.
        [Test]
        public void CerrarAMitadDeAbrir_ArrancaDesdeDondeEstaba()
        {
            _panel.Open(0.1f);
            _panel.Advance(0.05f);

            _panel.Close(0.1f);

            Assert.AreEqual(PanelChange.Moved, _panel.Advance(0.02f));
            Assert.AreEqual(0.3f, _panel.Openness, 0.001f);
            Assert.AreEqual(PanelChange.Closed, _panel.Advance(0.04f));
            Assert.AreEqual(0f, _panel.Openness);
        }

        [Test]
        public void CerrarConDuracionCero_QuedaCerradoEnElActo()
        {
            _panel.ShowOpen();

            _panel.Close(0f);

            Assert.AreEqual(0f, _panel.Openness);
        }

        [Test]
        public void CambiarDePantalla_NoRespondeHastaTerminar()
        {
            _panel.ShowOpen();

            _panel.Switch(0.15f);

            Assert.IsTrue(_panel.IsSwitching);
            Assert.IsFalse(_panel.IsSettled);
            Assert.AreEqual(PanelChange.Moved, _panel.Advance(0.1f));
            Assert.AreEqual(PanelChange.Switched, _panel.Advance(0.06f));
            Assert.IsTrue(_panel.IsSettled);
        }

        [Test]
        public void CambiarDePantallaConDuracionCero_NoAnima()
        {
            _panel.ShowOpen();

            _panel.Switch(0f);

            Assert.IsTrue(_panel.IsSettled);
        }

        [Test]
        public void Ocultar_CortaCualquierAnimacion()
        {
            _panel.Open(0.1f);
            _panel.Advance(0.05f);
            _panel.Switch(0.15f);

            _panel.Hide();

            Assert.AreEqual(0f, _panel.Openness);
            Assert.IsFalse(_panel.IsSwitching);
            Assert.AreEqual(PanelChange.None, _panel.Advance(0.1f));
        }
    }
}
