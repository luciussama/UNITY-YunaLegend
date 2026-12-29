using UnityEngine;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreDanceCast : MonoBehaviour
    {
        private readonly PicnicYunaRigView[] rigs = new PicnicYunaRigView[3];
        private readonly Transform[] frontShoulders = new Transform[3];
        private readonly Transform[] backShoulders = new Transform[3];

        public void Build()
        {
            for (int i = 0; i < rigs.Length; i++)
            {
                var actor = new GameObject(i == 1 ? "YunaDance" : "FriendPlaceholder_" + i);
                actor.transform.SetParent(transform, false);
                actor.transform.localScale = Vector3.one * 2.6f;
                rigs[i] = actor.AddComponent<PicnicYunaRigView>();
                if (!rigs[i].TryBuild(30 + i, TheatrePlayerController.TheatreRigResourceRoot, true))
                {
                    throw new System.InvalidOperationException("Existing theatre rig could not be built.");
                }
                foreach (Transform bone in rigs[i].GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name == "Bone_ArmFront")
                    {
                        frontShoulders[i] = bone;
                    }
                    else if (bone.name == "Bone_ArmBack")
                    {
                        backShoulders[i] = bone;
                    }
                }
            }
        }
        public void Present(TheatreDanceRun run, double time)
        {
            bool bow = run.Phase == TheatreDancePhase.Bow || run.Phase == TheatreDancePhase.Complete;
            for (int i = 0; i < rigs.Length; i++)
            {
                var rig = rigs[i];
                rig.transform.position = new Vector3((i - 1) * (bow ? 1.38f : 2.3f), 0f, 0f);
                Color tint = i == 1 ? Color.white : i == 0 ? new Color(0.68f, 0.85f, 1f) : new Color(0.72f, 1f, 0.77f);
                rig.ApplyPose(TheatreDancePose.Sample(run, time, i == 1), 1, 1f, Time.deltaTime, lighting: tint, exactPose: true);
            }
            if (!bow)
            {
                return;
            }
            // Both participants target exactly the same grip after all shoulders have moved.
            // The front arm is on the left of this existing profile rig; the back arm is on its right.
            for (int i = 0; i < rigs.Length; i++)
            {
                Vector3 frontHand = i > 0
                    ? (backShoulders[i - 1].position + frontShoulders[i].position) * 0.5f + Vector3.down * 0.04f
                    : frontShoulders[i].position + Vector3.down * 0.5f;
                Vector3 backHand = i < rigs.Length - 1
                    ? (backShoulders[i].position + frontShoulders[i + 1].position) * 0.5f + Vector3.down * 0.04f
                    : backShoulders[i].position + Vector3.down * 0.5f;
                rigs[i].SolveClimbArmsLocalIk(frontHand, backHand, 1);
            }
        }
    }
}
