using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldShelterTests
    {
        [Test]
        public void EveryShelterClearsTheWholeStandingBodyEvenOnSlopes()
        {
            foreach (DreamWorldCoverRockSpec rock in DreamWorldLayout.Build().CoverRocks)
            {
                for (float x = rock.Left + 18f; x <= rock.Right - 18f; x += 8f)
                {
                    Assert.IsTrue(DreamWorldShelterProfile.Protects(rock, x), rock.Id);
                    Assert.LessOrEqual(DreamWorldShelterProfile.TopY(rock),
                        DreamWorldLayout.MudTerrainTopAt(x) - DreamWorldConfig.YunaBodyHeight - 24f);
                }
                Assert.IsFalse(DreamWorldShelterProfile.Protects(rock, rock.Right + 1f));
            }
        }

        [Test]
        public void EveryShelterStandsOutAboveTheNaturalRelief()
        {
            // O abrigo precisa ser obvio para o jogador: topo bem acima do corpo em pe
            // e relevo local claramente maior que a ondulacao natural do terreno (+-28u).
            foreach (DreamWorldCoverRockSpec rock in DreamWorldLayout.Build().CoverRocks)
            {
                float exposed = DreamWorldLayout.MudTerrainTopAt(rock.CenterX) - DreamWorldShelterProfile.TopY(rock);
                Assert.That(exposed, Is.GreaterThanOrEqualTo(DreamWorldConfig.YunaBodyHeight + 140f), rock.Id);
            }
        }

        [Test]
        public void GroundLightCannotPaintAnyProtectedPositionOrBridgeTheShelterEdges()
        {
            var rocks = DreamWorldLayout.Build().CoverRocks;
            foreach (var rock in rocks)
            {
                Assert.IsTrue(DreamWorldShelterProfile.ShadowsGround(rocks, rock.Left));
                Assert.IsTrue(DreamWorldShelterProfile.ShadowsGround(rocks, rock.Right));
                for (float x = rock.Left; x <= rock.Right; x += 4f)
                {
                    Assert.IsTrue(DreamWorldShelterProfile.ShadowsGround(rocks, x));
                }
                Assert.IsFalse(DreamWorldShelterProfile.ShadowsGround(rocks, rock.Right + 2f));
            }
        }

        [Test]
        public void LightEndsAtTheFirstShelterSurfaceAndDoesNotReachProtectedGround()
        {
            var rock = DreamWorldLayout.Build().CoverRocks[0];
            var profiles = new[] { new DreamWorldShelterProfile(rock) };
            float top = DreamWorldShelterProfile.TopY(rock);
            float ground = DreamWorldLayout.MudTerrainTopAt(rock.CenterX);
            float t = DreamWorldShelterProfile.ClipRay(profiles,
                rock.CenterX, top - 50f, 465f, rock.CenterX, ground, 0f);
            Assert.That(t, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.Less(top - 50f + (ground - top + 50f) * t, ground);
            Assert.AreEqual(1f, DreamWorldShelterProfile.ClipRay(profiles,
                rock.Right + 30f, top - 50f, 465f, rock.Right + 30f, ground, 0f));
        }

        [Test]
        public void RayParallelToShelterFaceOutsideItIsNotClipped()
        {
            var rock = DreamWorldLayout.Build().CoverRocks[0];
            var profiles = new[] { new DreamWorldShelterProfile(rock) };
            float y = DreamWorldShelterProfile.TopY(rock) - 1f;
            Assert.AreEqual(1f, DreamWorldShelterProfile.ClipRay(profiles,
                rock.Left - 50f, y, 100f, rock.Right + 50f, y, 100f));
        }
    }
}
