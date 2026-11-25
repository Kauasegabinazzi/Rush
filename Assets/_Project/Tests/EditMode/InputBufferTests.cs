using NUnit.Framework;
using Rush.Core;


namespace Rush.Tests
{
    [TestFixture]
    public class InputBufferTests
    {
        private const float Window = 0.15f;

        [Test]
        public void NeverPressed_HasNoPress()
        {
            var buffer = new InputBuffer();

            Assert.IsFalse(buffer.HasPress(Window));
        }

        [Test]
        public void PressedThisFrame_HasPress()
        {
            var buffer = new InputBuffer();

            buffer.Tick(pressedThisFrame: true, deltaTime: 0.016f);

            Assert.IsTrue(buffer.HasPress(Window));
        }

        [Test]
        public void PressedJustBefore_InsideWindow_HasPress()
        {
            var buffer = new InputBuffer();
            buffer.Tick(true, 0.016f);

            buffer.Tick(false, 0.05f);
            buffer.Tick(false, 0.05f);

            Assert.IsTrue(buffer.HasPress(Window));
        }

        [Test]
        public void PressedTooLongAgo_HasNoPress()
        {
            var buffer = new InputBuffer();
            buffer.Tick(true, 0.016f);

            buffer.Tick(false, 0.1f);
            buffer.Tick(false, 0.1f);

            Assert.IsFalse(buffer.HasPress(Window));
        }

        [Test]
        public void AfterConsume_HasNoPress()
        {
            var buffer = new InputBuffer();
            buffer.Tick(true, 0.016f);

            buffer.Consume();

            Assert.IsFalse(buffer.HasPress(Window));
        }

        [Test]
        public void NewPressAfterConsume_HasPressAgain()
        {
            var buffer = new InputBuffer();
            buffer.Tick(true, 0.016f);
            buffer.Consume();
            buffer.Tick(false, 0.3f);

            buffer.Tick(true, 0.016f);

            Assert.IsTrue(buffer.HasPress(Window));
        }
    }
}
