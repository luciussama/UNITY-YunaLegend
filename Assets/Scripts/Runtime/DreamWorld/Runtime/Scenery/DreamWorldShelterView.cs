using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>Fits existing sculpted artwork to the shared exposed shelter profile, once per scene.</summary>
    public static class DreamWorldShelterView
    {
        private static readonly MaterialPropertyBlock HighlightBlock = new MaterialPropertyBlock();

        // Coberturas mais claras que o fundo escuro da floresta: o jogador precisa ler
        // de relance onde se esconder. Tint lunar frio nas pedras/troncos e musgo luminoso no topo.
        private static void ApplyMoonlitHighlight(Renderer renderer)
        {
            string objectName = renderer.gameObject.name;
            bool isMoss = objectName.Contains("Moss");
            bool isWood = objectName.Contains("Stump") || objectName.Contains("Trunk") || objectName.Contains("Root");
            HighlightBlock.Clear();
            // Troncos: clareamento quente forte para nao lerem como arvores de fundo.
            // Pedras: clareamento quente leve que neutraliza o azul da textura.
            HighlightBlock.SetColor("_BaseColor", isMoss
                ? new Color(1.15f, 1.35f, 1.18f, 1f)
                : isWood
                    ? new Color(1.55f, 1.38f, 1.12f, 1f)
                    : new Color(1.28f, 1.20f, 1.04f, 1f));
            renderer.SetPropertyBlock(HighlightBlock);
        }

        public static void Fit(Transform scenery, DreamWorldLayoutSpec layout)
        {
            for (int i = 0; i < layout.CoverRocks.Count; i++)
            {
                DreamWorldCoverRockSpec rock = layout.CoverRocks[i];
                Transform root = scenery.Find("Cover3D_" + i + "_" + rock.Id);
                if (root == null)
                {
                    continue;
                }
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    continue;
                }
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    ApplyMoonlitHighlight(renderer);
                }
                float bottom = DreamWorldCoordinates.ToWorldY(DreamWorldShelterProfile.BaseY(rock)) - 0.18f;
                float top = DreamWorldCoordinates.ToWorldY(DreamWorldShelterProfile.TopY(rock));
                float targetWidth = DreamWorldCoordinates.ToWorldLength(rock.Width) * 1.32f;
                float heightScale = (top - bottom) / Mathf.Max(0.01f, bounds.size.y);
                Vector3 scale = root.localScale;
                root.localScale = Vector3.Scale(scale, new Vector3(targetWidth / Mathf.Max(0.01f, bounds.size.x), heightScale, 1f));
                Bounds fitted = renderers[0].bounds;
                foreach (Renderer renderer in renderers)
                {
                    fitted.Encapsulate(renderer.bounds);
                }
                // Face frontal logo atras da Yuna (Z=-0,18m): a cobertura le como primeiro plano/esconderijo,
                // nao como elemento de fundo afastado.
                const float targetFrontZ = -0.02f;
                root.position += new Vector3(DreamWorldCoordinates.ToWorldX(rock.CenterX) - fitted.center.x,
                    bottom - fitted.min.y, targetFrontZ - fitted.min.z);
            }
        }
    }
}
