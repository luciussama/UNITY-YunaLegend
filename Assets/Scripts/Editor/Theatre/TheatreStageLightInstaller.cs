using UnityEditor;
using UnityEngine;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.EditorScripts
{
    /// <summary>Installs visual children only, preserving every support and collider transform.</summary>
    public static class TheatreStageLightInstaller
    {
        private const string Folder = "Assets/Art/Theatre/Materials/";

        public static void InstallRigLights(TheatreActOneController act, Sprite pixel, Sprite housing)
        {
            var root = new GameObject("DecorativeRigLights").transform;
            // These are scenery above jumping reach, never additional route supports.
            foreach (int index in new[] { 3, 48, 60, 66, 74, 82 })
            {
                var fixture = new GameObject("RigSpotlight_" + index).transform;
                fixture.SetParent(root, false);
                fixture.position = new Vector3(TheatreStageLightSpec.AnchorX(index), TheatreStageLightSpec.AnchorTop(index) + 4.5f, 0f);
                var visual = new GameObject("Visual").transform;
                visual.SetParent(fixture, false);
                visual.localScale = new Vector3(1.15f / housing.bounds.size.x, 1.5f / housing.bounds.size.y, 1f);
                var renderer = visual.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = housing;
                renderer.sortingOrder = 12;
                var cable = new GameObject("RigSuspension").transform;
                cable.SetParent(fixture, false);
                var ropeRenderer = cable.gameObject.AddComponent<SpriteRenderer>();
                ropeRenderer.sprite = pixel;
                ropeRenderer.sortingOrder = 11;
                ropeRenderer.color = new Color(0.45f, 0.39f, 0.26f);
                cable.localScale = new Vector3(0.035f / pixel.bounds.size.x, 1f, 1f);
                cable.gameObject.AddComponent<TheatreSuspensionView>().Bind(fixture,
                    fixture.position + Vector3.up * 0.75f, TheatreSceneBuilder.RiggingTopY);
                Install(fixture, index, act, pixel);
            }
        }

        public static void Install(Transform platform, int index, TheatreActOneController act, Sprite pixel)
        {
            TheatreStageLightSpec spec = TheatreStageLightSpec.ForSupport(index);
            var visual = platform.Find("Visual");
            var visualRenderer = visual.GetComponent<SpriteRenderer>();
            var suspension = platform.GetComponentInChildren<TheatreSuspensionView>();
            bool isRouteSupport = platform.parent != null && platform.parent.name == "Platforms";

            Vector3 v412Center = isRouteSupport
                ? new Vector3(TheatreStageLightSpec.AnchorX(index), TheatreStageLightSpec.AnchorTop(index) - 0.105f, 0f)
                : visual.position;
            Vector3 v412OriginalLens = v412Center + new Vector3(0.16f, -0.40f, 0f);
            Quaternion rotation = Quaternion.Euler(0f, 0f, spec.Angle);
            // Keep the v4.12 landing pool at its exact world position.
            Vector3 poolPosition = v412OriginalLens + rotation * new Vector3(0f, -spec.Length * 0.90f, 0f);
            TheatreSpotlightHousingSpec housing = TheatreSpotlightHousingSpec.ForSupport(index);

            if (isRouteSupport)
            {
                TheatreSupportVisualSpec.ResolveRouteSpotlightVisualCenter(index, out float cx, out float cy);
                visual.position = new Vector3(cx, cy, 0f);
                visual.rotation = rotation;
                visual.localScale *= housing.Scale;
                visualRenderer.sortingOrder = TheatreSupportVisualSpec.BackgroundDeckSortingOrder;
                if (suspension != null)
                {
                    Vector3 fixedTop = visual.TransformPoint(new Vector3(0f, visualRenderer.sprite.bounds.size.y * 0.5f, 0f));
                    suspension.Bind(platform, fixedTop, TheatreSceneBuilder.RiggingTopY);
                }
            }
            else
            {
                Vector3 attachment = suspension != null ? suspension.Attachment : visual.position + Vector3.up * 0.75f;
                visual.position = attachment + rotation * ((visual.position - attachment) * housing.Scale);
                visual.rotation = rotation;
                visual.localScale *= housing.Scale;
            }

            visualRenderer.color = new Color(housing.Red, housing.Green, housing.Blue, 1f);
            float baseWidth = isRouteSupport
                ? Mathf.Min(TheatreRhythmRoute.SupportWidth(index), 1.15f)
                : 1.15f;
            Vector3 lensPosition = visual.TransformPoint(new Vector3(
                0.16f / baseWidth * visualRenderer.sprite.bounds.size.x,
                -0.40f / 1.5f * visualRenderer.sprite.bounds.size.y,
                0f));

            var root = new GameObject("StageLight").transform;
            root.SetParent(platform, false);
            root.position = lensPosition;
            root.localRotation = Quaternion.Euler(0f, 0f, spec.Angle);
            var cone = Create("Cone", root, pixel, new Vector2(spec.Width, spec.Length),
                new Vector2(0f, -spec.Length * 0.5f), spec, 0.38f, false);
            var lens = Create("LensGlow", root, pixel, new Vector2(0.65f, 0.65f),
                Vector2.zero, spec, 0.90f, true);
            // Keep the landing ellipse horizontal even when the beam is inclined.
            var pool = Create("LightPool", root, pixel, new Vector2(spec.Width * 1.15f, 0.55f),
                new Vector2(0f, -spec.Length * 0.90f), spec, 0.24f, true);
            pool.transform.position = poolPosition;
            pool.transform.rotation = Quaternion.identity;
            // The lens is an emissive accent on the face, above the painted housing.
            lens.sortingOrder = 14;
            root.gameObject.AddComponent<TheatreStageLightView>().Bind(index, act, cone, lens, pool);
        }

        private static SpriteRenderer Create(string name, Transform root, Sprite pixel, Vector2 size,
            Vector2 position, TheatreStageLightSpec spec, float alpha, bool radial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x / pixel.bounds.size.x, size.y / pixel.bounds.size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = pixel;
            renderer.sortingOrder = TheatreStageLightSpec.LightOrder;
            renderer.color = new Color(spec.Red, spec.Green, spec.Blue, alpha);
            renderer.sharedMaterial = Material(radial);
            return renderer;
        }

        private static Material Material(bool radial)
        {
            string path = Folder + (radial ? "TheatreLightRadial.mat" : "TheatreLightCone.mat");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("YunaLegend/TheatreStageLight"));
                material.SetFloat("_Shape", radial ? 1f : 0f);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }
    }
}
