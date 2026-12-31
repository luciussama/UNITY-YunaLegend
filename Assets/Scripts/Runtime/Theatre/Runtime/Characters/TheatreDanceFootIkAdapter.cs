using System;
using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>
    /// Thin Animator IK adapter that restricts Humanoid Foot IK to grounded contact phases
    /// using the manifest flight curve and per-foot relative elevation, releasing kicks and
    /// airborne flourishes freely.
    /// </summary>
    public sealed class TheatreDanceFootIkAdapter : MonoBehaviour
    {
        private Animator animator;
        private Func<(float flightMeters, bool isClumsy, bool isMixamoDance)> queryState;

        public void Bind(Animator targetAnimator, Func<(float flightMeters, bool isClumsy, bool isMixamoDance)> stateProvider)
        {
            animator = targetAnimator;
            queryState = stateProvider;
        }

        public bool Enabled { get; set; } = true;

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || animator == null || queryState == null)
            {
                return;
            }

            if (!Enabled)
            {
                ClearGoal(AvatarIKGoal.LeftFoot);
                ClearGoal(AvatarIKGoal.RightFoot);
                return;
            }

            (float flightMeters, bool isClumsy, bool isMixamoDance) = queryState();
            if (isClumsy || !isMixamoDance)
            {
                ClearGoal(AvatarIKGoal.LeftFoot);
                ClearGoal(AvatarIKGoal.RightFoot);
                return;
            }

            Vector3 leftPos = animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Quaternion leftRot = animator.GetIKRotation(AvatarIKGoal.LeftFoot);
            Vector3 rightPos = animator.GetIKPosition(AvatarIKGoal.RightFoot);
            Quaternion rightRot = animator.GetIKRotation(AvatarIKGoal.RightFoot);

            float scaleY = Mathf.Max(0.01f, animator.transform.lossyScale.y);
            float lowestY = Mathf.Min(leftPos.y, rightPos.y);
            float leftLift = Mathf.Max(0f, (leftPos.y - lowestY) / scaleY);
            float rightLift = Mathf.Max(0f, (rightPos.y - lowestY) / scaleY);

            float leftWeight = TheatreDanceFootIkPolicy.EvaluateFootWeight(flightMeters, leftLift, false, true);
            float rightWeight = TheatreDanceFootIkPolicy.EvaluateFootWeight(flightMeters, rightLift, false, true);

            ApplyGoal(AvatarIKGoal.LeftFoot, leftPos, leftRot, leftWeight);
            ApplyGoal(AvatarIKGoal.RightFoot, rightPos, rightRot, rightWeight);
        }

        private void ClearGoal(AvatarIKGoal goal)
        {
            animator.SetIKPositionWeight(goal, 0f);
            animator.SetIKRotationWeight(goal, 0f);
        }

        private void ApplyGoal(AvatarIKGoal goal, Vector3 position, Quaternion rotation, float weight)
        {
            animator.SetIKPositionWeight(goal, 0f);
            animator.SetIKRotationWeight(goal, weight);
            if (weight > 0f)
            {
                animator.SetIKRotation(goal, rotation);
            }
        }
    }
}
