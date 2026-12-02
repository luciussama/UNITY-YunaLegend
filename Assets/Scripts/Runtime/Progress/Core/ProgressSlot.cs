using System;
using System.Globalization;

namespace YunaLegend.Progress
{
    public sealed class SavedCheckpoint
    {
        public string Scene { get; }
        public int Index { get; }

        public SavedCheckpoint(string scene, int index)
        {
            Scene = scene;
            Index = index;
        }
    }

    public interface IProgressStorage
    {
        string Read(string key);
        void Write(string key, string value);
        void Flush();
    }

    public sealed class ProgressSlot
    {
        public const string PrimaryKey = "YunaLegend.Checkpoint";
        public const string BackupKey = "YunaLegend.Checkpoint.Backup";
        private readonly IProgressStorage storage;
        private readonly Func<string, bool> isPlayable;

        private bool pendingFlush;

        public ProgressSlot(IProgressStorage storage, Func<string, bool> isPlayable)
        {
            this.storage = storage;
            this.isPlayable = isPlayable;
        }

        public SavedCheckpoint Read()
        {
            return Decode(storage.Read(PrimaryKey)) ?? Decode(storage.Read(BackupKey));
        }

        public void Write(string scene, int index)
        {
            if (index < 0 || !isPlayable(scene))
            {
                return;
            }

            string record = "1|" + scene + "|" + index.ToString(CultureInfo.InvariantCulture);
            string previous = storage.Read(PrimaryKey);
            if (!pendingFlush && previous == record && storage.Read(BackupKey) == record)
            {
                return;
            }

            // Two complete copies of the current slot. Never recover a superseded adventure.
            pendingFlush = true;
            storage.Write(PrimaryKey, record);
            storage.Write(BackupKey, record);
            storage.Flush();
            pendingFlush = false;
        }

        private SavedCheckpoint Decode(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            string[] fields = value.Split('|');
            if (fields.Length != 3 || fields[0] != "1" || !isPlayable(fields[1]) ||
                !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int index))
            {
                return null;
            }

            return new SavedCheckpoint(fields[1], index);
        }
    }
}
