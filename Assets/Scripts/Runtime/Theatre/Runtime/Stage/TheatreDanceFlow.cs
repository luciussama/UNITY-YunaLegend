using UnityEngine;
using UnityEngine.SceneManagement;
using YunaLegend.Theatre.Core;
using YunaLegend.Qa.Runtime;
namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Composition root: subscribes only to Act I's terminal event; Act I is otherwise untouched.</summary>
    public sealed class TheatreDanceFlow : MonoBehaviour
    {
        private TheatreStageDirector director;
        private bool started;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!TheatreDanceEntryPolicy.IsTheatre(scene.name))
            {
                return;
            }
            var flow = new GameObject("TheatreDanceFlow").AddComponent<TheatreDanceFlow>();
            if (TheatreDanceEntryPolicy.IsShortcut(scene.name))
            {
                // sceneLoaded precedes Start: no Act I audio, dialogue or traversal is run.
                flow.Begin();
            }
        }
        private void Start()
        {
            if (started)
            {
                return;
            }
            director = FindFirstObjectByType<TheatreStageDirector>();
            if (director == null)
            {
                return;
            }
            director.ActOneCompleted += Begin;
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url))
            {
                url = System.Environment.GetEnvironmentVariable("YUNA_QA_URL") ?? "";
            }
            if (WebQaRuntime.Current.AutoPlay && url.Contains("qa_theatre_dance=1"))
            {
                Begin();
            }
        }
        private void OnDestroy()
        {
            if (director != null)
            {
                director.ActOneCompleted -= Begin;
            }
        }
        public void Begin()
        {
            if (started)
            {
                return;
            }
            started = true;
            var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
            string sceneName = gameObject.scene.name;
            var run = new TheatreDanceRun(chart, YunaLegend.Presentation.TouchControlVisibility.HasTouch,
                TheatreDanceEntryPolicy.InitialWarmth(sceneName));
            var background = GameObject.Find("Backdrop").GetComponent<SpriteRenderer>();
            var floor = GameObject.Find("Floor_Visual").GetComponent<SpriteRenderer>();
            CopyVisual(background);
            CopyVisual(floor);
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                if (root != gameObject && root.GetComponent<UnityEngine.EventSystems.EventSystem>() == null)
                {
                    root.SetActive(false);
                }
            }
            var cameraObject = new GameObject("DanceCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(transform, false);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            cameraObject.AddComponent<TheatreDanceCamera>();
            var dancers = new GameObject("DanceCast").AddComponent<TheatreDanceCast>();
            dancers.transform.SetParent(transform, false);
            dancers.Build();
            var hudObject = new GameObject("DanceHud", typeof(RectTransform));
            hudObject.transform.SetParent(transform, false);
            var hud = hudObject.AddComponent<TheatreDanceHud>();
            hud.Build(run);
            var audio = gameObject.AddComponent<TheatreDanceAudio>();
            audio.Begin();
            gameObject.AddComponent<TheatreDanceController>().Bind(run, audio, dancers, hud);
            WebQaRuntime.LogEvent("theatre_transition_to_dance", "scene=" + sceneName
                + ";state=Part2;shortcut=" + TheatreDanceEntryPolicy.IsShortcut(sceneName)
                + ";initial_warmth=" + run.Warmth + ";music_start=0");
        }
        private void CopyVisual(SpriteRenderer original)
        {
            var copy = new GameObject("Dance_" + original.name, typeof(SpriteRenderer));
            copy.transform.SetParent(transform, false);
            copy.transform.position = original.transform.position;
            copy.transform.localScale = original.transform.lossyScale;
            var renderer = copy.GetComponent<SpriteRenderer>();
            renderer.sprite = original.sprite;
            renderer.sharedMaterial = original.sharedMaterial;
            renderer.sortingOrder = original.sortingOrder;
        }
    }
}
