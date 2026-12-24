using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Named replacement hook for Muse's final pose; current painted sprite bows and shakes.</summary>
    public sealed class TheatreFacepalmView : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer facepalmPose;
        private Quaternion restRotation;
        private Vector3 restPosition;
        private float age = -1f;

        public void Bind(Transform target, SpriteRenderer pose)
        {
            visual = target;
            facepalmPose = pose;
        }

        public void Play()
        {
            if (age < 0f)
            {
                restRotation = visual.localRotation;
                restPosition = visual.localPosition;
            }
            age = 0f;
        }

        private void LateUpdate()
        {
            if (age < 0f || visual == null)
            {
                return;
            }
            age += Time.deltaTime;
            float envelope = Mathf.Sin(Mathf.Clamp01(age / TheatreRhythmRules.DisturbanceSeconds) * Mathf.PI);
            visual.localRotation = restRotation * Quaternion.Euler(0f, 0f, envelope * (12f + Mathf.Sin(age * 19f) * 7f));
            visual.localPosition = restPosition + Vector3.down * (0.12f * envelope);
            if (facepalmPose != null)
            {
                facepalmPose.enabled = facepalmPose.sprite != null;
            }
            if (age >= TheatreRhythmRules.DisturbanceSeconds)
            {
                visual.localRotation = restRotation;
                visual.localPosition = restPosition;
                if (facepalmPose != null)
                {
                    facepalmPose.enabled = false;
                }
                age = -1f;
            }
        }
    }
}
