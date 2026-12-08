using System;
using NUnit.Framework;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Tests
{
    public sealed class PlaygroundFootPlantTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void PaintedSoleStaysAtTheSameWorldPointThroughoutEachSupport(int hz)
        {
            for (int foot = 0; foot < 2; foot++)
            {
                bool front = foot == 0;
                bool wasPlanted = false;
                double previousX = 0;
                for (int frame = 0; frame < hz * 9; frame++)
                {
                    float distance = frame / (float)hz * 0.18f;
                    var target = PlaygroundFootPlant.Target(distance, front);
                    var angles = PlaygroundFootPlant.Solve(target, front);
                    double hip = angles.Hip * Math.PI / 180;
                    double shin = (angles.Hip + angles.Knee) * Math.PI / 180;
                    double sole = (angles.Hip + angles.Knee + angles.Ankle) * Math.PI / 180;
                    double sx = front ? PlaygroundFootPlant.FrontSoleX : PlaygroundFootPlant.BackSoleX;
                    double sy = front ? PlaygroundFootPlant.FrontSoleY : PlaygroundFootPlant.BackSoleY;
                    double x = (front ? -0.014 : 0.014) + PlaygroundFootPlant.UpperLeg * Math.Sin(hip)
                        + PlaygroundFootPlant.LowerLeg * Math.Sin(shin) + sx * Math.Cos(sole) - sy * Math.Sin(sole);
                    double y = PlaygroundFootPlant.HipHeight - PlaygroundFootPlant.UpperLeg * Math.Cos(hip)
                        - PlaygroundFootPlant.LowerLeg * Math.Cos(shin) + sx * Math.Sin(sole) + sy * Math.Cos(sole);
                    Assert.That(x, Is.EqualTo(target.X).Within(0.00001));
                    Assert.That(y, Is.EqualTo(target.Y).Within(0.00001));
                    if (target.Planted && wasPlanted)
                        Assert.That(distance + x, Is.EqualTo(previousX).Within(0.00001));
                    previousX = distance + x;
                    wasPlanted = target.Planted;
                }
            }
        }

        [Test]
        public void NumberOfStepsUsesTravelAndImageScaleRatherThanElapsedTime()
        {
            float desktop = PlaygroundFootPlant.DistanceInRigUnits(435f, 273f, 0.58f);
            float portrait = PlaygroundFootPlant.DistanceInRigUnits(132f, 148f, 0.58f);
            Assert.That(desktop / PlaygroundFootPlant.WalkCycleDistance, Is.GreaterThan(5f));
            Assert.That(portrait / PlaygroundFootPlant.WalkCycleDistance, Is.LessThan(3f));
            var first = PlaygroundArrivalMotion.EvaluateDistance(0.4f, 1f);
            var later = PlaygroundArrivalMotion.EvaluateDistance(0.4f, 8f);
            Assert.That(first.FrontLegDeg, Is.EqualTo(later.FrontLegDeg));
            Assert.That(first.BackLegDeg, Is.EqualTo(later.BackLegDeg));
        }
    }
}
