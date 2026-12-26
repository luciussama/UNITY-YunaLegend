using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    /// <summary>v4.11 explicitly retires the v4.9 running section.</summary>
    public sealed class TheatreActOneV49Tests
    {
        [Test]
        public void RetiredRunningClassificationCannotActivateAnywhere()
        {
            for (int i = -10; i <= 120; i++)
            {
                Assert.IsFalse(TheatreRouteMechanics.IsRunDestination(i));
            }
        }

        [TestCase(88)]
        [TestCase(89)]
        [TestCase(90)]
        [TestCase(107)]
        public void ActionRemainsJumpIncludingTheCurtainEntry(int current)
        {
            Assert.AreEqual("PULAR", TheatreRouteMechanics.ActionLabelFor(current));
        }
    }
}
