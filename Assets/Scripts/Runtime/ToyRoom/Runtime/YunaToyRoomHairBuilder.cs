using System;
using System.Collections.Generic;
using UnityEngine;

namespace YunaLegend.ToyRoom.Runtime
{
    /// <summary>
    /// Construtor runtime de cabelo 3D da Yuna na Fase 2 (Toy Room):
    /// gera calota castanha volumosa, franja suave sobre a testa, mechas laterais
    /// e DOIS rabos de cavalo gemeos (maria-chiquinha) com xuxinhas coral-rosa,
    /// ancorados diretamente ao osso Head com shader URP/Painterly seguro para WebGL.
    /// </summary>
    public static class YunaToyRoomHairBuilder
    {
        public const string HairRootName = "Yuna_HairRoot";
        public const string LeftPonytailPivotName = "Ponytail_L_Pivot";
        public const string RightPonytailPivotName = "Ponytail_R_Pivot";

        private const float Pi = Mathf.PI;

        private static readonly Vector3 LeftPonytailLocalPos = new(-0.170f, 0.185f, -0.105f);
        private static readonly Vector3 RightPonytailLocalPos = new(0.170f, 0.185f, -0.105f);

        private static Texture2D cachedHairTexture;
        private static Texture2D cachedScrunchieTexture;

        /// <summary>
        /// Garante que o cabelo completo com dois ponytails esteja montado sob o osso Head.
        /// Idempotente: se ja existir, apenas devolve os pivos esquerdo e direito.
        /// </summary>
        public static bool EnsureTwinPonytailHair(
            Transform bodyRoot,
            Transform headBone,
            out Transform ponytailLeftPivot,
            out Transform ponytailRightPivot)
        {
            ponytailLeftPivot = null;
            ponytailRightPivot = null;

            if (headBone == null)
            {
                return false;
            }

            Transform existingRoot = headBone.Find(HairRootName);
            if (existingRoot != null)
            {
                ponytailLeftPivot = existingRoot.Find(LeftPonytailPivotName);
                ponytailRightPivot = existingRoot.Find(RightPonytailPivotName);
                return ponytailLeftPivot != null && ponytailRightPivot != null;
            }

            Shader shader = ResolveWebGlSafeShader(bodyRoot);
            Material hairMat = CreateHairMaterial(shader, outlineWidth: 0.0022f);
            Material strandMat = CreateHairMaterial(shader, outlineWidth: 0.0010f);
            Material scrunchieMat = CreateScrunchieMaterial(shader, outlineWidth: 0.0020f);

            var hairRootGo = new GameObject(HairRootName);
            Transform hairRoot = hairRootGo.transform;
            hairRoot.SetParent(headBone, false);
            hairRoot.localPosition = Vector3.zero;
            hairRoot.localRotation = Quaternion.identity;
            hairRoot.localScale = Vector3.one;

            BuildHairCap(hairRoot, hairMat);
            BuildForeheadBangs(hairRoot, strandMat);
            BuildSideLocks(hairRoot, strandMat);

            ponytailLeftPivot = BuildTwinPonytail(
                hairRoot,
                LeftPonytailPivotName,
                LeftPonytailLocalPos,
                side: -1,
                scrunchieMat,
                hairMat,
                strandMat);

            ponytailRightPivot = BuildTwinPonytail(
                hairRoot,
                RightPonytailPivotName,
                RightPonytailLocalPos,
                side: 1,
                scrunchieMat,
                hairMat,
                strandMat);

            return true;
        }

        private static Shader ResolveWebGlSafeShader(Transform bodyRoot)
        {
            if (bodyRoot != null)
            {
                var smr = bodyRoot.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr != null && smr.sharedMaterial != null && smr.sharedMaterial.shader != null)
                {
                    return smr.sharedMaterial.shader;
                }

                var mr = bodyRoot.GetComponentInChildren<MeshRenderer>(true);
                if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.shader != null)
                {
                    return mr.sharedMaterial.shader;
                }
            }

            return Shader.Find("YunaLegend/ToyRoom_Painterly3D")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Sprites/Default");
        }

        private static Material CreateHairMaterial(Shader shader, float outlineWidth)
        {
            var mat = new Material(shader)
            {
                name = outlineWidth > 0.0015f ? "M_Yuna_HairRuntime" : "M_Yuna_HairStrandRuntime"
            };

            Texture2D hairTex = GetOrCreateHairTexture();
            ApplyCommonMaterialProps(
                mat,
                hairTex,
                baseColor: Color.white,
                shadowColor: new Color(0.56f, 0.36f, 0.28f, 1f),
                rimColor: new Color(1.0f, 0.84f, 0.62f, 1f),
                outlineColor: new Color(0.24f, 0.12f, 0.07f, 1f),
                outlineWidth: outlineWidth,
                brushNoise: 0.035f);
            return mat;
        }

        private static Material CreateScrunchieMaterial(Shader shader, float outlineWidth)
        {
            var mat = new Material(shader)
            {
                name = "M_Yuna_ScrunchieRuntime"
            };

            Texture2D scrunchieTex = GetOrCreateScrunchieTexture();
            ApplyCommonMaterialProps(
                mat,
                scrunchieTex,
                baseColor: Color.white,
                shadowColor: new Color(0.76f, 0.42f, 0.44f, 1f),
                rimColor: new Color(1.0f, 0.88f, 0.84f, 1f),
                outlineColor: new Color(0.42f, 0.14f, 0.16f, 1f),
                outlineWidth: outlineWidth,
                brushNoise: 0.03f);
            return mat;
        }

        private static void ApplyCommonMaterialProps(
            Material mat,
            Texture2D texture,
            Color baseColor,
            Color shadowColor,
            Color rimColor,
            Color outlineColor,
            float outlineWidth,
            float brushNoise)
        {
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", texture);
            }

            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", texture);
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", baseColor);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", baseColor);
            }

            if (mat.HasProperty("_ShadowColor"))
            {
                mat.SetColor("_ShadowColor", shadowColor);
            }

            if (mat.HasProperty("_RimColor"))
            {
                mat.SetColor("_RimColor", rimColor);
            }

            if (mat.HasProperty("_RimStrength"))
            {
                mat.SetFloat("_RimStrength", 0.18f);
            }

            if (mat.HasProperty("_OutlineColor"))
            {
                mat.SetColor("_OutlineColor", outlineColor);
            }

            if (mat.HasProperty("_OutlineWidth"))
            {
                mat.SetFloat("_OutlineWidth", outlineWidth);
            }

            if (mat.HasProperty("_BrushNoiseStrength"))
            {
                mat.SetFloat("_BrushNoiseStrength", brushNoise);
            }

            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", Color.black);
            }

            if (mat.HasProperty("_OcclusionFade"))
            {
                mat.SetFloat("_OcclusionFade", 1f);
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.25f);
            }
        }

        private static Texture2D GetOrCreateHairTexture()
        {
            if (cachedHairTexture != null)
            {
                return cachedHairTexture;
            }

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "T_Yuna_Hair_Runtime",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color deepChestnut = new(0.24f, 0.12f, 0.07f, 1f);
            Color midChestnut = new(0.36f, 0.21f, 0.12f, 1f);
            Color warmHighlight = new(0.55f, 0.34f, 0.19f, 1f);

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                float sheenBand = Mathf.Exp(-Mathf.Pow((v - 0.38f) / 0.18f, 2f)) * 0.42f;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float wave = Mathf.Sin(v * Pi * 2.5f) * 0.035f;
                    float fineStrands = 0.5f + 0.5f * Mathf.Sin((u + wave) * 2f * Pi * 18f);
                    float broadLocks = 0.5f + 0.5f * Mathf.Cos((u - wave * 0.5f) * 2f * Pi * 6f);
                    float tone = Mathf.Clamp01(0.32f + 0.42f * fineStrands + 0.26f * broadLocks);

                    Color col = Color.Lerp(deepChestnut, midChestnut, tone);
                    col = Color.Lerp(col, warmHighlight, Mathf.Clamp01(sheenBand * (0.45f + 0.55f * fineStrands)));
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, true);
            cachedHairTexture = tex;
            return cachedHairTexture;
        }

        private static Texture2D GetOrCreateScrunchieTexture()
        {
            if (cachedScrunchieTexture != null)
            {
                return cachedScrunchieTexture;
            }

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "T_Yuna_Scrunchie_Runtime",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color coralDeep = new(0.76f, 0.28f, 0.28f, 1f);
            Color coralMid = new(0.92f, 0.44f, 0.42f, 1f);
            Color coralHighlight = new(0.98f, 0.66f, 0.62f, 1f);

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                float ribHighlight = Mathf.Exp(-Mathf.Pow((v - 0.5f) / 0.28f, 2f)) * 0.35f;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / (size - 1);
                    float pleats = 0.5f + 0.5f * Mathf.Sin(u * 2f * Pi * 14f);
                    Color col = Color.Lerp(coralDeep, coralMid, 0.35f + 0.65f * pleats);
                    col = Color.Lerp(col, coralHighlight, ribHighlight * (0.4f + 0.6f * pleats));
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, true);
            cachedScrunchieTexture = tex;
            return cachedScrunchieTexture;
        }

        private static void BuildHairCap(Transform hairRoot, Material hairMat)
        {
            // Calota cheia em castanho quente abracando o topo, laterais e nuca do modelo Yuna_ToyRoom.obj,
            // mantendo a abertura frontal limpa sobre o rosto (+Z).
            Mesh capMesh = CreateParametricMesh("Yuna_HairCap_Runtime", 48, 24, (u, v) =>
            {
                float a = (u - 0.5f) * 2f * Pi;
                float frontFaceMask = Mathf.Exp(-Mathf.Pow(a / 0.98f, 2f));
                float maxPhi = Mathf.Lerp(2.38f, 0.94f, frontFaceMask);
                float phi = 0.002f + v * maxPhi;

                float crownLift = Mathf.Exp(-phi * 1.45f) * 0.028f;
                float softLocks = 1f + 0.016f * Mathf.Cos(a * 10f) * Mathf.Sin(phi);

                float x = 0.222f * Mathf.Sin(phi) * Mathf.Sin(a) * softLocks;
                float y = 0.185f + (0.228f + crownLift) * Mathf.Cos(phi);
                float z = -0.025f + 0.232f * Mathf.Sin(phi) * Mathf.Cos(a) * softLocks;
                return new Vector3(x, y, z);
            });

            AttachMesh("Hair_Cap", hairRoot, capMesh, hairMat);
        }

        private static void BuildForeheadBangs(Transform hairRoot, Material strandMat)
        {
            var specs = new (Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float w, float th, float hook)[]
            {
                // Franja central macia acima dos olhos
                (new Vector3(-0.012f, 0.382f, 0.045f), new Vector3(0.004f, 0.348f, 0.165f), new Vector3(0.018f, 0.285f, 0.198f), new Vector3(0.030f, 0.225f, 0.186f), 0.068f, 0.020f, 0.008f),
                // Mechas varridas para a direita (+X)
                (new Vector3(0.015f, 0.378f, 0.040f), new Vector3(0.062f, 0.340f, 0.158f), new Vector3(0.102f, 0.278f, 0.186f), new Vector3(0.125f, 0.218f, 0.168f), 0.068f, 0.020f, 0.010f),
                (new Vector3(0.042f, 0.368f, 0.028f), new Vector3(0.115f, 0.326f, 0.136f), new Vector3(0.165f, 0.262f, 0.150f), new Vector3(0.188f, 0.205f, 0.118f), 0.064f, 0.018f, 0.010f),
                // Mechas varridas para a esquerda (-X)
                (new Vector3(-0.020f, 0.378f, 0.042f), new Vector3(-0.056f, 0.342f, 0.158f), new Vector3(-0.092f, 0.278f, 0.188f), new Vector3(-0.112f, 0.218f, 0.168f), 0.068f, 0.020f, -0.008f),
                (new Vector3(-0.045f, 0.368f, 0.028f), new Vector3(-0.115f, 0.326f, 0.136f), new Vector3(-0.165f, 0.262f, 0.150f), new Vector3(-0.188f, 0.205f, 0.118f), 0.064f, 0.018f, -0.010f),
                // Mecha frontal secundaria direita/esquerda para volume cheio
                (new Vector3(0.002f, 0.386f, 0.050f), new Vector3(0.036f, 0.352f, 0.168f), new Vector3(0.062f, 0.292f, 0.196f), new Vector3(0.078f, 0.235f, 0.182f), 0.058f, 0.018f, 0.006f),
                (new Vector3(-0.008f, 0.386f, 0.050f), new Vector3(-0.032f, 0.352f, 0.168f), new Vector3(-0.052f, 0.292f, 0.196f), new Vector3(-0.064f, 0.235f, 0.182f), 0.058f, 0.018f, -0.006f)
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                Mesh bangMesh = CreateHairRibbonLockMesh(
                    $"Yuna_Bang_{i}",
                    s.p0,
                    s.p1,
                    s.p2,
                    s.p3,
                    s.w,
                    s.th,
                    s.hook,
                    sides: 10,
                    segments: 14);
                AttachMesh($"Bang_{i}", hairRoot, bangMesh, strandMat);
            }
        }

        private static void BuildSideLocks(Transform hairRoot, Material strandMat)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                Mesh sideLock = CreateHairRibbonLockMesh(
                    $"Yuna_SideLock_{tag}",
                    new Vector3(side * 0.160f, 0.285f, 0.050f),
                    new Vector3(side * 0.214f, 0.210f, 0.072f),
                    new Vector3(side * 0.218f, 0.125f, 0.068f),
                    new Vector3(side * 0.188f, 0.068f, 0.080f),
                    width: 0.048f,
                    thickness: 0.018f,
                    tipHookOffset: -side * 0.012f,
                    sides: 10,
                    segments: 14);
                AttachMesh($"SideLock_{tag}", hairRoot, sideLock, strandMat);
            }
        }

        private static Transform BuildTwinPonytail(
            Transform hairRoot,
            string pivotName,
            Vector3 pivotLocalPos,
            int side,
            Material scrunchieMat,
            Material hairMat,
            Material strandMat)
        {
            string tag = side < 0 ? "L" : "R";

            var pivotGo = new GameObject(pivotName);
            Transform pivot = pivotGo.transform;
            pivot.SetParent(hairRoot, false);
            pivot.localPosition = pivotLocalPos;
            pivot.localRotation = Quaternion.identity;
            pivot.localScale = Vector3.one;

            // 1. Xuxinha coral-rosa franzida na base de cada maria-chiquinha (discreta e mais baixa)
            Mesh scrunchieMesh = CreateParametricMesh($"Yuna_Scrunchie_{tag}", 32, 14, (u, v) =>
            {
                float a = u * 2f * Pi;
                float b = v * 2f * Pi;
                float folds = 1f + 0.24f * Mathf.Sin(a * 12f + Mathf.Sin(b * 2f));
                const float majorR = 0.048f;
                float minorR = 0.022f * folds;
                float r = majorR + minorR * Mathf.Cos(b);
                return new Vector3(
                    r * Mathf.Cos(a),
                    minorR * 1.08f * Mathf.Sin(b) + 0.005f * Mathf.Cos(a * 12f),
                    r * Mathf.Sin(a) * 0.92f);
            });
            GameObject scrunchieGo = AttachMesh($"Scrunchie_{tag}", pivot, scrunchieMesh, scrunchieMat);
            scrunchieGo.transform.localPosition = new Vector3(side * 0.010f, 0.002f, -0.010f);
            scrunchieGo.transform.localRotation = Quaternion.Euler(18f, side * -28f, side * -72f);

            // 2. Massa cacheada do rabo de cavalo com caimento suave para baixo (sem arco armado de "chifre")
            Vector3 p0 = Vector3.zero;
            Vector3 p1 = new(side * 0.065f, 0.005f, -0.048f);
            Vector3 p2 = new(side * 0.105f, -0.095f, -0.078f);
            Vector3 p3 = new(side * 0.078f, -0.215f, -0.052f);

            Mesh massMesh = CreateParametricMesh($"Yuna_PonytailMass_{tag}", 36, 26, (u, v) =>
            {
                float t = Mathf.Clamp(v, 0.002f, 0.998f);
                float a = u * 2f * Pi;

                Vector3 spine = Bezier(p0, p1, p2, p3, t);
                Vector3 nextSpine = Bezier(p0, p1, p2, p3, Mathf.Min(1f, t + 0.008f));
                Vector3 tangent = (nextSpine - spine).normalized;
                if (tangent.sqrMagnitude < 0.01f)
                {
                    tangent = Vector3.down;
                }

                Vector3 refUp = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
                Vector3 bx = Vector3.Cross(tangent, refUp).normalized;
                Vector3 by = Vector3.Cross(bx, tangent).normalized;

                float env = Mathf.Sin(Pi * Mathf.Pow(t, 0.68f));
                float rx = 0.032f + 0.064f * env;
                float ry = 0.032f + 0.068f * env;

                float curlLobes = 1f
                    + 0.11f * Mathf.Sin(a * 6f + t * 7.0f * side) * env
                    + 0.06f * Mathf.Cos(a * 10f - t * 8.5f * side) * env;

                return spine + bx * (rx * curlLobes * Mathf.Cos(a)) + by * (ry * curlLobes * Mathf.Sin(a));
            });
            AttachMesh($"PonytailMass_{tag}", pivot, massMesh, hairMat);

            // 3. Cachos delicados acompanhando o caimento natural do ponytail (fiel a girl-acting-v1.png)
            for (int i = 0; i < 6; i++)
            {
                float ringT = 0.34f + 0.54f * (i / 5f);
                float angle = (i * 2f * Pi / 6f) + (side < 0 ? 0.35f : 0.95f);
                Vector3 anchor = Bezier(p0, p1, p2, p3, ringT);
                float env = Mathf.Sin(Pi * Mathf.Pow(ringT, 0.68f));

                Vector3 outDir = new(
                    Mathf.Cos(angle) * 0.050f * env + side * 0.012f,
                    Mathf.Sin(angle) * 0.042f * env - 0.026f,
                    -0.024f * env);
                Vector3 tipOffset = new(
                    outDir.x * 1.25f + side * 0.010f,
                    outDir.y * 1.15f - 0.052f,
                    outDir.z - 0.020f);
                float hookSign = (i % 2 == 0) ? side : -side;

                Mesh curlMesh = CreateHairRibbonLockMesh(
                    $"Yuna_PonytailCurl_{tag}_{i}",
                    anchor + outDir * 0.30f,
                    anchor + outDir * 0.78f - Vector3.up * 0.008f,
                    anchor + tipOffset,
                    anchor + tipOffset + new Vector3(hookSign * 0.024f, 0.010f, 0.016f),
                    width: 0.040f,
                    thickness: 0.024f,
                    tipHookOffset: hookSign * 0.014f,
                    sides: 10,
                    segments: 12);
                AttachMesh($"PonytailCurl_{tag}_{i}", pivot, curlMesh, strandMat);
            }

            return pivot;
        }

        private static Mesh CreateHairRibbonLockMesh(
            string name,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            float width,
            float thickness,
            float tipHookOffset,
            int sides,
            int segments)
        {
            return CreateParametricMesh(name, sides, segments, (u, v) =>
            {
                float t = Mathf.Clamp(v, 0.002f, 0.998f);
                Vector3 center = Bezier(p0, p1, p2, p3, t);
                Vector3 tangent = (Bezier(p0, p1, p2, p3, Mathf.Min(1f, t + 0.005f))
                    - Bezier(p0, p1, p2, p3, Mathf.Max(0f, t - 0.005f))).normalized;
                if (tangent.sqrMagnitude < 0.01f)
                {
                    tangent = Vector3.down;
                }

                Vector3 radialOut = center.sqrMagnitude > 0.0001f ? center.normalized : Vector3.forward;
                Vector3 bx = Vector3.Cross(tangent, radialOut).normalized;
                if (bx.sqrMagnitude < 0.01f)
                {
                    bx = Vector3.right;
                }

                Vector3 bz = Vector3.Cross(bx, tangent).normalized;

                float hookT = Mathf.Clamp01((t - 0.70f) / 0.30f);
                center += bx * (tipHookOffset * hookT * hookT) + bz * (Mathf.Abs(tipHookOffset) * 0.40f * hookT * hookT);

                float taper = Mathf.Pow(Mathf.Sin(Pi * t), 0.32f) * (1f - 0.76f * Mathf.Pow(t, 2.2f));
                float a = u * 2f * Pi;
                float strandGroove = 1f + 0.14f * Mathf.Cos(a * 3f);
                float xOff = Mathf.Cos(a) * width * 0.5f * taper;
                float zOff = (Mathf.Sin(a) * thickness * 0.5f * strandGroove - 0.22f * thickness * Mathf.Cos(a) * Mathf.Cos(a)) * taper;
                return center + bx * xOff + bz * zOff;
            });
        }

        private static Mesh CreateParametricMesh(
            string meshName,
            int nu,
            int nv,
            Func<float, float, Vector3> evalPoint)
        {
            int vertCount = (nu + 1) * (nv + 1);
            var verts = new List<Vector3>(vertCount);
            var norms = new List<Vector3>(vertCount);
            var uvs = new List<Vector2>(vertCount);
            var tris = new List<int>(nu * nv * 6);

            const float eps = 0.002f;
            Vector3 centroid = Vector3.zero;

            for (int j = 0; j <= nv; j++)
            {
                float v = (float)j / nv;
                for (int i = 0; i <= nu; i++)
                {
                    float u = (float)i / nu;
                    Vector3 p = evalPoint(u, v);
                    Vector3 du = evalPoint(u + eps, v) - evalPoint(u - eps, v);
                    Vector3 dv = evalPoint(u, Mathf.Min(1f, v + eps)) - evalPoint(u, Mathf.Max(0f, v - eps));
                    Vector3 n = Vector3.Cross(du.normalized, dv.normalized).normalized;
                    if (n.sqrMagnitude < 0.1f)
                    {
                        n = p.sqrMagnitude > 0.0001f ? p.normalized : Vector3.up;
                    }

                    verts.Add(p);
                    norms.Add(n);
                    uvs.Add(new Vector2(u, v));
                    centroid += p;
                }
            }

            if (verts.Count > 0)
            {
                centroid /= verts.Count;
            }

            float outwardAlignment = 0f;
            for (int k = 0; k < verts.Count; k++)
            {
                outwardAlignment += Vector3.Dot(norms[k], verts[k] - centroid);
            }

            bool flipWinding = outwardAlignment < 0f;
            if (flipWinding)
            {
                for (int k = 0; k < norms.Count; k++)
                {
                    norms[k] = -norms[k];
                }
            }

            for (int j = 0; j < nv; j++)
            {
                for (int i = 0; i < nu; i++)
                {
                    int a = j * (nu + 1) + i;
                    int b = a + nu + 1;
                    if (flipWinding)
                    {
                        tris.Add(a);
                        tris.Add(b);
                        tris.Add(a + 1);
                        tris.Add(a + 1);
                        tris.Add(b);
                        tris.Add(b + 1);
                    }
                    else
                    {
                        tris.Add(a);
                        tris.Add(a + 1);
                        tris.Add(b);
                        tris.Add(a + 1);
                        tris.Add(b + 1);
                        tris.Add(b);
                    }
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject AttachMesh(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        private static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0
                + 3f * u * u * t * p1
                + 3f * u * t * t * p2
                + t * t * t * p3;
        }
    }
}
