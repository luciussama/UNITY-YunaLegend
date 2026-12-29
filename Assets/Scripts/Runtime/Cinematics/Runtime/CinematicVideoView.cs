using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using YunaLegend.Cinematics.Core;
using YunaLegend.Presentation;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Cinematics.Runtime
{
    /// <summary>Preloaded silent video sequence. One overlay spans every clip; the stage owns music and gameplay.</summary>
    public sealed class CinematicVideoView : MonoBehaviour
    {
        private const string CommandContext = "darkroom/opening-video";
        private VideoPlayer[] players;
        private RenderTexture[] textures;
        private bool[] failed;
        private CinematicVideoSequence sequence;
        private GameObject overlay;
        private RawImage image;
        private Action continuation;
        private float prepareStarted;
        public bool IsActive { get; private set; }

        public void Play(string[] relativePaths, Action onCompleted)
        {
            sequence = new CinematicVideoSequence(relativePaths.Length);
            continuation = onCompleted;
            IsActive = true;
            BuildOverlay();
            image.enabled = false;
            players = new VideoPlayer[relativePaths.Length];
            textures = new RenderTexture[relativePaths.Length];
            failed = new bool[relativePaths.Length];
            prepareStarted = Time.realtimeSinceStartup;
            for (int i = 0; i < relativePaths.Length; i++)
            {
                PreparePlayer(i, relativePaths[i]);
            }
        }

        private void PreparePlayer(int index, string relativePath)
        {
            var texture = new RenderTexture(960, 540, 0, RenderTextureFormat.ARGB32);
            texture.Create();
            textures[index] = texture;
            var player = gameObject.AddComponent<VideoPlayer>();
            players[index] = player;
            player.playOnAwake = false;
            player.isLooping = false;
            player.waitForFirstFrame = true;
            player.skipOnDrop = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.aspectRatio = VideoAspectRatio.FitInside;
            player.targetTexture = texture;
            player.source = VideoSource.Url;
            player.url = Application.streamingAssetsPath.TrimEnd('/') + "/" + relativePath;
            player.prepareCompleted += OnPrepared;
            player.loopPointReached += OnEnded;
            player.errorReceived += OnError;
            WebQaRuntime.LogEvent("opening_video_prepare", $"clip={index + 1} muted=true aspect=16:9");
            player.Prepare();
        }

        public void TickCommands()
        {
            if (!IsActive)
            {
                return;
            }
            int index = sequence.ClipIndex;
            bool requested = NarrativeCommandInput.Advance(CommandContext)
                || NarrativeCommandInput.Skip(CommandContext);
            if (CinematicCommandController.CanSkip(IsActive, requested))
            {
                CompleteClip(index, "skipped");
                return;
            }
            if (IsActive && !players[index].isPrepared && Time.realtimeSinceStartup - prepareStarted > 20f)
            {
                Debug.LogWarning("Opening clip preparation timed out; advancing this video beat.");
                CompleteClip(index, "prepare_timeout");
            }
        }

        private void OnPrepared(VideoPlayer source)
        {
            int index = Array.IndexOf(players, source);
            WebQaRuntime.LogEvent("opening_video_prepared", $"clip={index + 1}");
            if (IsActive && index == sequence.ClipIndex)
            {
                StartCurrentClip();
            }
        }

        private void StartCurrentClip()
        {
            int index = sequence.ClipIndex;
            prepareStarted = Time.realtimeSinceStartup;
            if (failed[index])
            {
                CompleteClip(index, "error");
                return;
            }
            VideoPlayer source = players[index];
            if (!source.isPrepared)
            {
                return;
            }
            image.texture = textures[index];
            image.enabled = true;
            source.Play();
            WebQaRuntime.LogEvent("opening_video_started", $"clip={index + 1} duration={source.length:F2} muted={source.audioOutputMode == VideoAudioOutputMode.None}");
        }

        private void OnEnded(VideoPlayer source)
        {
            CompleteClip(Array.IndexOf(players, source), "ended");
        }

        private void OnError(VideoPlayer source, string message)
        {
            int index = Array.IndexOf(players, source);
            failed[index] = true;
            Debug.LogWarning($"Opening video clip {index + 1} unavailable: {message}");
            CompleteClip(index, "error");
        }

        private void CompleteClip(int index, string reason)
        {
            if (!IsActive || !sequence.TryCompleteClip(index))
            {
                return;
            }
            VideoPlayer source = players[index];
            WebQaRuntime.LogEvent("opening_video_clip_completed", $"clip={index + 1} reason={reason} time={source.time:F2} next={(sequence.IsFinished ? "gameplay" : "clip" + (sequence.ClipIndex + 1))}");
            // Keep the last frame visible while the already-prepared next decoder starts.
            source.Pause();
            if (!sequence.IsFinished)
            {
                StartCurrentClip();
                return;
            }
            IsActive = false;
            foreach (VideoPlayer player in players)
            {
                player.Stop();
            }
            overlay.SetActive(false);
            WebQaRuntime.LogEvent("opening_video_completed", "next=Stage1Gameplay");
            Action next = continuation;
            continuation = null;
            next?.Invoke();
        }

        private void BuildOverlay()
        {
            overlay = new GameObject("OpeningVideo", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var black = new GameObject("Letterbox", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(overlay.transform, false);
            Stretch(black.GetComponent<RectTransform>());
            black.GetComponent<Image>().color = Color.black;
            NarrativeCommandInput.RegisterAdvanceSurface(black.transform);
            var video = new GameObject("Video16x9", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            video.transform.SetParent(black.transform, false);
            image = video.GetComponent<RawImage>();
            image.raycastTarget = false;
            AspectRatioFitter fit = video.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (players != null)
            {
                foreach (VideoPlayer player in players)
                {
                    if (player == null)
                    {
                        continue;
                    }
                    player.prepareCompleted -= OnPrepared;
                    player.loopPointReached -= OnEnded;
                    player.errorReceived -= OnError;
                    player.Stop();
                    Destroy(player);
                }
            }
            if (textures != null)
            {
                foreach (RenderTexture texture in textures)
                {
                    texture.Release();
                    Destroy(texture);
                }
            }
            if (overlay != null)
            {
                Destroy(overlay);
            }
        }
    }
}
