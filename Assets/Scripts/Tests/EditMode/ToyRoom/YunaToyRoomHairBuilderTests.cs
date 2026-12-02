using NUnit.Framework;
using UnityEngine;
using YunaLegend.ToyRoom.Runtime;

namespace YunaLegend.ToyRoom.Tests
{
    public class YunaToyRoomHairBuilderTests
    {
        [Test]
        public void EnsureTwinPonytailHair_BuildsSymmetricTwinPonytailsAndCapUnderHead()
        {
            var bodyRoot = new GameObject("Yuna_BodyRoot");
            var headBone = new GameObject("Head");
            headBone.transform.SetParent(bodyRoot.transform, false);

            try
            {
                bool created = YunaToyRoomHairBuilder.EnsureTwinPonytailHair(
                    bodyRoot.transform,
                    headBone.transform,
                    out Transform leftPivot,
                    out Transform rightPivot);

                Assert.IsTrue(created);
                Assert.IsNotNull(leftPivot);
                Assert.IsNotNull(rightPivot);

                Transform hairRoot = headBone.transform.Find(YunaToyRoomHairBuilder.HairRootName);
                Assert.IsNotNull(hairRoot);
                Assert.IsNotNull(hairRoot.Find("Hair_Cap"));
                Assert.IsNotNull(hairRoot.Find("Bang_0"));
                Assert.IsNotNull(hairRoot.Find("SideLock_L"));
                Assert.IsNotNull(hairRoot.Find("SideLock_R"));

                // Twin ponytails devem ser simetricos em X (esquerda negativa, direita positiva)
                Assert.Less(leftPivot.localPosition.x, -0.1f);
                Assert.Greater(rightPivot.localPosition.x, 0.1f);
                Assert.AreEqual(-leftPivot.localPosition.x, rightPivot.localPosition.x, 0.001f);
                Assert.AreEqual(leftPivot.localPosition.y, rightPivot.localPosition.y, 0.001f);
                Assert.AreEqual(leftPivot.localPosition.z, rightPivot.localPosition.z, 0.001f);

                Assert.IsNotNull(leftPivot.Find("Scrunchie_L"));
                Assert.IsNotNull(leftPivot.Find("PonytailMass_L"));
                Assert.IsNotNull(rightPivot.Find("Scrunchie_R"));
                Assert.IsNotNull(rightPivot.Find("PonytailMass_R"));

                var renderers = hairRoot.GetComponentsInChildren<MeshRenderer>(true);
                Assert.GreaterOrEqual(renderers.Length, 24);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Assert.IsNotNull(renderers[i].sharedMaterial);
                    var filter = renderers[i].GetComponent<MeshFilter>();
                    Assert.IsNotNull(filter);
                    Assert.IsNotNull(filter.sharedMesh);
                    Assert.Greater(filter.sharedMesh.vertexCount, 0);
                }

                // Idempotencia: chamar novamente nao duplica a hierarquia
                int childCountBefore = headBone.transform.childCount;
                bool secondCall = YunaToyRoomHairBuilder.EnsureTwinPonytailHair(
                    bodyRoot.transform,
                    headBone.transform,
                    out Transform leftAgain,
                    out Transform rightAgain);

                Assert.IsTrue(secondCall);
                Assert.AreEqual(childCountBefore, headBone.transform.childCount);
                Assert.AreSame(leftPivot, leftAgain);
                Assert.AreSame(rightPivot, rightAgain);
            }
            finally
            {
                Object.DestroyImmediate(bodyRoot);
            }
        }

        [Test]
        public void YunaToyRoomAnimator_AnimatesBothTwinPonytailsDuringWalk()
        {
            var playerGo = new GameObject("Yuna_PlayerTest");
            var bodyRoot = new GameObject("Yuna_BodyRoot");
            bodyRoot.transform.SetParent(playerGo.transform, false);

            var hips = CreateChild(bodyRoot.transform, "Hips");
            var spine = CreateChild(hips, "Spine");
            var chest = CreateChild(spine, "Chest");
            var neck = CreateChild(chest, "Neck");
            var head = CreateChild(neck, "Head");
            var upperArmL = CreateChild(chest, "UpperArm_L");
            var upperArmR = CreateChild(chest, "UpperArm_R");
            var thighL = CreateChild(hips, "Thigh_L");
            var thighR = CreateChild(hips, "Thigh_R");

            try
            {
                var animator = playerGo.AddComponent<YunaToyRoomAnimator>();
                animator.Configure(null, bodyRoot.transform, thighL, thighR, upperArmL, upperArmR, head);
                animator.ConfigureRig(new YunaToyRoomAnimator.RigBones
                {
                    Hips = hips,
                    Spine = spine,
                    Chest = chest,
                    Neck = neck,
                    Head = head,
                    UpperArmL = upperArmL,
                    UpperArmR = upperArmR,
                    ThighL = thighL,
                    ThighR = thighR
                });

                for (int i = 0; i < 10; i++)
                {
                    animator.SimulateWalkStep(0.05f, isMoving: true, isCarrying: false);
                }

                Assert.IsNotNull(animator.PonytailLeftPivot);
                Assert.IsNotNull(animator.PonytailRightPivot);
                Assert.Greater(Quaternion.Angle(Quaternion.identity, animator.PonytailLeftPivot.localRotation), 1f);
                Assert.Greater(Quaternion.Angle(Quaternion.identity, animator.PonytailRightPivot.localRotation), 1f);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
            }
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
