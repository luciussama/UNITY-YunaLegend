using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Orçamento de sombras dos postes (desempenho, Sérgio, 2026-12-22):
    /// no máximo N spots projetam sombra — sempre os mais próximos da
    /// Yuna; a luz de todos permanece acesa.
    /// </summary>
    public class CityLanternShadowBudgetTests
    {
        private static List<Vector3> LineOfSpots(int count)
        {
            var positions = new List<Vector3>(count);
            for (int i = 0; i < count; i++)
            {
                positions.Add(new Vector3(i * 10f, 0f, 0f));
            }

            return positions;
        }

        [Test]
        public void Select_KeepsOnlyTheNearestSix()
        {
            List<Vector3> positions = LineOfSpots(17);
            var selected = new HashSet<int>();

            CityMazeView.SelectShadowSpotIndices(positions, new Vector3(21f, 0f, 0f), 6, selected);

            Assert.AreEqual(6, selected.Count);
            // Em volta de x=21: os índices 0..4 distam 21,11,1,9,19; o 5º dista 29.
            Assert.IsTrue(selected.Contains(2), "O spot sobre a jogadora projeta sombra.");
            Assert.IsTrue(selected.Contains(1));
            Assert.IsTrue(selected.Contains(3));
            Assert.IsTrue(selected.Contains(0));
            Assert.IsTrue(selected.Contains(4));
            Assert.IsTrue(selected.Contains(5), "O sexto mais próximo (29 m) entra.");
            Assert.IsFalse(selected.Contains(6), "O sétimo (39 m) fica de fora.");
            Assert.IsFalse(selected.Contains(16), "O spot mais distante não projeta sombra.");
        }

        [Test]
        public void Select_FewerSpotsThanBudget_SelectsAll()
        {
            List<Vector3> positions = LineOfSpots(4);
            var selected = new HashSet<int>();

            CityMazeView.SelectShadowSpotIndices(positions, Vector3.zero, 6, selected);

            Assert.AreEqual(4, selected.Count);
        }

        [Test]
        public void Select_ZeroBudget_SelectsNone()
        {
            List<Vector3> positions = LineOfSpots(17);
            var selected = new HashSet<int> { 3 };

            CityMazeView.SelectShadowSpotIndices(positions, Vector3.zero, 0, selected);

            Assert.IsEmpty(selected);
        }
    }
}
