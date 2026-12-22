using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Expansão estética (Sérgio, 2026-12-22): o céu noturno da Cidade —
    /// cúpula que segue a câmera, sem projetar/receber sombra, com a
    /// textura pintada em código (1024×512).
    /// </summary>
    public class CitySkyViewTests
    {
        [Test]
        public void SkyDome_BuildsWithPaintedTexture_AndFollowsCamera()
        {
            var root = new GameObject("SkyViewTest");
            try
            {
                var view = new CitySkyView(root.transform);
                Transform dome = root.transform.Find("CityNightSky/SkyDome");
                Assert.IsNotNull(dome, "A cúpula do céu deve existir.");

                var renderer = dome.GetComponent<MeshRenderer>();
                Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode);
                Assert.IsFalse(renderer.receiveShadows, "O céu não pode receber sombra da cidade.");

                Material material = renderer.sharedMaterial;
                Assert.IsNotNull(material);
                var texture = material.GetTexture("_BaseMap") as Texture2D;
                Assert.IsNotNull(texture, "O material do céu deve carregar a textura pintada.");
                Assert.AreEqual(1024, texture.width);
                Assert.AreEqual(512, texture.height);

                view.Sync(new Vector3(3f, 9f, -7f));
                Assert.AreEqual(new Vector3(3f, 9f, -7f), root.transform.Find("CityNightSky").position,
                    "A cúpula acompanha a câmera para o céu nunca ter borda.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
