using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.Brinquedao.Core;
using Random = System.Random;

namespace YunaLegend.Brinquedao.Runtime
{
    internal sealed class PlaygroundScenery : MonoBehaviour
    {
        private static readonly Color[] Palette =
        {
            new Color32(218, 59, 87, 255), new Color32(38, 157, 197, 255),
            new Color32(221, 105, 160, 255), new Color32(225, 173, 66, 255),
            new Color32(147, 86, 191, 255), new Color32(218, 112, 72, 255)
        };

        private readonly List<Object> generated = new List<Object>();
        private readonly Random random = new Random(701);
        private readonly Transform[] balls = new Transform[PlaygroundCourse.Cannons.Length];
        private readonly Transform[] warnings = new Transform[PlaygroundCourse.Cannons.Length];
        private readonly Transform[] spray = new Transform[28];
        private Material[] bright;
        private Material[] pastel;
        private Material vinyl;
        private Material net;
        private Material trampoline;
        private Material glass;
        private readonly Transform[] toyFish = new Transform[PlaygroundEpilogue.FishStations.Length];
        private Transform[] matBallViews;
        private struct ElasticPanel
        {
            public float Station;
            public Transform Membrane;
        }

        private struct Balloon
        {
            public Vector3 Anchor;
            public Transform Body;
            public Transform[] Eyes;
            public Transform[] Pupils;
        }

        private readonly List<ElasticPanel> finaleWalls = new List<ElasticPanel>();
        private readonly List<Balloon> balloons = new List<Balloon>();
        private readonly Transform[] flightStreaks = new Transform[10];
        private readonly Transform[] launchBalls = new Transform[34];
        private Material[] rubber;
        private Material[] rubberWalls;
        private readonly Transform[][] breakawayPlanks = new Transform[PlaygroundCourse.BreakawayBridges.Length][];
        private readonly Transform[] breakawayBalls = new Transform[PlaygroundCourse.BreakawayBridges.Length];

        public void Build()
        {
            Texture2D texture = MakeWearTexture(false);
            Texture2D rubberTexture = MakeWearTexture(true);
            rubberWalls = new Material[Palette.Length];
            bright = new Material[Palette.Length];
            pastel = new Material[Palette.Length];
            for (int i = 0; i < bright.Length; i++)
            {
                bright[i] = MaterialFor(Palette[i], texture);
                pastel[i] = MaterialFor(Palette[i] * new Color(0.77f, 0.77f, 0.80f, 1f), texture);
                rubberWalls[i] = MaterialFor(Palette[i] * new Color(0.62f, 0.62f, 0.68f, 1f),
                    rubberTexture, 0.21f);
                rubberWalls[i].mainTextureScale = new Vector2(3f, 3f);
            }
            rubber = new[]
            {
                MaterialFor(Palette[0], rubberTexture, 0.16f),
                MaterialFor(Palette[2], rubberTexture, 0.16f),
                MaterialFor(Palette[3], rubberTexture, 0.16f)
            };
            vinyl = bright[3];
            net = MaterialFor(new Color32(37, 24, 78, 255), null, 0.12f);
            trampoline = MaterialFor(new Color32(41, 31, 70, 255), texture, 0.19f);
            glass = MaterialFor(new Color(0.49f, 0.88f, 1f, 0.22f), texture);
            glass.SetFloat("_Surface", 1);
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0);
            glass.SetInt("_Cull", (int)CullMode.Off);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;

            var runoutVinyl = Resources.Load<Material>("MaterialPilot/VinilCosturadoAzulPiscina");
            Deck(0, PlaygroundCourse.BridgeStart, 4f, 0, slide: true, finishPanel: runoutVinyl);
            Deck(PlaygroundCourse.BridgeStart, PlaygroundCourse.Launch, 3.2f, 0);
            Bridge(PlaygroundCourse.BridgeStart, PlaygroundCourse.Launch);
            DressBridgeTransitions();
            BuildLaunchPad();
            BuildCastle();
            BuildLoopSlide();

            for (int piece = 0; piece < 6; piece++)
            {
                float start = Mathf.Lerp(PlaygroundCourse.LoopsEnd, PlaygroundCourse.PoolStart, piece / 6f);
                float end = Mathf.Lerp(PlaygroundCourse.LoopsEnd, PlaygroundCourse.PoolStart, (piece + 1) / 6f);
                Deck(start, end, 3.1f, 1, slide: true);
                AddSlideBrace(start, 1.56f, banked: false);
            }
            Deck(PlaygroundCourse.PoolStart, PlaygroundCourse.PoolEnd, 5.3f, 1);
            Pool();
            BuildExtension();
            BuildFinale();
            BuildEpilogue();
            Background();
            DressBackgroundEquipment();

            for (int i = 0; i < balls.Length; i++)
            {
                Vector3 point = Point(PlaygroundCourse.Cannons[i]);
                Shape("Lançador de bolinhas", PrimitiveType.Cylinder, point + new Vector3(0, -1.25f, 0),
                    new Vector3(0.72f, 0.52f, 0.72f), bright[3]);
                warnings[i] = Shape("Sinal do lançador", PrimitiveType.Cylinder, point + new Vector3(0, 0.015f, 0),
                    new Vector3(1.25f, 0.025f, 1.25f), bright[3]);
                balls[i] = Shape("Bola em voo", PrimitiveType.Sphere, point, Vector3.one * 0.66f, bright[i]);
            }

            for (int i = 0; i < spray.Length; i++)
                spray[i] = Shape("Bola levantada pelo passo", PrimitiveType.Sphere, Vector3.zero,
                    Vector3.one * (0.17f + Range(0f, 0.2f)), bright[i % 6]);
        }

        public void Present(PlaygroundRun run)
        {
            PresentBreakaway(run);
            PresentFinale(run);
            PresentEpilogue(run);
            for (int i = 0; i < balls.Length; i++)
            {
                float x = PlaygroundCourse.Cannons[i];
                float phase = PlaygroundCourse.CannonPhase(i, run.OpeningBridgeTime);
                warnings[i].gameObject.SetActive(phase > 1.65f || phase < 0.30f);
                balls[i].gameObject.SetActive(phase < 1.1f);
                balls[i].position = Point(x) + new Vector3(0, PlaygroundCourse.BallHeight(phase), -0.12f);
            }

            bool splashing = (run.Section == PlaygroundSection.BallPit || run.Section == PlaygroundSection.FinishPool) && Mathf.Abs(run.Speed) > 0.6f;
            for (int i = 0; i < spray.Length; i++)
            {
                spray[i].gameObject.SetActive(splashing);
                if (!splashing) continue;
                float t = Mathf.Repeat(run.Time * 1.8f + i * 0.137f, 1f);
                spray[i].position = new Vector3(run.X - t * (1.3f + Mathf.Abs(run.Speed) * 0.36f),
                    PlaygroundCourse.Height(run.X) + 0.11f + 4f * t * (1f - t) * (0.45f + (i % 4) * 0.22f), (i % 2 == 0 ? 1 : -1) * t * (0.7f + i % 4 * 0.36f));
            }
        }

        private void DressBridgeTransitions()
        {
            Vector3 mouth = Point(2f);
            PlaceTreat("slide_A_tower", mouth + new Vector3(0f, -2.9f, 3.6f),
                new Vector3(3.0f, 5.0f, 3.0f), 0f, bright[2]);
            Link(mouth + new Vector3(-1.4f, -0.22f, 1.4f),
                mouth + new Vector3(-1.4f, -0.22f, 3.8f), 0.48f, bright[1]);
            Link(mouth + new Vector3(1.4f, -0.22f, 1.4f),
                mouth + new Vector3(1.4f, -0.22f, 3.8f), 0.48f, bright[1]);
            for (float x = 38f; x <= 42f; x += 4f)
                AddSlideBrace(x, 2f, banked: false);

            foreach (float x in new[] { PlaygroundCourse.BridgeStart, PlaygroundCourse.Launch - 0.7f })
            {
                Vector3 point = Point(x);
                PlaceTreat("fence_straight_open", point + new Vector3(0f, 0f, 1.55f),
                    new Vector3(1.5f, 1.05f, 0.30f), 0f, bright[0]);
            }
        }

        private void BuildLaunchPad()
        {
            Vector3 point = Point(PlaygroundCourse.Launch);
            Shape("Aro do trampolim", PrimitiveType.Cylinder, point + Vector3.down * 0.27f,
                new Vector3(5.8f, 0.25f, 4.7f), bright[4]);
            Shape("Lona do trampolim", PrimitiveType.Cylinder, point + Vector3.down * 0.13f,
                new Vector3(5.2f, 0.13f, 4.1f), trampoline);
            for (int leg = -1; leg <= 1; leg += 2)
            {
                Vector3 brace = point + new Vector3(2.1f * leg, -0.47f, 1.15f);
                Post(brace, 0.57f, bright[4]);
                Link(brace, point + new Vector3(0f, -0.95f, 1.15f), 0.38f, bright[2]);
                PlaceTreat("fence_post", brace + Vector3.down * 0.85f,
                    new Vector3(0.75f, 0.90f, 0.75f), 0f, bright[0]);
            }
        }

        private void BuildCastle()
        {
            float entry = PlaygroundCourse.CastleStart;
            float exit = PlaygroundCourse.SlidesStart;
            Deck(entry - 1f, entry, 4.8f, 4);
            Deck(entry, exit, 4.8f, 4);
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Lerp(entry + 0.65f, exit - 0.65f, i / 2f);
                Vector3 basePoint = new Vector3(x, PlaygroundCourse.CastleHeight, 3.1f);
                Material upholstery = bright[i == 1 ? 2 : 0];
                PlaceTreat(i == 1 ? "sandcastle_B" : "sandcastle_A",
                    basePoint + Vector3.up * 4.42f, new Vector3(1.2f, 1.55f, 1.2f), 0f, bright[2]);
                Post(basePoint, 1.15f, upholstery);
                Shape("Torre acolchoada do castelo", PrimitiveType.Capsule, basePoint + Vector3.up * 2.4f,
                    new Vector3(2.4f, 2.85f, 2.4f), upholstery);
                Shape("Coroa da torre", PrimitiveType.Cylinder, basePoint + Vector3.up * 4.45f,
                    new Vector3(2.65f, 0.32f, 2.65f), bright[1]);
                for (int tooth = 0; tooth < 5; tooth++)
                {
                    float angle = tooth * Mathf.PI * 2f / 5f;
                    Vector3 cap = basePoint + new Vector3(Mathf.Cos(angle), 4.95f, Mathf.Sin(angle));
                    Shape("Ameia de espuma", PrimitiveType.Capsule, cap,
                        new Vector3(0.62f, 0.54f, 0.62f), bright[3]);
                }
            }
            for (float x = entry + 1.7f; x < exit - 1f; x += 0.85f)
            {
                Shape("Ameia da muralha", PrimitiveType.Capsule,
                    new Vector3(x, PlaygroundCourse.CastleHeight + 1.65f, 3.1f),
                    new Vector3(0.57f, 0.7f, 0.62f), bright[4]);
            }
            Link(new Vector3(entry + 0.65f, PlaygroundCourse.CastleHeight + 0.78f, 3.1f),
                new Vector3(exit - 0.65f, PlaygroundCourse.CastleHeight + 0.78f, 3.1f), 1.45f, bright[4]);
        }

        private void BuildLoopSlide()
        {
            const float radius = 1.55f;
            float start = PlaygroundCourse.SlidesStart;
            float end = PlaygroundCourse.LoopsEnd;
            SweepProfile("Escorregador dos três loopings", start, end, radius, bright[1], bright[0],
                slide: true, banked: true);
            for (float x = start; x <= end; x += 3.75f)
                AddSlideBrace(x, radius, banked: true);
            for (int i = 0; i <= PlaygroundCourse.LoopCount; i++)
            {
                float x = Mathf.Lerp(start, end, i / (float)PlaygroundCourse.LoopCount);
                Post(Point(x) + new Vector3(0f, -0.15f, radius * 0.75f), 0.85f, bright[1]);
            }
        }

        private void AddSlideBrace(float x, float halfWidth, bool banked)
        {
            Vector3 up = banked ? TrackUp(x) : Vector3.up;
            Vector3 center = Point(x);
            Vector3 rear = center + Vector3.forward * (halfWidth * 1.01f);
            Link(center - Vector3.forward * halfWidth - up * 0.34f, rear - up * 0.34f, 0.24f, bright[2]);
            Link(rear - up * 0.34f, rear + up * 0.55f, 0.22f, bright[0]);
            if (Mathf.Sin(x * 0.81f) > 0.72f)
            {
                Vector3 skew = Vector3.right * (0.10f * Mathf.Cos(x));
                Link(rear - up * 0.22f, rear + up * 0.32f + skew, 0.35f, pastel[4]);
            }
        }

        private void Deck(float start, float end, float width, int color, bool slide = false,
            Material finishPanel = null)
        {
            // Yuna follows Point(x), on the flat central run of both profiles.
            SweepProfile(slide ? "Canaleta com proteção lateral" : "Piso de espuma", start, end, width / 2f,
                bright[slide ? 1 : color], bright[slide ? 0 : (color + 3) % Palette.Length], slide, finishPanel: finishPanel);
            for (float x = start + 1; x < end; x += 7.5f)
            {
                Vector3 p = Point(x);
                Post(p + new Vector3(0, -0.25f, width * 0.32f), 0.63f, bright[(color + 2) % 6]);
                if (!slide && start < PlaygroundCourse.PoolStart)
                    Shape("Emenda de espuma", PrimitiveType.Capsule, p + Vector3.down * 0.05f,
                        new Vector3(0.10f, width * 0.46f, 0.13f), vinyl).rotation = Quaternion.Euler(90, 0, 0);
            }
        }

        private void Bridge(float start, float end)
        {
            const float depth = 1.54f;
            for (float x = start + 0.4f; x < end; x += 2.1f)
            {
                Shape("Montante da rede", PrimitiveType.Capsule, Point(x) + new Vector3(0, 0.55f, depth),
                    new Vector3(0.16f, 0.67f, 0.16f), bright[3]);
            }
            for (float x = start; x < end; x += 2.1f)
            {
                Vector3 left = Point(x) + new Vector3(0, 0.1f, depth);
                Vector3 right = Point(Mathf.Min(x + 2.1f, end)) + new Vector3(0, 0.1f, depth);
                NetPanel(left, right, Vector3.up * 0.95f, 0.24f);
                Link(left + Vector3.up, right + Vector3.up, 0.18f, vinyl);
            }
        }

        private void Pool()
        {
            for (int i = 0; i < 340; i++)
            {
                float x = Range(PlaygroundCourse.PoolStart, PlaygroundCourse.PoolEnd);
                float z = Range(-2.5f, 2.5f);
                float size = Range(0.24f, 0.57f);
                Shape("Piscina de bolinhas", PrimitiveType.Sphere, new Vector3(x, -0.09f, z),
                    Vector3.one * size, bright[i % 6]);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Link(new Vector3(PlaygroundCourse.PoolStart, 0.27f, 2.7f * side), new Vector3(PlaygroundCourse.PoolEnd, 0.27f, 2.7f * side),
                    0.76f, bright[4]);
            }
            for (int i = 0; i < 9; i++)
            {
                float angle = (i / 8f) * Mathf.PI;
                Shape("Portal da saída da piscina", PrimitiveType.Sphere,
                    new Vector3(PlaygroundCourse.PoolEnd, 0.3f + Mathf.Sin(angle) * 2.7f, Mathf.Cos(angle) * 2.6f),
                    Vector3.one * 1.05f, bright[i % 6]);
            }
        }

        private void BuildExtension()
        {
            Deck(PlaygroundCourse.PoolEnd, PlaygroundCourse.MegaArcStart, 4.4f, 1, slide: true);
            SweepProfile("Megalooping da piscina", PlaygroundCourse.MegaArcStart, PlaygroundCourse.MegaArcEnd,
                2.2f, bright[1], bright[0], slide: true, banked: true);
            Deck(PlaygroundCourse.MegaArcEnd, PlaygroundCourse.SideBounceStart, 4.4f, 1, slide: true);
            float arcSpan = PlaygroundCourse.MegaArcEnd - PlaygroundCourse.MegaArcStart;
            for (int i = 0; i <= 12; i++)
            {
                float x = PlaygroundCourse.MegaArcStart + i * arcSpan / 12f;
                AddSlideBrace(x, 2.2f, banked: true);
                if (i != 3 && i != 9) continue;
                Vector3 anchor = Point(x) - TrackUp(x) * 0.55f + Vector3.forward * 2.1f;
                float outside = i == 3 ? 2.4f : -2.4f;
                Vector3 upright = new Vector3(anchor.x + outside, anchor.y, anchor.z + 1.7f);
                Link(anchor, upright, 0.62f, pastel[4]);
                Post(upright, 0.76f, pastel[1]);
            }

            for (int i = 0; i <= 3; i++)
            {
                float x = PlaygroundCourse.SideBounceStart + i * 15f;
                Vector3 pad = new Vector3(x, PlaygroundCourse.BounceHeight(i), PlaygroundCourse.BounceDepth(i));
                Shape("Aro rosa da cama elástica lateral", PrimitiveType.Cylinder, pad + Vector3.down * 0.22f,
                    new Vector3(4.6f, 0.24f, 4.6f), bright[i % 2 == 0 ? 2 : 0]);
                Shape("Lona da cama elástica lateral", PrimitiveType.Cylinder, pad + Vector3.down * 0.12f,
                    new Vector3(3.96f, 0.12f, 3.96f), trampoline);
                Vector3 mount = pad + Vector3.down * 0.64f;
                Link(mount, new Vector3(mount.x, mount.y, 11.8f), 0.48f, bright[1]);
                Post(new Vector3(mount.x, mount.y, 11.8f), 0.60f, pastel[1]);
            }

            BuildTube(PlaygroundCourse.LoopTubeStart, PlaygroundCourse.SprintStart, true);
            Deck(PlaygroundCourse.SprintStart, PlaygroundCourse.FastTubeStart, 4.1f, 1);
            for (int i = 0; i < PlaygroundCourse.Triangles.Length; i++)
                BuildTriangle(PlaygroundCourse.Triangles[i], rubber[i]);
            BuildTube(PlaygroundCourse.FastTubeStart, PlaygroundCourse.BreakawayStart, false);
            BuildBreakawayBridges();
        }

        private void BuildFinale()
        {
            BuildFinalePad(Point(PlaygroundFinale.Start), 5.2f, 2);
            for (int i = 0; i < PlaygroundFinale.DescendingContacts.Length; i++)
                BuildElasticWall(PlaygroundFinale.DescendingContacts[i], i, 3.9f - i * 0.23f);

            Vector3 lower = Point(PlaygroundFinale.LowerTrampoline);
            BuildFinalePad(lower, 10.2f, 2);
            for (int i = 0; i < launchBalls.Length; i++)
            {
                float angle = i * 2.39996f;
                float radius = 4.35f * Mathf.Sqrt((i + 0.5f) / launchBalls.Length);
                Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0.16f, Mathf.Sin(angle) * radius);
                launchBalls[i] = Shape("Bolinhas sobre a lona", PrimitiveType.Sphere, lower + offset,
                    Vector3.one * Range(0.32f, 0.56f), bright[i % 6]);
            }

            BuildTube(PlaygroundFinale.TubeStart, PlaygroundFinale.TubeEnd, true);
            for (int i = 0; i < PlaygroundFinale.RicochetContacts.Length; i++)
            {
                float station = PlaygroundFinale.RicochetContacts[i];
                if (i == 0 || i == 3 || i == 5)
                    BuildFinalePad(Point(station), 4.2f + i * 0.21f, (i + 4) % 6);
                else
                    BuildElasticWall(station, i + 5, 3.6f + 0.24f * i);
            }

            BuildFinalePad(Point(PlaygroundFinale.FlightStart), 11f, 0);
            BuildFlightSky();
            BuildFinishPool();
        }

        private void BuildElasticWall(float station, int index, float height)
        {
            Vector3 contact = Point(station);
            float side = Mathf.Sign(contact.z);
            Vector3 center = contact + new Vector3(side < 0f ? -0.63f : 0.23f, 0.88f, side * 0.67f);
            float width = 2.4f + index % 3 * 0.42f;
            int color = index % 3 == 0 ? 0 : index % 3 == 1 ? 1 : 2;
            Transform membrane = Shape("Cama elástica vertical", PrimitiveType.Cube, center,
                new Vector3(width, height, 0.24f), rubberWalls[color]);
            membrane.rotation = Quaternion.Euler(0f, 13f * side, (index % 2 == 0 ? -1f : 1f) * 11f);
            finaleWalls.Add(new ElasticPanel { Station = station, Membrane = membrane });
            Vector3 foot = center - Vector3.up * (height / 2f);
            for (int post = -1; post <= 1; post += 2)
            {
                Vector3 edge = foot + Vector3.right * (post * width / 2f);
                Link(edge, edge + Vector3.up * height, 0.31f, bright[color]);
                Vector3 anchor = new Vector3(edge.x, edge.y, 9.8f);
                Link(edge, anchor, 0.32f, pastel[color]);
                Post(anchor, 0.40f, pastel[color]);
            }
            Link(foot + new Vector3(-width / 2f, height, 0f), foot + new Vector3(width / 2f, height, 0f),
                0.36f, bright[(color + 2) % 6]);
        }

        private void BuildFinalePad(Vector3 point, float width, int color)
        {
            Shape("Aro da cama elástica do circuito", PrimitiveType.Cylinder, point + Vector3.down * 0.28f,
                new Vector3(width, 0.28f, width), bright[color]);
            Shape("Lona da cama elástica do circuito", PrimitiveType.Cylinder, point + Vector3.down * 0.12f,
                new Vector3(width * 0.80f, 0.12f, width * 0.80f), trampoline);
            for (int side = -1; side <= 1; side += 2)
                Post(point + new Vector3(0f, -0.55f, side * width * 0.31f), 0.54f, pastel[color]);
        }

        private void BuildFlightSky()
        {
            Material white = MaterialFor(new Color32(255, 246, 239, 255), null, 0.32f);
            Material iris = MaterialFor(new Color32(33, 23, 60, 255), null, 0.42f);
            for (int i = 0; i < 15; i++)
            {
                float progress = Mathf.Lerp(PlaygroundFinale.FlightStart + 3f, PlaygroundFinale.PoolStart - 2f, i / 14f);
                float size = i % 4 == 1 ? Range(7.8f, 9.5f) : Range(4.4f, 6.5f);
                Vector3 anchor = Point(progress) + new Vector3(Range(-2.6f, 2.6f),
                    Range(-2.9f, 1.0f), 5.9f + i % 3 * 1.62f + size * 0.28f);
                int color = (i + 2) % 6;
                Transform body = Shape("Balão imaginário", PrimitiveType.Sphere, anchor,
                    new Vector3(size * (i % 2 == 0 ? 1.04f : 0.92f), size * (i % 2 == 0 ? 1.08f : 1.30f),
                        size * 0.82f), bright[color]);
                Shape("Nó do balão", PrimitiveType.Capsule, anchor + Vector3.down * size * 0.58f,
                    new Vector3(0.25f, 0.2f, 0.25f), bright[color]).SetParent(body, true);
                Transform tail = Link(anchor + Vector3.down * size * 0.65f,
                    anchor + new Vector3(0.22f, -size * 0.65f - 1.5f, 0f), 0.075f, pastel[color]);
                tail.SetParent(body, true);
                var balloon = new Balloon { Anchor = anchor, Body = body, Eyes = new Transform[2], Pupils = new Transform[2] };
                for (int eye = 0; eye < 2; eye++)
                {
                    Vector3 socket = anchor + new Vector3((eye == 0 ? -1f : 1f) * size * 0.16f, size * 0.10f, -size * 0.405f);
                    balloon.Eyes[eye] = Shape("Olho do balão", PrimitiveType.Sphere, socket,
                        new Vector3(size * 0.23f, size * 0.28f, size * 0.11f), white);
                    balloon.Eyes[eye].SetParent(body, true);
                    Transform pupil = Shape("Pupila que acompanha Yuna", PrimitiveType.Sphere,
                        socket + Vector3.back * size * 0.05f, Vector3.one * size * 0.105f, iris);
                    balloon.Pupils[eye] = pupil;
                    Shape("Brilho no olhar", PrimitiveType.Sphere, pupil.position + new Vector3(-0.018f, 0.023f, -0.047f) * size,
                        Vector3.one * size * 0.028f, white).SetParent(pupil, true);
                }
                Vector3 smile = anchor + new Vector3(0f, -0.15f, -0.412f) * size;
                for (int segment = 0; segment < 5; segment++)
                {
                    float t = segment / 5f;
                    float next = (segment + 1) / 5f;
                    Vector3 left = smile + new Vector3((t - 0.5f) * 0.29f, 0.29f * (t - 0.5f) * (t - 0.5f), 0f) * size;
                    Vector3 right = smile + new Vector3((next - 0.5f) * 0.29f, 0.29f * (next - 0.5f) * (next - 0.5f), 0f) * size;
                    Link(left, right, size * 0.029f, iris).SetParent(body, true);
                }
                balloons.Add(balloon);
                AddFlightStar(anchor + new Vector3(i % 2 == 0 ? 3.25f : -3.25f, 3.4f, 2.1f),
                    0.62f + i % 4 * 0.23f, bright[(color + 3) % 6]);
            }

            for (int i = 0; i < flightStreaks.Length; i++)
            {
                flightStreaks[i] = Shape("Filete de vento do lançamento", PrimitiveType.Capsule, Vector3.zero,
                    new Vector3(0.055f, 1.1f, 0.055f), white);
                flightStreaks[i].gameObject.SetActive(false);
            }
        }

        private void AddFlightStar(Vector3 center, float radius, Material material)
        {
            var vertices = new Vector3[11];
            var indices = new int[30];
            vertices[0] = center;
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float length = i % 2 == 0 ? radius : radius * 0.48f;
                vertices[i + 1] = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * length;
                indices[i * 3 + 1] = (i + 1) % 10 + 1;
                indices[i * 3 + 2] = i + 1;
            }
            DrawMesh("Estrela de papel no voo imaginário", vertices, new Vector2[11], indices, material);
        }

        private void PresentFinale(PlaygroundRun run)
        {
            if (run.X < PlaygroundFinale.Start && run.Section != PlaygroundSection.Breakaway) return;
            float x = run.X;
            foreach (ElasticPanel panel in finaleWalls)
            {
                float pulse = Mathf.Clamp01(1f - Mathf.Abs(x - panel.Station) / 1.7f);
                Vector3 scale = panel.Membrane.localScale;
                scale.z = 0.24f + pulse * 0.46f;
                panel.Membrane.localScale = scale;
            }

            Vector3 launch = Point(PlaygroundFinale.LowerTrampoline);
            float scatter = Mathf.Clamp01((x - PlaygroundFinale.LowerTrampoline) / 16f);
            for (int i = 0; i < launchBalls.Length; i++)
            {
                float angle = i * 2.39996f;
                float radius = 4.35f * Mathf.Sqrt((i + 0.5f) / launchBalls.Length) + scatter * (i % 5) * 0.34f;
                launchBalls[i].position = launch + new Vector3(Mathf.Cos(angle) * radius,
                    0.16f + 4f * scatter * (1f - scatter) * (1.0f + i % 4), Mathf.Sin(angle) * radius);
            }

            Vector3 actor = Point(x) + Vector3.up * 1.0f;
            for (int i = 0; i < balloons.Count; i++)
            {
                Balloon balloon = balloons[i];
                balloon.Body.position = balloon.Anchor + new Vector3(Mathf.Sin(run.Time * 1.45f + i) * 0.32f,
                    Mathf.Sin(run.Time * 2.3f + i) * 0.67f, 0f);
                balloon.Body.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(run.Time * 1.8f + i) * 7.5f);
                for (int j = 0; j < balloon.Pupils.Length; j++)
                {
                    Vector3 eye = balloon.Eyes[j].position;
                    Vector2 toward = Vector2.ClampMagnitude(new Vector2(actor.x - eye.x, actor.y - eye.y) / 7f, 1f);
                    float size = balloon.Body.localScale.x;
                    balloon.Pupils[j].position = eye + new Vector3(toward.x * size * 0.062f,
                        toward.y * size * 0.085f, -size * 0.056f);
                }
            }

            bool flying = PlaygroundFinale.HasWind(x);
            Vector3 forward = (Point(Mathf.Min(x + 0.32f, PlaygroundFinale.PoolStart)) - Point(x)).normalized;
            Vector3 across = new Vector3(-forward.y, forward.x, 0f);
            for (int i = 0; i < flightStreaks.Length; i++)
            {
                Transform streak = flightStreaks[i];
                streak.gameObject.SetActive(flying);
                if (!flying) continue;
                float t = Mathf.Repeat(run.Time * 3.1f + i * 0.173f, 1f);
                streak.position = actor - forward * (0.7f + t * 5.2f)
                    + across * ((i % 5 - 2) * 0.49f) + Vector3.forward * (i % 2 == 0 ? -0.76f : 0.31f);
                streak.rotation = Quaternion.FromToRotation(Vector3.up, forward);
                streak.localScale = new Vector3(0.035f, Mathf.Lerp(0.28f, 1.02f, t), 0.035f);
            }
        }

        private void BuildFinishPool()
        {
            const float start = PlaygroundFinale.PoolStart;
            const float end = PlaygroundEpilogue.Start;
            Deck(start, end, 8f, 1);
            for (int i = 0; i < 270; i++)
            {
                float size = Range(0.29f, 0.67f);
                Shape("Bolinhas da chegada", PrimitiveType.Sphere,
                    new Vector3(Range(start, end), PlaygroundFinale.PoolHeight - 0.07f, Range(-3.80f, 3.80f)),
                    Vector3.one * size, bright[i % 6]);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 rim = new Vector3(0f, 0.32f, side * 4.05f);
                Link(Point(start) + rim, Point(end) + rim, 0.68f, bright[2]);
            }
            Vector3 finish = Point(end - 0.65f);
            Shape("Faixa da saída da piscina", PrimitiveType.Cube, finish + Vector3.up * 0.02f,
                new Vector3(0.40f, 0.05f, 7.8f), bright[3]);
            Link(finish + new Vector3(0f, 0f, 1.72f), finish + new Vector3(0f, 3.2f, 1.72f),
                0.62f, bright[0]);
            Link(finish + new Vector3(0f, 3.2f, 1.72f), finish + new Vector3(0f, 3.2f, -1.72f),
                0.58f, bright[2]);
            Link(finish + new Vector3(0f, 3.2f, -1.72f), finish + new Vector3(0f, 0f, -1.72f),
                0.62f, bright[0]);
        }

        private void BuildEpilogue()
        {
            BuildFinalePad(Point(PlaygroundEpilogue.Start), 6.4f, 2);
            BuildFinalePad(Point(PlaygroundEpilogue.SecondLaunch), 5.6f, 0);
            Deck(PlaygroundEpilogue.FirstTower, PlaygroundEpilogue.FirstBridgeStart, 4.2f, 4);
            BuildToyTower(PlaygroundEpilogue.FirstBridgeEnd, PlaygroundEpilogue.SecondLaunch, 0);
            BuildToyTower(PlaygroundEpilogue.SecondTower, PlaygroundEpilogue.SecondBridgeStart, 2);
            BuildToyTower(PlaygroundEpilogue.SecondBridgeEnd, PlaygroundEpilogue.DropStart, 4);

            Texture2D wood = new Texture2D(128, 64, TextureFormat.RGBA32, true);
            var pixels = new Color[128 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
            {
                float grain = Mathf.Sin(y * 0.83f + Mathf.Sin(x * 0.08f + y * 0.035f) * 1.6f)
                    + 0.4f * Mathf.Sin(y * 2.15f + Mathf.Cos(x * 0.043f) * 3f);
                pixels[y * 128 + x] = Color.Lerp(new Color32(146, 72, 57, 255),
                    new Color32(235, 170, 109, 255), 0.63f + grain * 0.19f);
            }
            wood.SetPixels(pixels);
            wood.Apply(true, true);
            generated.Add(wood);
            Material timber = MaterialFor(Color.white, wood, 0.29f);
            Material approvedWood = Resources.Load<Material>("MaterialPilot/MadeiraMelPintadaV1");
            Material approvedVinyl = Resources.Load<Material>("MaterialPilot/VinilCosturadoAzulPiscina");
            var construction = gameObject.AddComponent<PlaygroundConstructionView>();
            construction.BuildTower(PlaygroundEpilogue.FirstTower, PlaygroundEpilogue.FirstBridgeStart,
                approvedVinyl != null ? approvedVinyl : bright[1], bright[0], approvedWood != null ? approvedWood : timber);
            construction.BuildBridge(PlaygroundEpilogue.FirstBridgeStart, PlaygroundEpilogue.FirstBridgeEnd,
                approvedWood != null ? approvedWood : timber, bright[3], bright[0]);
            BuildWoodBridge(PlaygroundEpilogue.SecondBridgeStart, PlaygroundEpilogue.SecondBridgeEnd, timber);
            for (int i = 0; i < toyFish.Length; i++) BuildToyFish(i);

            Vector3 matStart = Point(PlaygroundEpilogue.MatStart);
            Vector3 matEnd = Point(PlaygroundEpilogue.RunoutStart);
            Vector3 mid = (matStart + matEnd) / 2f;
            Shape("Lona do trampolim gigante", PrimitiveType.Cube, mid - Vector3.up * 0.17f,
                new Vector3(matEnd.x - matStart.x, 0.34f, 6.1f), trampoline);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 rim = new Vector3(0f, -0.08f, side * 3.24f);
                Link(matStart + rim, matEnd + rim, 0.65f, bright[2]);
                for (float x = matStart.x + 2f; x < matEnd.x; x += 6f)
                    Post(new Vector3(x, mid.y - 0.39f, rim.z), 0.68f, bright[1]);
            }
            Deck(PlaygroundEpilogue.RunoutStart, PlaygroundEpilogue.Finished + 2.5f, 5.2f, 1);
            Vector3 rest = Point(PlaygroundEpilogue.Rest);
            Shape("Almofadão do cochilo", PrimitiveType.Capsule, rest + Vector3.down * 0.11f,
                new Vector3(0.33f, 1.52f, 1.25f), rubber[1]).rotation = Quaternion.Euler(0f, 0f, 90f);
            for (int i = 0; i < 6; i++)
                AddFlightStar(rest + new Vector3((i - 2.5f) * 1.1f, 2.8f + (i % 2) * 0.65f, 2.4f),
                    0.18f + i % 3 * 0.11f, pastel[3]);
        }

        private void BuildToyTower(float start, float end, int color)
        {
            Deck(start, end, 4.2f, color);
            Vector3 center = Point((start + end) / 2f);
            Shape("Parede da torre de brinquedo", PrimitiveType.Cube,
                center + new Vector3(0f, -2.2f, 1.78f), new Vector3(end - start, 4.4f, 1.05f), bright[color]);
            Shape("Muralha acolchoada da torre", PrimitiveType.Cube,
                center + new Vector3(0f, 0.42f, 1.78f), new Vector3(end - start, 0.84f, 1.05f), bright[color]);
            for (float x = start + 0.55f; x < end; x += 1.05f)
                Shape("Ameia da torre", PrimitiveType.Capsule, Point(x) + new Vector3(0f, 1.02f, 1.78f),
                    new Vector3(0.60f, 0.32f, 0.74f), bright[3]);
        }

        private void BuildWoodBridge(float start, float end, Material timber)
        {
            Vector3 first = Point(start);
            Vector3 last = Point(end);
            int count = Mathf.CeilToInt(end - start);
            float span = (end - start) / count;
            for (int i = 0; i < count; i++)
            {
                Vector3 center = Point(start + (i + 0.5f) * span);
                Shape("Tábua da ponte suspensa", PrimitiveType.Cube, center - Vector3.up * 0.13f,
                    new Vector3(span - 0.035f, 0.26f, 3.75f), timber);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 offset = new Vector3(0f, side == -1 ? 0.10f : 0.93f, side * 1.77f);
                Link(first + offset, last + offset, 0.13f, vinyl);
                Vector3 previous = first + new Vector3(0f, -0.25f, offset.z);
                for (int i = 1; i <= 12; i++)
                {
                    float t = i / 12f;
                    Vector3 rope = Vector3.Lerp(first, last, t) +
                        new Vector3(0f, -0.25f - 4.8f * t * (1f - t), offset.z);
                    Link(previous, rope, 0.13f, bright[3]);
                    previous = rope;
                }
                for (int i = 0; i <= count; i += 4)
                {
                    Vector3 point = Point(start + i * span) + new Vector3(0f, 0f, offset.z);
                    Link(point - Vector3.up * 0.19f, point + Vector3.up * (offset.y + 0.12f),
                        0.18f, bright[2]);
                }
            }
        }

        private void BuildToyFish(int index)
        {
            Vector3 origin = Point(PlaygroundEpilogue.FishStations[index]) + new Vector3(0f, -4.5f, -2.4f);
            Transform fish = new GameObject("Piranha de brinquedo").transform;
            fish.SetParent(transform, false);
            fish.position = origin;
            Material body = bright[index == 1 ? 4 : 0];
            Shape("Corpo de plástico", PrimitiveType.Sphere, origin, new Vector3(2.05f, 1.32f, 0.88f), body)
                .SetParent(fish, true);
            Shape("Cauda articulada", PrimitiveType.Capsule, origin + Vector3.left * 1.03f,
                new Vector3(0.62f, 0.57f, 0.38f), bright[3]).SetParent(fish, true);
            Shape("Olho pintado da piranha", PrimitiveType.Sphere, origin + new Vector3(0.43f, 0.32f, -0.42f),
                Vector3.one * 0.34f, vinyl).SetParent(fish, true);
            Shape("Pupila pintada", PrimitiveType.Sphere, origin + new Vector3(0.50f, 0.33f, -0.56f),
                Vector3.one * 0.13f, trampoline).SetParent(fish, true);
            Link(origin + new Vector3(0.3f, -0.22f, -0.36f), origin + new Vector3(0.88f, -0.10f, -0.27f),
                0.12f, trampoline).SetParent(fish, true);
            toyFish[index] = fish;
        }

        private void PresentEpilogue(PlaygroundRun run)
        {
            if (run.X < PlaygroundEpilogue.Start - 12f) return;
            for (int i = 0; i < toyFish.Length; i++)
            {
                toyFish[i].position = new Vector3(PlaygroundEpilogue.FishStations[i],
                    PlaygroundEpilogue.FishHeight(i, run.Time), -2.4f);
                toyFish[i].localScale = new Vector3(i == 1 ? -1f : 1f, 1f, 1f);
                toyFish[i].rotation = Quaternion.Euler(0f, 0f, 9f * Mathf.Sin(run.Time * 7.4f + i));
            }
            if (matBallViews == null)
            {
                matBallViews = new Transform[run.MatBalls.Count];
                for (int i = 0; i < matBallViews.Length; i++)
                    matBallViews[i] = Shape("Bola solta no trampolim gigante", PrimitiveType.Sphere, Vector3.zero,
                        Vector3.one * Range(0.32f, 0.55f), bright[i % 6]);
            }
            for (int i = 0; i < matBallViews.Length; i++)
            {
                PlaygroundMatBall ball = run.MatBalls[i];
                float depth = Mathf.Sin(i * 2.399f) * (0.55f + i % 3 * 0.46f);
                matBallViews[i].position = new Vector3(ball.X, PlaygroundEpilogue.MatHeight + 0.21f + ball.Height, depth);
            }
        }

        private void BuildTube(float start, float end, bool banked)
        {
            SweepProfile("Piso interno do tubo", start, end, 1.78f, bright[1], bright[0], slide: true, banked: banked);
            int modules = Mathf.CeilToInt((end - start) / 6.4f);
            float span = (end - start) / modules;
            for (int i = 0; i < modules; i++)
            {
                float x = start + i * span;
                float next = i == modules - 1 ? end : start + (i + 1) * span;
                float windowStart = x + span * 0.27f;
                float windowEnd = x + span * 0.88f;
                Material shell = bright[i % 2 == 0 ? 1 : 2];
                TubeShell(x, windowStart, 2.13f, banked, shell);
                TubeShell(windowStart, windowEnd, 2.10f, banked, glass);
                TubeShell(windowEnd, next, 2.13f, banked, shell);
                TubeShell(windowStart - 0.11f, windowStart + 0.11f, 2.25f, banked, bright[0]);
                TubeShell(windowEnd - 0.11f, windowEnd + 0.11f, 2.25f, banked, bright[0]);
                Vector3 mount = Point(x) - (banked ? TrackUp(x) : Vector3.up) * 0.48f + Vector3.forward * 1.6f;
                Post(mount, 0.64f, pastel[1]);
            }
        }

        private void TubeShell(float start, float end, float radius, bool banked, Material material)
        {
            const int sides = 22;
            int rows = Mathf.Max(1, Mathf.CeilToInt((end - start) * 4f));
            var vertices = new Vector3[(rows + 1) * (sides + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>(rows * sides * 6);
            for (int row = 0; row <= rows; row++)
            {
                float x = Mathf.Lerp(start, end, row / (float)rows);
                Vector3 up = banked ? TrackUp(x) : Vector3.up;
                Vector3 center = Point(x) + up * 1.67f;
                for (int side = 0; side <= sides; side++)
                {
                    float angle = Mathf.Lerp(-2.78f, 2.78f, side / (float)sides);
                    int index = row * (sides + 1) + side;
                    vertices[index] = center + radius * (up * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle));
                    uv[index] = new Vector2(x * 0.45f, side / (float)sides);
                    if (row == rows || side == sides) continue;
                    int next = index + sides + 1;
                    triangles.Add(index);
                    triangles.Add(index + 1);
                    triangles.Add(next);
                    triangles.Add(next);
                    triangles.Add(index + 1);
                    triangles.Add(next + 1);
                }
            }
            DrawMesh("Casca do tubo", vertices, uv, triangles.ToArray(), material);
        }

        private void BuildTriangle(float x, Material material)
        {
            Vector3 origin = Point(x);
            const int samples = 12;
            const float halfDepth = 0.76f;
            var vertices = new Vector3[(samples + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>();
            for (int i = 0; i <= samples; i++)
            {
                float u = i / (float)samples;
                float offset = Mathf.Lerp(-PlaygroundCourse.TriangleHalfWidth, PlaygroundCourse.TriangleHalfWidth, u);
                float height = PlaygroundCourse.TriangleTop(offset);
                vertices[2 * i] = origin + new Vector3(offset, height, -halfDepth);
                vertices[2 * i + 1] = origin + new Vector3(offset, height, halfDepth);
                uv[2 * i] = new Vector2(u, 0f);
                uv[2 * i + 1] = new Vector2(u, 1f);
                if (i == samples) continue;
                int v = 2 * i;
                triangles.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
                if (i > 0)
                    triangles.AddRange(new[] { 0, v, v + 2, 1, v + 3, v + 1 });
            }
            DrawMesh("Triângulo baixo de borracha macia", vertices, uv, triangles.ToArray(), material);
        }

        private void BuildBreakawayBridges()
        {
            const int pieces = 8;
            for (int bridge = 0; bridge < PlaygroundCourse.BreakawayBridges.Length; bridge++)
            {
                float start = PlaygroundCourse.BreakawayBridges[bridge];
                float end = start + PlaygroundCourse.BreakawaySpan;
                float landingEnd = bridge + 1 < PlaygroundCourse.BreakawayBridges.Length
                    ? PlaygroundCourse.BreakawayBridges[bridge + 1] : PlaygroundFinale.Start;
                breakawayPlanks[bridge] = new Transform[pieces];
                float width = PlaygroundCourse.BreakawaySpan / pieces;
                for (int i = 0; i < pieces; i++)
                {
                    Vector3 center = Point(start + (i + 0.5f) * width);
                    Transform plank = Shape("Segmento de ponte que cede", PrimitiveType.Cube, center - Vector3.up * 0.19f,
                        new Vector3(width - 0.045f, 0.38f, 3.35f), bright[i % 2 == 0 ? 1 : 2]);
                    breakawayPlanks[bridge][i] = plank;
                    float markerX = PlaygroundCourse.BreakawayBallX(bridge) - PlaygroundCourse.BreakawayJumpLead;
                    if (markerX >= center.x - width / 2f && markerX < center.x + width / 2f)
                    {
                        Transform marker = Shape("Faixa de salto na ponte", PrimitiveType.Cube,
                            Point(markerX) + Vector3.up * 0.012f, new Vector3(0.32f, 0.025f, 3.15f), bright[3]);
                        marker.SetParent(plank, true);
                    }
                    Transform rail = Link(center + new Vector3(-width / 2f, 0.52f, 1.53f),
                        center + new Vector3(width / 2f, 0.52f, 1.53f), 0.19f, bright[0]);
                    rail.SetParent(plank, true);
                    Transform joint = Link(center + new Vector3(0f, -0.18f, 1.53f),
                        center + new Vector3(0f, 0.52f, 1.53f), 0.19f, bright[0]);
                    joint.SetParent(plank, true);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Post(Point(start) + new Vector3(0f, -0.2f, side * 1.5f), 0.68f, pastel[1]);
                    Post(Point(end) + new Vector3(0f, -0.2f, side * 1.5f), 0.68f, pastel[1]);
                }
                Deck(end, landingEnd, 3.7f, 1);
                breakawayBalls[bridge] = Shape("Bola saltadora da ponte", PrimitiveType.Sphere,
                    Point(PlaygroundCourse.BreakawayBallX(bridge)), Vector3.one * 1.05f, bright[5]);
            }
        }

        private void PresentBreakaway(PlaygroundRun run)
        {
            for (int bridge = 0; bridge < breakawayPlanks.Length; bridge++)
            {
                float age = run.BridgeAge(bridge);
                Transform[] planks = breakawayPlanks[bridge];
                float width = PlaygroundCourse.BreakawaySpan / planks.Length;
                for (int i = 0; i < planks.Length; i++)
                {
                    float sinceDrop = Mathf.Max(0f, age - PlaygroundCourse.BreakawayTime);
                    float warning = age > 0.52f && sinceDrop == 0f ? Mathf.Sin(age * 63f + i) * 0.046f : 0f;
                    Vector3 center = Point(PlaygroundCourse.BreakawayBridges[bridge] + (i + 0.5f) * width);
                    planks[i].position = center - Vector3.up * (0.19f + sinceDrop * sinceDrop * 12f - warning);
                    planks[i].rotation = Quaternion.Euler(0f, 0f, Mathf.Min(90f, sinceDrop * 78f) * (i % 2 == 0 ? 1f : -1f));
                    planks[i].gameObject.SetActive(sinceDrop < 1.4f);
                }
                breakawayBalls[bridge].gameObject.SetActive(age < PlaygroundCourse.BreakawayTime);
                breakawayBalls[bridge].position = Point(PlaygroundCourse.BreakawayBallX(bridge))
                    + Vector3.up * PlaygroundCourse.BreakawayBallHeight(run.Time);
            }
        }

        private void Background()
        {
            const float span = 16f;
            const float floor = -7.7f;
            const float near = 13f;
            const float far = 34f;
            Vector3 slabSize = new Vector3(PlaygroundCourse.End + 70f, 1f, 100f);
            Shape("Piso interno acolchoado", PrimitiveType.Cube,
                new Vector3(PlaygroundCourse.End / 2, floor - 0.5f, -3f), slabSize, pastel[1]);

            Material hall = MaterialFor(new Color32(52, 53, 133, 255), null, 0.12f);
            Material lamp = MaterialFor(new Color32(210, 232, 255, 255), null, 0.15f);
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(0.76f, 0.84f, 0.93f) * 0.78f);

            float previousCeiling = 0f;
            for (int bay = -1; bay * span < PlaygroundCourse.End + span; bay++)
            {
                float x = bay * span;
                // Step the ceiling down with the course so the enclosure stays visible from the camera.
                float ceiling = Mathf.Max(10f, (Mathf.Floor(PlaygroundCourse.Height(x + 5f) / 5f) + 3f) * 5f);
                if (x + span > PlaygroundCourse.MegaCenterX - PlaygroundCourse.MegaRadius &&
                    x < PlaygroundCourse.MegaCenterX + PlaygroundCourse.MegaRadius)
                    ceiling = Mathf.Max(ceiling, 53f);
                if (x + span > PlaygroundCourse.LoopTubeStart && x < PlaygroundCourse.SprintStart)
                    ceiling = Mathf.Max(ceiling, 32f);
                if (x + span > 654f && x < PlaygroundFinale.PoolStart)
                    ceiling = Mathf.Max(ceiling, 83f);
                Shape("Painel do teto interno", PrimitiveType.Cube,
                    new Vector3(x + span / 2, ceiling + 0.45f, 14f),
                    new Vector3(span + 0.02f, 0.9f, 47f), hall);
                if (bay > -1 && !Mathf.Approximately(previousCeiling, ceiling))
                {
                    Shape("Fechamento entre níveis do teto", PrimitiveType.Cube,
                        new Vector3(x, (ceiling + previousCeiling) / 2, 14f),
                        new Vector3(0.7f, Mathf.Abs(ceiling - previousCeiling) + 0.9f, 47f), hall);
                }
                previousCeiling = ceiling;
                Shape("Parede interna", PrimitiveType.Cube, new Vector3(x + span / 2, (ceiling + floor) / 2f, far + 1f),
                    new Vector3(span + 0.04f, ceiling - floor, 0.8f), hall);
                Shape("Luminária embutida", PrimitiveType.Cube, new Vector3(x + 6f, ceiling - 0.08f, near + 4f),
                    new Vector3(4.2f, 0.15f, 2.7f), lamp);

                bool tubeRoom = x + span > PlaygroundCourse.LoopTubeStart && x < PlaygroundCourse.BreakawayStart;
                if (tubeRoom)
                {
                    // In this bay the near wall is a solid padded skin. It meets the roof and floor.
                    // The game camera reads it behind the tube's own solid shells and windows.
                    Shape("Parede fechada de plástico e borracha", PrimitiveType.Cube,
                        new Vector3(x + span / 2, (ceiling + floor) / 2f, 12.9f),
                        new Vector3(span + 0.07f, ceiling - floor, 0.70f), rubberWalls[(bay + 3) % 6]);
                    Shape("Faixa maciça acolchoada", PrimitiveType.Cube,
                        new Vector3(x + span / 2, floor + 1.0f, 12.49f),
                        new Vector3(span + 0.04f, 2.0f, 0.44f), pastel[4]);
                    Shape("Parede do lado da câmera", PrimitiveType.Cube,
                        new Vector3(x + span / 2, (ceiling + floor) / 2f, -52f),
                        new Vector3(span + 0.07f, ceiling - floor, 0.70f), hall);
                    Shape("Teto do recinto fechado", PrimitiveType.Cube,
                        new Vector3(x + span / 2, ceiling + 0.42f, -19.5f),
                        new Vector3(span + 0.04f, 0.84f, 65.7f), hall);
                    continue;
                }

                Vector3 beam = new Vector3(x, ceiling, near);
                Link(beam, beam + Vector3.forward * (far - near), 0.57f, bright[(bay + 7) % 6]);
                NetPanel(beam, beam + Vector3.right * span, Vector3.forward * (far - near), 0.63f);
                for (int layer = 0; layer < 2; layer++)
                {
                    float z = layer == 0 ? near : far;
                    int color = (bay + layer + 7) % 6;
                    for (float y = floor; y < ceiling; y += 5f)
                    {
                        float top = Mathf.Min(y + 5f, ceiling);
                        Vector3 left = new Vector3(x, y, z);
                        Vector3 right = left + Vector3.right * span;
                        Link(left, new Vector3(x, top, z), 0.68f, bright[color]);
                        Link(left, right, 0.55f, bright[(color + 2) % 6]);
                        NetPanel(left, right, Vector3.up * (top - y), 0.52f);
                        if ((Mathf.RoundToInt((y - floor) / 5f) + bay + layer) % 3 == 0)
                        {
                            Shape("Passarela interna de espuma", PrimitiveType.Cube,
                                left + new Vector3(span / 2, -0.18f, 1.9f),
                                new Vector3(span, 0.38f, 3.8f), pastel[(color + 3) % 6]);
                        }
                    }
                }

                float tubeY = Mathf.Clamp(PlaygroundCourse.Height(x + 8f) + 1f, floor + 6f, ceiling - 6f);
                float canopyY = Mathf.Min(ceiling - 1f, PlaygroundCourse.Height(x + 8f) + 4.7f);
                Vector3 canopy = new Vector3(x, canopyY, near);
                Vector3 canopyEnd = canopy + Vector3.right * span;
                Link(canopy, canopyEnd, 0.36f, bright[(bay + 10) % 6]);
                Link(canopy, new Vector3(x, ceiling, near), 0.45f, bright[(bay + 7) % 6]);
                NetPanel(canopy, canopyEnd, Vector3.forward * 7.5f, 0.6f);

                bool behindLoopings = x + span > PlaygroundCourse.SlidesStart && x < PlaygroundCourse.LoopsEnd ||
                    x + span > PlaygroundCourse.PoolEnd && x < PlaygroundCourse.SprintStart;
                if (bay % 2 == 0 && !behindLoopings && x + span <= PlaygroundFinale.Start)
                    ScenicTube(new Vector3(x + 8f, tubeY, near + 5.5f), (bay + 6) % 6);
            }
        }

        private void DressBackgroundEquipment()
        {
            BuildTreatSlide("slide_A", new Vector3(23f, 10f, 17.2f), new Vector3(9.5f, 6.1f, 4.5f));
            BuildTreatSlide("slide_B", new Vector3(119f, 8f, 17.8f), new Vector3(10f, 7.2f, 5.8f));

            Vector3 seesaw = new Vector3(72f, 2.3f, 17.2f);
            ScenicLanding(seesaw, new Vector2(8.8f, 4.4f));
            PlaceTreat("seesaw_small", seesaw, new Vector3(1.15f, 0.85f, 1.65f), 90f, pastel[1]);
            PlaceTreat("seesaw_small_seat", seesaw + Vector3.up * 0.56f,
                new Vector3(4.8f, 0.7f, 0.8f), 90f, pastel[2]);

            Vector3 pool = Point(PlaygroundCourse.PoolStart);
            Link(pool + new Vector3(0.12f, 0.22f, 1.53f), pool + new Vector3(0.12f, 0.22f, 2.75f), 0.40f, bright[0]);
            Link(pool + new Vector3(0.12f, 0.22f, -2.75f), pool + new Vector3(0.12f, 0.22f, -1.53f), 0.40f, bright[0]);
            PlaceTreat("slide_A_chute", new Vector3(293f, 0.22f, 3.9f),
                new Vector3(1.85f, 2.6f, 4.2f), 180f, bright[1]);
            ScenicLanding(new Vector3(293f, 2.67f, 5.75f), new Vector2(2.4f, 1.4f));
            PlaceTreat("fence_post", new Vector3(293.95f, 2.67f, 5.75f),
                new Vector3(0.40f, 0.95f, 0.40f), 0f, bright[2]);

            Vector3 toys = new Vector3(298f, -2.7f, 17.5f);
            ScenicLanding(toys, new Vector2(12f, 5.6f));
            PlaceTreat("spring_horse_A", toys + Vector3.left * 1.4f,
                new Vector3(1.15f, 0.23f, 1.15f), 55f, pastel[1]);
            PlaceTreat("spring_horse_A_seat", toys + Vector3.left * 1.4f + Vector3.up * 0.17f,
                new Vector3(2.0f, 1.92f, 1.65f), 55f, pastel[2]);
            PlaceTreat("sandcastle_A", toys + Vector3.right * 2f, new Vector3(1.4f, 1.35f, 1.4f), 25f, pastel[0]);
            PlaceTreat("sandcastle_B", toys + Vector3.right * 3.5f, new Vector3(1.3f, 1.6f, 1.3f), 0f, pastel[4]);
        }

        private void BuildTreatSlide(string model, Vector3 center, Vector3 dimensions)
        {
            // The stock slide faces +Z. Turn its run-out toward +X and link both levels to the hall.
            ScenicLanding(center + Vector3.right * 1.3f, new Vector2(dimensions.x + 2f, dimensions.z + 0.5f));
            PlaceTreat(model, center, dimensions, 90f, pastel[1]);
            float platformFraction = model == "slide_A" ? 0.55f : 0.53f;
            Vector3 upper = center + new Vector3(-dimensions.x * 0.48f, dimensions.y * platformFraction, 0f);
            ScenicLanding(upper, new Vector2(2.3f, dimensions.z));
        }

        private void ScenicLanding(Vector3 top, Vector2 footprint)
        {
            Shape("Piso ligado à estrutura traseira", PrimitiveType.Cube, top - Vector3.up * 0.22f,
                new Vector3(footprint.x, 0.44f, footprint.y), pastel[4]);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 anchor = top + new Vector3(footprint.x * 0.42f * side, -0.32f, footprint.y * 0.35f);
                Post(anchor, 0.52f, pastel[0]);
                Link(anchor, new Vector3(anchor.x, anchor.y, 13f), 0.35f, pastel[1]);
            }
        }

        private void PlaceTreat(string model, Vector3 bottom, Vector3 dimensions, float yaw, Material material)
        {
            GameObject asset = Resources.Load<GameObject>("BrinquedaoTinyTreats/" + model);
            if (asset == null)
            {
                Debug.LogError("Malha Tiny Treats ausente: " + model, this);
                return;
            }

            var wrapper = new GameObject("Tiny Treats – " + model);
            wrapper.transform.SetParent(transform, false);
            GameObject instance = Instantiate(asset, wrapper.transform);
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogError("Malha Tiny Treats sem renderizador: " + model, this);
                Destroy(wrapper);
                return;
            }

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }

            Vector3 size = bounds.size;
            Vector3 scale = new Vector3(dimensions.x / size.x, dimensions.y / size.y, dimensions.z / size.z);
            Vector3 pivot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            wrapper.transform.localScale = scale;
            wrapper.transform.position = bottom - Vector3.Scale(pivot - transform.position, scale);
        }

        private void NetPanel(Vector3 a, Vector3 b, Vector3 rise, float spacing)
        {
            // Build the net as a single double-sided mesh across each opening.
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 across = b - a;
            int columns = Mathf.CeilToInt(across.magnitude / spacing);
            int rows = Mathf.CeilToInt(rise.magnitude / spacing);
            for (int i = 0; i <= columns; i++)
            {
                Vector3 start = a + across * (i / (float)columns);
                Strand(start, start + rise, across.normalized * 0.019f);
            }
            for (int i = 0; i <= rows; i++)
            {
                Vector3 start = a + rise * (i / (float)rows);
                Strand(start, start + across, rise.normalized * 0.019f);
            }
            DrawMesh("Rede de proteção", vertices.ToArray(), null, triangles.ToArray(), net);

            void Strand(Vector3 start, Vector3 end, Vector3 halfWidth)
            {
                int first = vertices.Count;
                vertices.Add(start - halfWidth);
                vertices.Add(start + halfWidth);
                vertices.Add(end - halfWidth);
                vertices.Add(end + halfWidth);
                triangles.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 });
            }
        }

        private void ScenicTube(Vector3 center, int color)
        {
            const int bands = 8;
            const int sides = 14;
            const int rows = 5;
            for (int band = 0; band < bands; band++)
            {
                var vertices = new Vector3[(rows + 1) * (sides + 1)];
                var uv = new Vector2[vertices.Length];
                var indices = new int[rows * sides * 6];
                int index = 0;
                for (int row = 0; row <= rows; row++)
                {
                    float t = (band + row / (float)rows) / bands;
                    float angle = Mathf.Lerp(-0.55f, Mathf.PI * 1.72f, t);
                    Vector3 radial = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                    Vector3 path = center + radial * 4.45f + Vector3.forward * (t * 7f);
                    for (int side = 0; side <= sides; side++)
                    {
                        float around = side * Mathf.PI * 2f / sides;
                        int v = row * (sides + 1) + side;
                        vertices[v] = path + (radial * Mathf.Cos(around) + Vector3.forward * Mathf.Sin(around)) * 1.32f;
                        uv[v] = new Vector2(row / (float)rows, side / (float)sides);
                        if (row == rows || side == sides) continue;
                        int w = v + sides + 1;
                        indices[index++] = v; indices[index++] = w; indices[index++] = v + 1;
                        indices[index++] = v + 1; indices[index++] = w; indices[index++] = w + 1;
                    }
                }
                Material material = band == 2 || band == 6 ? glass : bright[(color + (band / 2) * 2) % 6];
                DrawMesh("Tubo espiral do fundo", vertices, uv, indices, material);
            }
            Post(center - Vector3.up * 4.45f + Vector3.forward * 3.5f, 0.62f, bright[color]);
            Link(center + Vector3.up * 4.3f, center + Vector3.up * 4.3f + Vector3.back * 5.5f,
                0.55f, bright[(color + 3) % 6]);
        }

        private void Post(Vector3 top, float width, Material color)
        {
            Link(new Vector3(top.x, -7.7f, top.z), top, width, color);
        }

        private Transform Link(Vector3 a, Vector3 b, float width, Material material)
        {
            Vector3 delta = b - a;
            Transform piece = Shape("Conexão acolchoada", PrimitiveType.Capsule, (a + b) / 2f,
                new Vector3(width, (delta.magnitude + width) / 2f, width), material);
            piece.rotation = Quaternion.FromToRotation(Vector3.up, delta);
            return piece;
        }

        private void SweepProfile(string label, float start, float end, float halfWidth,
            Material surface, Material trim, bool slide, bool banked = false, Material finishPanel = null)
        {
            // Closed cross-section in local (depth, height). The camera-facing wall is lower
            // so the channel reads in side view while Yuna remains visible.
            Vector2[] profile = slide ? new[]
            {
                new Vector2(-1.02f, -0.17f), new Vector2(-1.06f, 0.21f),
                new Vector2(-1.02f, 0.36f), new Vector2(-0.94f, 0.41f),
                new Vector2(-0.87f, 0.33f), new Vector2(-0.82f, 0.10f),
                new Vector2(-0.72f, 0f), new Vector2(0f, 0f), new Vector2(0.71f, 0f),
                new Vector2(0.82f, 0.16f), new Vector2(0.89f, 0.59f),
                new Vector2(0.95f, 0.70f), new Vector2(1.03f, 0.65f),
                new Vector2(1.07f, 0.51f), new Vector2(1.03f, -0.18f),
                new Vector2(0.86f, -0.29f), new Vector2(-0.86f, -0.29f)
            } : new[]
            {
                new Vector2(-1f, -0.19f), new Vector2(-1.01f, -0.08f), new Vector2(-0.94f, 0f),
                new Vector2(0f, 0f), new Vector2(0.94f, 0f), new Vector2(1.01f, -0.08f),
                new Vector2(1f, -0.19f), new Vector2(0.94f, -0.24f), new Vector2(-0.94f, -0.24f)
            };

            int panels = Mathf.Max(1, Mathf.CeilToInt((end - start) / 2.2f));
            const int rowsPerPanel = 8;
            int rows = panels * rowsPerPanel;
            int columns = profile.Length + 1;
            var vertices = new Vector3[(rows + 1) * columns];
            var uv = new Vector2[vertices.Length];
            var materials = finishPanel == null ? new[] { surface, trim } : new[] { surface, trim, finishPanel };
            var faces = new List<int>[materials.Length];
            for (int i = 0; i < faces.Length; i++)
                faces[i] = new List<int>();
            for (int row = 0; row <= rows; row++)
            {
                float x = Mathf.Lerp(start, end, row / (float)rows);
                Vector3 center = Point(x);
                Vector3 up = banked ? TrackUp(x) : Vector3.up;
                for (int side = 0; side < columns; side++)
                {
                    int v = row * columns + side;
                    Vector2 section = profile[side % profile.Length];
                    vertices[v] = center + up * section.y + Vector3.forward * (section.x * halfWidth);
                    uv[v] = new Vector2(row / (float)rowsPerPanel, side / (float)profile.Length);
                    if (row == rows || side == profile.Length) continue;
                    bool guard = slide ? side < 6 || side >= 8 : row / rowsPerPanel % 2 == 1;
                    bool isFinishPanel = finishPanel != null && row >= rows - rowsPerPanel;
                    List<int> triangles = faces[isFinishPanel ? 2 : guard ? 1 : 0];
                    int next = v + columns;
                    triangles.Add(v);
                    triangles.Add(v + 1);
                    triangles.Add(next);
                    triangles.Add(next);
                    triangles.Add(v + 1);
                    triangles.Add(next + 1);
                }
            }

            DrawMesh(label, vertices, uv, null, surface, faces, materials);
        }

        private void DrawMesh(string label, Vector3[] vertices, Vector2[] uv, int[] indices,
            Material material, List<int>[] faces = null, Material[] materials = null)
        {
            var mesh = new Mesh { name = label, vertices = vertices };
            if (indices != null) mesh.triangles = indices;
            if (uv != null) mesh.uv = uv;
            if (faces != null)
            {
                mesh.subMeshCount = faces.Length;
                for (int i = 0; i < faces.Length; i++)
                    mesh.SetTriangles(faces[i], i);
            }
            mesh.RecalculateNormals();
            generated.Add(mesh);
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            if (materials == null) renderer.sharedMaterial = material;
            else renderer.sharedMaterials = materials;
        }

        private Transform Shape(string label, PrimitiveType primitive, Vector3 point, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = label;
            go.transform.SetParent(transform, false);
            go.transform.position = point;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(go.GetComponent<Collider>());
            return go.transform;
        }

        private Material MaterialFor(Color color, Texture2D texture, float smoothness = 0.51f)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = color,
                mainTexture = texture,
                enableInstancing = true
            };
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Cull", (int)CullMode.Off);
            generated.Add(material);
            return material;
        }

        private Texture2D MakeWearTexture(bool rubberFinish)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = rubberFinish ? "Borracha granulada e gasta" : "Vinil com marcas de uso",
                wrapMode = TextureWrapMode.Repeat
            };
            var colors = new Color[size * size];
            var grainRandom = new Random(rubberFinish ? 291 : 509);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float seamDistance = Mathf.Min(x, size - x);
                float seam = rubberFinish ? 0f : 0.30f * Mathf.Exp(-seamDistance * seamDistance / 5f);
                float stitches = !rubberFinish && seamDistance == 7 && y % 14 < 5 ? 0.11f : 0f;
                float grain = (float)grainRandom.NextDouble() - 0.5f;
                float marks = 0.14f * WearPatch(u, v, 0.21f, 0.28f, 0.078f, 0.32f)
                    + 0.17f * WearPatch(u, v, 0.72f, 0.62f, 0.11f, 0.18f)
                    + 0.12f * WearPatch(u, v, 0.48f, 0.84f, 0.07f, 0.11f);
                float scratches = WearPatch(u, v, 0.65f, 0.41f, 0.12f, 0.009f)
                    + WearPatch(u, v, 0.34f, 0.15f, 0.09f, 0.012f);
                float pebble = Mathf.Sin(u * Mathf.PI * 128f + Mathf.Sin(v * Mathf.PI * 56f))
                    * Mathf.Sin(v * Mathf.PI * 116f);
                float value = 0.96f - seam - stitches - marks + scratches * (rubberFinish ? -0.09f : 0.075f)
                    + grain * (rubberFinish ? 0.16f : 0.063f) + pebble * (rubberFinish ? 0.041f : 0.012f);
                colors[y * size + x] = new Color(value, value * (1f - marks * 0.20f), value * (1f - marks * 0.38f));
            }

            texture.SetPixels(colors);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            generated.Add(texture);
            return texture;
        }

        private static float WearPatch(float u, float v, float x, float y, float width, float height)
        {
            float dx = (u - x) / width;
            float dy = (v - y) / height;
            return Mathf.Exp(-(dx * dx + dy * dy) * 2f);
        }

        internal static Vector3 TrackUp(float x)
        {
            Vector3 tangent = Point(x + 0.025f) - Point(x - 0.025f);
            return new Vector3(-tangent.y, tangent.x, 0f).normalized;
        }

        internal static Vector3 Point(float x) => new Vector3(PlaygroundCourse.WorldX(x), PlaygroundCourse.Height(x), PlaygroundCourse.Depth(x));
        private float Range(float low, float high) => low + (high - low) * (float)random.NextDouble();

        private void OnDestroy()
        {
            foreach (Object asset in generated) Destroy(asset);
        }
    }
}
