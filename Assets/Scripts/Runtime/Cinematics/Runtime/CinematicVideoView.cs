using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using YunaLegend.Cinematics.Core;
using YunaLegend.Presentation;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Cinematics.Runtime
{
    /// <summary>Silent video beat; the stage owns music and the continuation.</summary>
    public sealed class CinematicVideoView : MonoBehaviour
    {
        private const string CommandContext = "darkroom/opening-video";
        private VideoPlayer player;
        private RenderTexture texture;
        private GameObject overlay;
        private RawImage image;
        private Action continuation;
        private float prepareStarted;
        public bool IsActive { get; private set; }

        public void Play(string relativePath, Action onCompleted)
        {
            continuation = onCompleted;
            IsActive = true;
            BuildOverlay();
            texture = new RenderTexture(960, 540, 0, RenderTextureFormat.ARGB32);
            texture.Create();
            image.texture = texture;
            image.enabled = false;
            player = gameObject.AddComponent<VideoPlayer>();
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
            prepareStarted = Time.realtimeSinceStartup;
            WebQaRuntime.LogEvent("opening_video_prepare", "muted=true aspect=16:9");
            player.Prepare();
        }

        public void TickCommands()
        {
            bool requested = NarrativeCommandInput.Advance(CommandContext)
                || NarrativeCommandInput.Skip(CommandContext);
            if (CinematicCommandController.CanSkip(IsActive, requested))
            {
                Complete("skipped");
                return;
            }
            if (IsActive && !player.isPrepared && Time.realtimeSinceStartup - prepareStarted > 20f)
            {
                Debug.LogWarning("Opening video preparation timed out; continuing at OpeningLine2.");
                Complete("prepare_timeout");
            }
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (!IsActive)
            {
                return;
            }
            image.enabled = true;
            source.Play();
            WebQaRuntime.LogEvent("opening_video_started", $"duration={source.length:F2} muted={source.audioOutputMode == VideoAudioOutputMode.None}");
        }

        private void OnEnded(VideoPlayer source)
        {
            Complete("ended");
        }

        private void OnError(VideoPlayer source, string message)
        {
            Debug.LogWarning("Opening video unavailable: " + message);
            Complete("error");
        }

        private void Complete(string reason)
        {
            if (!IsActive)
            {
                return;
            }
            IsActive = false;
            WebQaRuntime.LogEvent("opening_video_completed", $"reason={reason} time={player.time:F2} next=OpeningLine2");
            player.Stop();
            overlay.SetActive(false);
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
            if (player != null)
            {
                player.prepareCompleted -= OnPrepared;
                player.loopPointReached -= OnEnded;
                player.errorReceived -= OnError;
                player.Stop();
                Destroy(player);
            }
            if (texture != null)
            {
                texture.Release();
                Destroy(texture);
            }
            if (overlay != null)
            {
                Destroy(overlay);
            }
        }
    }
}
