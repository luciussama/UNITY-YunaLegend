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
        private Transform arm;
        private Vector3 armRest;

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
            if (arm == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Theatre/YunaRig2D/yuna_arm_front");
                if (texture != null)
                {
                    var go = new GameObject("FacepalmArm_ReusedRigPart");
                    arm = go.transform;
                    arm.SetParent(visual, false);
                    var renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f,.9f), 100f);
                    renderer.sortingOrder = 22;
                    arm.localScale = Vector3.one * .6f;
                    armRest = new Vector3(.15f, .8f, 0f);
                }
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
            if (arm != null)
            {
                float reach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / .65f));
                arm.gameObject.SetActive(true);
                arm.localPosition = armRest + new Vector3(-.1f * reach, .38f * reach + Mathf.Sin(reach * Mathf.PI) * .12f, 0f);
                arm.localRotation = Quaternion.Euler(0f, 0f, -130f * reach);
            }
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
                if (arm != null)
                {
                    arm.gameObject.SetActive(false);
                }
                age = -1f;
            }
        }
    }
}
