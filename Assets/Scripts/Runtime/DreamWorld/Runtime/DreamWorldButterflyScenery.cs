using UnityEngine;
using UnityEngine.Rendering;

namespace YunaLegend.DreamWorld.Runtime
{
    internal sealed class DreamWorldButterflyScenery
    {
        private const string ArtPath = "DreamWorldButterflies/";
        private const float Depth = 5.5f;
        // The transparent margins leave about 25 m of solid bark near the butterflies.
        private const float TrunkWidth = 36f;
        private readonly Transform[] eyes = new Transform[4];
        private readonly Transform[] pupils = new Transform[4];
        private readonly Transform[] antennae = new Transform[4];

        private DreamWorldButterflyScenery(Transform parent, float x, Sprite bark, Sprite butterfly, Sprite pupil, Sprite leftAntenna, Sprite rightAntenna)
        {
            var scenery = new GameObject("Ancient Trunk and Watchful Butterflies").transform;
            scenery.SetParent(parent, false);
            scenery.gameObject.AddComponent<SortingGroup>().sortingOrder = -1;
            float trunkHeight = TrunkWidth * bark.bounds.size.y / bark.bounds.size.x;
            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer trunk = Paint(scenery, "Mossy old-growth bark", bark, TrunkWidth, 0);
                trunk.transform.position = new Vector3(x, -17f + i * trunkHeight, Depth);
                trunk.flipY = i % 2 != 0;
                trunk.color = new Color(0.64f, 0.70f, 0.80f);
            }

            PlaceButterfly(scenery, butterfly, pupil, leftAntenna, rightAntenna,
                0, new Vector3(x - 4.8f, 4.0f, Depth - 0.07f), 10.1f, -9f);
            PlaceButterfly(scenery, butterfly, pupil, leftAntenna, rightAntenna,
                1, new Vector3(x + 4.4f, 4.8f, Depth - 0.13f), 11.1f, 8f);
        }

        public static DreamWorldButterflyScenery Create(Transform parent, float x)
        {
            if (parent != null)
            {
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    Transform child = parent.GetChild(i);
                    if (child.name == "Ancient Trunk and Watchful Butterflies")
                    {
                        if (Application.isPlaying)
                        {
                            Object.Destroy(child.gameObject);
                        }
                        else
                        {
                            Object.DestroyImmediate(child.gameObject);
                        }
                    }
                }
            }

            Sprite bark = Resources.Load<Sprite>(ArtPath + "Trunk");
            Sprite butterfly = Resources.Load<Sprite>(ArtPath + "Butterfly");
            Sprite pupil = Resources.Load<Sprite>(ArtPath + "Pupil");
            Sprite leftAntenna = Resources.Load<Sprite>(ArtPath + "AntennaLeft");
            Sprite rightAntenna = Resources.Load<Sprite>(ArtPath + "AntennaRight");
            if (bark == null || butterfly == null || pupil == null || leftAntenna == null || rightAntenna == null)
            {
                Debug.LogWarning("A decoração de borboletas do Jardim dos Sonhos está incompleta.");
                return null;
            }

            return new DreamWorldButterflyScenery(parent, x, bark, butterfly, pupil, leftAntenna, rightAntenna);
        }

        public void Update(Vector3 yuna, float time)
        {
            for (int i = 0; i < eyes.Length; i++)
            {
                Vector3 target = eyes[i].InverseTransformPoint(yuna);
                Vector2 gaze = Vector2.ClampMagnitude(new Vector2(target.x, target.y) * 0.38f, 1f);
                pupils[i].localPosition = new Vector3(gaze.x * 0.075f, gaze.y * 0.08f, -0.006f);
                float sway = Mathf.Sin(time * 0.92f + i * 0.67f) * 6f + gaze.x * 2.5f;
                antennae[i].localRotation = Quaternion.Euler(0f, 0f, sway);
            }
        }

        private void PlaceButterfly(Transform parent, Sprite butterfly, Sprite pupil, Sprite leftAntenna,
            Sprite rightAntenna, int index, Vector3 position, float width, float angle)
        {
            SpriteRenderer art = Paint(parent, "Perched rainbow butterfly", butterfly, width, 1);
            art.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            art.color = index == 0 ? new Color(0.88f, 0.94f, 1f) : new Color(1f, 0.92f, 0.96f);

            AddEye(art.transform, butterfly.bounds, pupil, index * 2, new Vector2(0.4637f, 0.5509f));
            AddEye(art.transform, butterfly.bounds, pupil, index * 2 + 1, new Vector2(0.5506f, 0.5509f));
            AddAntenna(art.transform, butterfly.bounds, leftAntenna, index * 2,
                new Vector2(0.4886f, 0.62414f), new Vector2(0.85135f, 0.06349f));
            AddAntenna(art.transform, butterfly.bounds, rightAntenna, index * 2 + 1,
                new Vector2(0.52137f, 0.62414f), new Vector2(0.125f, 0.03937f));
        }

        private void AddEye(Transform art, Bounds bounds, Sprite pupil, int index, Vector2 uv)
        {
            Transform eye = Anchor(art, "Eye anchor", bounds, uv);
            eyes[index] = eye;
            pupils[index] = Paint(eye, "Tracking pupil", pupil, 0.23f, 3).transform;
        }

        private void AddAntenna(Transform art, Bounds butterflyBounds, Sprite sprite, int index,
            Vector2 attachment, Vector2 pivot)
        {
            Transform hinge = Anchor(art, "Antenna hinge", butterflyBounds, attachment);
            Transform painted = Paint(hinge, "Painted antenna", sprite, sprite.bounds.size.x, 2).transform;
            painted.localPosition = -PointOnSprite(sprite.bounds, pivot);
            antennae[index] = hinge;
        }

        private static Transform Anchor(Transform art, string name, Bounds bounds, Vector2 uv)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(art, false);
            joint.localPosition = PointOnSprite(bounds, uv);
            return joint;
        }

        private static Vector3 PointOnSprite(Bounds bounds, Vector2 uv)
        {
            return new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, uv.x),
                Mathf.Lerp(bounds.min.y, bounds.max.y, uv.y), 0f);
        }

        private static SpriteRenderer Paint(Transform parent, string name, Sprite sprite, float width, int order)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
            var renderer = piece.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
