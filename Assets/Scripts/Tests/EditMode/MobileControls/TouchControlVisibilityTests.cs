using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using YunaLegend.Presentation;

namespace YunaLegend.MobileControls.Tests
{
    public sealed class TouchControlVisibilityTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void CapabilityControlsRenderingAndRaycastsWithoutChangingArtwork(bool touch)
        {
            var root = new GameObject("Action", typeof(RectTransform), typeof(Image));
            try
            {
                Image image = root.GetComponent<Image>();
                image.color = new Color(0.3f, 0.2f, 0.7f, 0.25f);
                Color before = image.color;
                MobileControlLayout.Attach(root.GetComponent<RectTransform>(), true);
                var gate = root.GetComponent<TouchControlVisibility>();
                Assert.IsNotNull(gate);
                gate.Apply(touch);
                CanvasGroup group = root.GetComponent<CanvasGroup>();
                Assert.That(group.alpha, Is.EqualTo(touch ? 1f : 0f));
                Assert.That(group.blocksRaycasts, Is.EqualTo(touch));
                Assert.That(group.interactable, Is.EqualTo(touch));
                Assert.That(image.color, Is.EqualTo(before));
                gate.Apply(!touch);
                Assert.That(group.alpha, Is.EqualTo(touch ? 0f : 1f));
                gate.Apply(touch);
                Assert.That(group.alpha, Is.EqualTo(touch ? 1f : 0f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("DarkRoom/Hud/DarkRoomMobileControls.cs")]
        [TestCase("ToyRoom/Runtime/Hud/ToyRoomHudController.cs")]
        [TestCase("Arena/Runtime/Hud/ArenaHudController.cs")]
        [TestCase("BearChase/Runtime/Hud/BearChaseHudController.cs")]
        [TestCase("Picnic/Runtime/Hud/PicnicNarrativeAndHudController.cs")]
        [TestCase("DreamWorld/Runtime/Hud/DreamWorldHudController.cs")]
        [TestCase("Brinquedao/Runtime/Hud/PlaygroundHud.cs")]
        [TestCase("City/Runtime/Hud/CityHudController.cs")]
        [TestCase("FlowerHouse/Runtime/Hud/FlowerHouseHudController.cs")]
        [TestCase("Theatre/Runtime/TheatreHudController.cs")]
        public void EveryPlayableHudUsesCapabilityGatedSharedControls(string relative)
        {
            string source = File.ReadAllText("Assets/Scripts/Runtime/" + relative);
            StringAssert.Contains("MobileControlLayout.Attach(", source, relative);
        }
        [Test]
        public void NativeTouchCapabilityIsRecognizedIndependentlyOfPlatformOrWindowSize()
        {
            Touchscreen device = InputSystem.AddDevice<Touchscreen>();
            try
            {
                Assert.IsTrue(TouchControlVisibility.HasTouch);
            }
            finally
            {
                InputSystem.RemoveDevice(device);
            }
            Assert.That(TouchControlVisibility.HasTouch,
                Is.EqualTo(Input.touchSupported || Touchscreen.current != null));
        }

        [TestCase("DarkRoom/Hud/DarkRoomMobileControls.cs")]
        [TestCase("ToyRoom/Runtime/Hud/ToyRoomHudController.cs")]
        [TestCase("Arena/Runtime/Hud/ArenaHudController.cs")]
        [TestCase("BearChase/Runtime/Hud/BearChaseHudController.cs")]
        [TestCase("DreamWorld/Runtime/Hud/DreamWorldHudController.cs")]
        [TestCase("City/Runtime/Hud/CityHudController.cs")]
        [TestCase("FlowerHouse/Runtime/Hud/FlowerHouseHudController.cs")]
        [TestCase("Brinquedao/Runtime/Hud/PlaygroundHud.cs")]
        public void StageContainerActivationUsesTheSharedCapability(string relative)
        {
            string source = File.ReadAllText("Assets/Scripts/Runtime/" + relative);
            StringAssert.Contains("TouchControlVisibility.HasTouch", source);
            StringAssert.DoesNotContain("Input.touchSupported || Screen.width < 900", source);
            StringAssert.DoesNotContain("forceMobileControls ||", source);
            StringAssert.DoesNotContain("Application.isMobilePlatform || forceMobileTouchControls", source);
        }
        [Test]
        public void PlaygroundCreatesControlsForTouchDesktopEvenWhenMobileFlagIsFalse()
        {
            Touchscreen device = InputSystem.AddDevice<Touchscreen>();
            var owner = new GameObject("TouchDesktopPlayground");
            try
            {
                System.Type type = System.Type.GetType("YunaLegend.Brinquedao.Runtime.PlaygroundHud, YunaLegend.Brinquedao.Runtime");
                Assert.IsNotNull(type);
                Component hud = owner.AddComponent(type);
                type.GetMethod("Build").Invoke(hud, new object[] { false });
                Assert.That(owner.GetComponentsInChildren<MobileDirectionalPad>(true).Length, Is.EqualTo(1));
                Assert.That(owner.GetComponentsInChildren<MobileControlLayout>(true).Length, Is.EqualTo(2));
            }
            finally
            {
                Object.DestroyImmediate(owner);
                InputSystem.RemoveDevice(device);
            }
        }
    }
}
