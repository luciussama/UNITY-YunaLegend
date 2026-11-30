using NUnit.Framework;
using YunaLegend.Presentation;

namespace YunaLegend.Tests.UI
{
    public sealed class DialogueTypographyPolicyTests
    {
        [Test]
        public void AbsoluteMinimumFontRule_NeverAllowsBelow14LogicalPx()
        {
            Assert.GreaterOrEqual(DialogueTypographyPolicy.AbsoluteMinLogicalPx, 14f);
            Assert.GreaterOrEqual(DialogueTypographyPolicy.MobileSpeakerLogicalPx, 14f);
            Assert.GreaterOrEqual(DialogueTypographyPolicy.MobileBodyLogicalPx, 14f);
            Assert.GreaterOrEqual(DialogueTypographyPolicy.MobileButtonLogicalPx, 14f);
            Assert.GreaterOrEqual(DialogueTypographyPolicy.MobileMinBodyLogicalPx, 14f);
            Assert.GreaterOrEqual(DialogueTypographyPolicy.DesktopSpeakerMinPx, 14);
            Assert.GreaterOrEqual(DialogueTypographyPolicy.DesktopBodyMinPx, 14);

            // Even under extreme height pressure, fitted mobile size NEVER drops below 14 logical px
            float fitted = DialogueTypographyPolicy.ComputeFittedMobileLogicalSize(15f, 300f, 90f);
            Assert.GreaterOrEqual(fitted, 14f, "Font size is strictly forbidden to drop below 14 logical px.");
        }

        [Test]
        public void MobileMaxBalloonSize_StaysCompactAndNeverCoversGameplay()
        {
            float portraitW = DialogueTypographyPolicy.ComputeMobileMaxBalloonWidth(390f);
            float portraitH = DialogueTypographyPolicy.ComputeMobileMaxBalloonHeight(390f, 844f);
            Assert.LessOrEqual(portraitW, 296f);
            Assert.LessOrEqual(portraitH, 844f * 0.28f + 0.01f);

            float landscapeW = DialogueTypographyPolicy.ComputeMobileMaxBalloonWidth(844f);
            float landscapeH = DialogueTypographyPolicy.ComputeMobileMaxBalloonHeight(844f, 390f);
            Assert.LessOrEqual(landscapeW, 296f);
            Assert.LessOrEqual(landscapeH, 390f * 0.34f + 0.01f);
        }

        [Test]
        public void NormalizeDesktopFontSize_ScalesWith1080pCanvasSoToyRoomIntroNeverShrinks()
        {
            // On 720p reference canvas: 16..22 body
            Assert.AreEqual(DialogueTypographyPolicy.DesktopBodyMinPx, DialogueTypographyPolicy.NormalizeDesktopFontSize(false, 10, 720f));
            Assert.AreEqual(DialogueTypographyPolicy.DesktopBodyMaxPx, DialogueTypographyPolicy.NormalizeDesktopFontSize(false, 30, 720f));

            // On 1080p canvas (scale 1.5x, e.g. ToyRoom intro & BearChase): 24..33 canvas px (~16..22px on 720p screen)
            int body1080 = DialogueTypographyPolicy.NormalizeDesktopFontSize(false, 28, 1080f);
            Assert.AreEqual(28, body1080, "1080p canvas dialogue font (28px) must NOT be shrunk down to 18px.");
            Assert.GreaterOrEqual(DialogueTypographyPolicy.ComputeDesktopMinimumFontSize(1080f), 21);
        }

        [Test]
        public void SafeTextHeightAndWrapping_GuaranteeNoSpeakerBodyOverlap()
        {
            float speakerH = DialogueTypographyPolicy.ComputeMinimumTextHeight(1, 14f, 1.08f);
            Assert.Greater(speakerH, 19f, "Single-line 14px speaker height must accommodate Lato ascenders/descenders.");

            int lines = DialogueTypographyPolicy.EstimateWrappedLineCount(
                "Acorda, dorminhoca! Precisamos atravessar o quarto antes que a escuridão nos alcance.",
                15f,
                250f);
            Assert.GreaterOrEqual(lines, 2, "Long dialogue must wrap into multiple lines.");
            float bodyH = DialogueTypographyPolicy.ComputeMinimumTextHeight(lines, 15f, 1.08f);
            Assert.Greater(bodyH, speakerH);
        }

        [Test]
        public void ExactPanelHeight_GrowsOnlyWhenTextOverflows_WithZeroExcess()
        {
            // Short text fits inside base 110px panel -> stays at 110px (no inflation)
            float shortH = DialogueTypographyPolicy.ComputeExactPanelHeight(110f, 84f, 12f, 320f);
            Assert.AreEqual(110f, shortH, 0.01f);

            // Long text ends at 142px + 12px tight padding = 154px -> grows by exact 44px, no excess
            float longH = DialogueTypographyPolicy.ComputeExactPanelHeight(110f, 142f, 12f, 320f);
            Assert.AreEqual(154f, longH, 0.01f);

            // Clamped by max guard when extreme
            float cappedH = DialogueTypographyPolicy.ComputeExactPanelHeight(110f, 400f, 12f, 320f);
            Assert.AreEqual(320f, cappedH, 0.01f);
        }
    }
}
