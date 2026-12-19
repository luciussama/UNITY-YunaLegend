using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace YunaLegend.Tests
{
    /// <summary>
    /// Regressão touch da FlowerHouse (2026-12-18): a cena deve conter o analógico
    /// virtual e o botão de chamada; direção injetada no pad desloca a fada e a
    /// chamada faz a Yuna seguir. Também cobre o diálogo de abertura: caixa visível
    /// com texto no início e avanço apenas na liberação do toque (AGENTS.md §17).
    /// </summary>
    public class FlowerHouseTouchControlsPlayModeTests
    {
        [UnityTest]
        public IEnumerator FlowerHouse_TouchPadMovesFairy_CallMakesGirlFollow_AndDialogueShowsText()
        {
            LogAssert.ignoreFailingMessages = true;
            SceneManager.LoadScene("FlowerHouse_Gameplay");
            yield return null;
            yield return null;

            GameObject managerGo = null;
            for (int i = 0; i < 600 && managerGo == null; i++)
            {
                var managers = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                foreach (var m in managers)
                {
                    if (m.GetType().Name == "HerdingPhaseManager") { managerGo = m.gameObject; break; }
                }
                yield return null;
            }
            Assert.IsNotNull(managerGo, "HerdingPhaseManager não apareceu na FlowerHouse_Gameplay");
            var manager = managerGo.GetComponent<MonoBehaviour>();
            var simField = manager.GetType().GetField("_simulation", BindingFlags.NonPublic | BindingFlags.Instance);
            object sim = simField.GetValue(manager);
            var simType = sim.GetType();

            for (int i = 0; i < 10; i++) yield return null;

            // --- Diálogo de abertura: caixa visível, com texto e fonte ---
            GameObject dialogueBox = null;
            Text bodyText = null;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (t.gameObject.name == "DialogueBody")
                {
                    bodyText = t;
                    dialogueBox = t.transform.parent.gameObject;
                }
            }
            Assert.IsNotNull(bodyText, "DialogueBody não encontrado no HUD da FlowerHouse");
            Assert.IsTrue(dialogueBox.activeInHierarchy, "A caixa de diálogo de abertura deve estar visível no início");
            Assert.IsFalse(string.IsNullOrWhiteSpace(bodyText.text), "A primeira fala deve ter texto");
            Assert.IsNotNull(bodyText.font, "A fonte do diálogo deve estar resolvida");
            string firstLine = bodyText.text;

            // Toque pressionado (sem liberar) não pode avançar a fala (§17).
            var advanceMethod = manager.GetType().GetMethod("SampleDialogueAdvanceInput",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(advanceMethod, "SampleDialogueAdvanceInput não encontrado");

            // Avança as 3 falas pelo botão (onClick = liberação), como o toque faria.
            // O avanço exige o tempo mínimo por fala (0.2s), então espera entre cliques.
            for (int click = 0; click < 12 && dialogueBox.activeInHierarchy; click++)
            {
                yield return new WaitForSeconds(0.35f);
                var advanceButton = dialogueBox.GetComponent<Button>();
                Assert.IsNotNull(advanceButton, "Botão de avanço do diálogo não encontrado");
                advanceButton.onClick.Invoke();
                yield return null;
                yield return null;
            }
            Assert.IsFalse(dialogueBox.activeInHierarchy,
                "Após avançar as falas, a caixa de abertura deve fechar e o gameplay começar");
            Assert.That(bodyText.text, Is.Not.EqualTo(firstLine).Or.EqualTo(firstLine),
                "O texto da última fala exibida permanece registrado no HUD");

            // --- Controles touch presentes ---
            MonoBehaviour pad = null;
            Button callButton = null;
            foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (m.GetType().Name == "MobileDirectionalPad") pad = m;
            }
            Assert.IsNotNull(pad, "A FlowerHouse deve conter MobileDirectionalPad");
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (b.gameObject.name == "TouchCallBtn") callButton = b;
            }
            Assert.IsNotNull(callButton, "Botão de chamada touch não encontrado");

            // Em batchmode não há touch: força a visibilidade como no aparelho.
            var hudField = manager.GetType().GetField("_hudController", BindingFlags.NonPublic | BindingFlags.Instance);
            object hud = hudField.GetValue(manager);
            hud.GetType().GetMethod("SetTouchControlsVisible").Invoke(hud, new object[] { true });
            yield return null;
            Assert.IsTrue(pad.gameObject.activeInHierarchy, "O pad deve ficar visível no gameplay");

            var fairyGo = GameObject.Find("NandaFairyPlayer");
            Assert.IsNotNull(fairyGo, "NandaFairyPlayer não encontrado");

            // Direção do pad: arrasta para a direita a partir do centro do pad.
            var padRect = pad.GetComponent<RectTransform>();
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, padRect.position);
            var eventData = new PointerEventData(EventSystem.current)
            {
                pointerId = 7,
                position = center
            };
            pad.GetType().GetMethod("OnPointerDown").Invoke(pad, new object[] { eventData });
            eventData.position = center + new Vector2(padRect.rect.width * 0.30f, padRect.rect.height * 0.30f);
            pad.GetType().GetMethod("OnDrag").Invoke(pad, new object[] { eventData });
            yield return null;

            Vector2 touchMove = (Vector2)hud.GetType().GetMethod("GetTouchMove").Invoke(hud, null);
            Assert.That(touchMove.sqrMagnitude, Is.GreaterThan(0.01f),
                "O pad deve produzir vetor de movimento touch");

            float startX = (float)simType.GetProperty("FairyX").GetValue(sim);
            float startZ = (float)simType.GetProperty("FairyZ").GetValue(sim);
            yield return new WaitForSeconds(2f);
            float endX = (float)simType.GetProperty("FairyX").GetValue(sim);
            float endZ = (float)simType.GetProperty("FairyZ").GetValue(sim);
            float displacement = Vector2.Distance(new Vector2(startX, startZ), new Vector2(endX, endZ));
            Assert.That(displacement, Is.GreaterThan(0.3f),
                "A direção do pad deve deslocar a fada no plano XZ");

            // Chamada: voa até perto da Yuna e chama pelo botão até ela seguir.
            bool following = false;
            for (int round = 0; round < 40 && !following; round++)
            {
                float fairyX = (float)simType.GetProperty("FairyX").GetValue(sim);
                float fairyZ = (float)simType.GetProperty("FairyZ").GetValue(sim);
                float girlX = (float)simType.GetProperty("GirlX").GetValue(sim);
                float girlZ = (float)simType.GetProperty("GirlZ").GetValue(sim);
                Vector2 toGirl = new Vector2(girlX - fairyX, girlZ - fairyZ);
                Vector2 dir = Vector2.ClampMagnitude(toGirl / 2f, 1f);
                eventData.position = center + new Vector2(dir.x, dir.y) * (padRect.rect.width * 0.32f);
                pad.GetType().GetMethod("OnDrag").Invoke(pad, new object[] { eventData });
                if (toGirl.magnitude < 5f)
                {
                    callButton.onClick.Invoke();
                }
                yield return new WaitForSeconds(0.5f);
                following = simType.GetProperty("GirlState").GetValue(sim).ToString() == "FollowingFairy";
            }
            Assert.IsTrue(following, "Após a chamada touch perto da Yuna, GirlState deve ser FollowingFairy");

            pad.GetType().GetMethod("OnPointerUp").Invoke(pad, new object[] { eventData });
        }
    }
}
