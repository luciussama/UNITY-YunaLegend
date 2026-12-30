using System.IO;
using NUnit.Framework;
using UnityEngine;
using YunaLegend.Shared.Core;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV417Tests
    {
        [Test]
        public void FrenteC_StageProgressionMap_TransitionsDirectlyFromCityToTheatre()
        {
            bool hasNext = StageProgressionMap.TryGetNextScene("City_Gameplay", out string nextScene);

            Assert.That(hasNext, Is.True);
            Assert.That(nextScene, Is.EqualTo("Theatre_Gameplay"));
        }

        [Test]
        public void FrenteC_BuildSettings_ContainsEnabledCityAndTheatreScenes()
        {
            string buildSettingsPath = Path.Combine(Application.dataPath, "..", "ProjectSettings", "EditorBuildSettings.asset");
            string content = File.ReadAllText(buildSettingsPath);

            StringAssert.Contains("path: Assets/Scenes/City_Gameplay.unity", content);
            StringAssert.Contains("path: Assets/Scenes/Theatre_Gameplay.unity", content);
        }

        [Test]
        public void FrenteC_CityStageBootstrap_LoadsTheatreDirectlyOnCompleteAndPersistsCitySave()
        {
            string bootstrapPath = Path.Combine(
                Application.dataPath,
                "Scripts", "Runtime", "City", "Runtime", "Stage", "CityStageBootstrap.cs");
            string source = File.ReadAllText(bootstrapPath);

            StringAssert.Contains("public const string TheatreSceneName = \"Theatre_Gameplay\";", source);
            StringAssert.Contains("public const string CityCompletedPrefKey = \"YunaLegend.City.Completed\";", source);
            StringAssert.Contains("if (_run.Phase == CityPhase.Complete)", source);
            StringAssert.Contains("PlayerPrefs.SetInt(CityCompletedPrefKey, 1);", source);
            StringAssert.Contains("CheckpointSave.LoadFresh(TheatreSceneName);", source);
            StringAssert.Contains("city_transition_to_theatre", source);
        }

        [Test]
        public void FrenteD_LandingWindowFor_Is200msWithTouchAnd120msWithoutTouch()
        {
            Assert.That(TheatreRhythmRules.TouchLandingWindowSeconds, Is.EqualTo(0.200).Within(1e-6));
            Assert.That(TheatreRhythmRules.DesktopLandingWindowSeconds, Is.EqualTo(0.120).Within(1e-6));
            Assert.That(TheatreRhythmRules.LandingWindowFor(true), Is.EqualTo(0.200).Within(1e-6));
            Assert.That(TheatreRhythmRules.LandingWindowFor(false), Is.EqualTo(0.120).Within(1e-6));
        }

        [Test]
        public void FrenteD_ClassifyInput_150msOffset_PassesOnTouchAndFailsOnDesktop()
        {
            var clock = new BeatClock(BeatGrid.Official);
            double beatTime = clock.TimeOfBeat(10);

            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime + 0.150, hasTouch: true), Is.EqualTo(TheatreLandingResult.OnBeat));
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime - 0.150, hasTouch: true), Is.EqualTo(TheatreLandingResult.OnBeat));

            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime + 0.150, hasTouch: false), Is.EqualTo(TheatreLandingResult.OffBeat));
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime - 0.150, hasTouch: false), Is.EqualTo(TheatreLandingResult.OffBeat));
        }

        [Test]
        public void FrenteD_ClassifyInput_110msPassesBoth_And210msFailsBoth()
        {
            var clock = new BeatClock(BeatGrid.Official);
            double beatTime = clock.TimeOfBeat(12);

            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime + 0.110, hasTouch: true), Is.EqualTo(TheatreLandingResult.OnBeat));
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime + 0.110, hasTouch: false), Is.EqualTo(TheatreLandingResult.OnBeat));

            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime + 0.210, hasTouch: true), Is.EqualTo(TheatreLandingResult.OffBeat));
            Assert.That(TheatreRhythmRules.ClassifyInput(clock, beatTime + 0.210, hasTouch: false), Is.EqualTo(TheatreLandingResult.OffBeat));
        }

        [Test]
        public void FrenteD_Machine_ReportJumpInput_AppliesDesktop120msWindow()
        {
            var clock = new BeatClock(BeatGrid.Official);
            double beatTime = clock.TimeOfBeat(8);

            var desktopMachine = new TheatreActOneMachine();
            desktopMachine.TryStartMusic();
            desktopMachine.TryBeginTraversal();
            TheatreLandingResult desktopResult = desktopMachine.ReportJumpInput(beatTime + 0.150, TheatreRhythmRules.DesktopLandingWindowSeconds);
            Assert.That(desktopResult, Is.EqualTo(TheatreLandingResult.OffBeat));
            Assert.That(desktopMachine.State, Is.EqualTo(TheatreActOneState.Falling));

            var touchMachine = new TheatreActOneMachine();
            touchMachine.TryStartMusic();
            touchMachine.TryBeginTraversal();
            TheatreLandingResult touchResult = touchMachine.ReportJumpInput(beatTime + 0.150, TheatreRhythmRules.TouchLandingWindowSeconds);
            Assert.That(touchResult, Is.EqualTo(TheatreLandingResult.OnBeat));
            Assert.That(touchMachine.JumpCount, Is.EqualTo(1));
        }

        [Test]
        public void FrenteD_QaPilot_UnderDesktop120msWindow_HappyIsOnBeatAndOffbeatIsOffBeat()
        {
            var clock = new BeatClock(BeatGrid.Official);
            var happyPilot = new TheatreActOneQaPilot(clock, "happy");
            var offbeatPilot = new TheatreActOneQaPilot(clock, "offbeat");

            double beat3 = clock.TimeOfBeat(3);
            var obsHappy = new TheatreActOneQaObservation(TheatreActOneState.Traversal, beat3 + 0.020, 0f, 0f, false, true);
            TheatreActOneQaCommand happyCmd = happyPilot.Decide(obsHappy, 0.016f);
            Assert.That(happyCmd.JumpPressed, Is.True);
            Assert.That(
                TheatreRhythmRules.ClassifyInput(clock, beat3 + 0.020, hasTouch: false),
                Is.EqualTo(TheatreLandingResult.OnBeat));

            // First jump for offbeat pilot, then offbeat press on beat 5 + 0.5*period (~265ms)
            offbeatPilot.Decide(obsHappy, 0.016f);
            double beat5 = clock.TimeOfBeat(5);
            double beat6 = clock.TimeOfBeat(6);
            double midBeat = (beat5 + beat6) * 0.5;
            var obsOffbeat = new TheatreActOneQaObservation(TheatreActOneState.Traversal, midBeat, 0f, 0f, false, true, jumpCount: 1, requiredBeatIndex: 4);
            TheatreActOneQaCommand offbeatCmd = offbeatPilot.Decide(obsOffbeat, 0.016f);
            Assert.That(offbeatCmd.JumpPressed, Is.True);
            Assert.That(
                TheatreRhythmRules.ClassifyInput(clock, midBeat, hasTouch: false),
                Is.EqualTo(TheatreLandingResult.OffBeat));
        }
    }
}
