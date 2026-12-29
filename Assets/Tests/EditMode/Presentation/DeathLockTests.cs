using NUnit.Framework;

namespace Vibora.Presentation.Tests
{
    [TestFixture]
    public sealed class DeathLockTests
    {
        private const float Lock = 0.3f;

        private DeathLock _lock = null!;

        [SetUp]
        public void SetUp()
        {
            _lock = new DeathLock();
            _lock.Begin(Lock);
        }

        // Criterio 21: Enter a los 100 ms no hace nada.
        [Test]
        public void EnterALos100ms_NoHaceNada()
        {
            Assert.AreEqual(DeathCommand.None, _lock.Advance(0.1f, confirm: true, back: false));
            Assert.IsTrue(_lock.IsLocked);
        }

        [Test]
        public void EscapeALos100ms_NoHaceNada()
        {
            Assert.AreEqual(DeathCommand.None, _lock.Advance(0.1f, confirm: false, back: true));
        }

        // Criterio 21: a los 300 ms o más, Enter reintenta.
        [Test]
        public void EnterALos300ms_Reintenta()
        {
            _lock.Advance(0.2f, false, false);

            Assert.AreEqual(DeathCommand.Retry, _lock.Advance(0.1f, confirm: true, back: false));
            Assert.IsFalse(_lock.IsLocked);
        }

        [Test]
        public void EscapePasadoElBloqueo_VaAlMenu()
        {
            _lock.Advance(0.5f, false, false);

            Assert.AreEqual(DeathCommand.QuitToMenu, _lock.Advance(0.016f, confirm: false, back: true));
        }

        // 📖 La tecla apretada durante el bloqueo se descarta: cuando termina, sin otra tecla, nada.
        [Test]
        public void EnterDuranteElBloqueo_NoQuedaPendiente()
        {
            _lock.Advance(0.05f, confirm: true, back: false);

            Assert.AreEqual(DeathCommand.None, _lock.Advance(1f, confirm: false, back: false));
        }

        [Test]
        public void SinTeclas_NoPideNadaAunquePaseElBloqueo()
        {
            Assert.AreEqual(DeathCommand.None, _lock.Advance(2f, false, false));
        }

        [Test]
        public void EnterYEscapeJuntos_GanaEnter()
        {
            Assert.AreEqual(DeathCommand.Retry, _lock.Advance(0.4f, confirm: true, back: true));
        }

        // 📖 Cada muerte arranca su propio bloqueo: el de la muerte anterior no cuenta.
        [Test]
        public void OtraMuerte_VuelveABloquear()
        {
            _lock.Advance(1f, false, false);
            _lock.Begin(Lock);

            Assert.AreEqual(DeathCommand.None, _lock.Advance(0.1f, confirm: true, back: false));
        }

        [Test]
        public void SinBloqueo_EnterReintentaEnElPrimerCuadro()
        {
            _lock.Begin(0f);

            Assert.AreEqual(DeathCommand.Retry, _lock.Advance(0f, confirm: true, back: false));
        }
    }
}
