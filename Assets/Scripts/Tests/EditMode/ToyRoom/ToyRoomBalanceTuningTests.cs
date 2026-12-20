using NUnit.Framework;
using UnityEngine;
using YunaLegend.ToyRoom.Core;
using YunaLegend.ToyRoom.Runtime;

namespace YunaLegend.ToyRoom.Tests
{
    /// <summary>
    /// Balanceamento da Sala de Brinquedos (auditoria de dificuldade de
    /// 2026-12-20, item 10): Normal dispara a investigacao no 3o retorno;
    /// Easy (toggle global) no 2o, com raios de coleta/entrega 30% maiores.
    /// </summary>
    public class ToyRoomBalanceTuningTests
    {
        [Test]
        public void TuningThresholds_NormalThree_EasyTwo()
        {
            Assert.AreEqual(3, ToyRoomBalanceTuning.InvestigationReturnCount(false));
            Assert.AreEqual(2, ToyRoomBalanceTuning.InvestigationReturnCount(true));
            Assert.AreEqual(2, ToyRoomBalanceTuning.StrangeDialogueReturnCount(false));
            Assert.AreEqual(1, ToyRoomBalanceTuning.StrangeDialogueReturnCount(true));
        }

        [Test]
        public void EasyPlanner_FiresStrangeAtFirstReturn_AndInvestigationAtSecond()
        {
            var planner = new ToyRecurrencePlanner(easyMode: true);
            bool strangeFired = false;
            bool investigationFired = false;

            planner.OnStrangeDialogueReached += () => strangeFired = true;
            planner.OnInvestigationReached += () => investigationFired = true;

            for (int i = 0; i < 6; i++)
            {
                string id = ToyRoomCatalog.Toys[i].Id;
                planner.TryPickUp(id);
                planner.TryStoreInChest(id);
            }

            string recurringId = ToyRoomCatalog.Toys[5].Id;

            planner.Tick(2.0f, new ToyRoomPoint(0f, 0f), _ => false);
            Assert.IsTrue(planner.TryPickUp(recurringId));
            Assert.IsTrue(planner.TryStoreInChest(recurringId));
            Assert.IsTrue(strangeFired, "No Easy o dialogo estranho dispara no 1o retorno.");
            Assert.IsFalse(investigationFired);

            planner.Tick(2.0f, new ToyRoomPoint(0f, 0f), _ => false);
            Assert.IsTrue(planner.TryPickUp(recurringId));
            Assert.IsTrue(planner.TryStoreInChest(recurringId));
            Assert.IsTrue(investigationFired, "No Easy a investigacao dispara no 2o retorno.");
        }

        [Test]
        public void EasyRadii_AreThirtyPercentLarger()
        {
            Assert.AreEqual(1.35f, ToyRoomBalanceTuning.PickupRadius(false), 0.0001f);
            Assert.AreEqual(1.35f * 1.30f, ToyRoomBalanceTuning.PickupRadius(true), 0.0001f);
            Assert.AreEqual(2.1f, ToyRoomBalanceTuning.DeliveryRadius(false), 0.0001f);
            Assert.AreEqual(2.1f * 1.30f, ToyRoomBalanceTuning.DeliveryRadius(true), 0.0001f);
            Assert.AreEqual(1.45f, ToyRoomBalanceTuning.SwordPickupRadius(false), 0.0001f);
            Assert.AreEqual(1.45f * 1.30f, ToyRoomBalanceTuning.SwordPickupRadius(true), 0.0001f);
        }

        [Test]
        public void RuntimePresets_ApplyEasyRadiiToPlayerChestAndSword()
        {
            var playerGo = new GameObject("BalancePlayer");
            playerGo.AddComponent<CharacterController>();
            var player = playerGo.AddComponent<ToyRoomPlayerController>();

            var chestGo = new GameObject("BalanceChest");
            var chest = chestGo.AddComponent<ToyChestController>();

            var swordGo = new GameObject("BalanceSword");
            var sword = swordGo.AddComponent<ToySwordView>();

            Assert.AreEqual(1.35f, player.PickupRadius, 0.0001f);
            Assert.AreEqual(2.1f, chest.DeliveryRadius, 0.0001f);
            Assert.AreEqual(1.45f, sword.PickupRadius, 0.0001f);

            player.ApplyDifficultyPreset(true);
            chest.ApplyDifficultyPreset(true);
            sword.ApplyDifficultyPreset(true);

            Assert.AreEqual(1.35f * 1.30f, player.PickupRadius, 0.0001f);
            Assert.AreEqual(2.1f * 1.30f, chest.DeliveryRadius, 0.0001f);
            Assert.AreEqual(1.45f * 1.30f, sword.PickupRadius, 0.0001f);

            GameObject.DestroyImmediate(playerGo);
            GameObject.DestroyImmediate(chestGo);
            GameObject.DestroyImmediate(swordGo);
        }
    }
}
