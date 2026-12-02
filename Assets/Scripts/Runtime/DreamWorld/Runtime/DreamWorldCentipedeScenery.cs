using UnityEngine;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>Painted scenery behind the second grass crossing, driven only by the stage clock.</summary>
    internal sealed class DreamWorldCentipedeScenery
    {
        private const string ArtPath = "DreamWorldCentipede/";
        private const float BackdropDepth = 3.6f;
        private const int BubbleCount = 7;

        private static readonly Color[] ShellColors =
        {
            new Color(0.96f, 0.77f, 0.77f), new Color(0.81f, 0.86f, 1f),
            new Color(0.83f, 0.98f, 0.80f), new Color(0.86f, 0.79f, 1f),
            new Color(1f, 0.94f, 0.77f)
        };

        private readonly Transform[] legs;
        private readonly SpriteRenderer[] bubbles = new SpriteRenderer[BubbleCount];
        private readonly Vector3 strawTip;

        private DreamWorldCentipedeScenery(Transform parent, float startX, float endX,
            Sprite root, Sprite elbow, Sprite shell, Sprite head, Sprite shoe, Sprite bubble)
        {
            var backdrop = new GameObject("Mossy Root and Bubble Centipede").transform;
            backdrop.SetParent(parent, false);

            // Entrada esquerda: joelho conectado ao trecho central + prolongamento curvo ate o subsolo profundo
            // (abaixo de y = -18m, fora do enquadramento mais baixo em retrato/paisagem mesmo no inicio de queda).
            Paint(backdrop, "Root emerging from the ground", elbow,
                new Vector3(startX + 0.4f, -3.5f, BackdropDepth), 8.8f, 0);
            BuildBuriedRootDescent(backdrop, root, startX - 1.35f, -5.0f, goingLeft: true);

            int rootCount = Mathf.CeilToInt((endX - startX) / 6.5f);
            float step = (endX - startX) / rootCount;
            for (int i = 0; i < rootCount; i++)
            {
                float x = startX + (i + 0.5f) * step;
                float width = step * 1.36f;
                float rootHeight = width * root.bounds.size.y / root.bounds.size.x;
                SpriteRenderer bark = Paint(backdrop, "Moss-covered root", root,
                    new Vector3(x, RootRidge(x, startX) - rootHeight * 0.32f, BackdropDepth), width, 0);
                bark.flipX = i % 2 == 1;
                bark.transform.localRotation = Quaternion.Euler(0f, 0f, RidgeAngle(x, startX));
            }

            // Saida direita: joelho espelhado conectado a crista final + prolongamento curvo descendo ao subsolo profundo.
            float exitRidgeY = RootRidge(endX, startX);
            SpriteRenderer exitElbow = Paint(backdrop, "Root plunging into the ground", elbow,
                new Vector3(endX - 0.1f, exitRidgeY - 1.65f, BackdropDepth), 8.8f, 0);
            exitElbow.flipX = true;
            BuildBuriedRootDescent(backdrop, root, endX + 1.65f, exitRidgeY - 3.15f, goingLeft: false);

            float firstSegmentX = startX + 2.1f;
            float lastSegmentX = endX - 3f;
            int segmentCount = 1 + Mathf.CeilToInt((lastSegmentX - firstSegmentX) / 2.05f);
            legs = new Transform[segmentCount * 2];
            for (int i = 0; i < segmentCount; i++)
            {
                float x = Mathf.Lerp(firstSegmentX, lastSegmentX, i / (segmentCount - 1f));
                float ridge = RootRidge(x, startX);
                SpriteRenderer body = Paint(backdrop, "Painted centipede segment", shell,
                    new Vector3(x, ridge + 0.56f, BackdropDepth - 0.12f), 2.55f, 3);
                body.color = ShellColors[i % ShellColors.Length];
                body.transform.localRotation = Quaternion.Euler(0f, 0f, RidgeAngle(x, startX));
                PlaceLeg(backdrop, shoe, i * 2, x - 0.34f, ridge + 0.18f, farSide: true);
                PlaceLeg(backdrop, shoe, i * 2 + 1, x + 0.37f, ridge + 0.32f, farSide: false);
            }

            SpriteRenderer portrait = Paint(backdrop, "Centipede blowing bubbles", head,
                new Vector3(endX - 0.8f, RootRidge(endX, startX) + 1.68f, BackdropDepth - 0.24f), 4.4f, 4);
            portrait.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Bounds headBounds = head.bounds;
            Vector3 nozzle = portrait.transform.TransformPoint(new Vector3(
                Mathf.Lerp(headBounds.min.x, headBounds.max.x, 0.038f),
                Mathf.Lerp(headBounds.min.y, headBounds.max.y, 0.55f), 0f));
            strawTip = new Vector3(nozzle.x, nozzle.y, BackdropDepth - 0.32f);

            for (int i = 0; i < bubbles.Length; i++)
            {
                bubbles[i] = Paint(backdrop, "Soap bubble", bubble, strawTip, 0.68f, 5);
                bubbles[i].transform.localScale *= 0.73f + i * 0.09f;
            }
        }

        public static DreamWorldCentipedeScenery Create(Transform parent, float startX, float endX)
        {
            RemoveExistingBackdrops(parent, "Mossy Root and Bubble Centipede");

            Sprite root = Resources.Load<Sprite>(ArtPath + "Root");
            Sprite elbow = Resources.Load<Sprite>(ArtPath + "RootElbow");
            Sprite shell = Resources.Load<Sprite>(ArtPath + "Shell");
            Sprite head = Resources.Load<Sprite>(ArtPath + "Head");
            Sprite shoe = Resources.Load<Sprite>(ArtPath + "SneakerLeg");
            Sprite bubble = Resources.Load<Sprite>(ArtPath + "Bubble");
            if (root == null || elbow == null || shell == null || head == null || shoe == null || bubble == null)
            {
                Debug.LogWarning("A arte da centopeia do Jardim dos Sonhos está incompleta.");
                return null;
            }

            return new DreamWorldCentipedeScenery(parent, startX, endX, root, elbow, shell, head, shoe, bubble);
        }

        public void Update(float time)
        {
            for (int i = 0; i < legs.Length; i++)
            {
                float swing = Mathf.Sin(time * 2.2f - i * 0.39f) * 13f;
                legs[i].localRotation = Quaternion.Euler(0f, 0f, swing);
            }

            for (int i = 0; i < bubbles.Length; i++)
            {
                float age = Mathf.Repeat(time - i * 0.56f, bubbles.Length * 0.56f);
                float fade = Mathf.Clamp01(age / 0.23f) * Mathf.Clamp01((3.75f - age) / 0.8f);
                float sway = Mathf.Sin(age * 2.1f + i) * Mathf.Min(age, 1.3f) * 0.24f;
                bubbles[i].transform.position = strawTip + new Vector3(sway - age * 0.43f, age * 1.57f, 0f);
                Color tint = ShellColors[i % ShellColors.Length];
                tint.a = fade * 0.82f;
                bubbles[i].color = tint;
            }
        }

        private void PlaceLeg(Transform parent, Sprite shoe, int index, float x, float y, bool farSide)
        {
            var pivot = new GameObject("Dangling leg").transform;
            pivot.SetParent(parent, false);
            pivot.position = new Vector3(x, y, BackdropDepth - (farSide ? 0.04f : 0.18f));
            float width = farSide ? 0.90f : 1.03f;
            float length = width * shoe.bounds.size.y / shoe.bounds.size.x;
            SpriteRenderer leg = Paint(pivot, "Colored sneaker", shoe,
                pivot.position + new Vector3(-width * 0.27f, -length * 0.43f, 0f), width, farSide ? 1 : 2);
            Color tint = Color.HSVToRGB(Mathf.Repeat(index * 0.618034f, 1f), 0.42f, farSide ? 0.75f : 0.98f);
            leg.color = tint;
            legs[index] = pivot;
        }

        private static void BuildBuriedRootDescent(
            Transform parent,
            Sprite root,
            float joinX,
            float joinY,
            bool goingLeft)
        {
            // Curva continua de 4 trechos sobrepostos descendo abaixo de y = -20m (bem alem do limite inferior
            // revelado pela camera em retrato/paisagem, mesmo com deslocamento vertical ou inicio de queda).
            const int segments = 4;
            const float segmentWidth = 9.4f;
            float sign = goingLeft ? -1f : 1f;
            float x = joinX;
            float y = joinY;

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                float angleDeg = Mathf.Lerp(56f, 82f, t);
                float rad = angleDeg * Mathf.Deg2Rad;
                float dx = Mathf.Cos(rad) * 4.5f * sign;
                float dy = -Mathf.Sin(rad) * 4.5f;

                float cx = x + dx * 0.5f;
                float cy = y + dy * 0.5f;
                SpriteRenderer trunk = Paint(
                    parent,
                    goingLeft ? "Root entry underground" : "Root exit underground",
                    root,
                    new Vector3(cx, cy, BackdropDepth + 0.04f + i * 0.01f),
                    segmentWidth,
                    -1);
                trunk.flipX = !goingLeft;
                trunk.transform.localRotation = Quaternion.Euler(0f, 0f, goingLeft ? angleDeg : -angleDeg);

                x += dx;
                y += dy;
            }
        }

        private static float RootRidge(float x, float startX)
        {
            float distance = x - startX;
            return -1.9f + Mathf.SmoothStep(0f, 2.45f, distance / 10f)
                + Mathf.Sin(distance * 0.31f) * 0.58f + Mathf.Sin(distance * 0.65f) * 0.19f;
        }

        private static float RidgeAngle(float x, float startX)
        {
            return Mathf.Atan2(RootRidge(x + 0.5f, startX) - RootRidge(x - 0.5f, startX), 1f) * Mathf.Rad2Deg;
        }

        private static void RemoveExistingBackdrops(Transform parent, string backdropName)
        {
            if (parent == null)
            {
                return;
            }

            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name == backdropName)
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

        private static SpriteRenderer Paint(Transform parent, string name, Sprite sprite,
            Vector3 position, float width, int order)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.transform.position = position;
            piece.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
            var renderer = piece.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = new Color(0.88f, 0.94f, 1f);
            return renderer;
        }
    }
}
