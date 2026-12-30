using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>
    /// Facepalm dos atores na interrupção. v4.3: cada personagem tem um
    /// sprite dedicado já desenhado na pose de mão na testa (arte do Muse
    /// aprovada pelo Sérgio); na interrupção o sprite normal é escondido, o
    /// sprite-facepalm aparece no mesmo lugar e tamanho, e o ator faz uma
    /// reverência curta de constrangimento.
    /// O braço procedural das versões anteriores (textura do rig da Yuna
    /// reposicionada por geometria, v4.2) foi aposentado a pedido dele:
    /// "cria o sprite da pessoa, colocando a mão na testa — faça do jeito
    /// certo".
    /// </summary>
    public sealed class TheatreFacepalmView : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer actorRenderer;
        [SerializeField] private SpriteRenderer facepalmPose;
        [SerializeField] private float bowDirection = 1f;
        private Quaternion restRotation;
        private Vector3 restPosition;
        private float age = -1f;

        public void Bind(Transform target, SpriteRenderer pose, SpriteRenderer actor, float bowDir)
        {
            visual = target;
            facepalmPose = pose;
            actorRenderer = actor;
            bowDirection = bowDir;
            if (facepalmPose != null)
            {
                facepalmPose.enabled = false;
            }
        }

        public void Play()
        {
            if (visual == null || facepalmPose == null || facepalmPose.sprite == null)
            {
                return;
            }
            if (age < 0f)
            {
                restRotation = visual.localRotation;
                restPosition = visual.localPosition;
            }
            if (actorRenderer != null)
            {
                actorRenderer.enabled = false;
            }
            facepalmPose.enabled = true;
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
            // Reverência curta de constrangimento: o topo do corpo inclina
            // na direção do olhar e o corpo afunda um pouco. Sem tremedeira.
            visual.localRotation = restRotation * Quaternion.Euler(0f, 0f, bowDirection * 5f * envelope);
            visual.localPosition = restPosition + Vector3.down * (0.07f * envelope);
            if (age >= TheatreRhythmRules.DisturbanceSeconds)
            {
                Restore();
            }
        }

        private void Restore()
        {
            if (visual != null)
            {
                visual.localRotation = restRotation;
                visual.localPosition = restPosition;
            }
            if (facepalmPose != null)
            {
                facepalmPose.enabled = false;
            }
            if (actorRenderer != null)
            {
                actorRenderer.enabled = true;
            }
            age = -1f;
        }
    }
}
