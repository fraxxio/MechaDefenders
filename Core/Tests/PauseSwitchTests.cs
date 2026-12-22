using NUnit.Framework;

namespace RoboDefenders.Core.Tests
{
    // Acceptance tests of Specs/pause-key.md.
    // Runs in Unity's Edit mode (NUnit 3.5) and under dotnet test (NUnit 3.14): only the API both have.
    public class PauseSwitchTests
    {
        [Test]
        public void ANewSwitchIsRunningAtFullSpeed()
        {
            var pause = new PauseSwitch();
            Assert.That(pause.IsPaused, Is.False);
            Assert.That(pause.TimeScale, Is.EqualTo(1f));
        }

        [Test]
        public void OnePressPausesAndStopsTime()
        {
            var pause = new PauseSwitch();
            pause.Press();
            Assert.That(pause.IsPaused, Is.True);
            Assert.That(pause.TimeScale, Is.EqualTo(0f));
        }

        [Test]
        public void ASecondPressLetsTheLevelGoOn()
        {
            var pause = new PauseSwitch();
            pause.Press();
            pause.Press();
            Assert.That(pause.IsPaused, Is.False);
            Assert.That(pause.TimeScale, Is.EqualTo(1f));
        }

        [Test]
        public void EveryPressFlipsTheSwitch()
        {
            var pause = new PauseSwitch();
            for (var presses = 1; presses <= 9; presses++)
            {
                pause.Press();
                var paused = presses % 2 == 1;
                Assert.That(pause.IsPaused, Is.EqualTo(paused), $"after {presses} presses");
                Assert.That(pause.TimeScale, Is.EqualTo(paused ? 0f : 1f), $"after {presses} presses");
            }
        }

        [Test]
        public void ANewSwitchStartsRunningWhateverAnotherOneIs()
        {
            var earlier = new PauseSwitch();
            earlier.Press();
            var fresh = new PauseSwitch();
            Assert.That(fresh.IsPaused, Is.False);
            Assert.That(fresh.TimeScale, Is.EqualTo(1f));
            Assert.That(earlier.IsPaused, Is.True, "the earlier switch is left as it was");
        }
    }
}
