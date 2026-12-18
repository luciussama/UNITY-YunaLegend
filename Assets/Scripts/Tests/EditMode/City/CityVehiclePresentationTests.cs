using System.Linq;
using NUnit.Framework;
using UnityEngine;
using YunaLegend.City.Core;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Tests
{
    public sealed class CityVehiclePresentationTests
    {
        [Test]
        public void ParkedCarsDoNotIntersectActiveCrateBarricadesInAnyStoryStage()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            foreach (CityStoryStage stage in System.Enum.GetValues(typeof(CityStoryStage)))
            {
                foreach (CityStreetBlocker car in catalog.StreetBlockers.Where(b =>
                    b.Kind == CityBlockerKind.VintageCar && b.IsPresentInStage(stage)))
                {
                    foreach (CityStreetBlocker crates in catalog.StreetBlockers.Where(b =>
                        b.Kind == CityBlockerKind.StreetCrates && b.IsPresentInStage(stage)))
                    {
                        float overlapX = car.HalfWidth + crates.HalfWidth - Mathf.Abs(car.CenterX - crates.CenterX);
                        float overlapZ = car.HalfDepth + crates.HalfDepth - Mathf.Abs(car.CenterZ - crates.CenterZ);
                        Assert.That(overlapX <= 0.05f || overlapZ <= 0.05f, Is.True,
                            stage + ": " + car.Id + " intersects " + crates.Id);
                    }
                }
            }
        }

        [Test]
        public void Casa2ApproachAndReturnCarNeverOccupyTheStreetAtTheSameStage()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            CityStreetBlocker approach = catalog.StreetBlockers.First(b => b.Id == "blk_portal_casa2_approach");
            CityStreetBlocker car = catalog.StreetBlockers.First(b => b.Id == "blk_seal_casa2_east");

            Assert.That(approach.IsPresentInStage(CityStoryStage.GoingToCasa2), Is.True);
            Assert.That(car.IsPresentInStage(CityStoryStage.GoingToCasa2), Is.False);
            Assert.That(approach.IsPresentInStage(CityStoryStage.GoingToTheater), Is.False);
            Assert.That(car.IsPresentInStage(CityStoryStage.GoingToTheater), Is.True);

            var run = new CityRun();
            run.ResumeAfterFlowerHouse();
            Assert.That(run.IsPenetratingSolidObstacle(car.CenterX, car.CenterZ, CityRun.PlayerRadius), Is.True,
                "Removing the obsolete entrance barricade must preserve the solid return car.");
        }

        [TestCase(1.46f)]
        [TestCase(1.91f)]
        public void HeadlightsHaveTwoEmissiveLensesAndForwardFacingBeamsAtModelScale(float scale)
        {
            var root = new GameObject("CarLightsTest");
            try
            {
                var view = new CityCarLightsView(root.transform, scale);
                Light[] beams = root.GetComponentsInChildren<Light>();
                Renderer[] lenses = root.GetComponentsInChildren<Renderer>();
                Assert.That(beams.Length, Is.EqualTo(2));
                Assert.That(lenses.Length, Is.EqualTo(2));
                Assert.That(Mathf.Abs(beams[0].transform.position.z - beams[1].transform.position.z),
                    Is.EqualTo(0.788f * scale).Within(0.001f));
                foreach (Light beam in beams)
                {
                    Assert.That(beam.transform.position.x, Is.GreaterThan(0.99f * scale));
                    Assert.That(Vector3.Dot(beam.transform.forward, Vector3.right), Is.GreaterThan(0.95f));
                    Assert.That(beam.transform.forward.y, Is.LessThan(0f));
                }
                foreach (Renderer lens in lenses)
                {
                    Assert.That(lens.sharedMaterial.IsKeywordEnabled("_EMISSION"), Is.True);
                    Assert.That(lens.sharedMaterial.mainTexture, Is.SameAs(
                        Resources.Load<Texture2D>("CityProps/prop_vintage_car_albedo")),
                        "Keep the approved painted glass and rim rather than a flat primitive lens.");
                    Assert.That(lens.sharedMaterial.GetTexture("_EmissionMap"), Is.SameAs(lens.sharedMaterial.mainTexture));
                    Assert.That(lens.sharedMaterial.GetColor("_EmissionColor").maxColorComponent,
                        Is.InRange(0.25f, 1f), "Lenses must stay luminous without an HDR white disc.");
                }
                view.SetIntensity(6.2f);
                Assert.That(beams.Sum(b => b.intensity), Is.EqualTo(6.2f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
