using NUnit.Framework;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.Tests.EditMode.Dialogue
{
    [TestFixture]
    public sealed class DialogueVoicePolicyTests
    {
        [Test]
        public void NarratorNeverDisplaysNarradorLabel()
        {
            Assert.AreEqual(string.Empty, DialogueVoicePolicy.GetDisplayName(DialogueVoice.Narrator));
            Assert.AreEqual(string.Empty, DialogueVoicePolicy.GetDisplayName(DialogueVoice.Narrator, "Narrador"));
            Assert.AreEqual(string.Empty, DialogueVoicePolicy.GetDisplayName(DialogueVoice.Narrator, "NARRADOR"));
            Assert.IsFalse(DialogueVoicePolicy.HasVisibleSpeakerLabel(DialogueVoice.Narrator));
            Assert.IsFalse(DialogueVoicePolicy.IsCharacterVoice(DialogueVoice.Narrator));
        }

        [Test]
        public void NarratorAllowsExplicitPoeticChapterHeader()
        {
            Assert.AreEqual("UM PRIMEIRO PASSO", DialogueVoicePolicy.GetDisplayName(DialogueVoice.Narrator, "UM PRIMEIRO PASSO"));
            Assert.IsTrue(DialogueVoicePolicy.HasVisibleSpeakerLabel(DialogueVoice.Narrator, "UM PRIMEIRO PASSO"));
        }

        [Test]
        public void CharacterVoicesReturnCanonicalDisplayNamesAndInitials()
        {
            Assert.AreEqual("MENINA", DialogueVoicePolicy.GetDisplayName(DialogueVoice.Menina));
            Assert.AreEqual("YUNA", DialogueVoicePolicy.GetDisplayName(DialogueVoice.Yuna));
            Assert.AreEqual("NANDA", DialogueVoicePolicy.GetDisplayName(DialogueVoice.Nanda));

            Assert.AreEqual("Y", DialogueVoicePolicy.GetInitial(DialogueVoice.Menina));
            Assert.AreEqual("Y", DialogueVoicePolicy.GetInitial(DialogueVoice.Yuna));
            Assert.AreEqual("N", DialogueVoicePolicy.GetInitial(DialogueVoice.Nanda));
            Assert.AreEqual(string.Empty, DialogueVoicePolicy.GetInitial(DialogueVoice.Narrator));

            Assert.IsTrue(DialogueVoicePolicy.IsCharacterVoice(DialogueVoice.Menina));
            Assert.IsTrue(DialogueVoicePolicy.IsCharacterVoice(DialogueVoice.Yuna));
            Assert.IsTrue(DialogueVoicePolicy.IsCharacterVoice(DialogueVoice.Nanda));
        }
    }
}
