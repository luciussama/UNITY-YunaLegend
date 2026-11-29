using NUnit.Framework;
using YunaLegend.Presentation;

namespace YunaLegend.Tests.UI
{
    public sealed class DialogueTypographyPolicyTests
    {
        [Test]
        public void MobileMaxBalloonSize_StaysCompactAndNeverCoversGameplay()
        {
            // Mobile portrait 390x844
            float portraitW = DialogueTypographyPolicy.ComputeMobileMaxBalloonWidth(390f);
            float portraitH = DialogueTypographyPolicy.ComputeMobileMaxBalloonHeight(390f, 844f);
            Assert.LessOrEqual(portraitW, 272f);
            Assert.LessOrEqual(portraitH, 844f * 0.24f + 0.01f);

            // Mobile landscape 844x390
            float landscapeW = DialogueTypographyPolicy.ComputeMobileMaxBalloonWidth(844f);
            float landscapeH = DialogueTypographyPolicy.ComputeMobileMaxBalloonHeight(844f, 390f);
            Assert.LessOrEqual(landscapeW, 272f);
            Assert.LessOrEqual(landscapeH, 390f * 0.30f + 0.01f);
        }

        [Test]
        public void ComputeFittedMobileLogicalSize_StepsDownInsteadOfEnlargingBox()
        {
            float preferred = DialogueTypographyPolicy.MobileBodyLogicalPx;
            float maxH = 117f; // 30% of 390px landscape

            // Short text fits: keeps preferred standardized size
            Assert.AreEqual(preferred, DialogueTypographyPolicy.ComputeFittedMobileLogicalSize(preferred, 72f, maxH), 0.001f);

            // Long text would overflow cap: steps font size down cleanly within [Min, Preferred]
            float fitted = DialogueTypographyPolicy.ComputeFittedMobileLogicalSize(preferred, 180f, maxH);
            Assert.Less(fitted, preferred);
            Assert.GreaterOrEqual(fitted, DialogueTypographyPolicy.MobileMinBodyLogicalPx);
        }

        [Test]
        public void NormalizeDesktopFontSize_ClampsWildSizesToStandardRange()
        {
            Assert.AreEqual(DialogueTypographyPolicy.DesktopSpeakerMinPx, DialogueTypographyPolicy.NormalizeDesktopFontSize(true, 10));
            Assert.AreEqual(DialogueTypographyPolicy.DesktopSpeakerMaxPx, DialogueTypographyPolicy.NormalizeDesktopFontSize(true, 30));
            Assert.AreEqual(DialogueTypographyPolicy.DesktopBodyMinPx, DialogueTypographyPolicy.NormalizeDesktopFontSize(false, 11));
            Assert.AreEqual(DialogueTypographyPolicy.DesktopBodyMaxPx, DialogueTypographyPolicy.NormalizeDesktopFontSize(false, 28));
            Assert.AreEqual(18, DialogueTypographyPolicy.NormalizeDesktopFontSize(false, 18));
        }

        [Test]
        public void MobileBaseLogicalSize_UsesConsistentSpeakerAndBodyHierarchy()
        {
            float speaker = DialogueTypographyPolicy.ComputeMobileBaseLogicalSize(true);
            float body = DialogueTypographyPolicy.ComputeMobileBaseLogicalSize(false);
            Assert.Greater(speaker, 11f);
            Assert.Greater(body, speaker);
            Assert.LessOrEqual(body, 14f);
        }
    }
}
