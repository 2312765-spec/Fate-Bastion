using NUnit.Framework;
using FateBastion.Heroes;

namespace FateBastion.Tests.EditMode.S6
{
    /// <summary>Attack cadence is deterministic and independent of Unity scene state.</summary>
    public class AttackTimerTests
    {
        [Test]
        public void Tick_FirstValidTarget_AttacksImmediately()
        {
            var timer = new AttackTimer();

            Assert.IsTrue(timer.Tick(0f, 1f, true));
        }

        [Test]
        public void Tick_OneAttackPerSecond_WaitsForScaledInterval()
        {
            var timer = new AttackTimer();
            Assert.IsTrue(timer.Tick(0f, 1f, true));

            Assert.IsFalse(timer.Tick(0.99f, 1f, true));
            Assert.IsTrue(timer.Tick(0.01f, 1f, true));
        }

        [Test]
        public void Tick_TargetLostAndFoundEarly_WaitsForTheRestOfTheInterval()
        {
            var timer = new AttackTimer();
            Assert.IsTrue(timer.Tick(0f, 1f, true));
            Assert.IsFalse(timer.Tick(0.5f, 1f, true));

            Assert.IsFalse(timer.Tick(0.1f, 1f, false));
            Assert.IsFalse(timer.Tick(0f, 1f, true), "A new target must not skip the cooldown.");
            Assert.IsTrue(timer.Tick(0.4f, 1f, true));
        }

        [Test]
        public void Tick_NoTargetForLongerThanInterval_AttacksAtOnceButOnlyOnce()
        {
            var timer = new AttackTimer();
            Assert.IsTrue(timer.Tick(0f, 1f, true));

            Assert.IsFalse(timer.Tick(5f, 1f, false));
            Assert.IsTrue(timer.Tick(0f, 1f, true));
            Assert.IsFalse(timer.Tick(0f, 1f, true), "Waiting with no target must not store several attacks.");
        }

        [Test]
        public void Tick_TargetFlickersEveryFrame_KeepsAttacksPerSecond()
        {
            var timer = new AttackTimer();
            int attacks = 0;
            // 10 s at 100 FPS, the target lost every other frame: still 1 attack per second (+ the first one).
            for (int frame = 0; frame < 1000; frame++)
                if (timer.Tick(0.01f, 1f, frame % 2 == 0)) attacks++;

            Assert.AreEqual(11, attacks, 1);
        }

        [Test]
        public void Reset_ThenTarget_AttacksImmediately()
        {
            var timer = new AttackTimer();
            Assert.IsTrue(timer.Tick(0f, 1f, true));
            Assert.IsFalse(timer.Tick(0.2f, 1f, true));

            timer.Reset();
            Assert.IsTrue(timer.Tick(0f, 1f, true));
        }

        [Test]
        public void Tick_AttackSpeedMultiplier_ShortensInterval()
        {
            var timer = new AttackTimer();
            Assert.IsTrue(timer.Tick(0f, 2f, true));

            Assert.IsFalse(timer.Tick(0.49f, 2f, true));
            Assert.IsTrue(timer.Tick(0.01f, 2f, true));
        }

        [Test]
        public void Tick_InvalidAttackSpeed_DoesNotAttack()
        {
            var timer = new AttackTimer();

            Assert.IsFalse(timer.Tick(0.1f, 0f, true));
            Assert.IsFalse(timer.Tick(0.1f, float.NaN, true));
        }
    }
}
