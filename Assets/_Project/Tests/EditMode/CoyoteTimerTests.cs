using NUnit.Framework;
using Rush.Core;

namespace Rush.Tests
{
    [TestFixture]
    public class CoyoteTimerTests
    {
        private const float Window = 0.1f;

        [Test]
        public void NeverGrounded_CannotJump()
        {
            var timer = new CoyoteTimer();

            Assert.IsFalse(timer.CanJump(Window));
        }

        [Test]
        public void OnGround_CanJump()
        {
            var timer = new CoyoteTimer();

            timer.Tick(grounded: true, deltaTime: 0.016f);

            Assert.IsTrue(timer.CanJump(Window));
        }

        [Test]
        public void JustLeftGround_InsideWindow_CanJump()
        {
            var timer = new CoyoteTimer();
            timer.Tick(true, 0.016f);


            timer.Tick(grounded: false, deltaTime: 0.04f);

            Assert.IsTrue(timer.CanJump(Window));
        }

        [Test]
        public void LeftGroundTooLongAgo_CannotJump()
        {
            var timer = new CoyoteTimer();
            timer.Tick(true, 0.016f);

            timer.Tick(false, 0.08f);
            timer.Tick(false, 0.08f);

            Assert.IsFalse(timer.CanJump(Window));
        }

        [Test]
        public void AfterConsume_CannotJumpAgainInTheAir()
        {
            var timer = new CoyoteTimer();
            timer.Tick(true, 0.016f);

            timer.Consume();
            timer.Tick(false, 0.02f);

            Assert.IsFalse(timer.CanJump(Window));
        }

        [Test]
        public void LandingAgain_ResetsTheWindow()
        {
            var timer = new CoyoteTimer();
            timer.Tick(true, 0.016f);
            timer.Consume();
            timer.Tick(false, 0.5f);

            timer.Tick(true, 0.016f);

            Assert.IsTrue(timer.CanJump(Window));
        }
    }
}
