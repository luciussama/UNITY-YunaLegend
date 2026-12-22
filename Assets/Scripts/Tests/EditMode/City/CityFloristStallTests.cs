using System.Linq;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Banca da florista (Sérgio, 2026-12-22): a antiga barricada de
    /// caixas/barris virou a banca, e a vaga do carrinho vizinho é
    /// calculada da área varrida dele — os dois nunca se invadem.
    /// </summary>
    [TestFixture]
    public sealed class CityFloristStallTests
    {
        private static CityStreetBlocker Find(CityMazeCatalog catalog, string id)
        {
            return catalog.StreetBlockers.First(b => b.Id == id);
        }

        [Test]
        public void Stall_ReplacesTheLooseBarricade_AndStaysADecoy()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            CityStreetBlocker stall = Find(catalog, CityFloristStallLayout.StallBlockerId);
            Assert.That(stall.Kind, Is.EqualTo(CityBlockerKind.FloristStall));
            Assert.That(stall.ClearsWithEarmuffs, Is.False,
                "A banca é cenário fixo: não abre com o fone, como a barricada não abria.");
        }

        [Test]
        public void Stall_NeverTouchesTheCart_InAnyCartState()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            CityStreetBlocker stall = Find(catalog, CityFloristStallLayout.StallBlockerId);
            CityStreetBlocker cart = Find(catalog, CityFloristStallLayout.BerthCartId);

            CityBlockerGeometry.GetBody(stall, 1f, 0f, 0,
                out float sx, out float sz, out float shw, out float shd);
            CityFloristStallLayout.GetCartSweptAabb(cart,
                out float minX, out float maxX, out float minZ, out float maxZ);

            float gapX = (sx - shw) - maxX;
            Assert.That(gapX, Is.GreaterThanOrEqualTo(0.5f),
                "A banca precisa ficar a pelo menos meio metro da área varrida do carrinho.");
            Assert.That(sz - shd, Is.LessThan(maxZ),
                "Sanidade: a banca e o carrinho são vizinhos no mesmo canto (sobreposição em Z esperada).");
        }

        [Test]
        public void BerthBeams_ClearTheSweptCart_AndCoverItsTravel()
        {
            var catalog = CityMazeCatalog.CreateDefault();
            CityStreetBlocker cart = Find(catalog, CityFloristStallLayout.BerthCartId);

            CityFloristStallLayout.GetCartSweptAabb(cart,
                out float minX, out float maxX, out float minZ, out float maxZ);
            CityFloristStallLayout.GetBerthBeams(cart,
                out float westX, out float eastX, out float centerZ, out float lengthZ);

            float westInner = westX + CityFloristStallLayout.BeamHalfWidth;
            float eastInner = eastX - CityFloristStallLayout.BeamHalfWidth;
            Assert.That(minX - westInner, Is.GreaterThanOrEqualTo(0.10f),
                "A viga oeste não pode encostar no carrinho em nenhum estado.");
            Assert.That(eastInner - maxX, Is.GreaterThanOrEqualTo(0.10f),
                "A viga leste não pode encostar no carrinho em nenhum estado.");
            Assert.That(centerZ - lengthZ * 0.5f, Is.LessThanOrEqualTo(minZ + 0.001f));
            Assert.That(centerZ + lengthZ * 0.5f, Is.GreaterThanOrEqualTo(maxZ - 0.001f),
                "As vigas precisam cobrir todo o vai-e-vem do carrinho (staging a aberto).");
        }
    }
}
