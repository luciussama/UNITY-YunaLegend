using System.Collections.Generic;
using UnityEngine;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Runtime
{
    // Renders the catalog's supports and mechanisms. All interaction state belongs to Core.
    internal sealed class PlaygroundCreativeView
    {
        private readonly Transform root;
        private readonly PlaygroundConstructionView construction;
        private readonly Material wood;
        private readonly Material ivory;
        private readonly Material[] colors;
        private readonly Transform[] gates = new Transform[3];
        private readonly Transform[] keys = new Transform[4];
        private readonly Transform[] hints = new Transform[4];
        private readonly Renderer[] hintFaces = new Renderer[4];
        private readonly List<Material> owned = new List<Material>();
        private Transform parcel;
        private Transform hintRail;
        private Camera camera;

        public PlaygroundCreativeView(Transform parent)
        {
            root = new GameObject("Três oficinas do Brinquedão").transform;
            root.SetParent(parent, false);
            construction = root.gameObject.AddComponent<PlaygroundConstructionView>();
            wood = Resources.Load<Material>("MaterialPilot/MadeiraMelPintadaV1");
            Material vinyl = Resources.Load<Material>("MaterialPilot/VinilCosturadoAzulPiscina");
            colors = new[]
            {
                Tint(vinyl, new Color32(235, 106, 91, 255)),
                Tint(vinyl, new Color32(41, 192, 185, 255)),
                Tint(vinyl, new Color32(246, 192, 65, 255)),
                Tint(vinyl, new Color32(166, 133, 208, 255))
            };
            ivory = Tint(vinyl, new Color32(249, 232, 192, 255));
            root.gameObject.AddComponent<PlaygroundCreativeMaterials>().Materials = owned;
        }

        public void BindCamera(Camera value)
        {
            camera = value;
        }

        public void Build()
        {
            for (float x = PlaygroundCreativeCatalog.Start; x < PlaygroundCreativeCatalog.End; x += 2.5f)
            {
                float span = Mathf.Min(2.5f, PlaygroundCreativeCatalog.End - x);
                construction.Board("Tablado mel · apoio contínuo", Point(x + span * 0.5f), span - 0.025f, 5.2f, 0.42f, wood, x * 0.031f);
            }
            foreach (PlaygroundCreativeSpec section in PlaygroundCreativeCatalog.Sections)
            {
                if (section.Kind != PlaygroundCreativeKind.Weave) BuildGate(section);
            }
            BuildEcho();
            BuildParcel();
            BuildFinalSprint();
        }

        private void BuildEcho()
        {
            for (int key = 0; key < keys.Length; key++)
            {
                float x = PlaygroundCreativeCatalog.KeyStation(key);
                keys[key] = Group("Tecla de vinil embutida", Point(x));
                Builder(keys[key]).Board("Lâmina de nota com quinas suaves", Vector3.zero, 2.4f, 4.7f, 0.18f, colors[key]);
                DotSeal(keys[key], new Vector3(0f, 0.035f, -1.55f), key + 1, 0.18f, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 bolt = Point(x) + new Vector3(side * 0.91f, -0.08f, -2.38f);
                    construction.Tube("Pino de fixação da tecla", new[] { bolt, bolt + Vector3.forward * 0.14f }, 0.10f, ivory);
                }
            }
            for (int arrow = 0; arrow < 3; arrow++)
            {
                Vector3 origin = Point(PlaygroundCreativeCatalog.KeyStation(3) + 2f + arrow * 0.8f);
                construction.Tube("Seta pintada do grande impulso", new[]
                {
                    origin + new Vector3(-0.4f, 0.055f, -0.65f),
                    origin + new Vector3(0.4f, 0.055f, 0f),
                    origin + new Vector3(-0.4f, 0.055f, 0.65f)
                }, 0.045f, ivory);
            }
            hintRail = Group("Carga do salto · quatro medalhões", Point(1174f) + Vector3.up * 6f);
            var rail = Builder(hintRail);
            rail.Tube("Travessa de madeira do instrumento", new[] { new Vector3(-4.6f, 0.95f, 0f), new Vector3(4.6f, 0.95f, 0f) }, 0.12f, wood);
            for (int side = -1; side <= 1; side += 2)
                rail.Tube("Haste suspensa da travessa", new[] { new Vector3(side * 4.1f, 0.95f, 0f), new Vector3(side * 4.1f, 7.5f, 0f) }, 0.06f, wood);
            for (int note = 0; note < hints.Length; note++)
            {
                int key = PlaygroundCreativeCatalog.NoteAt(note);
                hints[note] = Group("Medalhão da frase " + (note + 1), hintRail, new Vector3((note - 1.5f) * 1.7f, 0f, 0f));
                var builder = Builder(hints[note]);
                builder.Tube("Cordão do medalhão", new[] { Vector3.up * 0.65f, Vector3.up * 0.95f }, 0.035f, ivory);
                hintFaces[note] = Sphere(hints[note], "Disco acolchoado da nota", Vector3.zero, new Vector3(1.25f, 1.25f, 0.28f), colors[key]).GetComponent<Renderer>();
                DotSeal(hints[note], Vector3.back * 0.18f, key + 1, 0.12f, false);
            }
        }

        private void BuildParcel()
        {
            parcel = Group("Encomenda acolchoada com cinta e selo", Point(PlaygroundCreativeCatalog.ParcelOrigin));
            var builder = Builder(parcel);
            builder.Board("Corpo chanfrado da encomenda", Vector3.up * PlaygroundCreativeCatalog.ParcelHeight, 2.2f, 2.3f, PlaygroundCreativeCatalog.ParcelHeight, colors[1]);
            builder.Board("Cinta superior da encomenda", Vector3.up * (PlaygroundCreativeCatalog.ParcelHeight + 0.02f), 0.32f, 2.36f, 0.055f, colors[2]);
            for (int side = -1; side <= 1; side += 2)
            {
                builder.Tube("Cinta vertical presa ao pacote", new[] { new Vector3(0f, 0.07f, side * 1.17f), new Vector3(0f, PlaygroundCreativeCatalog.ParcelHeight, side * 1.17f) }, 0.14f, colors[2]);
                for (int stitch = 0; stitch < 10; stitch++)
                {
                    float x = -0.93f + stitch * 0.205f;
                    builder.Tube("Ponto aparente de costura", new[] { new Vector3(x, 0.18f, side * 1.16f), new Vector3(x + 0.08f, 0.23f, side * 1.16f) }, 0.018f, ivory);
                }
            }
            DotSeal(parcel, new Vector3(0.59f, 0.85f, -1.18f), 3, 0.12f, false);
            Transform dock = Group("Encaixe da encomenda com selo igual", Point(PlaygroundCreativeCatalog.ParcelDock));
            Builder(dock).Board("Rebaixo mel do encaixe", Vector3.up * 0.018f, 3.2f, 3.2f, 0.10f, wood);
            DotSeal(dock, new Vector3(0f, 0.04f, -1.30f), 3, 0.14f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Builder(dock).Tube("Canto amarelo de alinhamento", new[] { new Vector3(side * 1.4f, 0.08f, -1.25f), new Vector3(side * 1.4f, 0.08f, 1.25f) }, 0.055f, colors[2]);
            }
        }

        private void BuildFinalSprint()
        {
            for (int i = 0; i < PlaygroundCreativeCatalog.FinalStepStations.Length; i++)
            {
                float x = PlaygroundCreativeCatalog.FinalStepStations[i];
                float h = PlaygroundCreativeCatalog.FinalStepHeights[i];
                Transform step = Group("Degrau acolchoado final " + (i + 1), Point(x));
                var builder = Builder(step);
                builder.Board("Almofada de degrau", Vector3.up * h, PlaygroundCreativeCatalog.FinalStepHalfWidth * 2f, 3.8f, h, colors[i % colors.Length]);
                builder.Board("Faixa superior do degrau", Vector3.up * (h + 0.02f), PlaygroundCreativeCatalog.FinalStepHalfWidth * 1.75f, 3.5f, 0.06f, ivory);
            }

            Transform spring = Group("Mini trampolim da reta final", Point(PlaygroundCreativeCatalog.FinalSpringStation));
            var springBuilder = Builder(spring);
            springBuilder.Board("Base do trampolim", Vector3.up * 0.22f, PlaygroundCreativeCatalog.FinalSpringHalfWidth * 2f, 4.2f, 0.22f, wood);
            springBuilder.Board("Lona elástica de impulso", Vector3.up * 0.42f, PlaygroundCreativeCatalog.FinalSpringHalfWidth * 1.85f, 3.8f, 0.16f, colors[2]);
            for (int arrow = 0; arrow < 2; arrow++)
            {
                Vector3 origin = Point(PlaygroundCreativeCatalog.FinalSpringStation - 0.6f + arrow * 0.9f);
                construction.Tube("Seta de impulso do trampolim", new[]
                {
                    origin + new Vector3(-0.35f, 0.48f, -0.55f),
                    origin + new Vector3(0.35f, 0.48f, 0f),
                    origin + new Vector3(-0.35f, 0.48f, 0.55f)
                }, 0.045f, ivory);
            }

            Transform mound = Group("Monte macio de almofadas", Point(PlaygroundCreativeCatalog.FinalMoundCenter));
            var moundBuilder = Builder(mound);
            float moundH = PlaygroundCreativeCatalog.FinalMoundHeight;
            moundBuilder.Board("Base larga das almofadas", Vector3.up * (moundH * 0.55f), PlaygroundCreativeCatalog.FinalMoundHalfWidth * 2f, 4.2f, moundH * 0.55f, colors[3]);
            moundBuilder.Board("Topo acolchoado do monte", Vector3.up * moundH, PlaygroundCreativeCatalog.FinalMoundHalfWidth * 1.55f, 3.7f, moundH * 0.50f, colors[1]);
            moundBuilder.Board("Detalhe central da almofada", Vector3.up * (moundH + 0.02f), PlaygroundCreativeCatalog.FinalMoundHalfWidth * 1.2f, 3.1f, 0.06f, colors[2]);

            for (int i = 0; i < PlaygroundCreativeCatalog.FinalHurdleStations.Length; i++)
            {
                float x = PlaygroundCreativeCatalog.FinalHurdleStations[i];
                float h = PlaygroundCreativeCatalog.FinalHurdleHeight;
                Transform hurdle = Group("Barreirinha acolchoada " + (i + 1), Point(x));
                var builder = Builder(hurdle);
                builder.Board("Travessa baixa de espuma", Vector3.up * h, 0.65f, 4.1f, 0.36f, colors[(i + 1) % colors.Length]);
                builder.Board("Listra de destaque", Vector3.up * (h + 0.02f), 0.42f, 3.8f, 0.05f, ivory);
                for (int side = -1; side <= 1; side += 2)
                    builder.Tube("Apoio da barreirinha", new[] { new Vector3(0f, 0f, side * 1.95f), new Vector3(0f, h - 0.1f, side * 1.95f) }, 0.11f, wood);
            }

            float archX = PlaygroundCreativeCatalog.FinalArchStation;
            for (int side = -1; side <= 1; side += 2)
                construction.Tube("Poste do arco final", new[] { Point(archX) + new Vector3(0f, 0f, side * 2.55f), Point(archX) + new Vector3(0f, 4.9f, side * 2.55f) }, 0.18f, wood);
            construction.Board("Faixa festiva do arco final", Point(archX) + Vector3.up * 4.65f, 0.45f, 5.4f, 0.48f, colors[0]);
            construction.Board("Detalhe claro do arco final", Point(archX) + Vector3.up * 4.68f, 0.48f, 4.6f, 0.14f, ivory);
        }

        private void BuildGate(PlaygroundCreativeSpec spec)
        {
            int index = (int)spec.Kind;
            Transform gate = Group("Portinhola da oficina " + spec.Kind, Point(spec.Gate));
            gates[index] = gate;
            var builder = Builder(gate);
            if (spec.Kind == PlaygroundCreativeKind.Parcel)
            {
                float top = PlaygroundCreativeCatalog.ParcelFenceHeight;
                for (int row = 0; row < 3; row++)
                    builder.Board("Travessa acolchoada da cerca saltável", new Vector3(0f, 0.85f + row * 1.1f, 0f), 0.34f, 5.1f, 0.42f, colors[(row + 1) % colors.Length]);
                builder.Board("Borda superior da cerca", new Vector3(0f, top, 0f), 0.38f, 5.15f, 0.14f, ivory);
                for (int side = -1; side <= 1; side += 2)
                    construction.Tube("Montante da cerca saltável", new[] { Point(spec.Gate) + new Vector3(0f, 0f, side * 2.7f), Point(spec.Gate) + new Vector3(0f, top + 0.12f, side * 2.7f) }, 0.18f, wood);
                return;
            }
            for (int row = 0; row < 4; row++)
                builder.Board("Travessa acolchoada da portinhola", new Vector3(0f, 0.9f + row * 0.95f, 0f), 0.3f, 5.1f, 0.40f, colors[(row + index) % colors.Length]);
            for (int side = -1; side <= 1; side += 2)
                construction.Tube("Montante de madeira da portinhola", new[] { Point(spec.Gate) + new Vector3(0f, 0f, side * 2.7f), Point(spec.Gate) + new Vector3(0f, 5.3f, side * 2.7f) }, 0.18f, wood);
        }

        public void Present(PlaygroundRun run)
        {
            if (run.Creative == null) return;
            var progress = run.Creative;
            bool[] open = { progress.Echo.Solved, false, true };
            for (int gate = 0; gate < gates.Length; gate++)
            {
                if (gates[gate] != null)
                    gates[gate].localPosition = Point(PlaygroundCreativeCatalog.Sections[gate].Gate) + Vector3.up * (open[gate] ? 5.6f : 0f);
            }
            for (int key = 0; key < keys.Length; key++)
            {
                keys[key].localPosition = Point(PlaygroundCreativeCatalog.KeyStation(key))
                    + Vector3.up * progress.Echo.KeyOffset(key);
            }
            for (int note = 0; note < hints.Length; note++)
            {
                bool charged = progress.Echo.IsActivated(note);
                hints[note].localScale = Vector3.one * (charged ? 1.13f : 0.8f);
                hintFaces[note].sharedMaterial = charged ? colors[note] : wood;
            }
            parcel.localPosition = Point(progress.Parcel.X) - Vector3.up * (progress.Parcel.Docked ? 0.06f : 0f);
            bool inEcho = run.X >= PlaygroundCreativeCatalog.Start && run.X < PlaygroundCreativeCatalog.ParcelStart;
            hintRail.gameObject.SetActive(inEcho);
            if (camera != null && inEcho)
            {
                float distance = Vector3.Dot(Point(run.X) - camera.transform.position, camera.transform.forward);
                hintRail.position = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.80f, distance));
                hintRail.rotation = camera.transform.rotation;
                float span = Vector3.Distance(camera.ViewportToWorldPoint(new Vector3(0.1f, 0.8f, distance)), camera.ViewportToWorldPoint(new Vector3(0.9f, 0.8f, distance)));
                hintRail.localScale = Vector3.one * Mathf.Min(1f, span / 10f);
            }
        }

        private void DotSeal(Transform parent, Vector3 center, int count, float radius, bool horizontal)
        {
            for (int dot = 0; dot < count; dot++)
            {
                Vector3 offset = Vector3.right * ((dot - (count - 1) * 0.5f) * radius * 2.7f);
                Vector3 scale = horizontal ? new Vector3(radius * 2f, 0.045f, radius * 2f) : new Vector3(radius * 2f, radius * 2f, 0.045f);
                Sphere(parent, "Ponto do selo tátil", center + offset, scale, ivory);
            }
        }

        private void Spiral(PlaygroundConstructionView builder, Vector3 center, float radius, bool horizontal)
        {
            var points = new List<Vector3>();
            for (int i = 0; i <= 64; i++)
            {
                float t = i / 64f;
                float angle = t * Mathf.PI * 4.5f;
                float x = Mathf.Cos(angle) * radius * t;
                float y = Mathf.Sin(angle) * radius * t;
                points.Add(center + (horizontal ? new Vector3(x, 0f, y) : new Vector3(x, y, 0f)));
            }
            builder.Tube("Espiral pintada do mecanismo", points, 0.038f, ivory);
        }

        private Material Tint(Material source, Color color)
        {
            var material = new Material(source) { color = color };
            // Neutral approved wear carries the palette without multiplying it by cyan dye.
            material.mainTexture = Resources.Load<Texture2D>("MaterialPilot/BorrachaPintadaV7");
            owned.Add(material);
            return material;
        }

        private static Vector3 Point(float x) => PlaygroundScenery.Point(x);
        private static PlaygroundConstructionView Builder(Transform parent) => parent.gameObject.AddComponent<PlaygroundConstructionView>();
        private Transform Group(string label, Vector3 position) => Group(label, root, position);
        private static Transform Group(string label, Transform parent, Vector3 position)
        {
            Transform group = new GameObject(label).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        private static Transform Sphere(Transform parent, string label, Vector3 center, Vector3 scale, Material material)
        {
            var sphere = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            sphere.transform.SetParent(parent, false);
            sphere.transform.localPosition = center;
            sphere.transform.localScale = scale;
            sphere.GetComponent<MeshFilter>().sharedMesh = PlaygroundProceduralAssets.GetBuiltinMesh(PrimitiveType.Sphere);
            sphere.GetComponent<MeshRenderer>().sharedMaterial = material;
            return sphere.transform;
        }
    }

    internal sealed class PlaygroundCreativeMaterials : MonoBehaviour
    {
        internal List<Material> Materials;
        private void OnDestroy()
        {
            if (Materials == null) return;
            foreach (Material material in Materials) Destroy(material);
        }
    }
}
