using System;
using System.Collections.Generic;
using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Thin painted-sprite adapter for palco-vazio backdrop and the three distinct dancers (pose swap, no bone rig).</summary>
    public sealed class TheatreDanceCast : MonoBehaviour
    {
        private static readonly TheatreDanceDancerId[] DancerOrder =
        {
            TheatreDanceDancerId.Azul,
            TheatreDanceDancerId.Yuna,
            TheatreDanceDancerId.Amarela
        };

        private static readonly string[] DancerNames =
        {
            "AmigaAzul",
            "YunaDance",
            "AmigaAmarela"
        };

        private static readonly int[] DancerSortingOrders = { 10, 12, 10 };

        private readonly SpriteRenderer[] renderers = new SpriteRenderer[3];
        private readonly Dictionary<TheatreDancePoseId, Sprite>[] spriteTables =
        {
            new Dictionary<TheatreDancePoseId, Sprite>(),
            new Dictionary<TheatreDancePoseId, Sprite>(),
            new Dictionary<TheatreDancePoseId, Sprite>()
        };
        private readonly TheatreDancePoseSample[] currentSamples = new TheatreDancePoseSample[3];

        private SpriteRenderer backdropRenderer;
        private TheatreDancePoseState poseState;
        private Camera stageCamera;

        public Sprite BackdropSprite => backdropRenderer != null ? backdropRenderer.sprite : null;
        public TheatreDancePoseState PoseState => poseState;

        public TheatreDancePoseSample CurrentSample(TheatreDanceDancerId dancer) => currentSamples[(int)dancer];

        public SpriteRenderer DancerRenderer(TheatreDanceDancerId dancer) => renderers[(int)dancer];

        public void Build(TheatreDanceRun run, Camera camera = null, Func<int, int> randomInt = null)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            stageCamera = camera;
            poseState = new TheatreDancePoseState(run.Chart, randomInt);

            BuildBackdrop();
            BuildDancers();
            Present(run, 0.0);
        }

        public void OnJudged(TheatreDanceJudgement judgement, double musicTime, BeatClock clock)
        {
            poseState?.OnJudged(judgement, musicTime, clock);
        }

        public void Present(TheatreDanceRun run, double time)
        {
            if (run == null || poseState == null)
            {
                return;
            }

            float aspect = ResolveAspect();
            bool bow = run.Phase == TheatreDancePhase.Bow
                || run.Phase == TheatreDancePhase.Complete
                || time >= run.Chart.beatTimes[400];

            float floorY = LayoutBackdrop(aspect);
            float spacing = TheatreDanceFraming.DancerSpacing(aspect, bow);
            float scale = TheatreDanceFraming.DancerScale(aspect);

            for (int i = 0; i < DancerOrder.Length; i++)
            {
                TheatreDanceDancerId dancer = DancerOrder[i];
                TheatreDancePoseSample sample = poseState.Sample(run, time, dancer);
                currentSamples[i] = sample;

                SpriteRenderer renderer = renderers[i];
                renderer.sprite = spriteTables[i][sample.Pose];
                renderer.flipX = sample.FlipX;
                renderer.color = Color.white;

                float x = (i - 1) * spacing;
                float yOffset = dancer == TheatreDanceDancerId.Yuna ? -0.06f : 0f;
                renderer.transform.position = new Vector3(x, floorY + yOffset, 0f);
                renderer.transform.localScale = Vector3.one * scale;
            }
        }

        private void BuildBackdrop()
        {
            string backdropPath = TheatreDancePoseState.BackdropResourcePath();
            Sprite backdropSprite = Resources.Load<Sprite>(backdropPath);
            if (backdropSprite == null)
            {
                throw new InvalidOperationException("Dance stage backdrop sprite missing at Resources/" + backdropPath);
            }

            var backdropObject = new GameObject("DanceStageBackdrop", typeof(SpriteRenderer));
            backdropObject.transform.SetParent(transform, false);
            backdropRenderer = backdropObject.GetComponent<SpriteRenderer>();
            backdropRenderer.sprite = backdropSprite;
            backdropRenderer.sortingOrder = -20;
            backdropRenderer.color = Color.white;
        }

        private void BuildDancers()
        {
            for (int i = 0; i < DancerOrder.Length; i++)
            {
                TheatreDanceDancerId dancer = DancerOrder[i];
                spriteTables[i].Clear();
                foreach (TheatreDancePoseId pose in TheatreDancePoseState.RequiredPosesFor(dancer))
                {
                    string path = TheatreDancePoseState.SpriteResourcePath(dancer, pose);
                    Sprite sprite = Resources.Load<Sprite>(path);
                    if (sprite == null)
                    {
                        throw new InvalidOperationException("Dance pose sprite missing at Resources/" + path);
                    }

                    spriteTables[i][pose] = sprite;
                }

                var actor = new GameObject(DancerNames[i], typeof(SpriteRenderer));
                actor.transform.SetParent(transform, false);
                SpriteRenderer renderer = actor.GetComponent<SpriteRenderer>();
                renderer.sortingOrder = DancerSortingOrders[i];
                renderer.color = Color.white;
                renderer.sprite = spriteTables[i][TheatreDancePoseId.Ready];
                renderers[i] = renderer;
            }
        }

        private float LayoutBackdrop(float aspect)
        {
            if (backdropRenderer == null || backdropRenderer.sprite == null)
            {
                return -1.8f;
            }

            Vector2 size = backdropRenderer.sprite.bounds.size;
            float coverScale = TheatreDanceFraming.BackdropCoverScale(aspect, size.x, size.y);
            backdropRenderer.transform.position = new Vector3(0f, TheatreDanceFraming.CameraCenterY, 2f);
            backdropRenderer.transform.localScale = new Vector3(coverScale, coverScale, 1f);
            return TheatreDanceFraming.StageFloorY(aspect, size.x, size.y);
        }

        private float ResolveAspect()
        {
            if (stageCamera == null)
            {
                stageCamera = Camera.main;
            }

            if (stageCamera != null && stageCamera.aspect > 0.1f)
            {
                return stageCamera.aspect;
            }

            if (Screen.height > 0 && Screen.width > 0)
            {
                return Screen.width / (float)Screen.height;
            }

            return 16f / 9f;
        }
    }
}
