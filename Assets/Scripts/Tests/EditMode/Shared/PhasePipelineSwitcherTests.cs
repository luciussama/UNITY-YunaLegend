using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using YunaLegend.Shared.Runtime;

namespace YunaLegend.Shared.Tests
{
    /// <summary>
    /// Guards the per-phase URP pipeline split: each phase scene must map to
    /// its own quality profile, and each profile's pipeline asset must keep
    /// the lighting settings that phase needs. A performance tuning made for
    /// one phase (e.g. the City) must never silently change another phase
    /// (e.g. the ToyRoom) again.
    /// </summary>
    public sealed class PhasePipelineSwitcherTests
    {
        [TestCase("ToyRoom_Gameplay", PhasePipelineSwitcher.ToyRoomQualityName)]
        [TestCase("TitleScreen", PhasePipelineSwitcher.ToyRoomQualityName)]
        [TestCase("City_Gameplay", PhasePipelineSwitcher.CityQualityName)]
        [TestCase("Arena_Gameplay", PhasePipelineSwitcher.DefaultQualityName)]
        [TestCase("BearChase_Gameplay", PhasePipelineSwitcher.DefaultQualityName)]
        [TestCase("Picnic_Gameplay", PhasePipelineSwitcher.DefaultQualityName)]
        [TestCase("DreamWorld_Gameplay", PhasePipelineSwitcher.DefaultQualityName)]
        [TestCase("Brinquedao_Gameplay", PhasePipelineSwitcher.DefaultQualityName)]
        [TestCase("FlowerHouse_Gameplay", PhasePipelineSwitcher.DefaultQualityName)]
        [TestCase("Fase-Jogavel-Completa", PhasePipelineSwitcher.DefaultQualityName)]
        public void SceneMapsToItsPhaseProfile(string sceneName, string expectedLevel)
        {
            Assert.That(
                PhasePipelineSwitcher.GetQualityLevelNameForScene(sceneName),
                Is.EqualTo(expectedLevel));
        }

        [Test]
        public void ToyRoomProfileKeepsAdditionalLightShadows()
        {
            UniversalRenderPipelineAsset pipeline = LoadPipelineForLevel(PhasePipelineSwitcher.ToyRoomQualityName);

            Assert.That(pipeline.supportsAdditionalLightShadows, Is.True,
                "ToyRoom window/fairy lights are additional lights and must cast shadows.");
            Assert.That(pipeline.maxAdditionalLightsCount, Is.GreaterThanOrEqualTo(8));
            Assert.That(HasActiveSsao(pipeline), Is.True,
                "ToyRoom relies on screen-space ambient occlusion for contact shadows.");
        }

        [Test]
        public void CityProfileKeepsFullQualitySettings()
        {
            UniversalRenderPipelineAsset pipeline = LoadPipelineForLevel(PhasePipelineSwitcher.CityQualityName);

            Assert.That(pipeline.supportsAdditionalLightShadows, Is.True,
                "City runs full quality after the collision broadphase and sparse crowd removed the old CPU cost.");
            Assert.That(pipeline.maxAdditionalLightsCount, Is.GreaterThanOrEqualTo(8));
            Assert.That(HasActiveSsao(pipeline), Is.True,
                "City uses screen-space ambient occlusion like the other phases.");
        }

        [Test]
        public void DefaultProfileKeepsAdditionalLightShadows()
        {
            UniversalRenderPipelineAsset pipeline = LoadPipelineForLevel(PhasePipelineSwitcher.DefaultQualityName);

            Assert.That(pipeline.supportsAdditionalLightShadows, Is.True,
                "DreamWorld, Arena and BearChase have shadow-casting additional lights.");
        }

        [Test]
        public void PhaseProfilesUseDistinctPipelineAssets()
        {
            UniversalRenderPipelineAsset toyRoom = LoadPipelineForLevel(PhasePipelineSwitcher.ToyRoomQualityName);
            UniversalRenderPipelineAsset city = LoadPipelineForLevel(PhasePipelineSwitcher.CityQualityName);
            UniversalRenderPipelineAsset fallback = LoadPipelineForLevel(PhasePipelineSwitcher.DefaultQualityName);

            Assert.That(toyRoom, Is.Not.SameAs(city));
            Assert.That(toyRoom, Is.Not.SameAs(fallback));
            Assert.That(city, Is.Not.SameAs(fallback));
        }

        private static UniversalRenderPipelineAsset LoadPipelineForLevel(string levelName)
        {
            int index = Array.IndexOf(QualitySettings.names, levelName);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), $"Quality level '{levelName}' is missing.");

            int previous = QualitySettings.GetQualityLevel();
            try
            {
                QualitySettings.SetQualityLevel(index, false);
                var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                Assert.That(pipeline, Is.Not.Null, $"Quality level '{levelName}' has no URP asset.");
                return pipeline;
            }
            finally
            {
                QualitySettings.SetQualityLevel(previous, false);
            }
        }

        private static bool HasActiveSsao(UniversalRenderPipelineAsset pipeline)
        {
            foreach (ScriptableRendererData rendererData in pipeline.rendererDataList)
            {
                if (rendererData == null)
                {
                    continue;
                }

                foreach (ScriptableRendererFeature feature in rendererData.rendererFeatures)
                {
                    if (feature is ScreenSpaceAmbientOcclusion && feature.isActive)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
