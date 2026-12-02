using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.Progress;

namespace YunaLegend.Tests
{
    public class ProgressSlotTests
    {
        private sealed class Preferences : IProgressStorage
        {
            private readonly Dictionary<string, string> records = new Dictionary<string, string>();
            public int FlushCount { get; private set; }
            public string Read(string key) => records.TryGetValue(key, out var value) ? value : "";
            public void Write(string key, string value) => records[key] = value;
            public void Flush() => FlushCount++;
        }

        private static ProgressSlot Reopen(Preferences preferences)
        {
            return new ProgressSlot(preferences, scene => scene == "Picnic" || scene == "DreamWorld");
        }

        [Test]
        public void NewStageReplacesThePreviousStageAndPersistsItsLatestCheckpoint()
        {
            var preferences = new Preferences();
            var slot = Reopen(preferences);
            Assert.IsNull(slot.Read());
            slot.Write("Picnic", 0);
            slot.Write("Picnic", 4);
            Assert.AreEqual(4, Reopen(preferences).Read().Index);
            slot.Write("DreamWorld", 0);
            Assert.AreEqual(0, Reopen(preferences).Read().Index);
            slot.Write("DreamWorld", 2);
            slot.Write("DreamWorld", 2);
            var saved = Reopen(preferences).Read();
            Assert.AreEqual("DreamWorld", saved.Scene);
            Assert.AreEqual(2, saved.Index);
            Assert.AreEqual(4, preferences.FlushCount);
        }

        [TestCase("1|Missing|2")]
        [TestCase("1|Picnic|-1")]
        [TestCase("1|Picnic|999999999999999")]
        [TestCase("2|DreamWorld|1")]
        [TestCase("1|")]
        public void DamagedRecordRecoversCurrentSlotFromBackup(string damaged)
        {
            var preferences = new Preferences();
            var slot = Reopen(preferences);
            slot.Write("Picnic", 3);
            slot.Write("DreamWorld", 1);
            preferences.Write(ProgressSlot.PrimaryKey, damaged);
            Assert.AreEqual("DreamWorld", Reopen(preferences).Read().Scene);
            Assert.AreEqual(1, Reopen(preferences).Read().Index);
            preferences.Write(ProgressSlot.BackupKey, damaged);
            Assert.IsNull(Reopen(preferences).Read());
        }
    }
}
