using NUnit.Framework;
using UnityEngine;
using YunaLegend.DarkRoom;
using YunaLegend.Illustrated25D.Preview.Controllers;

namespace YunaLegend.Tests
{
    /// <summary>
    /// Balanceamento do Quarto Escuro (auditoria de dificuldade de 2026-12-20,
    /// item 9): auto-mira por modo, presets Easy (runSpeed x0,85,
    /// coyote/buffer 0,20 s), rampa continua de velocidade da Etapa 2,
    /// vaos finais de 4,5 m alcancaveis e checkpoint intermediario na
    /// plataforma 29 da volta.
    /// </summary>
    [TestFixture]
    public class DarkRoomBalanceTuningTests
    {
        [TearDown]
        public void RestoreEasyModePref()
        {
            PlayerPrefs.SetInt(DarkRoomBalanceTuning.EasyModePrefKey, 0);
            PlayerPrefs.Save();
        }

        [Test]
        public void AutoAimStrength_NormalIs055_EasyKeeps075()
        {
            Assert.AreEqual(0.55f, DarkRoomBalanceTuning.AutoAimStrength(false), 0.0001f);
            Assert.AreEqual(0.75f, DarkRoomBalanceTuning.AutoAimStrength(true), 0.0001f);
        }

        [Test]
        public void PlayerPreset_AppliesAutoAimAndJumpWindowsPerMode()
        {
            var go = new GameObject("BalancePlayer");
            go.AddComponent<CharacterController>();
            var player = go.AddComponent<Yuna25DPlayerController>();

            player.ApplyDifficultyPreset(false);
            Assert.AreEqual(0.55f, player.AutoAimStrength, 0.0001f);
            Assert.AreEqual(0.15f, player.CoyoteTime, 0.0001f);
            Assert.AreEqual(0.15f, player.JumpBufferTime, 0.0001f);

            player.ApplyDifficultyPreset(true);
            Assert.AreEqual(0.75f, player.AutoAimStrength, 0.0001f);
            Assert.AreEqual(0.20f, player.CoyoteTime, 0.0001f);
            Assert.AreEqual(0.20f, player.JumpBufferTime, 0.0001f);

            GameObject.DestroyImmediate(go);
        }

        [Test]
        public void EasyRunSpeed_Is085OfNormal()
        {
            Assert.AreEqual(4.0f, DarkRoomBalanceTuning.RunSpeed(4.0f, false), 0.0001f);
            Assert.AreEqual(3.4f, DarkRoomBalanceTuning.RunSpeed(4.0f, true), 0.0001f);
            Assert.AreEqual(5.1f, DarkRoomBalanceTuning.Stage2RunSpeed(21, true), 0.0001f);
        }

        [Test]
        public void Stage2SpeedRamp_IsContinuousFromAnchorPlatform9()
        {
            Assert.AreEqual(4.0f, DarkRoomBalanceTuning.Stage2RunSpeed(9, false), 0.0001f);
            Assert.AreEqual(6.0f, DarkRoomBalanceTuning.Stage2RunSpeed(21, false), 0.0001f);

            float expectedStep = DarkRoomBalanceTuning.Stage2RunSpeed(10, false)
                - DarkRoomBalanceTuning.Stage2RunSpeed(9, false);
            Assert.Greater(expectedStep, 0f, "A rampa nao pode ficar plana de 9 para 10.");

            for (int platform = 10; platform < 21; platform++)
            {
                float step = DarkRoomBalanceTuning.Stage2RunSpeed(platform + 1, false)
                    - DarkRoomBalanceTuning.Stage2RunSpeed(platform, false);
                Assert.AreEqual(expectedStep, step, 0.0001f,
                    $"Incremento de velocidade deve ser uniforme entre {platform} e {platform + 1} (sem descontinuidade 10->11).");
            }
        }

        [Test]
        public void Stage2Gaps_AreMonotonicAndFinalGapIs45()
        {
            Assert.AreEqual(4.5f, DarkRoomBalanceTuning.Stage2GapAfter(20), 0.0001f);

            float previous = 0f;
            for (int platform = 10; platform <= 20; platform++)
            {
                float gap = DarkRoomBalanceTuning.Stage2GapAfter(platform);
                Assert.Greater(gap, previous, $"Vao apos a plataforma {platform} deve crescer monotonicamente.");
                previous = gap;
            }

            // O gerador mede os vaos entre superficies reais de apoio: o vao
            // gerado deve coincidir com o preset.
            var stage2 = DarkRoomThreeStageCircuitGenerator.GenerateStage2Platforms();
            for (int i = 0; i < stage2.Count - 1; i++)
            {
                float generatedGap = PlatformSupportProfile.Gap(
                    DarkRoomPlatformGeometry.GetSupportProfile(stage2[i]),
                    DarkRoomPlatformGeometry.GetSupportProfile(stage2[i + 1]),
                    1f);
                Assert.AreEqual(DarkRoomBalanceTuning.Stage2GapAfter(10 + i), generatedGap, 0.01f,
                    $"Vao gerado entre {10 + i} e {11 + i} deve seguir o preset.");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Stage2Jumps_RemainReachableWithRuntimeGravity(bool easyMode)
        {
            const float gravity = 28f;
            var stage2 = DarkRoomThreeStageCircuitGenerator.GenerateStage2Platforms();

            for (int i = 0; i < stage2.Count - 1; i++)
            {
                int platform = 10 + i;
                float speed = DarkRoomBalanceTuning.Stage2RunSpeed(platform, easyMode);
                float jumpHeight = DarkRoomBalanceTuning.Stage2JumpHeight(platform);
                float deltaY = stage2[i + 1].TopSurfaceCenter.y - stage2[i].TopSurfaceCenter.y;
                float gap = DarkRoomBalanceTuning.Stage2GapAfter(platform);

                float tUp = Mathf.Sqrt(2f * jumpHeight / gravity);
                float tDown = Mathf.Sqrt(2f * Mathf.Max(0.05f, jumpHeight - deltaY) / gravity);
                float tFlight = tUp + tDown;
                float baseReach = speed * tFlight;

                if (!easyMode)
                {
                    Assert.Greater(baseReach, gap,
                        $"No Normal o alcance balistico puro ({baseReach:F2} m) deve superar o vao ({gap:F2} m) entre {platform} e {platform + 1}.");
                }

                // Modelo do controlador (ComputeJumpHorizontalSpeed): salto a
                // partir da borda de saida, auto-mira em direcao ao ponto de
                // pouso com clamp de velocidade [0,80x, 1,22x] no sentido +X.
                var targetProfile = DarkRoomPlatformGeometry.GetSupportProfile(stage2[i + 1]);
                float targetWidth = targetProfile.MaxX - targetProfile.MinX;
                float landingX = targetProfile.LandingPoint(stage2[i + 1].x + stage2[i + 1].contact.offsetX, 1f, .12f).x;
                float distToLanding = gap + (landingX - targetProfile.MinX);

                float desiredReach = Mathf.Lerp(baseReach, distToLanding, DarkRoomBalanceTuning.AutoAimStrength(easyMode));
                float aimedSpeed = Mathf.Clamp(desiredReach / tFlight, 0.80f * speed, 1.22f * speed);
                float aimedReach = aimedSpeed * tFlight;

                Assert.Greater(aimedReach, gap,
                    $"Alcance com auto-mira ({aimedReach:F2} m) deve superar o vao ({gap:F2} m) entre {platform} e {platform + 1} (easy={easyMode}).");
                Assert.LessOrEqual(aimedReach, gap + targetWidth,
                    $"Alcance com auto-mira ({aimedReach:F2} m) deve pousar sobre o apoio entre {platform} e {platform + 1} (easy={easyMode}).");
            }
        }

        [Test]
        public void GlobalEasyModeToggle_DrivesOpeningSpeedAndPreset()
        {
            var go = new GameObject("BalanceProgression");
            var playerGo = new GameObject("BalancePlayer");
            playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<Yuna25DPlayerController>();
            var progression = go.AddComponent<DarkRoomProgressionManager>();
            progression.BindPlayer(player);

            PlayerPrefs.SetInt(DarkRoomBalanceTuning.EasyModePrefKey, 1);
            PlayerPrefs.Save();
            progression.HandleOpeningCompleted();

            Assert.IsTrue(progression.EasyMode);
            Assert.AreEqual(DarkRoomStartLayout.RunSpeed * 0.85f, player.RunSpeed, 0.0001f);
            Assert.AreEqual(0.75f, player.AutoAimStrength, 0.0001f);
            Assert.AreEqual(0.20f, player.CoyoteTime, 0.0001f);

            GameObject.DestroyImmediate(go);
            GameObject.DestroyImmediate(playerGo);
        }

        [Test]
        public void CameraScrollSpeed_EasyKeeps078MultiplierOnEffectiveRunSpeed()
        {
            Assert.AreEqual(6.0f, DarkRoomBalanceTuning.CameraScrollSpeed(6.0f, false), 0.0001f);
            Assert.AreEqual(6.0f * 0.85f * 0.78f, DarkRoomBalanceTuning.CameraScrollSpeed(6.0f, true), 0.0001f);
            Assert.AreEqual(0.78f, DarkRoomBalanceTuning.EasyCameraSpeedMultiplier, 0.0001f);
        }

        [Test]
        public void Stage2ContinuousRunSpeed_NeverDropsWhenLandingOnPlatform11()
        {
            // Rampa temporal sobre a plataforma 10: 4,0 -> 5,4 m/s em 1,6 s.
            float appliedNormal = 4.0f;
            for (int step = 0; step <= 16; step++)
            {
                float desired = Mathf.Lerp(4.0f, 5.4f, step / 16f);
                float speed = DarkRoomBalanceTuning.Stage2ContinuousRunSpeed(appliedNormal, desired, false);
                Assert.AreEqual(desired, speed, 0.0001f);
                appliedNormal = Mathf.Max(appliedNormal, desired);
            }

            Assert.AreEqual(5.4f, appliedNormal, 0.0001f);

            // Pousar na 11: a rampa por plataforma daria 4,18 m/s; a
            // velocidade aplicada preserva os 5,4 m/s (sem reset).
            float platformRamp11 = Mathf.Lerp(
                DarkRoomFullStageCatalog.Stage2InitialSpeed,
                DarkRoomFullStageCatalog.Stage2MaxSpeed,
                (11 - 10) / 11f);
            Assert.AreEqual(4.18f, platformRamp11, 0.01f);
            Assert.AreEqual(5.4f,
                DarkRoomBalanceTuning.Stage2ContinuousRunSpeed(appliedNormal, platformRamp11, false),
                0.0001f);
            Assert.AreEqual(5.4f * 0.85f,
                DarkRoomBalanceTuning.Stage2ContinuousRunSpeed(appliedNormal, platformRamp11, true),
                0.0001f);

            // Da 11 em diante a velocidade segue a rampa sem nunca cair.
            float current = appliedNormal;
            for (int platform = 11; platform <= 21; platform++)
            {
                float desired = Mathf.Lerp(
                    DarkRoomFullStageCatalog.Stage2InitialSpeed,
                    DarkRoomFullStageCatalog.Stage2MaxSpeed,
                    (platform - 10) / 11f);
                float speed = DarkRoomBalanceTuning.Stage2ContinuousRunSpeed(current, desired, false);
                Assert.GreaterOrEqual(speed, current - 0.0001f,
                    $"Velocidade nao pode cair ao pousar na plataforma {platform}.");
                current = Mathf.Max(current, desired);
            }

            Assert.AreEqual(6.0f, current, 0.0001f);
        }

        [Test]
        public void Stage2CatalogGaps_FinalIs45_AndGeneratedSpecsMatch()
        {
            Assert.AreEqual(2.35f, DarkRoomFullStageCatalog.Stage2GapAfter(10), 0.0001f);
            Assert.AreEqual(4.5f, DarkRoomFullStageCatalog.Stage2GapAfter(20), 0.0001f);
            Assert.AreEqual(4.5f, DarkRoomFullStageCatalog.Stage2FinalGap, 0.0001f);

            float previous = 0f;
            for (int platform = 10; platform <= 20; platform++)
            {
                float gap = DarkRoomFullStageCatalog.Stage2GapAfter(platform);
                Assert.Greater(gap, previous, $"Vao apos a plataforma {platform} deve crescer monotonicamente.");
                previous = gap;
            }

            var specs = DarkRoomFullStageCatalog.BuildSpecsUpTo(21);
            Assert.AreEqual(12, specs.Length);
            for (int i = 0; i < specs.Length - 1; i++)
            {
                float prevSupportMaxX = specs[i].targetX + specs[i].SupportOffsetX + specs[i].SupportWidth * 0.5f;
                float nextSupportMinX = specs[i + 1].targetX + specs[i + 1].SupportOffsetX - specs[i + 1].SupportWidth * 0.5f;
                Assert.AreEqual(DarkRoomFullStageCatalog.Stage2GapAfter(10 + i), nextSupportMinX - prevSupportMaxX, 0.001f,
                    $"Vao gerado entre {10 + i} e {11 + i} deve seguir o preset (final 4,5 m).");
            }
        }

        [Test]
        public void Phase3IntermediateCheckpoint_ResumesOnPlatform29()
        {
            var go = new GameObject("BalanceProgression");
            var playerGo = new GameObject("BalancePlayer");
            playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<Yuna25DPlayerController>();
            var progression = go.AddComponent<DarkRoomProgressionManager>();
            progression.BindPlayer(player);

            progression.StartPhase3AfterPlotTwist();
            Assert.AreEqual(-1, progression.Phase3IntermediateCheckpointPlatform);

            // Morrer antes do checkpoint intermediario retoma do chao da porta falsa.
            player.TriggerDeath("Queda antes do checkpoint");
            progression.RetryCurrentCheckpoint();
            Assert.AreEqual(21, progression.CurrentPlatformIndex);

            // Pousar na plataforma 29 grava o checkpoint intermediario.
            progression.NotifyPlatformLanded(DarkRoomBalanceTuning.Phase3IntermediateCheckpointPlatform);
            Assert.AreEqual(29, progression.Phase3IntermediateCheckpointPlatform);

            player.TriggerDeath("Queda apos o checkpoint");
            progression.RetryCurrentCheckpoint();

            Assert.IsFalse(player.IsDead);
            Assert.AreEqual(29, progression.CurrentPlatformIndex);
            Assert.AreEqual(29, player.CurrentSupportIndex);
            Assert.AreEqual(-1f, player.RunDirection);
            Assert.AreEqual(
                DarkRoomBalanceTuning.Phase3RunSpeed(29, progression.EasyMode),
                player.RunSpeed,
                0.0001f);

            GameObject.DestroyImmediate(go);
            GameObject.DestroyImmediate(playerGo);
        }
    }
}
