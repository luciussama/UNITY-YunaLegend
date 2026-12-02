using UnityEngine;
using UnityEngine.SceneManagement;

namespace YunaLegend.Progress
{
    public static class CheckpointSave
    {
        public const string FirstStage = "Fase-Jogavel-Completa";
        public const string LegacyFlag = "YunaLegend.HasSave";
        private static readonly ProgressSlot Slot = new ProgressSlot(new Preferences(), IsPlayable);
        private static SavedCheckpoint resume;
        private static SavedCheckpoint initial;

        private sealed class Preferences : IProgressStorage
        {
            public string Read(string key) => PlayerPrefs.GetString(key, "");
            public void Write(string key, string value) => PlayerPrefs.SetString(key, value);
            public void Flush() => PlayerPrefs.Save();
        }

        private static bool IsPlayable(string scene)
        {
            return !string.IsNullOrEmpty(scene) && scene != "TitleScreen" &&
                Application.CanStreamedLevelBeLoaded(scene);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            resume = null;
            initial = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            if (initial != null && initial.Scene == scene.name)
            {
                initial = null;
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
            {
                return;
            }

            initial = resume != null && resume.Scene == scene.name ? resume : null;
            resume = null;
            if (scene.buildIndex > 0)
            {
                Persist(scene.name, initial?.Index ?? 0);
            }
        }

        public static int InitialCheckpoint(string scene)
        {
            // Awake can run before sceneLoaded; Start runs afterwards.
            var checkpoint = resume ?? initial;
            return checkpoint != null && checkpoint.Scene == scene ? checkpoint.Index : 0;
        }

        public static void Reach(string scene, int checkpoint)
        {
            if (checkpoint > 0 && scene == SceneManager.GetActiveScene().name)
            {
                Persist(scene, checkpoint);
            }
        }

        private static void Persist(string scene, int checkpoint)
        {
            try
            {
                Slot.Write(scene, checkpoint);
            }
            catch (PlayerPrefsException error)
            {
                Debug.LogWarning($"Falha ao gravar checkpoint de {scene}: {error.Message}");
            }
        }

        private static SavedCheckpoint Read()
        {
            var saved = Slot.Read();
            if (saved == null && !PlayerPrefs.HasKey(ProgressSlot.PrimaryKey) &&
                !PlayerPrefs.HasKey(ProgressSlot.BackupKey) && PlayerPrefs.GetInt(LegacyFlag) == 1)
            {
                // The historical flag carried no scene or checkpoint.
                return new SavedCheckpoint(FirstStage, 0);
            }
            return saved;
        }

        public static bool HasSave => Read() != null;

        public static void SetAvailable(bool available)
        {
            if (available)
            {
                if (!HasSave)
                {
                    Persist(FirstStage, 0);
                }
                return;
            }

            PlayerPrefs.DeleteKey(ProgressSlot.PrimaryKey);
            PlayerPrefs.DeleteKey(ProgressSlot.BackupKey);
            PlayerPrefs.DeleteKey(LegacyFlag);
            PlayerPrefs.Save();
        }

        public static void LoadFresh(string scene)
        {
            if (!IsPlayable(scene))
            {
                Debug.LogError($"Cena de destino indisponível: {scene}");
                return;
            }

            initial = null;
            resume = null;
            SceneManager.LoadScene(scene);
        }

        public static void Continue()
        {
            var saved = Read();
            if (saved == null)
            {
                return;
            }

            resume = saved;
            SceneManager.LoadScene(saved.Scene);
        }
    }
}
